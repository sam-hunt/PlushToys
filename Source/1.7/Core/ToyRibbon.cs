using UnityEngine;
using Verse;

namespace PlushToys;

// The ribbon tied on every toy (Design.md section 4.8): a bow drawn over the middle of the
// toy's body, which is what tells a toy on the floor from a small animal, and the one part of
// a toy that takes a colour.
//
// Colour. The ribbon's colour is the toy's own apparel colour, held by the CompColorable that
// ApparelBase gives the def, so everything vanilla does with an apparel colour reaches it with
// no code of ours (1.7.5041 rev1065): the styling station lists the toy on its apparel colour
// tab and sets DesiredColor, the recolour job spends the dye and sets the comp, and the
// station's portraits preview a colour by setting the comp around the render
// (PawnRenderer.RenderCache). PlushToy.RibbonColor reads it through Apparel.DrawColor, which
// also turns it rotten on a tainted toy. A new toy rolls one of Pastels (PlushToy.PostMake).
// The def has no colorGenerator, vanilla's own way to roll a colour, on purpose:
// ThingDef.ResolveIcon would tint the def's icon with it, and that icon shows the whole toy.
//
// Art. One texture, a white body inside a black outline, drawn under a shader that multiplies
// it by the colour: the body takes the colour and the outline stays black, so it needs no
// mask. It is authored for Size: its outline is ToyOutline.Target of a toy when drawn that
// large. The bow is symmetric, since a west-facing holder mirrors it with the toy.
//
// Where it is drawn. Always a quad of its own over the toy's, never part of the toy's
// material, so it is the same on every face a toy can have (ToyGraphics) and each place has
// its own switch:
//
//   in the hand         PawnRenderNode_ToyRibbon, a child of the held-toy node   OnHeldToys
//   on the ground       Graphic_ToyOnGround, after the toy and at its tilt       OnLooseToys
//   our own icons       DrawIcon, from ToyGraphics.DrawIcon                      OnLooseToys
//   the colour picker   DrawIcon, from Widgets_ColorSelector_Patch               always
//
// The icons the game draws for a toy (a Gear tab or trade row, the inspect pane) show no
// ribbon: Widgets.ThingIcon draws one material. A statue's toy has one, in the statue's
// stone colour like the rest of it (PawnRenderNodeWorker_ToyRibbon).
//
// The quad's middle is the body's middle wherever the toy is drawn with a toy shader
// (ToyGraphics, "Place"). Without one (a statue, art the toy shaders cannot restyle) the
// ribbon sits at the middle of the texture.
//
// The graphic is pooled by GraphicDatabase per colour and looked up on every call, never
// held: a play-data reload empties the database and kills the texture.
public static class ToyRibbon
{
    public const string TexPath = "PlushToys/Things/Ribbon";

    // The side of the ribbon's quad on the ground, in cells. In the hand and in an icon it
    // keeps this proportion to the toy (ToyGraphics.GroundSize is a typical toy's quad).
    public const float Size = 0.24f;

    // How far over the toy the ribbon is drawn on the ground. Far less than the step between
    // two altitude layers, and about what three pawn render layers come to.
    private const float GroundLift = 0.001f;

    // The colours a new toy's ribbon is rolled from: pink, blue, yellow, green and lavender.
    private static readonly Color[] Pastels =
    {
        new Color(0.98f, 0.71f, 0.78f),
        new Color(0.66f, 0.82f, 0.96f),
        new Color(0.99f, 0.93f, 0.62f),
        new Color(0.70f, 0.90f, 0.72f),
        new Color(0.80f, 0.72f, 0.94f),
    };

    private static Texture2D texture;

    // Re-resolved after a play-data reload, which kills mod-shipped textures: the test is
    // Unity's overloaded one, true for a destroyed texture.
    public static Texture2D Texture
    {
        get
        {
            if (texture == null)
                texture = ContentFinder<Texture2D>.Get(TexPath);
            return texture;
        }
    }

    public static bool OnHeldToys => PlushToysMod.Settings.ribbonOnHeldToys;

    // Toys that are not in a hand: on the ground, on a shelf, carried, and in our own icons.
    public static bool OnLooseToys => PlushToysMod.Settings.ribbonOnLooseToys;

    public static Color RandomColor() => Pastels.RandomElement();

    // The ribbon in a colour, as a quad of Size. Under the plain toy shader where it is
    // usable, for the blended edge a toy has (with no ink and no centre set it draws as
    // Cutout does but for the edge), else under Cutout. Main thread only.
    public static Graphic GraphicFor(Color color)
    {
        Shader shader = ToyGraphics.ToyShader("PLT_ToyCutout");
        if (shader == null)
            shader = ShaderDatabase.Cutout;
        return GraphicDatabase.Get<Graphic_Single>(TexPath, shader, new Vector2(Size, Size), color);
    }

    // The same graphic for a toy lying at a tilt (PlushToy's ground graphic), or null where
    // loose toys show no ribbon.
    public static Graphic GroundGraphicFor(Color color) => OnLooseToys ? GraphicFor(color) : null;

    public static Vector3 Lifted(Vector3 loc) => new Vector3(loc.x, loc.y + GroundLift, loc.z);

    // Draws the ribbon over an icon of a toy. toySide is the length in pixels a quad of
    // ToyGraphics.GroundSize has in that icon, which is how ToyGraphics.DrawIcon sizes a toy.
    public static void DrawIcon(Vector2 centre, float toySide, Color color)
    {
        Texture2D tex = Texture;
        if (tex == null || Event.current.type != EventType.Repaint)
            return;
        float side = toySide * Size / ToyGraphics.GroundSize;
        Color old = GUI.color;
        GUI.color = new Color(color.r, color.g, color.b, color.a * old.a);
        GUI.DrawTexture(new Rect(centre.x - side / 2f, centre.y - side / 2f, side, side), tex);
        GUI.color = old;
    }
}

// A toy lying at its tilt with its ribbon over it: the toy's graphic wherever the toy itself
// is drawn in the world (on the ground, on a shelf, carried). Graphic_RandomRotated draws the
// toy, and a second one draws the ribbon after it. Both take the angle from the thing (its
// id, or the rack it lies in), so the two agree with no copy of the angle here.
//
// Everything else is Graphic_RandomRotated's, which hands a caller on to the face: the
// game's icons reach the face's pooled material through it (the table on Graphic_ToyFace).
public class Graphic_ToyOnGround : Graphic_RandomRotated
{
    // Graphic_RandomRotated takes the angle modulo twice its limit, which is not a number
    // for a limit of 0, so a def that asks for no tilt gets this one, too small to see.
    public const float MinAngle = 0.01f;

    private readonly Graphic_RandomRotated ribbon;

    // ribbon is null for a toy drawn without one.
    public Graphic_ToyOnGround(Graphic_ToyFace face, Graphic ribbon, float maxAngle)
        : base(face, Mathf.Max(maxAngle, MinAngle))
    {
        this.ribbon = ribbon == null ? null : new Graphic_RandomRotated(ribbon, Mathf.Max(maxAngle, MinAngle));
    }

    public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
    {
        base.DrawWorker(loc, rot, thingDef, thing, extraRotation);
        ribbon?.DrawWorker(ToyRibbon.Lifted(loc), rot, thingDef, thing, extraRotation);
    }
}
