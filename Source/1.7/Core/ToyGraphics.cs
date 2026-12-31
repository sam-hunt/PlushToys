using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace PlushToys;

// One facing of an animal's body art, as a graphic of its own. The same material answers
// every rotation, which is what lets the in-hand render node show the side view whichever way
// the holder faces. With no GraphicData there is no shadow.
//
// A face holds up to two materials, and every draw path asks for its own by name
// (1.7.5028 rev893). Adding a draw path or a material means adding a row here:
//
//   the game's icons    MatAt, MatSingle   mat        Widgets.GetIconFor swaps in the UI shader
//                                                     through MaterialPool's request, so this
//                                                     one must be pooled
//   our own icons       ToyMat             ToyMat     ToyGraphics.DrawIcon (the picker's
//                                                     cells, the rename window's art, the
//                                                     Choose animal gizmo) and DrawInCells
//                                                     (the settings window's toy that is
//                                                     not being held), which fall back to
//                                                     mat as the game's icons draw it
//   on the ground       MatSingleFor       WorldMat   Graphic_ToyOnGround, a
//                                                     Graphic_RandomRotated
//   drawn directly      DrawWorker         WorldMat
//   in the hand         NodeGetMat         WorldMat
//
// mat is the art as ToyGraphics resolved it for this kind of face, and ToyMat the same art
// under a toy shader where ToyGraphics made one (it brings the art's outline up to the one
// every toy carries, blends its edge and puts the body's centre at the middle of the quad).
// WorldMat is ToyMat, or mat where there is none. An icon of ours draws
// ToyMat too, so it shows the toy as it is drawn in the world: the GUI draws a material with
// its shader's own blend state and no depth test.
// A face never changes what it draws by who holds it, in what state or under what setting:
// a different look is a different face (ToyFaceKind, and a look's plain face under the
// "Use plain shaders" setting), which keeps every material choice on the main thread, in
// ToyGraphics.Build.
//
// The toy's ribbon is no part of a face: it is a second quad drawn over the face's, with a
// pooled graphic of its own per colour, on each of the draw paths above but the game's icons
// (ToyRibbon has the table).
//
// FOOTGUN: toyMat can be destroyed under a face that something still holds
// (ToyGraphics.Invalidate; a render node keeps its graphic until its tree is next dirtied).
// WorldMat therefore falls back through Unity's overloaded null check, which is true for a
// destroyed material, and whoever draws with ToyMat tests it the same way. Keep both an
// explicit `!= null` test.
public class Graphic_ToyFace : Graphic
{
    private readonly Material mat;

    // The styled material, or null when the art has no toy shader to be drawn under (the
    // matrix in ToyGraphics).
    private readonly Material toyMat;

    // True when the art has to be mirrored to face east (a kind that ships only a west
    // texture: Graphic_Multi.EastFlipped).
    public readonly bool mirrored;

    // How far the art is scaled from ToyGraphics.GroundSize to bring the body to toy size
    // (ToyFit). drawSize already holds it.
    public readonly float fit;

    // How many times the art's size the quad is: over 1 on a face whose toy material turns
    // its art level, which needs the room for the art's corners (ToyFit.Room), else 1.
    // drawSize already holds it.
    public readonly float room;

    // The lean, in degrees, that the art was measured as levelled from (ToyGraphics.FishLean),
    // whether or not the face has a toy material to turn it with. It names the measurement
    // ToyFit keeps for the face.
    public readonly float turn;

    public Graphic_ToyFace(Material mat, Material toyMat, Graphic source, Color color, Vector2 drawSize, float fit, bool mirrored,
        float room = 1f, float turn = 0f)
    {
        this.mat = mat;
        this.toyMat = toyMat;
        this.mirrored = mirrored;
        this.fit = fit;
        this.room = room;
        this.turn = turn;
        this.drawSize = drawSize;
        this.color = color;
        path = source.path;
        colorTwo = source.colorTwo;
    }

    public override Material MatSingle => mat;

    public override Material MatAt(Rot4 rot, Thing thing = null) => mat;

    public Material WorldMat => toyMat != null ? toyMat : mat;

    // May be null or destroyed (the footgun above): test it with `!= null` before drawing.
    public Material ToyMat => toyMat;

    // The art's own size on the quad, in cells.
    public Vector2 ArtSize => drawSize / room;

    // The scale that draws the quad in an icon's rect with its body at the size the fit gives
    // it. No body is longer than ToyFit.MaxLength, so none leaves the rect; the transparent
    // rest of a padded texture does, and the room of a turned face.
    public float IconScale => fit * room / ToyFit.MaxLength;

    public override Material MatSingleFor(Thing thing) => WorldMat;

