using HarmonyLib;
using Verse;

namespace PlushToys.Patches;

// Re-runs the def-derived startup work after every play-data load (see Startup). The first
// load is covered by ModInit itself: its static constructor runs inside CallAll, so this patch
// is applied while that call is already in flight and only sees the later ones.
[HarmonyPatch(typeof(StaticConstructorOnStartupUtility), nameof(StaticConstructorOnStartupUtility.CallAll))]
public static class StaticConstructorOnStartupUtility_CallAll_Patch
{
    public static void Postfix() => Startup.Run();
}
