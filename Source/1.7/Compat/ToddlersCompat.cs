using System.Reflection;
using HarmonyLib;
using Verse;

namespace PlushToys;

// What the code needs to know about Toddlers (cyanobot.toddlers), with no reference to its
// assembly and no load root: it needs no def of ours and we need none of its.
//
// Read on Toddlers at its "Add RimWorld 1.7 support" build (repo commit 1197f34), against
// RimWorld 1.7.5041 rev1065.
//
// The one thing that breaks. Toddlers decides which apparel a baby may wear by rewriting
// ApparelProperties.developmentalStageFilter on the loaded defs
// (Toddlers.ApparelSettings.ApplyApparelSettings): every apparel def that lists Child, from
// any mod, loses Baby unless its "Baby apparel" setting allows it. The toy lists all three
// stages, so it is caught, and a toddler is a Baby too (its life stage's developmentalStage),
// so left at that neither a baby nor a toddler can hold a toy: Force wear is refused
// (EquipmentUtility.CanEquip) and Pawn_ApparelTracker.Wear logs "tried to wear ... but is
// not allowed to" and leaves the toy unworn. Toddlers runs that method from its own startup
// class and again whenever its settings are written.
//
// The fix is KeepToyForBabies, which puts Baby back, from two places that between them cover
// either load order: Startup.Run (Toddlers started first, so its rewrite is already done) and
// a postfix on that method (Patches/Toddlers_ApparelSettings_ApplyApparelSettings_Patch.cs:
// Toddlers starts later, or its setting changes). The method is found by name; with Toddlers
// active and no such method, Resolve says so in the log, since the patch is then silently
// absent.
//
// Not Toddlers' own way in, its WearableByBaby list (a Toddlers.DefListDef an XML patch could
// add the toy to): under the "No Babywear" setting the listed defs lose Baby with the rest.
// That setting is about clothes ("Babies and toddlers must go naked"), and a toy is not
// clothing (countsAsClothingForNudity is off), so a baby keeps its toy there too.
//
// What needs nothing, for whoever reads this next:
//   - A toddler stands and walks with a baby's body, so the toy is drawn in its hand at the
//     "babies" size. Its crawl and wobble animations turn the tree's root, which the toy's
//     node hangs off, so the toy turns with the body. Crawling south Toddlers draws the pawn
//     facing north turned upside down (a postfix on PawnRenderTree.AdjustParms), and the toy
//     is not drawn on a north-facing holder.
//   - Toddlers' learning hediff takes up to 0.85 off Manipulation. The toy's cost is a
//     factor, so the two never reach zero together, and Toddlers gates what a toddler can do
//     (feed itself, dress itself) on the hediff's stage, never on the capacity. The one thing
//     it scales by a toddler's Manipulation is the mess of feeding itself, so a toddler that
//     eats with a toy in its hand spills more.
//   - Baby play with a toy is a JobDriver_PlayStatic, so Toddlers' patches on that driver and
//     on ChildcareUtility.MakeBabyPlayJob reach it as they reach vanilla's (the baby's paired
//     job, a toddler's loneliness). A toddler's own play reads
//     BabyPlayUtility.GetRoomPlayGainFactors, so a held toy helps it as it helps any play.
//   - A toddler's "remove clothes" mental state can pick the toy among what it wears and
//     drops it unforbidden at its feet.
//   - Nobody fetches a toy for a baby or a toddler: Toddlers' own optimiser for babies
//     (JobGiver_OptimizeBabyApparel) and a toddler that dresses itself both score apparel
//     through JobGiver_OptimizeApparel.ApparelScoreGain, where a toy is only ever chosen by a
//     child (Patches/JobGiver_OptimizeApparel_ApparelScoreGain_Patch.cs). A baby or a toddler
//     gets one by a player order, as without Toddlers.
public static class ToddlersCompat
{
    public const string PackageId = "cyanobot.toddlers";

    private const string ApparelSettingsTypeName = "Toddlers.ApparelSettings";
    private const string ApplyMethodName = "ApplyApparelSettings";

    // Toddlers' method that rewrites the stage filters, or null without Toddlers (or with a
    // build of it that has moved the method).
    public static MethodInfo ApplyApparelSettingsMethod()
    {
        System.Type type = GenTypes.GetTypeInAnyAssembly(ApparelSettingsTypeName);
        return type == null ? null : AccessTools.Method(type, ApplyMethodName, System.Type.EmptyTypes);
    }

    // Run on every play-data load (Startup.Run), after the patches are applied.
    public static void Resolve()
    {
        KeepToyForBabies();
        if (ModDetection.IsActive(PackageId) && ApplyApparelSettingsMethod() == null)
        {
            Log.Warning($"[Plush Toys] Toddlers is active but {ApparelSettingsTypeName}.{ApplyMethodName} was not found. "
                + "Changing its baby apparel setting may stop babies and toddlers from holding a plush toy until the game is restarted.");
        }
    }

    // A baby can hold a toy, whatever has been done to the def's stage filter. Without
    // Toddlers this restates the def's own value.
    public static void KeepToyForBabies() =>
        PLT_DefOf.PLT_PlushToy.apparel.developmentalStageFilter |= DevelopmentalStage.Baby;
}