    // Called from the parallel pre-draw: it may only hand out a material that already exists.
    public override Material NodeGetMat(PawnDrawParms parms) => WorldMat;

    public override void DrawWorker(Vector3 loc, Rot4 rot, ThingDef thingDef, Thing thing, float extraRotation)
    {
        Quaternion turn = QuatFromRot(rot) * Quaternion.AngleAxis(extraRotation, Vector3.up);
        Graphics.DrawMesh(MeshAt(rot), loc, turn, WorldMat, 0);
    }

    public override Mesh MeshAt(Rot4 rot) =>
        mirrored ? MeshPool.GridPlaneFlip(drawSize) : MeshPool.GridPlane(drawSize);

    public override Graphic GetColoredVersion(Shader newShader, Color newColor, Color newColorTwo) => this;
}

// The three ways a look is drawn. Each is a face of its own, cached per look.
public enum ToyFaceKind
{
    // The animal's art as the animal wears it.
    Plain,
    // A tainted toy (Apparel.WornByCorpse): the art whole in the rotten mix of its colour.
    Tainted,
    // In the hand of a statue: the art in white, for the statue's stone colour.
    Statue,
}

// Builds and caches the graphics a toy borrows from its animal. Main thread only: resolving a
// kind's GraphicData creates materials.
//
// The path mirrors PawnRenderNode_AnimalPart.GraphicFor (1.7.5028 rev893): the life stage's
// body graphic, replaced by an alternate skin when one is chosen (alternates take precedence
// over gender and are always built from the body data), else by the female graphic when asked
// for and present. AlternateGraphic.GetGraphic reuses one mutable GraphicData per alternate, so
// the material is taken from the result at once and nothing else of it is kept.
//
// A kind drawn in parts (ToyPool, "Kinds drawn in parts") leaves that path: its body art lacks
// whatever the rest of its render tree draws, so the toy borrows the race's picture of the
// whole animal (ToyPool.WholeArtOf), as the game's own icons do. The picture is a single
// texture with no mask, drawn under Cutout in the icon's colour, on a quad of the texture's
// proportions as long as the body art is authored. It is a Plain face of the Cutout row
// below and is measured, fitted, centred and inked as any other art. Should the picture fail
// to load, the toy falls back to the body art.
//
// A fish (ToyPool, "Fish") has no body art: its look is an item, and the toy borrows the
// item's picture of a single fish (ItemArt). The game draws a fish by its stack
// (Graphic_StackCount: one fish, a few, a pile), and the item's icon is the pile's
// (Graphic_StackCount.MatSingle is the last of them; 1.7.5041 rev1065), so the picture is
// asked for as the art of a stack of one, which is how the game draws a lone fish on the
// ground. It is one picture for every facing, a row of the matrix below by its shader as any
// kind's art is, and measured, fitted, centred and inked the same. The game's fish and
// Vanilla Fishing Expanded's are all drawn head to the west, where a kind's side view
// faces east, so a fish's face is mirrored and a fish toy faces as every other toy does.
// They are also all drawn on one diagonal, head down (FishLean), where a kind's side view
// is level, so a fish's toy material turns the art level (Turn, below).
//
// Which materials a face gets depends on its kind and on the shader of the animal's own
// material. This is the whole matrix; a new shader path means a new row, in Build and
// ToyMaterialFor together:
//
//   kind      animal's shader     mat (the game's icons)            WorldMat
//   Plain     Cutout              the animal's own                  PLT_ToyCutout
//   Plain     CutoutComplex       the animal's own                  PLT_ToyCutoutComplex
//   Plain     CutoutWithOverlay   the animal's own                  PLT_ToyCutout, no overlay
//   Plain     CutoutSkin          the animal's own                  PLT_ToyCutoutSkin
//   Plain     anything else       the animal's own                  the animal's own
//   Tainted   any                 pooled Cutout, rotten colour      PLT_ToyCutout
//   Statue    any                 pooled Cutout, white              PLT_ToyCutout
//
// A face under one of the four shaders always gets the toy shader's WorldMat, even where it
// adds no ink (the shader then draws as the one it mirrors does, edge aside). WorldMat is mat
// itself only when the shader has no toy counterpart and on a plain face, which is every face
// asked for while toys are drawn without the toy shaders (PlainShaders: the "Use plain
// shaders" setting, or a toy shader the game cannot draw with). A plain face is the same
// look and kind built with no toy material, cached beside the other, so switching the
// setting destroys nothing.
//
// The "anything else" row is art the toy shaders cannot restyle: a vanilla shader with no toy
// counterpart (Transparent, the mote shaders) or one a mod ships. Where such art is authored
// larger than a toy is drawn the toy is a faint miniature of its animal, and ToyPool.DrawsUnstyled
// keeps the look out of new toys while the "Skip unsupported modded animals" setting is on. The
// pool's test is by draw size alone (IsShrunk), so that it needs no measured art; IsShrunk and
// HasToyShader are its two halves, and HasToyShader is shared with ToyMaterialFor so the pool
// and the materials cannot disagree.
//
// FOOTGUN: on that fallback a Plain mechanoid's own CutoutWithOverlay material is drawn in the
// hand with its overlay in the holder's faction colour (the base PawnRenderNodeWorker sets it
// on any material whose shader is CutoutWithOverlay itself) and on the ground without one (no
// property block there, and the shader's overlay opacity defaults to 0). Under the toy
// shader there is no overlay in either place. Every CutoutWithOverlay face gets the toy
// shader, so the fallback shows only for a toy shader the game cannot draw with and while
// the "Use plain shaders" setting is on.
//
// Tainted. Vanilla draws tainted apparel in PawnRenderUtility.GetRottenColor of its colour,
// wherever it is drawn: Apparel.DrawColor returns the rotten mix while WornByCorpse is set, and
// the worn graphic, the ground graphic and the icon are all built from DrawColor
// (ApparelGraphicRecordGetter, GraphicData.GraphicColoredFor, Widgets.GetIconFor). The toy
// follows that with a face of its own: PlushToy picks the Tainted face while it is tainted,
// for the hand, the ground and the icon alike, and its DrawColor is that face's colour. The
// one departure is the mask. Under CutoutComplex a colour tints only where the mask is red, so
// the rotten colour would leave most of an animal's art clean; as PawnRenderNode_AnimalPart
// does for a rotting animal, the Tainted face is the same art under Cutout, tinted whole.
//
// A statue (Odyssey CompStatue) draws the same art as plain stone: the Statue face is a
// cutout on the same texture in white, since the render node's property block supplies the
// statue colour and masks and second colours must not show through. Its WorldMat is the
// toy shader's as a Plain face's is, so the statue's toy has the outline, the edge and the
// place of the toy it was carved from. PLT_ToyCutout tints its art whole by the colour, as
// Cutout does, and the rim it adds is black under any tint, like the dark lines of the
// statue's own body. The vanilla nodes of a statue stay on Cutout.
//
// Size. A toy's quad is GroundSize on its longer side times the fit of its art (ToyFit),
// which evens out how much of its texture each animal's body fills, so the bodies come out
// about one size (a turned face's quad has its room on top; Turn, below). Every draw path
// takes it from the face: the ground and the hand through drawSize, the icons this class
// draws through IconScale. The icons vanilla draws for a toy (a Gear tab or trade row) fit
// the whole texture to their rect and do not take it.
// The two size settings are applied on top, each by the path it is for and never to the
// face (Graphic_ToyOnGround's own drawSize, PawnRenderNodeWorker_HeldToy.ScaleFor), so a
// face, its outline and the icons are the same at any setting. The outline is a share of
// the quad, so it is drawn heavier on a toy set larger and finer on one set smaller.
//
// Place. A body that sits off the middle of its texture would sit off the hand and off the
// toy's cell, the more for a larger fit. The toy shaders draw the texture's ToyFit.CentreOf
// at the middle of the quad instead, moving the art inside the quad, so every draw path of a
// ToyMat follows without knowing of it: the tilt on the ground and in the hand, the mirrored
// meshes and an icon's rect all stay as they are. A draw without a ToyMat shows the art
// where its texture has it: the "anything else" row, the game's own icons and a greyed-out
// gizmo.
//
// Turn. Leaning art (a fish's) is levelled the same way: the toy shaders turn it about that
// centre, inside the quad (_PLT_Turn), so the ground, the hand, the mirrored meshes, the
// icons and the ribbon over the quad's middle all stay as they are. ToyFit measures such art
// as levelled, so its fit and centre are the level body's. A turned texture reaches past
// its own sides, so the quad of a face with a toy material is ToyFit.Room times the art's
// size and the shader draws the art that much smaller in it: the face's drawSize and
// IconScale hold the room, its fit does not, and the ink is worked out on the art's own
// size (Graphic_ToyFace.ArtSize). A face with no toy material has nothing to turn it: it
// keeps the levelled fit, so its body is the size the turned one is, with no room, and shows
// the art leaning as its texture has it, as do the game's own icons.
//
// Icons. Two paths draw a toy's art in the GUI. The icons this class draws (DrawIcon: the
// picker's cells for a look, the rename window's art and the Choose animal gizmo for a toy)
// draw the face's ToyMat, so they carry the line weight the toy has in the world. DrawStyled
// hands the material to Graphics.DrawTexture itself: the GUI draws any shader that has a
// program, with the shader's own blend state and no depth test (ImGuiGuiBackend and
// ImGuiMaterialRenderer in RimWorld.dll, 1.7.5041 rev1065), and GenUI.DrawTextureWithMaterial,
// which Widgets.DrawTextureFitted ends in, would halve the vertex colour for a shader with no
// mask texture. Every icon the game draws for a toy goes through Widgets.ThingIcon and is the
// animal's own material, without the added line weight; so are ours where a face has no
// ToyMat, and a greyed-out gizmo, since the toy shaders have no greyscale.
//
// Line weight. Every toy is drawn at about one size (and smaller still in the hand), whatever
// size the art was authored for, and the outline of the art goes with it: a hive queen's art
// (4 cells) is shrunk to 13% where a bluebird's (0.6) is not shrunk at all, and the outline's
// width in the texture runs several-fold from one animal to the next. So every toy's outline
// is brought up to ToyOutline.Target of the typical toy's length (GroundSize). The art's own
// outline is measured per texture (ToyFit.OutlineOf) and scaled by how large the toy draws
// it, and only the shortfall is added, by a material of the face's own under a toy shader
// (Defs/ShaderDefs/ToyCutout.xml, ToyCutoutComplex.xml and ToyCutoutSkin.xml,
// Shaders/PLT_ToyInk.glsl; the arithmetic is ToyOutline's). Art whose own outline is already
// heavier is left as it is, since the shader cannot thin it, and the material then draws
// as the shader it mirrors does but for the edge: every toy shader blends the art's edge
// where the mirrored one cuts it out at half opacity, since a hard edge is all stair-steps on
// an outline as thin and as small as a toy's. The shaders mirror Cutout, CutoutComplex and
// CutoutSkin. CutoutSkin is there for the grown pig, whose darker art is a look of its own
// (ToyPool.LooksOf), and for the modded animals that use it. The shaders are ShaderDefs,
// resolved by name through ShaderDatabase.LoadShader, which hands back the same late-bound
// Shader on every call (1.7.5028 rev893).
//
// FOOTGUN: the toy shader materials are ours, not MaterialPool's (a pooled request cannot
// carry the per-animal amounts), so they last as long as their faces do and Invalidate
// destroys them with the faces. Invalidate is for a play-data reload alone (Startup.Run),
// which replaces the defs a look names and kills mod-shipped textures; the game reloads play
// data only from the main menu (Dialog_Options turns a language change away in a game,
// 1.7.5041 rev1065), where no holder or statue is left to draw with a face. A settings
// change must not call it: no setting changes a face (Size, above), a render node keeps its
// graphic until its tree is next dirtied and a statue's fake pawn is in no list to dirty it
// from, and vanilla keeps an invisible variant of every material a node has drawn with for
// good (InvisibilityMatPool). Graphic_ToyFace still falls back to its pooled material
// should its toy material ever be destroyed under it. The toy materials also have no
// MaterialPool request, so they can never be the material Widgets.GetIconFor starts from
// (mat in the tables).
//
// Version goes up whenever what a toy resolved may be stale: a settings change
// (NotifySettingsChanged: a toy's ground graphic holds the ground size and the ribbon the
// settings give), or a play-data reload (Invalidate). Toys compare it against the version
// they resolved at, so every toy refreshes itself wherever it is.
public static class ToyGraphics
{
    // Ground size of the longer side of a quad whose art has a fit of 1 (ToyFit), in cells.
    public const float GroundSize = 0.9f;

