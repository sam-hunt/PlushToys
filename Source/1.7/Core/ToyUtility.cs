using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PlushToys;

// Shared lookups and numbers for held toys.
public static class ToyUtility
{
    // The plush toy a pawn holds, or null. One toy per pawn: two toys share a layer and a body
    // part group, so they can never be worn together.
    public static PlushToy HeldToy(this Pawn pawn)
    {
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null)
            return null;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i] is PlushToy toy)
                return toy;
        }
        return null;
    }

    // How much a toy's quality scales its mood thought, its baby play bonus and its stat offsets
    // (StatPart_ToyQuality). Normal is 1; the spread is kept narrow so a legendary toy is a
    // treat and an awful one still a toy.
    public static float QualityFactor(this PlushToy toy)
    {
        if (!toy.TryGetQuality(out QualityCategory quality))
            return 1f;
        return quality switch
        {
            QualityCategory.Awful => 0.6f,
            QualityCategory.Poor => 0.8f,
            QualityCategory.Normal => 1f,
            QualityCategory.Good => 1.1f,
            QualityCategory.Excellent => 1.2f,
            QualityCategory.Masterwork => 1.35f,
            QualityCategory.Legendary => 1.5f,
            _ => 1f,
        };
    }

    private static readonly List<Corpse> tmpCorpses = new List<Corpse>();

    // Redraws every pawn that holds a toy, after a setting that changes how held toys look.
    // SetAllGraphicsDirty is the only thing that refreshes the atlas frame a zoomed-out pawn
    // is drawn from, and the only thing that makes a render node take a new graphic.
    //
    // FOOTGUN: PawnsFinder's "alive or dead" lists hold the world's dead and no corpse on a
    // map, so corpses are swept here by hand, the ones inside a grave or being carried too.
    // A statue's fake pawn is in neither sweep (PawnRenderNodeWorker_HeldToy).
    public static void DirtyAllHolders()
    {
        if (Current.ProgramState != ProgramState.Playing)
            return;
        foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
            DirtyIfHolder(pawn);
        foreach (Map map in Find.Maps)
        {
            ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.Corpse), tmpCorpses);
            foreach (Corpse corpse in tmpCorpses)
                DirtyIfHolder(corpse.InnerPawn);
        }
        tmpCorpses.Clear();
    }

    private static void DirtyIfHolder(Pawn pawn)
    {
        if (pawn.HeldToy() != null)
            pawn.Drawer?.renderer?.SetAllGraphicsDirty();
    }
}
