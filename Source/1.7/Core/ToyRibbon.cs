using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The ribbon tied on every toy (Design.md section 4.8): a bow drawn over the toy's body, just
// under its middle, which is what tells a toy on the floor from a small animal, and the one
// part of a toy that takes a colour.
//
// Colour. The ribbon's colour is the toy's own apparel colour, held by the CompColorable that
// ApparelBase gives the def, so everything vanilla does with an apparel colour reaches it with
// no code of ours (1.7.5041 rev1065): the styling station lists the toy on its apparel colour
// tab and sets DesiredColor, the recolour job spends the dye and sets the comp, and the
// station's portraits preview a colour by setting the comp around the render
// (PawnRenderer.RenderCache). PlushToy.RibbonColor reads it through Apparel.DrawColor, which
// also turns it rotten on a tainted toy. A new toy rolls one of Pastels (PlushToy.PostMake).
// The station's colours are the game's own for all apparel and have no pastel among them, so
// Widgets_ColorSelector_Patch adds Pastels to the toy's row there.
// The def has no colorGenerator, vanilla's own way to roll a colour, on purpose:
// ThingDef.ResolveIcon would tint the def's icon with it, and that icon shows the whole toy.
//
// Art. One texture, a white body shaded in grey inside a black outline, drawn under a shader
// that multiplies it by the colour: the body takes the colour and the outline stays black,
// so it needs no mask. The outline is part of the art and so a share of the bow, 3 of the
// canvas's 64 pixels: at the default size that is a little over half of ToyOutline.Target,
// lighter than a toy's own, and the lines inside it are lighter again. The bow is
// symmetric, since a west-facing holder mirrors it with the toy.
//
// Size. One bow on every toy, a quad whose side is Share of a typical toy's: the "Size of
// ribbons" setting (PlushToysSettings.ribbonSize), read at every draw. The bow fills 54 of
// its canvas's 64 pixels across. A statue's ribbon keeps the setting's default, as its toy
// keeps the held size's (PawnRenderNodeWorker_ToyRibbon).
//
// Where it is drawn. Always a quad of its own over the toy's, never part of the toy's
// material, so it is the same on every face a toy can have (ToyGraphics) and each place has
// its own switch:
//
//   in the hand         PawnRenderNode_ToyRibbon, a child of the held-toy node   OnHeldToys
//   on the ground       Graphic_ToyOnGround, after the toy and at its tilt       OnLooseToys
//   our own icons       DrawIcon, from ToyGraphics.DrawIcon                      OnLooseToys
//   the settings' toy   DrawIcon, from ToyGraphics.DrawInCells                   the window's box
//   the colour picker   DrawIcon, from Widgets_ColorSelector_Patch               always
//
// Each of the three draws applies Share and Drop itself, in its own units: the node's worker
// in the parent node's space (PawnRenderNodeWorker_ToyRibbon), the ground in cells
// (GroundMesh, at whatever scale the toy under it is drawn) and an icon in pixels (DrawIcon).
// None of them reads the graphic's drawSize, so one graphic per colour serves every size.
//
// The icons the game draws for a toy (a Gear tab or trade row, the info card) show no
// ribbon: Widgets.ThingIcon draws one material. A statue's toy has one, in the statue's
// stone colour like the rest of it (PawnRenderNodeWorker_ToyRibbon).
//
// The toy's quad has the body's middle at its own wherever the toy is drawn with a toy shader
// (ToyGraphics, "Place"), and the ribbon hangs Drop under that, down the toy as it is tilted.
// Without a toy shader (art the toy shaders cannot restyle) it hangs under the middle of
// the texture.
//
// The graphic is pooled by GraphicDatabase per colour and looked up on every call, never
// held: a play-data reload empties the database and kills the texture.
//
// StaticConstructorOnStartup because of the texture field: the game runs the static
// constructor on the main thread once mod content is loaded
// (StaticConstructorOnStartupUtility.CallAll, 1.7.5041 rev1065), which is where an asset is
// meant to be resolved first, and in dev mode it logs a warning at boot for any type that
// holds an asset in a static field without the attribute (ReportProbablyMissingAttributes).
[StaticConstructorOnStartup]
public static class ToyRibbon
{
    public const string TexPath = "PlushToys/Things/Ribbon";

    // How far under the middle of the toy's quad the ribbon's middle is, as a share of a
    // typical toy's quad, measured down the toy and so tilted with it. The same at every
    // size of ribbon.
    public const float Drop = 0.03f;

    // How far over the toy the ribbon is drawn on the ground. Far less than the step between
    // two altitude layers, and about what three pawn render layers come to.
    private const float GroundLift = 0.001f;

    // The lavender of the pastels, by name for the settings window's previews
    // (HeldToyPreview), which show every toy with that one.
    public static readonly Color Lavender = new Color(0.80f, 0.72f, 0.94f);