    private static readonly int InkId = Shader.PropertyToID("_PLT_Ink");

    private static readonly int CentreId = Shader.PropertyToID("_PLT_Centre");

    private static readonly int TurnId = Shader.PropertyToID("_PLT_Turn");

    // The lean of a fish's picture, in degrees: its body rises this far from level towards
    // the tail, head to the west and down. Measured over the single-fish art of the game's
    // 14 fish and Vanilla Fishing Expanded's 26 (1.7.5041 rev1065): the long axis of the 33
    // that have one (the rest are round) averages 25.4 degrees with a spread of 4, and both
    // sets sit on it, so one turn for the category levels them all. A fish drawn at another
    // angle is turned by this much all the same.
    public const float FishLean = 25f;

    private static readonly List<Material> toyMaterials = new List<Material>();

    private static readonly Dictionary<(ToyLook look, ToyFaceKind kind, bool plain), Graphic_ToyFace> faces =
        new Dictionary<(ToyLook look, ToyFaceKind kind, bool plain), Graphic_ToyFace>();

    public static int Version { get; private set; }

    // Log.ErrorOnce key of a kind whose face could not be built, under the kind's short hash.
    private const int FaceErrorKey = 0x504D0000;

    // The longest art, in cells, that a toy still shows at about the size it was authored
    // for: a little over what a typical toy's quad comes to in an adult's hand (the def's
    // node size of the 1.5 cell body mesh), where a toy is drawn smallest.
    private const float ShrunkAbove = 0.6f;

