using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// A toy near a baby raises its play gain by 10%, whatever play it is doing.
//
// Every baby play driver reads BabyPlayUtility.GetRoomPlayGainFactors(baby) once per job (the
// result is cached in roomPlayGainFactor; 1.7.5028 rev893). Vanilla's version multiplies in the
// stat of the first BabyDecoration within 9.9 cells in the baby's room and returns 1 for a baby
// in no room or a huge one. This postfix multiplies the result once by 1.1 when the baby holds
// a toy, or a PLT_PlushToy lies spawned in the same room within the same 9.9 cells, using the
// same room list (contained and adjacent things) and distance test. The two never stack with
// each other, and a decoration's factor is left alone.
//
// Without Biotech nothing calls the method, so the patch never runs.
[HarmonyPatch(typeof(BabyPlayUtility), nameof(BabyPlayUtility.GetRoomPlayGainFactors))]
public static class BabyPlayUtility_GetRoomPlayGainFactors_Patch
{
    private const float ToyNearbyFactor = 1.1f;
    private const float MaxToyDistance = 9.9f;

    public static void Postfix(Pawn baby, ref float __result)
    {
        if (baby.HeldToy() != null || ToyNearby(baby))
            __result *= ToyNearbyFactor;
    }

    private static bool ToyNearby(Pawn baby)
    {
        Map map = baby.MapHeld;
        if (map == null)
            return false;
        Room room = baby.PositionHeld.GetRoom(map);
        if (room == null || room.IsHuge)
            return false;
        var things = room.ContainedAndAdjacentThings;
        for (int i = 0; i < things.Count; i++)
        {
            if (things[i].def == PLT_DefOf.PLT_PlushToy && things[i].Position.DistanceTo(baby.Position) < MaxToyDistance)
                return true;
        }
        return false;
    }
}
