using System.Collections.Generic;
using LudeonTK;
using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// One pawn of the lineup: where it stands, which way it faces and what it holds, for a log
// legend and for re-applying the facing later.
public class LineupEntry
{
    public int row;
    public int column;
    public IntVec3 cell;
    public Rot4 facing;
    public Pawn pawn;
    public PlushToy toy;
    public string description;
}

// Dev-mode helpers for looking at the toy in a running game: a fixed grid of pawns holding
// toys, a tool that puts a toy on a clicked pawn, and a replay of the first-load allowance. The same lineup feeds the screenshot
// driver (VisualProbe, compiled only with -p:VisualProbe=true).
//
// Engine facts relied on (1.7.5028 rev893, decompile-verified):
//   - DebugActionAttribute lives in LudeonTK; ToolMap passes no argument and ToolMapForPawns
//     passes the clicked Pawn. DebugToolsSpawning builds a child or baby with
//     PawnGenerationRequest.developmentalStages and spawns it with GenSpawn.Spawn.
//   - Pawn_ApparelTracker.Wear runs Notify_Equipped, which is where a toy adds its hediff.
//   - Biotech children and babies may have no drafter, so a pawn without one is kept still
//     with a long Wait job instead.
public static class ToyLineup
{
    // Column order, left to right.
    public static readonly Rot4[] Facings = { Rot4.South, Rot4.East, Rot4.North, Rot4.West };

    private const int Spacing = 2;

    // Lays the lineup out with its top-left cell at origin: columns are the four facings, rows
    // run down the map. Returns the pawns that could be placed.
    public static List<LineupEntry> Spawn(Map map, IntVec3 origin)
    {
        var entries = new List<LineupEntry>();
        ToyLook small = LookOf("Husky");
        string smallName = small.IsValid ? small.Source.defName : "random";
        ToyLook large = LargeLook();

        int row = 0;
        SpawnRow(map, origin, row++, entries, small, DevelopmentalStage.Adult, false, "adult, no weapon, " + smallName);
        if (ModsConfig.BiotechActive)
        {
            SpawnRow(map, origin, row++, entries, small, DevelopmentalStage.Child, false, "child, " + smallName);
            SpawnRow(map, origin, row++, entries, small, DevelopmentalStage.Baby, false, "baby, " + smallName);
        }
        SpawnRow(map, origin, row++, entries, small, DevelopmentalStage.Adult, true, "adult, rifle, drafted (toy hidden), " + smallName);
        SpawnRow(map, origin, row, entries, large, DevelopmentalStage.Adult, false,
            "adult, no weapon, " + (large.IsValid ? large.Source.defName : "random"));
        return entries;
    }

    // A pawn with a toy, not yet placed on the map. A baby is half a year old unless an age is
    // given: that is the race's first life stage with or without Toddlers, whose toddler stage
    // starts at one year (without it the whole Baby range is one life stage).
    public static Pawn MakePawn(DevelopmentalStage stage, bool rifle, float? ageYears = null)
    {
        if (ageYears == null && stage == DevelopmentalStage.Baby)
            ageYears = 0.5f;
        Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(
            PawnKindDefOf.Colonist, Faction.OfPlayer, PawnGenerationContext.NonPlayer,
            forceGenerateNewPawn: true, allowDowned: true, canGeneratePawnRelations: false,
            mustBeCapableOfViolence: stage == DevelopmentalStage.Adult,
            fixedBiologicalAge: ageYears, fixedChronologicalAge: ageYears,
            developmentalStages: stage, dontGiveWeapon: true));
        if (rifle)
        {
            ThingDef rifleDef = DefDatabase<ThingDef>.GetNamedSilentFail("Gun_BoltActionRifle");
            if (rifleDef != null && ThingMaker.MakeThing(rifleDef) is ThingWithComps weapon)
                pawn.equipment.AddEquipment(weapon);
        }
        return pawn;
    }

    // Makes a toy with the given look and puts it on the pawn.
    public static PlushToy GiveToy(Pawn pawn, ToyLook look)
    {
        // A generated child may already hold one (PawnApparelGenerator patch).
        pawn.HeldToy()?.Destroy();
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        if (look.IsValid)
            toy.SetLook(look);
        pawn.apparel.Wear(toy, dropReplacedApparel: false);
        return toy;
    }

    // The look of a named kind (variant rolled the way a real pawn would), or a random look
    // when the kind is missing or not in the pool.
    public static ToyLook LookOf(string defName)
    {
        PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        return kind != null && ToyPool.Contains(kind) ? new ToyLook(kind) : ToyPool.RandomLook();
    }

    private static ToyLook LargeLook()
    {
        foreach (string name in new[] { "Thrumbo", "Elephant", "Megasloth", "Dromedary" })
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(name);
            if (kind != null && ToyPool.Contains(kind))
                return ToyPool.RandomLookFor(kind);
        }
        return ToyPool.RandomLook();
    }

    private static void SpawnRow(Map map, IntVec3 origin, int row, List<LineupEntry> entries,
        ToyLook look, DevelopmentalStage stage, bool rifle, string description)
    {
        for (int col = 0; col < Facings.Length; col++)
        {
            IntVec3 cell = new IntVec3(origin.x + col * Spacing, origin.y, origin.z - row * Spacing);
            if (!cell.InBounds(map) || !cell.Standable(map))
                continue;
            Pawn pawn = MakePawn(stage, rifle);
            GenSpawn.Spawn(pawn, cell, map);
            PlushToy toy = GiveToy(pawn, look);
            HoldStill(pawn);
            pawn.Rotation = Facings[col];
            entries.Add(new LineupEntry
            {
                row = row,
                column = col,
                cell = cell,
                facing = Facings[col],
                pawn = pawn,
                toy = toy,
                description = description,
            });
        }
    }

    internal static void HoldStill(Pawn pawn)
    {
        if (pawn.drafter != null)
        {
            pawn.drafter.Drafted = true;
            return;
        }
        Job wait = JobMaker.MakeJob(JobDefOf.Wait);
        wait.expiryInterval = 1000000;
        wait.checkOverrideOnExpire = false;
        pawn.jobs?.StartJob(wait, JobCondition.InterruptForced);
    }
}

public static class ToyDebugActions
{
    [DebugAction("Plush Toys", "Spawn toy lineup", actionType = DebugActionType.ToolMap,
        allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SpawnLineup()
    {
        ToyLineup.Spawn(Find.CurrentMap, UI.MouseCell());
    }

    [DebugAction("Plush Toys", "Give toy to pawn", actionType = DebugActionType.ToolMapForPawns,
        allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void GiveToy(Pawn pawn)
    {
        if (pawn.apparel == null || !pawn.RaceProps.Humanlike)
            return;
        pawn.HeldToy()?.Destroy();
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        pawn.apparel.Wear(toy, dropReplacedApparel: false);
        // Forced, as a player's Force wear order would be, so the outfit policy cannot take it
        // off again.
        pawn.outfits?.forcedHandler?.SetForced(toy, true);
    }

    // Unticks the toy everywhere, then runs the first-load allowance again and reports what it
    // ticked: the way to see GameComponent_AllowToysOnce work without an old save.
    [DebugAction("Plush Toys", "Redo first-load allowance", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RedoAllowance()
    {
        GameComponent_AllowToysOnce.DisallowEverywhere();
        GameComponent_AllowToysOnce.AllowWhereExpected(out int policies, out int storages);
        Messages.Message($"Plush toys: allowed in {policies} apparel policies and {storages} storage filters.",
            MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