    // True for art authored larger than a toy is drawn in the hand, by the def's draw size
    // alone, so that the pool can ask without measuring any art (ToyPool.DrawsUnstyled).
    public static bool IsShrunk(float authoredSize) => authoredSize > ShrunkAbove;

    // True while every toy is drawn without the toy shaders: FaceFor hands out a look's
    // plain face, whose one material is the animal's own, and the ribbon is under Cutout
    // (ToyRibbon.GraphicFor). That is while the game cannot draw with one of the toy shaders
    // (ToyShaders, which changes only with a play-data load) and while the "Use plain
    // shaders" setting is on, the player's way out where a toy shader draws wrongly and
    // ToyShaders did not catch it. Read on the main thread, where a face is
    // asked for; never at a draw, so a render node warms the one material its face has
    // (PawnRenderNode_HeldToy's footgun). A toy takes the other face when it next resolves
    // its graphic (PlushToy.ResolveGraphic compares this), a holder and a statue when the
    // settings are applied and they are redrawn (PlushToysSettings.Apply).
    public static bool PlainShaders => PlushToysMod.Settings.plainShaders || ToyShaders.AnyBroken;

    // True for a shader a toy shader stands in for (the matrix in the header).
    public static bool HasToyShader(Shader shader) =>
        shader == ShaderDatabase.Cutout || shader == ShaderDatabase.CutoutComplex
        || shader == ShaderDatabase.CutoutWithOverlay || shader == ShaderDatabase.CutoutSkin;

