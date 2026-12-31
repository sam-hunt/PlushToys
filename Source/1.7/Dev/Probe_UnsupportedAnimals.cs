#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the "Skip unsupported modded animals" setting (ToyPool.Unsupported).
// Compiled only with -p:VisualProbe=true; VisualProbe calls it once a map exists and logs the
// verdict. It places nothing on the map.
//
// Three things it proves:
//   - The pool's verdict, read from def data, matches the material ToyGraphics really builds,
//     for every look in the pool. A toy shader that failed to compile shows here too: every
//     shrunk look would then be drawn unstyled while the pool calls it styled.
//   - None of the game's own toy types, fish included, is unsupported (ToyPool.UnsupportedTypes:
//     a look drawn unstyled, or a kind drawn in parts with no whole art; Probe_WholeArt covers the
//     latter). The
//     probe boots the game and its DLCs with no other mod, so a hit means a game update put an
//     animal under a shader the toy shaders do not cover, and the setting's default would drop
//     it from new toys unnoticed.
//   - A stand-in for a modded animal (a thrumbo's art under Transparent) is left out of the
//     enabled kinds while the setting is on and let in while it is off, and its toy is drawn
//     with the animal's own material. The same art authored at toy size is not unstyled.
//
// Engine facts relied on (1.7.5028 rev893, decompile-verified): DefDatabase<T>.Add is public and
// needs only a defName; Remove is private static and reindexes. The stand-in is removed and the
// pool rebuilt before the check returns, so nothing later in the run can roll it.
public static class Probe_UnsupportedAnimals
{
    private static string Verdict(bool pass, string detail) => (pass ? "PASS " : "FAIL ") + detail;

    public static string Check()
    {
        var disagree = new List<string>();
        int styled = 0;
        foreach (ToyLook look in ToyPool.AllLooks)
        {
            Graphic_ToyFace face = ToyGraphics.FaceFor(look);
            if (face == null)
                continue;
            bool built = BuiltUnstyled(look, face);
            if (face.WorldMat != face.MatSingle)
                styled++;
            bool pool = ToyPool.DrawsUnstyled(look);
            if (pool != built)
                disagree.Add($"{VisualProbe.LookText(look)} (pool {pool}, built {built}, shader {face.MatSingle.shader.name})");
        }
        string ownUnsupported = string.Join(", ", ToyPool.UnsupportedTypes.Select(k => k.defName));
        bool pass = disagree.Count == 0 && ToyPool.UnsupportedTypes.Count == 0 && styled > 0;
        string detail = $"{ToyPool.AllLooks.Count} looks of {ToyPool.AllTypes.Count} toy types, {styled} under a toy shader, "
            + $"disagreements [{string.Join("; ", disagree)}], unsupported among the game's own [{ownUnsupported}]";

        PawnKindDef thrumbo = DefDatabase<PawnKindDef>.GetNamedSilentFail("Thrumbo");
        if (thrumbo == null)
            return Verdict(false, detail + "; no Thrumbo kind to model the stand-in on");

        PawnKindDef faint = StandIn(thrumbo, "PLT_ProbeFaintThrumbo", ShaderTypeDefOf.Transparent, null);
        PawnKindDef small = StandIn(thrumbo, "PLT_ProbeSmallThrumbo", ShaderTypeDefOf.Transparent, new Vector2(0.6f, 0.6f));
        PlushToysSettings settings = PlushToysMod.Settings;
        bool wasSkipping = settings.skipUnsupportedAnimals;
        bool wasAnimals = settings.animals;
        bool pooled, flagged, smallFlagged, outWhenOn, inWhenOff, ownMaterial;
        string shaderName;
        DefDatabase<PawnKindDef>.Add(faint);
        DefDatabase<PawnKindDef>.Add(small);
        try
        {
            settings.animals = true;
            settings.skipUnsupportedAnimals = true;
            ToyPool.Rebuild();
            pooled = ToyPool.Contains(faint) && ToyPool.Contains(small);
            flagged = ToyPool.UnsupportedTypes.Contains(faint);
            smallFlagged = ToyPool.UnsupportedTypes.Contains(small);
            outWhenOn = !ToyPool.EnabledKinds.Contains(faint) && ToyPool.EnabledKinds.Contains(small);
            settings.skipUnsupportedAnimals = false;
            ToyPool.RefreshEnabled();
            inWhenOff = ToyPool.EnabledKinds.Contains(faint);

            Graphic_ToyFace face = ToyGraphics.FaceFor(new ToyLook(faint));
            ownMaterial = face != null && face.WorldMat == face.MatSingle
                && face.MatSingle.shader == ShaderDatabase.Transparent;
            shaderName = face == null ? "no face" : face.WorldMat.shader.name;
        }
        finally
        {
            settings.skipUnsupportedAnimals = wasSkipping;
            settings.animals = wasAnimals;
            var remove = AccessTools.Method(typeof(DefDatabase<PawnKindDef>), "Remove");
            remove.Invoke(null, new object[] { faint });
            remove.Invoke(null, new object[] { small });
            ToyPool.Rebuild();
        }
        bool gone = !ToyPool.Contains(faint) && !ToyPool.Contains(small);

        pass = pass && pooled && flagged && !smallFlagged && outWhenOn && inWhenOff && ownMaterial && gone;
        return Verdict(pass, detail + $"; stand-in: pooled {pooled}, flagged {flagged}, toy-sized one flagged {smallFlagged}, "
            + $"left out while on {outWhenOn}, let in while off {inWhenOff}, drawn with its own material {ownMaterial} "
            + $"({shaderName}), removed {gone}");
    }

    // What ToyGraphics did for the look's plain face: a shrunk look left on the animal's own
    // material. A fish's art is its item's own. A kind's is the look's stage's female art when
    // it is asked for and present, otherwise the stage's body art, which an alternate skin copies.
    private static bool BuiltUnstyled(ToyLook look, Graphic_ToyFace face)
    {
        GraphicData art;
        if (look.item != null)
        {
            art = look.item.graphicData;
        }
        else
        {
            PawnKindLifeStage stage = look.kind.lifeStages[look.lifeStageIndex];
            GraphicData female = stage.femaleGraphicData;
            bool useFemale = look.altIndex < 0 && look.female && female != null && !female.texPath.NullOrEmpty();
            art = useFemale ? female : stage.bodyGraphicData;
        }
        Vector2 size = art.drawSize;
        return ToyGraphics.IsShrunk(Mathf.Max(size.x, size.y)) && face.WorldMat == face.MatSingle;
    }

    // A one-stage kind of the model's race with its youngest body art under another shader,
    // and at another size when one is given.
    private static PawnKindDef StandIn(PawnKindDef model, string defName, ShaderTypeDef shader, Vector2? drawSize)
    {
        var body = new GraphicData();
        body.CopyFrom(model.lifeStages[0].bodyGraphicData);
        body.shaderType = shader;
        if (drawSize.HasValue)
            body.drawSize = drawSize.Value;
        var standIn = new PawnKindDef
        {
            defName = defName,
            label = defName,
            race = model.race,
            lifeStages = new List<PawnKindLifeStage> { new PawnKindLifeStage { bodyGraphicData = body } },
        };
        // A loaded def has the hash of its name, which Def's own equality compares: without
        // it the two stand-ins would be one def to a list of toy types.
        standIn.ResolveDefNameHash();
        return standIn;
    }
}
#endif
