using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys.Patches;

// Draws a toy that is on an outfit stand (Odyssey), in the place a person of the stand's size
// would hold it (Design.md section 5).
//
// A stand has no render tree. Building_OutfitStand.DrawAt (1.7.5041 rev1065) draws each
// stored apparel's worn graphic over the mannequin on a mesh of an adult's body width, and
// RecacheGraphics passes over apparel with no worn graphic path
// (ApparelGraphicRecordGetter.TryGetGraphicApparel), which the toy leaves empty so that a
// holder gets no default apparel node (Defs/ThingDefs/PlushToy.xml). So the stand draws
// nothing for a toy, and this postfix draws what the held-toy node and its ribbon node would:
// the same two quads, worked out here from the same numbers. The kid stand
// (Building_KidOutfitStand) does not override DrawAt, so the one patch covers both. DrawAt
// runs in the draw phase, on the main thread (Thing.DynamicDrawPhaseAt).
//
// What is taken from the held toy, so the two cannot drift:
//   - how far across the body it is held for the facing, the tilt, the layer and the
//     facings drawn, from the def's own node (the renderNodeProperties entry whose
//     nodeClass is PawnRenderNode_HeldToy); the offset shrinks with the stand's body type
//     as it does with a holder's (PawnRenderNodeWorker.OffsetFor, scaleOffsetByBodySize);
//   - the art, from PlushToy.HandGraphic, so a tainted toy is rotten here too, and the
//     mirroring of art that ships facing west only (PawnRenderNode_HeldToy.FlipGraphic); a
//     west-facing stand mirrors the toy as a west-facing holder's body mesh does;
//   - the size: the art's proportions and fit times the holder's share of its body width
//     (PawnRenderNodeWorker_HeldToy.ScaleFor). The stand is an adult, or a child on the kid
//     stand, told as DrawAt tells it, by its body type: the "Size of toys held by adults" or
//     "... by children" setting, of 1.5 cells or of the child life stage's body width
//     (HumanlikeMeshPoolUtility.HumanlikeBodyWidthForPawn);
//   - the ribbon's size, drop and colour (PawnRenderNodeWorker_ToyRibbon), one layer over
//     the toy, under "Ribbons on held toys".
//
// "Show toys on outfit stands" off hides the toy, and "Show held toys" does not reach a
// stand: a toy on one is on show, not in a hand.
//
// The rules of a holder that apply to a stand:
//   - no toy on a stand facing north, as on a holder seen from behind (visibleFacing);
//   - no toy while the stand holds a weapon: the stand draws it always, where the toy would
//     be (PawnRenderUtility.DrawCarriedWeapon), as a holder's drawn weapon fills its hands
//     (ToyUtility.HandsFull). A weapon on a stand is told as the stand tells it
//     (Notify_ItemAdded): a thing that is no apparel and whose def is a weapon.
//
// Height is the one thing not taken from the hand. A holder's hand is at its hips, with the
// legs under it; the mannequin is a torso on a base with no arms or legs, and the base is
// where a holder's legs would be, so a toy at hand height lies across the base. The toy's
// middle is put level with the middle of the mannequin's torso instead, and both middles
// are the same measure of art: ToyFit.CentreOf, which the toy shaders use to put an
// animal's body at the middle of the toy's quad (ToyGraphics, "Place"), taken here of the
// torso's texture for the facing. So the two bodies are centred on each other up the stand
// with no number tuned by eye, on either stand and under a retexture of one. The torso is
// the stand's own graphic, a private static of Building_OutfitStand that DrawAt has
// resolved by the time this runs (InitGraphics), drawn about the stand's own place at the
// graphic's draw size. Without it (a moved field), or for art that cannot be measured, the
// toy is level with the middle of the torso's quad. The measurement is one GPU readback
// per torso texture, kept by ToyFit until play data reloads.
//
// Altitude. The stand draws body apparel over the Item layer and the mannequin's head, its
// headgear and its weapon over ItemImportant, each plus the pawn layer's share
// (PawnRenderUtility.AltitudeForLayer). The toy takes ItemImportant and its node's layer,
// which puts it over the clothes and the head as in a holder's hand.
//
// Every draw reads the stand's items and the settings afresh, so a toy put on or taken off,
// a changed animal and a moved slider all show on the next frame with nothing to refresh.
// HeldItems is the stand's own list, a handful of things, walked once per stand on screen.
[HarmonyPatch(typeof(Building_OutfitStand), "DrawAt")]
public static class Building_OutfitStand_DrawAt_Patch
{
    // The stand's body type is a protected virtual property; a subclass's override is
    // reached through the base getter. Null if the property is gone, and the stand's class
    // then tells the kid stand.
    private static readonly Func<Building_OutfitStand, BodyTypeDef> bodyTypeOf = BodyTypeGetter();

    // The mannequin's torso, the adult's and the child's: the graphics DrawAt draws. Null
    // if the field is gone.
    private static readonly AccessTools.FieldRef<Graphic_Multi> torso = TorsoField("bodyGraphic");
    private static readonly AccessTools.FieldRef<Graphic_Multi> torsoKid = TorsoField("bodyGraphicChild");