    // Drops every face and destroys the toy materials. For a play-data reload alone (the
    // header's FOOTGUN).
    public static void Invalidate()
    {
        faces.Clear();
        foreach (Material mat in toyMaterials)
            Object.Destroy(mat);
        toyMaterials.Clear();
        Version++;
    }

    // Has every toy resolve its graphics again, which is where the ground size and the ribbon
    // the settings give are taken. The faces and their materials stay.
    public static void NotifySettingsChanged() => Version++;

    // The toy graphic for a look, sized for the ground, or null when the look cannot be
    // resolved (no kind, or art that failed to load). Faces are built on demand, so only a
    // look that ends up tainted or on a statue ever builds those materials.
    // A build runs a modded animal's own graphic class, so one that throws is caught here and
    // kept as null like any other look that cannot be resolved: asked for again on every
    // frame by the picker, it would otherwise throw out of the window on each. One error per
    // kind, whatever the number of its looks and however often the faces are dropped.
    public static Graphic_ToyFace FaceFor(ToyLook look, ToyFaceKind kind = ToyFaceKind.Plain)
    {
        if (!look.IsValid)
            return null;
        bool plain = PlainShaders;
        if (!faces.TryGetValue((look, kind, plain), out Graphic_ToyFace face))
        {
            try
            {
                face = Build(look, kind, plain);
            }
            catch (System.Exception e)
            {
                face = null;
                Log.ErrorOnce($"[Plush Toys] Could not build the toy art of {look.Source.defName}, so its toys are drawn "
                    + $"with the plain toy art: {e}", FaceErrorKey ^ look.Source.shortHash);
            }
            faces[(look, kind, plain)] = face;
        }
        return face;
    }

    // Draws a look as an icon: as a toy of that look is drawn in the world where the face has
    // a toy material, else the way Widgets.ThingIcon would draw it. With a ribbon colour, the
    // ribbon is drawn over it as on a toy. A look whose art could not be built is the toy
    // def's own picture, which is what a toy of it shows, with no ribbon over the bow in
    // that art. Nothing is drawn for no look at all.
    public static void DrawIcon(Rect rect, ToyLook look, Color? ribbon = null, float scale = 1f)
    {
        Graphic_ToyFace face = FaceFor(look);
        if (face == null)
        {
            if (look.IsValid)
                Widgets.DefIcon(rect, PLT_DefOf.PLT_PlushToy, scale: scale);
            return;
        }
        DrawFace(rect, face, scale * face.IconScale);
        if (ribbon is Color color)
            ToyRibbon.DrawIcon(rect.center, ToySide(rect, face.drawSize, scale * face.IconScale), color);
    }