    // The colours a new toy's ribbon is rolled from: pink, blue, yellow, green and lavender.
    // The styling station offers them for a toy too (Widgets_ColorSelector_Patch).
    public static readonly IReadOnlyList<Color> Pastels = new[]
    {
        new Color(0.98f, 0.71f, 0.78f),
        new Color(0.66f, 0.82f, 0.96f),
        new Color(0.99f, 0.93f, 0.62f),
        new Color(0.70f, 0.90f, 0.72f),
        Lavender,
    };

    private static Texture2D texture;

    // GroundMesh's planes by the toy's scale, in hundredths, and the ribbon's share, in
    // thousandths.
    private static readonly Dictionary<(int scale, int share), Mesh> groundMeshes =
        new Dictionary<(int scale, int share), Mesh>();

    static ToyRibbon()
    {
        texture = ContentFinder<Texture2D>.Get(TexPath);
    }

    // Re-resolved after a play-data reload, which kills mod-shipped textures and does not
    // run the static constructor again: the test is Unity's overloaded one, true for a
    // destroyed texture.
    public static Texture2D Texture
    {
        get
        {
            if (texture == null)
                texture = ContentFinder<Texture2D>.Get(TexPath);
            return texture;
        }
    }

    // The side of the ribbon's quad as a share of a typical toy's (ToyGraphics.GroundSize on
    // the ground), the same in the hand, on the ground and in an icon.
    public static float Share => PlushToysMod.Settings.RibbonShare(statue: false);

    public static bool OnHeldToys => PlushToysMod.Settings.ribbonOnHeldToys;

    // Toys that are not in a hand: on the ground, on a shelf, carried, and in our own icons.
    public static bool OnLooseToys => PlushToysMod.Settings.ribbonOnLooseToys;

    public static Color RandomColor() => Pastels.RandomElement();

    // The ribbon in a colour. Under the plain toy shader, for the blended edge a toy has
    // (with no ink and no centre set it draws as Cutout does but for the edge), or under
    // Cutout where the game cannot draw with that shader and while the "Use plain shaders"
    // setting is on (ToyGraphics.PlainShaders). Its drawSize is a placeholder: whoever
    // draws it sizes it. Main thread only.
    public static Graphic GraphicFor(Color color)
    {
        Shader shader = ToyGraphics.PlainShaders ? null : ToyGraphics.ToyShader(ToyShaders.Cutout);
        if (shader == null)
            shader = ShaderDatabase.Cutout;
        return GraphicDatabase.Get<Graphic_Single>(TexPath, shader, Vector2.one, color);
    }

    // The same graphic for a toy lying at a tilt (PlushToy's ground graphic), or null where
    // loose toys show no ribbon.
    public static Graphic GroundGraphicFor(Color color) => OnLooseToys ? GraphicFor(color) : null;

    public static Vector3 Lifted(Vector3 loc) => new Vector3(loc.x, loc.y + GroundLift, loc.z);

    // The ribbon's quad on the ground: a plane of Share of a typical toy's quad whose middle
    // is Drop under the point it is drawn at. Whoever draws it turns it about that point,
    // the toy's middle, so the drop turns with the toy and nothing has to know the angle.
    // scale is how large the toy under it is drawn against its own size
    // (Graphic_ToyOnGround), and the plane and its drop take it; it is kept to the
    // hundredth and the share is one of the setting's few steps, so the planes are few.
    // Laid out as MeshMakerPlanes.NewPlaneMesh lays out a plane (1.7.5041 rev1065), and
    // ours to keep: they are not in MeshPool, so they have no metadata there and
    // MeshPool.GridPlaneFlip cannot take one. Main thread only.
    public static Mesh GroundMesh(float scale)
    {
        int hundredths = Mathf.Max(1, Mathf.RoundToInt(scale * 100f));
        int thousandths = Mathf.RoundToInt(Share * 1000f);
        if (!groundMeshes.TryGetValue((hundredths, thousandths), out Mesh mesh) || mesh == null)
        {
            float half = hundredths / 100f * thousandths / 1000f * ToyGraphics.GroundSize / 2f;
            float mid = -hundredths / 100f * Drop * ToyGraphics.GroundSize;
            mesh = new Mesh
            {
                name = "PLT_RibbonOnGround",
                vertices = new[]
                {
                    new Vector3(-half, 0f, mid - half),
                    new Vector3(-half, 0f, mid + half),
                    new Vector3(half, 0f, mid + half),
                    new Vector3(half, 0f, mid - half),
                },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) },
            };
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            groundMeshes[(hundredths, thousandths)] = mesh;
        }
        return mesh;
    }

    // Draws the ribbon over an icon of a toy, whose middle is centre. toySide is the length
    // in pixels a quad of ToyGraphics.GroundSize has in that icon, which is how
    // ToyGraphics.DrawIcon sizes a toy. An icon's toy is upright, so the drop is straight down.
    public static void DrawIcon(Vector2 centre, float toySide, Color color)
    {
        Texture2D tex = Texture;
        if (tex == null || Event.current.type != EventType.Repaint)
            return;
        float side = toySide * Share;
        float middle = centre.y + toySide * Drop;
        Color old = GUI.color;
        GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
        GUI.DrawTexture(new Rect(centre.x - side / 2f, middle - side / 2f, side, side), tex);
        GUI.color = old;
    }
}

