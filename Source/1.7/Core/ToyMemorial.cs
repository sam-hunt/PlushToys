using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// One dead animal a toy can remember, and the living colonists bonded to it.
public sealed class MemorialCandidate
{
    public Pawn animal;
    public List<Pawn> mourners = new List<Pawn>();
}

// The memorial plush: turning a toy into a memorial of a dead animal a colonist was bonded to.
// The "Make memorial" gizmo (PlushToy.Gizmos.cs) shows while any candidate exists and opens a
// float menu of them; picking one gives the toy that animal's look and name and records the
// mourners on the toy (PlushToy, "Memorial"), who then get PLT_HoldingMemorialToy.
//
// Engine facts (1.7.5028 rev893, decompile-verified):
// - A bond survives the animal's death on both pawns. Bond is reflexive and has no
//   removeOnDeath (Core PawnRelations_Misc.xml), so Pawn_RelationsTracker.RemoveRelationsOnDeath,
//   run from Notify_PawnKilled and Notify_PawnDestroyed, leaves it alone. It goes when the
//   animal pawn is discarded (Pawn.Discard calls ClearAllRelations, which also clears the other
//   side), and earlier only if the living animal was sold (Pawn_RelationsTracker.
//   Notify_PawnSold) or gifted by transport pod (TransportersArrivalAction_GiveGift).
// - A dead animal stays referenced after its corpse is gone. Pawn.Kill ends in
//   Pawn.Destroy(KillFinalize), which passes the pawn to WorldPawns at once (deep-saved in
//   pawnsDead); the corpse only holds it by reference, and Corpse.Destroy (butchering, rotting
//   away, any destruction) clears its container without discarding the pawn. WorldPawnGC then
//   keeps it while GetCriticalPawnReason finds a reason, the first being "BondedAnimal":
//   TrainableUtility.GetAllColonistBondsFor, a Bond whose other pawn IsColonist. IsColonist does
//   not test Dead, so a dead colonist still keeps the animal; a colonist who leaves the faction
//   does not, and the animal is discarded at a later GC pass unless another reason holds it,
//   taking the bond with it. Either way the candidate test below starts from a living
//   colonist's bond, so a discarded animal can never be offered.
// - PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists covers every living
//   IsColonist pawn on any map, held in any container there (cryptosleep caskets, loaded
//   transporters, carried pawns: MapPawns.AllPawnsUnspawned walks every ThingOwner), in a
//   caravan or in transporters in flight. It excludes colonists who are world pawns for any
//   other reason (kidnapped, away on a quest). It returns a shared result list and walks every
//   container on every map, so it is too dear for a gizmo that is asked every frame: the
//   gizmo's answer is cached for CacheTicks game ticks (and for good while paused).
// - An animal's alternate skin is not stored: PawnGraphicUtils.TryGetAlternate re-rolls it
//   from a Rand state seeded with thingIDNumber every time PawnRenderNode_AnimalPart.GraphicFor
//   asks, and GetGraphicIndex returns that index or -1. It reads only kindDef and
//   thingIDNumber, so it is safe on a dead pawn and touches no render tree. It must not run on
//   a kind without alternates, whose null list would throw once the chance roll passed.
// - Bonding names an unnamed or numerically named animal (RelationsUtility.
//   TryDevelopBondRelation), so a real name is the norm; the kind label is the fallback.
public static class ToyMemorial
{
    private const int CacheTicks = 60;

    private static readonly List<MemorialCandidate> cached = new List<MemorialCandidate>();
    private static int cachedTick = -1;
    private static Game cachedGame;

    // Whether any candidate exists, cached for the gizmo.
    public static bool AnyCandidate()
    {
        int tick = Find.TickManager.TicksGame;
        if (cachedGame != Current.Game || cachedTick < 0 || tick < cachedTick || tick - cachedTick >= CacheTicks)
        {
            cached.Clear();
            cached.AddRange(FindCandidates());
            cachedTick = tick;
            cachedGame = Current.Game;
        }
        return cached.Count > 0;
    }

    public static void Invalidate() => cachedTick = -1;

    // Every dead animal a living colonist is bonded to and a toy can look like, each once, with
    // all its living bonded colonists. Uncached.
    public static List<MemorialCandidate> FindCandidates()
    {
        var result = new List<MemorialCandidate>();
        List<Pawn> colonists = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists;
        for (int i = 0; i < colonists.Count; i++)
        {
            Pawn colonist = colonists[i];
            if (colonist.Dead || colonist.relations == null)
                continue;
            List<DirectPawnRelation> relations = colonist.relations.DirectRelations;
            for (int j = 0; j < relations.Count; j++)
            {
                DirectPawnRelation relation = relations[j];
                Pawn animal = relation.otherPawn;
                if (relation.def != PawnRelationDefOf.Bond || animal == null || !animal.Dead || animal.Discarded
                    || !ToyPool.Contains(animal.kindDef))
                    continue;
                MemorialCandidate candidate = result.Find(c => c.animal == animal);
                if (candidate == null)
                {
                    candidate = new MemorialCandidate { animal = animal };
                    result.Add(candidate);
                }
                if (!candidate.mourners.Contains(colonist))
                    candidate.mourners.Add(colonist);
            }
        }
        return result;
    }

    // The animal's real name, or null when it has none or only a numbered one.
    public static string RealName(Pawn animal) =>
        animal.Name is { Numerical: false } name && !name.ToStringShort.NullOrEmpty() ? name.ToStringShort : null;

    // The look a toy takes from the animal: its kind at the youngest life stage, its female
    // art when it is female and the stage has some, and its alternate skin.
    public static ToyLook LookOf(Pawn animal)
    {
        PawnKindDef kind = animal.kindDef;
        bool female = animal.gender == Gender.Female && kind.lifeStages[0].femaleGraphicData != null;
        int alt = kind.alternateGraphics.NullOrEmpty() ? -1 : animal.GetGraphicIndex();
        return new ToyLook(kind, female, alt);
    }

    // Makes the toy a memorial of the candidate's animal.
    public static void Apply(PlushToy toy, MemorialCandidate candidate)
    {
        Pawn animal = candidate.animal;
        string name = RealName(animal);
        toy.SetLook(LookOf(animal));
        if (name != null)
            toy.CustomName = name;
        toy.SetMemorial(name ?? animal.KindLabelIndefinite(), candidate.mourners);
        toy.Wearer?.needs?.mood?.thoughts?.situational?.Notify_SituationalThoughtsDirty();
        Invalidate();
    }

    // The gizmo's action: one option per candidate, searched afresh.
    public static void OpenMenu(PlushToy toy)
    {
        List<MemorialCandidate> candidates = FindCandidates();
        if (candidates.Count == 0)
            return;
        var options = new List<FloatMenuOption>();
        foreach (MemorialCandidate candidate in candidates)
        {
            MemorialCandidate picked = candidate;
            options.Add(new FloatMenuOption(OptionLabel(picked), () =>
            {
                if (!toy.Destroyed)
                    Apply(toy, picked);
            }));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static string OptionLabel(MemorialCandidate candidate)
    {
        Pawn animal = candidate.animal;
        string mourners = candidate.mourners.Select(p => p.LabelShort).ToCommaList(useAnd: true);
        string name = RealName(animal);
        return name != null
            ? "PLT_MemorialOptionNamed".Translate(name, animal.KindLabel, mourners)
            : "PLT_MemorialOption".Translate(animal.KindLabelIndefinite().CapitalizeFirst(), mourners);
    }
}