    // Draws a look at a size given in cells, as a toy of that look is drawn lying upright
    // in the world: its quad's middle at centre, a cell of the face's own size coming to
    // pixelsPerCell, so whoever asks folds a size setting into that. With a ribbon colour,
    // the ribbon is drawn over it as on a toy. The settings window's preview of a toy that
    // is not being held (HeldToyPreview).
    public static void DrawInCells(Vector2 centre, ToyLook look, float pixelsPerCell, Color? ribbon = null)
    {
        Graphic_ToyFace face = FaceFor(look);
        if (face == null)
            return;
        Vector2 size = face.drawSize * pixelsPerCell;
        DrawFace(new Rect(centre.x - size.x / 2f, centre.y - size.y / 2f, size.x, size.y), face, 1f);
        if (ribbon is Color color)
            ToyRibbon.DrawIcon(centre, GroundSize * pixelsPerCell, color);
    }

    // Draws a face fitted inside the rect and then scaled about its middle by scale, which
    // is the whole of it: an icon's caller has put the face's IconScale in.
    private static void DrawFace(Rect rect, Graphic_ToyFace face, float scale)
    {
        if (DrawStyled(rect, face, scale))
            return;
        Material mat = face.MatSingle;
        Rect texCoords = TexCoords(face);
        Material uiMat = null;
        Color color = mat.color;
        if (ShaderDatabase.TryGetUIShader(mat.shader, out Shader uiShader)
            && MaterialPool.TryGetRequestForMat(mat, out MaterialRequest request))
        {
            request.shader = uiShader;
            uiMat = MaterialPool.MatFrom(request);
            color = Color.white;
        }
        Color old = GUI.color;
        GUI.color = color;
        Widgets.DrawTextureFitted(rect, mat.mainTexture, scale, face.drawSize, texCoords, 0f, uiMat);
        GUI.color = old;
    }

    // Draws a face with its toy material, as the toy is drawn in the world, and says whether
    // it had one. The material holds the art's colour, so the vertex colour is the GUI's alone.
    // scale is DrawFace's.
    private static bool DrawStyled(Rect rect, Graphic_ToyFace face, float scale)
    {
        Material toyMat = face.ToyMat;
        if (toyMat == null)
            return false;
        if (Event.current.type == EventType.Repaint)
            Graphics.DrawTexture(Fitted(rect, face.drawSize, scale), toyMat.mainTexture, TexCoords(face), 0, 0, 0, 0, GUI.color, toyMat);
        return true;
    }