// A toy lying at its tilt with its ribbon over it: the toy's graphic wherever the toy itself
// is drawn in the world (on the ground, on a shelf, carried). Graphic_RandomRotated draws the
// toy, and a second one draws the ribbon after it. Both take the angle from the thing (its
// id, or the rack it lies in), so the two agree with no copy of the angle here. The second
// draws ToyRibbon.GroundMesh at the toy's own place, which is what hangs the ribbon under
// the toy's middle at any tilt.
//
// A toy that shares its cell, on a shelf say, is drawn at SharedCellScale with its ribbon.
// Vanilla shrinks any item so, but in Graphic.Print (1.7.5041 rev1065), which writes an
// item into the map mesh; a toy is drawn every frame (drawerType RealtimeOnly) and never
// printed, so the rule is repeated here with vanilla's own test and factor. Where the toy
// is put in its cell is vanilla's already, through Thing.DrawPos (GenThing.ItemCenterAt).
// Graphic_RandomRotated.DrawWorker draws whatever MeshAt hands it and MeshAt is not told
// the thing, so DrawWorker leaves word for it in a field. Main thread only, as all drawing
// here is.
//
// Storage mods. The toy's size is read from drawSize at every draw, and the ribbon is sized
// by how far drawSize is from the face's own, so whatever scales this graphic for a draw
// scales the two together. Adaptive Storage Framework draws a stored item that way (read in
// its 1.6 source, PrintDatas/UnsupportedGraphicPrintData.cs): a graphic that overrides
// DrawWorker is drawn by multiplying its drawSize around a call to DrawWorker, at the place
// and extra rotation the storage building gives the item. It also divides vanilla's
// shared-cell factor back out before applying its own, so the factor has to be applied
// here for a toy to come out at the size it means. A storage that hides its contents takes
// the toy out of the draw manager, and nothing is drawn.
//
// Everything else is Graphic_RandomRotated's, which hands a caller on to the face: the
// game's icons reach the face's pooled material through it (the table on Graphic_ToyFace).
public class Graphic_ToyOnGround : Graphic_RandomRotated
{
    // Graphic_RandomRotated takes the angle modulo twice its limit, which is not a number
    // for a limit of 0, so a def that asks for no tilt gets this one, too small to see.
    public const float MinAngle = 0.01f;

    // How large an item is drawn while two or more share its cell: Graphic.Print's factor.
    public const float SharedCellScale = 0.8f;

    private readonly Graphic_RibbonOnGround ribbon;

    // True only while DrawWorker draws a toy that shares its cell.
    private bool shrunk;

    // ribbon is null for a toy drawn without one. scale is the "Size of toys not being held"
    // setting as a factor on the face's size: it goes into this graphic's drawSize and
    // leaves the face's alone, so the toy's mesh, the shared-cell shrink and the ribbon all
    // take it as they take a storage mod's scaling, and the hand and the icons, which read
    // the face, do not.
    public Graphic_ToyOnGround(Graphic_ToyFace face, Graphic ribbon, float maxAngle, float scale = 1f)
        : base(face, Mathf.Max(maxAngle, MinAngle))
    {
        drawSize *= scale;
        this.ribbon = ribbon == null ? null : new Graphic_RibbonOnGround(ribbon, Mathf.Max(maxAngle, MinAngle));
    }

    public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
    {
        shrunk = thing != null && thing.MultipleItemsPerCellDrawn();
        try
        {
            base.DrawWorker(loc, rot, thingDef, thing, extraRotation);
            if (ribbon != null)
            {
                float own = SubGraphic.drawSize.x;
                ribbon.scale = (shrunk ? SharedCellScale : 1f) * (own > 0f ? drawSize.x / own : 1f);
                ribbon.DrawWorker(ToyRibbon.Lifted(loc), rot, thingDef, thing, extraRotation);
            }
        }
        finally
        {
            shrunk = false;
        }
    }

    // Mirrored where the face is (art that ships only a west side), as the hand and the
    // previews draw it. Graphic's own choice of mesh goes by the facing, and an item lying
    // about has none to speak of (always north), so it would never mirror.
    public override Mesh MeshAt(Rot4 rot)
    {
        Vector2 size = shrunk ? drawSize * SharedCellScale : drawSize;
        return SubGraphic is Graphic_ToyFace { mirrored: true } ? MeshPool.GridPlaneFlip(size) : MeshPool.GridPlane(size);
    }
}

// The ribbon of a toy lying at its tilt. Graphic_RandomRotated.DrawWorker draws whatever
// MeshAt hands it, turned about the place it is given (1.7.5041 rev1065).
public class Graphic_RibbonOnGround : Graphic_RandomRotated
{
    // Set by Graphic_ToyOnGround before each draw: how large the toy is drawn against its
    // own size.
    public float scale = 1f;

    public Graphic_RibbonOnGround(Graphic ribbon, float maxAngle)
        : base(ribbon, maxAngle)
    {
    }

    public override Mesh MeshAt(Rot4 rot) => ToyRibbon.GroundMesh(scale);
}
