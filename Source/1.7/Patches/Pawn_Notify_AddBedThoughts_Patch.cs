using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// Gives a one-day memory when a pawn wakes having held a toy (Defs/ThoughtDefs/SleptWithToy.xml).
//
// Pawn.Notify_AddBedThoughts (public, no parameters, Verse.Pawn, 1.7.5028 rev893) is called by
// Toils_LayDown.ApplyBedThoughts once per lying-down job, after it has returned early for a pawn
// without a mood need and cleared the previous sleep's bed memories. It runs for every humanlike
// race and every bed, so no comp is needed. The memory has stackLimit 1, so it refreshes rather
// than stacks.
//
// Memories skip the Inhumanized check that situational thoughts get from their worker, and the
// def cannot name that Anomaly hediff without a DLC gate, so the check is made here.
[HarmonyPatch(typeof(Pawn), nameof(Pawn.Notify_AddBedThoughts))]
public static class Pawn_Notify_AddBedThoughts_Patch
{
    public static void Postfix(Pawn __instance)
    {
        MemoryThoughtHandler memories = __instance.needs?.mood?.thoughts?.memories;
        if (memories == null || __instance.HeldToy() == null || __instance.Inhumanized())
            return;
        memories.TryGainMemory(PLT_DefOf.PLT_SleptWithToy);
    }
}