    private static Rect TexCoords(Graphic_ToyFace face) =>
        face.mirrored ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f);

    // The rect Widgets.DrawTextureFitted draws in: proportions fitted inside outer, centred,
    // then scaled about the centre.
    private static Rect Fitted(Rect outer, Vector2 proportions, float scale)
    {
        Vector2 size = proportions * (FitFactor(outer, proportions) * scale);
        return new Rect(outer.center.x - size.x / 2f, outer.center.y - size.y / 2f, size.x, size.y);
    }

    // What one unit of proportions comes to, in pixels, when they are fitted inside outer.
    private static float FitFactor(Rect outer, Vector2 proportions) =>
        proportions.x / proportions.y < outer.width / outer.height
            ? outer.height / proportions.y
            : outer.width / proportions.x;

    // The length in pixels of a quad of GroundSize in an icon that fits a quad of drawSize
    // (in cells) to rect at scale: the measure the ribbon is sized by (ToyRibbon.DrawIcon).
    private static float ToySide(Rect rect, Vector2 drawSize, float scale) =>
        GroundSize * FitFactor(rect, drawSize) * scale;

    // Draws a toy's own icon large, filling the rect as a texture icon would: for a button
    // or a portrait. Widgets.ThingIcon shrinks an icon by the def's draw size
    // (GenUI.IconDrawScale, 1.7.5028 rev893), which suits a list row and leaves a larger
    // rect mostly empty, so the scale passed in divides that back out, and takes the toy's
    // fit, which ThingIcon knows nothing of. The toy's face is drawn styled where it can be,
    // into the same rect as ThingIcon would fill.
    //
    // The toy's ribbon is drawn over it where loose toys show one (ToyRibbon.OnLooseToys),
    // grey on a greyed-out icon. ribbon names a colour to show in place of the toy's own,
    // whatever the setting says: the colour picker's preview (Widgets_ColorSelector_Patch).
    // A toy with no art of its animal (PlushToy.HasArt) gets none: the def's icon, which is
    // what it shows, has a bow in its art.
    public static void DrawIcon(Rect rect, PlushToy toy, float scale = 1f, bool grayscale = false, Color? ribbon = null)
    {
        DrawToy(rect, toy, scale, grayscale);
        if (!toy.HasArt || (ribbon == null && !ToyRibbon.OnLooseToys))
            return;
        Color color = ribbon ?? toy.RibbonColor;
        if (grayscale)
        {
            float grey = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
            color = new Color(grey, grey, grey, color.a);
        }
        // The face's quad, not the toy's DrawSize, which carries the ground size setting.
        ToyRibbon.DrawIcon(rect.center, ToySide(rect, toy.HandGraphic.drawSize, scale * toy.IconScale), color);
    }

    // ThingIcon fits the art's whole texture to the rect, so it takes the icon scale without
    // the room of a turned face.
    private static void DrawToy(Rect rect, PlushToy toy, float scale, bool grayscale)
    {
        var face = toy.HandGraphic as Graphic_ToyFace;
        if (!grayscale && face != null && DrawStyled(rect, face, scale * face.IconScale))
            return;
        float defScale = GenUI.IconDrawScale(toy.def) * (face?.room ?? 1f);
        Widgets.ThingIcon(rect, toy, 1f, null, stackOfOne: false, scale * toy.IconScale / (defScale > 0f ? defScale : 1f), grayscale);
    }

    private static Graphic_ToyFace Build(ToyLook look, ToyFaceKind faceKind, bool plain)
    {
        bool fish = look.kind == null;
        Graphic source = fish ? ItemArt(look.item) : KindArt(look);
        if (source == null)
            return null;

        Material mat = fish ? source.MatSingle : source.MatEast;
        if (mat == null || mat == BaseContent.BadMat)
            return null;

        // The Tainted and Statue faces are the art whole in one colour: a pooled Cutout on the
        // same texture. Pooled, because mat is the icon material.
        Color color = source.color;
        if (faceKind != ToyFaceKind.Plain)
        {
            color = faceKind == ToyFaceKind.Statue ? Color.white : PawnRenderUtility.GetRottenColor(mat.color);
            mat = MaterialPool.MatFrom(new MaterialRequest(mat.mainTexture, ShaderDatabase.Cutout)
            {
                color = color,
            });
        }

        // Keep the art's proportions; the longer side is GroundSize times the art's fit. A
        // size with no width or no height has no proportions to keep. A face whose toy
        // material turns the art gets the room for it on top (the header's Turn).
        float turn = fish ? FishLean : 0f;
        Vector2 size = source.drawSize;
        float longest = Mathf.Max(size.x, size.y);
        if (size.x <= 0f || size.y <= 0f)
            size = Vector2.one;
        float fit = ToyFit.For(mat.mainTexture, size, turn);
        size *= GroundSize * fit / Mathf.Max(size.x, size.y);
        Material toyMat = plain ? null : ToyMaterialFor(mat, longest, size, turn);
        float room = toyMat != null ? ToyFit.Room(size.x, size.y, turn) : 1f;
        return new Graphic_ToyFace(mat, toyMat, source, color, size * room, fit, mirrored: fish || source.EastFlipped, room, turn);
    }

    // The graphic a kind's look draws (the header has the path), or null where the kind has
    // no art for it.
    private static Graphic KindArt(ToyLook look)
    {
        PawnKindDef kind = look.kind;
        if (kind.lifeStages.NullOrEmpty())
            return null;
        PawnKindLifeStage stage = kind.lifeStages[Mathf.Clamp(look.lifeStageIndex, 0, kind.lifeStages.Count - 1)];
        Graphic source = stage?.bodyGraphicData?.Graphic;
        if (source == null)
            return null;
        Graphic whole = WholeArt(kind, source);
        if (whole != null)
            return whole;
        if (look.altIndex >= 0 && kind.alternateGraphics != null && look.altIndex < kind.alternateGraphics.Count)
            return kind.alternateGraphics[look.altIndex].GetGraphic(source);
        if (look.female && stage.femaleGraphicData != null)
            return stage.femaleGraphicData.Graphic;
        return source;
    }

    // An item's picture of one of it: the art of a stack of one where the item is drawn by
    // its stack, from under the wrapper that turns an item on the ground (GraphicData.Init
    // adds a Graphic_RandomRotated for onGroundRandomRotateAngle; 1.7.5041 rev1065). Null
    // for an item with no art.
    private static Graphic ItemArt(ThingDef item)
    {
        Graphic source = item?.graphicData?.Graphic;
        if (source is Graphic_RandomRotated rotated)
            source = rotated.SubGraphic;
        if (source is Graphic_StackCount stack)
            source = stack.SubGraphicForStackCount(1, item);
        return source;
    }

    // The picture of the whole animal that a kind drawn in parts is borrowed from, as a
    // graphic: pooled, so its material can be the game's icon material as any body art's is.
    // Null for any other kind, and when the picture does not load.
    private static Graphic WholeArt(PawnKindDef kind, Graphic body)
    {
        string path = ToyPool.WholeArtOf(kind);
        if (path == null)
            return null;
        Texture2D picture = ContentFinder<Texture2D>.Get(path, reportFailure: false);
        if (picture == null)
            return null;
        float authored = Mathf.Max(body.drawSize.x, body.drawSize.y);
        var size = new Vector2(picture.width, picture.height);
        size *= (authored > 0f ? authored : 1f) / Mathf.Max(size.x, size.y);
        return GraphicDatabase.Get<Graphic_Single>(path, ShaderDatabase.Cutout, size, kind.race.uiIconColor);
    }

    // A texture's ToyFit.CentreOf as the toy shaders take it (_PLT_Centre). A fragment
    // shader's v runs down the art, from its top row, where ToyFit measures up from the
    // bottom row, as a readback hands the pixels over (1.7.5041 rev1065). Taking the one for
    // the other moves every body the wrong way, up and down only. quad and turn are those
    // the art is measured with (ToyFit.CentreOf).
    public static Vector4 ShaderCentre(Texture texture, Vector2 quad = default, float turn = 0f)
    {
        Vector2 centre = ToyFit.CentreOf(texture, quad, turn);
        return new Vector4(centre.x, 1f - centre.y, 0f, 0f);
    }

    // The turn that levels art leaning `turn` degrees, drawn artSize in cells, as the toy
    // shaders take it (_PLT_Turn): the cosine and sine of the lean, the room and the quad's
    // width over its height. The shader samples, so it turns the quad's UV the way the art
    // leans, and its own arithmetic allows for v running down (PLT_ToyUv). No turn is the
    // shader's default.
    public static Vector4 ShaderTurn(Vector2 artSize, float turn)
    {
        float radians = turn * Mathf.Deg2Rad;
        return new Vector4(Mathf.Cos(radians), Mathf.Sin(radians), ToyFit.Room(artSize.x, artSize.y, turn),
            artSize.x > 0f && artSize.y > 0f ? artSize.x / artSize.y : 1f);
    }

    // A toy shader by its ShaderDef's name. Never null and never unsupported for a ShaderDef,
    // whatever became of its source, so nothing here tells a broken one: ToyShaders does,
    // and whoever builds with a toy shader asks PlainShaders first.
    public static Shader ToyShader(string defName) => ShaderDatabase.LoadShader(defName);

    // The art of mat under the toy shader that matches its own, with the ink that brings its
    // outline up to ToyOutline.Target when drawn at size (art authored authoredSize cells
    // long), its body's centre at the middle of the quad and the turn that levels a lean of
    // `turn` degrees. size is the art's own, without a turned face's room: the ink is a share
    // of the art, in the texture's UV. Null when the shader has no toy counterpart; any
    // other face gets one, though it needs no ink.
    private static Material ToyMaterialFor(Material mat, float authoredSize, Vector2 size, float turn)
    {
        if (!HasToyShader(mat.shader))
            return null;
        bool masked = mat.shader == ShaderDatabase.CutoutComplex;
        Shader shader = ToyShader(masked ? ToyShaders.CutoutComplex
            : mat.shader == ShaderDatabase.CutoutSkin ? ToyShaders.CutoutSkin : ToyShaders.Cutout);
        if (shader == null)
            return null;

        // The art's own outline as it comes out on this toy, and the shortfall to the target
        // as a share of GroundSize, handed over in UV units of each axis of the quad. Where
        // the art has enough of its own the width is 0 and the material adds no ink.
        float drawn = Mathf.Max(size.x, size.y);
        float own = ToyOutline.OwnOnToy(ToyFit.OutlineOf(mat.mainTexture, size, turn), drawn, authoredSize, GroundSize);
        float width = ToyOutline.InkWidth(own);
        var toyMat = new Material(shader)
        {
            mainTexture = mat.mainTexture,
            color = mat.color,
            renderQueue = mat.renderQueue,
        };
        if (masked)
        {
            toyMat.SetTexture(ShaderPropertyIDs.MaskTex, mat.GetTexture(ShaderPropertyIDs.MaskTex));
            toyMat.SetColor(ShaderPropertyIDs.ColorTwo, mat.GetColor(ShaderPropertyIDs.ColorTwo));
        }
        toyMat.SetVector(InkId, new Vector4(width * GroundSize / size.x, width * GroundSize / size.y,
            ToyOutline.Strength(width), 0f));
        toyMat.SetVector(CentreId, ShaderCentre(mat.mainTexture, size, turn));
        toyMat.SetVector(TurnId, ShaderTurn(size, turn));
        toyMaterials.Add(toyMat);
        return toyMat;
    }
}