    private static AccessTools.FieldRef<Graphic_Multi> TorsoField(string name)
    {
        FieldInfo field = AccessTools.Field(typeof(Building_OutfitStand), name);
        return field == null ? null : AccessTools.StaticFieldRefAccess<Graphic_Multi>(field);
    }

    private static Func<Building_OutfitStand, BodyTypeDef> BodyTypeGetter()
    {
        MethodInfo getter = AccessTools.PropertyGetter(typeof(Building_OutfitStand), "BodyTypeDefForRendering");
        return getter == null ? null : AccessTools.MethodDelegate<Func<Building_OutfitStand, BodyTypeDef>>(getter);
    }

    public static void Postfix(Building_OutfitStand __instance, Vector3 drawLoc, bool flip)
    {
        if (!PlushToysMod.Settings.showToysOnStands)
            return;
        PlushToy toy = null;
        IReadOnlyList<Thing> items = __instance.HeldItems;
        for (int i = 0; i < items.Count; i++)
        {
            Thing item = items[i];
            if (item is PlushToy held)
                toy = held;
            else if (item is not Apparel && item.def.IsWeapon)
                return;
        }
        if (toy == null)
            return;
        PawnRenderNodeProperties node = HeldToyNode(toy.def);
        if (node == null)
            return;
        Rot4 rot = flip ? __instance.Rotation.Opposite : __instance.Rotation;
        if (node.visibleFacing != null && !node.visibleFacing.Contains(rot))
            return;

        BodyTypeDef bodyType = bodyTypeOf?.Invoke(__instance)
            ?? (__instance is Building_KidOutfitStand ? BodyTypeDefOf.Child : BodyTypeDefOf.Male);
        bool kid = bodyType == BodyTypeDefOf.Child;
        float side = (kid ? LifeStageDefOf.HumanlikeChild.bodyWidth ?? 1.5f : 1.5f)
            * PlushToysMod.Settings.HeldToyShareOnStand(kid);

        Vector3 offset = Vector3.zero;
        float tilt = 0f;
        if (node.drawData != null)
        {
            offset = node.drawData.OffsetForRot(rot);
            if (node.drawData.scaleOffsetByBodySize && bodyType != null)
                offset *= (bodyType.bodyGraphicScale.x + bodyType.bodyGraphicScale.y) / 2f;
            tilt = node.drawData.RotationOffsetForRot(rot);
        }
        Vector3 centre = drawLoc;
        centre.x += offset.x;
        centre.z += TorsoMiddle(kid ? torsoKid : torso, rot);
        float altitude = AltitudeLayer.ItemImportant.AltitudeFor();
        centre.y = altitude + PawnRenderUtility.AltitudeForLayer(node.baseLayer);
        Quaternion turn = Quaternion.AngleAxis(tilt, Vector3.up);

        Graphic graphic = toy.HandGraphic;
        var face = graphic as Graphic_ToyFace;
        Material mat = face != null ? face.WorldMat : graphic?.MatAt(rot, toy);
        if (mat == null)
            return;
        Vector3 scale = new Vector3(side, 1f, side);
        if (face != null)
        {
            scale.x *= face.drawSize.x / ToyGraphics.GroundSize;
            scale.z *= face.drawSize.y / ToyGraphics.GroundSize;
        }
        bool mirrored = (rot == Rot4.West) ^ (face != null && face.mirrored);
        Graphics.DrawMesh(mirrored ? MeshPool.plane10Flip : MeshPool.plane10, Matrix4x4.TRS(centre, turn, scale), mat, 0);

        if (!toy.HasArt || !ToyRibbon.OnHeldToys)
            return;
        Material ribbon = ToyRibbon.GraphicFor(toy.RibbonColor)?.MatSingle;
        if (ribbon == null)
            return;
        Vector3 knot = centre + turn * new Vector3(0f, 0f, -ToyRibbon.Drop * side);
        knot.y = altitude + PawnRenderUtility.AltitudeForLayer(node.baseLayer + 1f);
        float bow = side * ToyRibbon.Share;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(knot, turn, new Vector3(bow, 1f, bow)), ribbon, 0);
    }

    // How far up the stand's own place the middle of the mannequin's torso is, in cells.
    private static float TorsoMiddle(AccessTools.FieldRef<Graphic_Multi> field, Rot4 rot)
    {
        Graphic_Multi graphic = field?.Invoke();
        if (graphic == null)
            return 0f;
        Material mat = graphic.MatAt(rot);
        if (mat == null)
            return 0f;
        return (ToyFit.CentreOf(mat.mainTexture).y - 0.5f) * graphic.drawSize.y;
    }

    // The def's node for a toy in the hand, which holds where and how it is drawn.
    private static PawnRenderNodeProperties HeldToyNode(ThingDef toyDef)
    {
        List<PawnRenderNodeProperties> nodes = toyDef.apparel?.RenderNodeProperties;
        if (nodes == null)
            return null;
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i].nodeClass == typeof(PawnRenderNode_HeldToy))
                return nodes[i];
        }
        return null;
    }
}
