using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// Where a child plays with a toy (1.7.5041 rev1065).
//
// At a toy box, if the child can get to one. Vanilla has no use for a toy box once a baby has
// grown: the one thing that reads the def is the giver of a carer's play with a baby
// (BabyPlayGiver_PlayToys). Toy play gives it one, as a school desk's blackboards have for a
// lesson: play beside a toy box fills the Learning need faster (JobDriver_ToyPlay), so a
// playroom is worth keeping. The box is one in the child's own bedroom, else the nearest the
// child can reach, wherever it is: vanilla's activities send a child as far (the nearest
// comms console or school desk, a spot outside the colony). A box in the bedroom comes first
// so that a child with a playroom of its own uses it. The box must not be forbidden to the
// child or burning, as the baby play giver asks, and nothing is reserved: any number of
// children play at one box. The spots are cells of the box's room within BoxRadius of it
// that the child may stand on and reach (standable, not forbidden, no danger), which works
// the same for a box out of doors.
//
// With no toy box, in a room. The room is the child's own bedroom, if its bed is on the map
// the child is on, else the room it is standing in, and only a proper room that is not huge
// counts (Room.IsHuge is more than 60 regions), so a child never wanders across an open field
// or a hangar to play. The cell is a random one in that room, by the same rules. With no such
// room or cell the child plays where it stands.
//
// Choosing by the bedroom first, for the box and for the room, keeps the choice independent
// of where the toy is, which matters for the play job queued behind the fetch (the child is
// not at the toy yet, nor in any room it will be in when the job starts). Nothing is
// reserved, as with sky dreaming.
//
// A child at play moves on every few seconds (JobDriver_ToyPlay). Next gives the spot after
// the one it stands on: another spot by the job's toy box while the child is in the box's
// room, else another cell of the room it is in no more than StepRadius away, so a big room
// is pottered about in and not crossed. It is invalid where there is no such cell, and the
// child then stays put.
public static class ToyPlaySpot
{
    // A baby's play at a toy box is beside it; a child moves about, so its spots reach a few
    // cells out. BoxReach is how far from the box the play still counts as at it, vanilla's
    // own distance for a baby decoration to count for a baby.
    public const float BoxRadius = 3.9f;
    public const float BoxReach = 9.9f;
    private const float StepRadius = 4.9f;

    private static readonly List<IntVec3> Candidates = new List<IntVec3>();

    // The first spot of a play, and the toy box it is at, if any.
    public static IntVec3 Choose(Pawn pawn, out Thing toyBox)
    {
        toyBox = null;
        Map map = pawn.Map;
        if (map == null)
            return pawn.Position;
        // A child away from home keeps its bed there, and that room's cells are another
        // map's: only a bed on this map gives a bedroom.
        Building_Bed bed = pawn.ownership?.OwnedBed;
        Room bedroom = bed != null && bed.Map == map ? bed.GetRoom() : null;
        toyBox = FindToyBox(pawn, map, bedroom);
        if (toyBox != null)
            return SpotBy(pawn, map, toyBox);
        IntVec3 cell = FindIn(pawn, map, bedroom);
        if (cell.IsValid)
            return cell;
        cell = FindIn(pawn, map, pawn.GetRoom());
        return cell.IsValid ? cell : pawn.Position;
    }

    public static IntVec3 Next(Pawn pawn, Thing toyBox)
    {
        Map map = pawn.Map;
        if (map == null)
            return IntVec3.Invalid;
        if (AtToyBox(pawn, toyBox))
            return SpotBy(pawn, map, toyBox);
        return FindIn(pawn, map, pawn.GetRoom(), StepRadius);
    }

    // True while the child is at play beside this toy box: in its room and near it, with the
    // box still standing and allowed.
    public static bool AtToyBox(Pawn pawn, Thing toyBox)
    {
        return Usable(pawn, toyBox)
            && pawn.Spawned
            && pawn.Position.InHorDistOf(toyBox.Position, BoxReach)
            && pawn.GetRoom() == toyBox.GetRoom();
    }

    private static bool Usable(Pawn pawn, Thing toyBox)
    {
        return toyBox != null
            && toyBox.Spawned
            && toyBox.def == ThingDefOf.ToyBox
            && !toyBox.IsForbidden(pawn)
            && !toyBox.IsBurning();
    }

    private static Thing FindToyBox(Pawn pawn, Map map, Room bedroom)
    {
        if (ThingDefOf.ToyBox == null || !pawn.Spawned)
            return null;
        if (bedroom != null && bedroom.ProperRoom && !bedroom.IsHuge)
        {
            foreach (Thing box in bedroom.ContainedThings(ThingDefOf.ToyBox))
            {
                if (Usable(pawn, box) && SpotBy(pawn, map, box).IsValid)
                    return box;
            }
        }
        return GenClosest.ClosestThingReachable(
            pawn.Position,
            map,
            ThingRequest.ForDef(ThingDefOf.ToyBox),
            PathEndMode.Touch,
            TraverseParms.For(pawn, Danger.None),
            9999f,
            t => Usable(pawn, t) && SpotBy(pawn, map, t).IsValid);
    }

    // A random cell by the box, other than the one the child is on. The reach check is the
    // dear one, so it is run on the cells in random order until one passes.
    private static IntVec3 SpotBy(Pawn pawn, Map map, Thing toyBox)
    {
        Room room = toyBox.GetRoom();
        if (room == null)
            return IntVec3.Invalid;
        Candidates.Clear();
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(toyBox.Position, BoxRadius, false))
        {
            if (cell.InBounds(map) && cell != pawn.Position && cell.GetRoom(map) == room && Allowed(pawn, map, cell))
                Candidates.Add(cell);
        }
        Candidates.Shuffle();
        IntVec3 found = IntVec3.Invalid;
        for (int i = 0; i < Candidates.Count; i++)
        {
            if (pawn.CanReach(Candidates[i], PathEndMode.OnCell, Danger.None))
            {
                found = Candidates[i];
                break;
            }
        }
        Candidates.Clear();
        return found;
    }

    // maxStep limits the cell to that far from the child, and then leaves the child's own
    // cell out. Every cell of the room is listed and shuffled, whatever maxStep is: a room
    // that is not huge has 60 regions of 144 cells at most, and this runs once for each stop
    // of a play.
    private static IntVec3 FindIn(Pawn pawn, Map map, Room room, float maxStep = -1f)
    {
        if (room == null || !room.ProperRoom || room.IsHuge)
            return IntVec3.Invalid;
        foreach (IntVec3 cell in room.Cells.InRandomOrder())
        {
            if (maxStep >= 0f && (cell == pawn.Position || !cell.InHorDistOf(pawn.Position, maxStep)))
                continue;
            if (Allowed(pawn, map, cell) && pawn.CanReach(cell, PathEndMode.OnCell, Danger.None))
                return cell;
        }
        return IntVec3.Invalid;
    }

    private static bool Allowed(Pawn pawn, Map map, IntVec3 cell)
    {
        return cell.Standable(map) && !cell.IsForbidden(pawn) && cell.GetDangerFor(pawn, map) == Danger.None;
    }
}
