using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// Where a child plays with a toy (1.7.5028 rev893). The room is the child's own bedroom, else the
// room it is standing in, and only a proper room that is not huge counts (Room.IsHuge is more
// than 60 regions), so a child never wanders across an open field or a hangar to play. The cell
// is a random one in that room the child may stand on and reach: standable, not forbidden, no
// danger. With no such room or cell the child plays where it stands.
//
// Choosing the bedroom first keeps the choice independent of where the toy is, which matters
// for the play job queued behind the fetch (the child is not at the toy yet, nor in any room it
// will be in when the job starts). Nothing is reserved, as with sky dreaming.
public static class ToyPlaySpot
{
    public static IntVec3 Choose(Pawn pawn)
    {
        Map map = pawn.Map;
        if (map == null)
            return pawn.Position;
        IntVec3 cell = FindIn(pawn, map, pawn.ownership?.OwnedBed?.GetRoom());
        if (cell.IsValid)
            return cell;
        cell = FindIn(pawn, map, pawn.GetRoom());
        return cell.IsValid ? cell : pawn.Position;
    }

    private static IntVec3 FindIn(Pawn pawn, Map map, Room room)
    {
        if (room == null || !room.ProperRoom || room.IsHuge)
            return IntVec3.Invalid;
        foreach (IntVec3 cell in room.Cells.InRandomOrder())
        {
            if (cell.Standable(map)
                && !cell.IsForbidden(pawn)
                && cell.GetDangerFor(pawn, map) == Danger.None
                && pawn.CanReach(cell, PathEndMode.OnCell, Danger.None))
            {
                return cell;
            }
        }
        return IntVec3.Invalid;
    }
}
