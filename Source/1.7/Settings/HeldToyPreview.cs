using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The previews in the settings window's Display section, under the rows they follow
// (Design.md section 12):
// a baby in a crib, a child, a preteen and an old adult, from the youngest on the left,
// one for each held size row, each holding a husky toy with a lavender ribbon and drawn as
// the map draws a pawn, so the rows under "Show held toys" can be judged as they are
// changed. The three young ones need Biotech; without it the old adult is the only holder.
// A last tile, after the old adult, shows the same toy not being held, for the two rows
// under the previews ("The loose toy" below).
//
// The holders. Each is a pawn of its own that is never spawned, saved or given a faction,
// built the way CompStatue.InitFakePawn builds a statue's (1.7.5041 rev1065): a bare Human
// from ThingMaker with PawnComponentsUtility.CreateInitialComponents, a locked life stage,
// and a story and worn apparel set field by field. The apparel is added to WornApparel
// itself, so nothing is equipped: no Notify_Equipped, no holding hediff, no health check
// (one would down the baby, with all that follows for a pawn that is nowhere). The life
// stage is locked before the body type is set, as the statue does it: with no stage before
// it the humanlike life stage workers return early, and the adult's leaves a body type
// alone unless it is a child's or a baby's. The skin colour is set outright, since
// Pawn_StoryTracker.SkinColorBase would otherwise roll a melanin gene on first read.
// Building happens inside a pushed Rand state, so opening the window never moves the
// game's own.
//
// Drawing. PawnCacheRenderer.RenderPawn with portrait false is the call that bakes the
// atlas frame a zoomed-out pawn is drawn from (PawnRenderer.GetBlitMeshUpdatedFrame), so a
// tile shows the render tree as the map does, our held-toy node and its ribbon included.
// At zoom 1 the camera sees a square two cells a side with the pawn's root at its middle,
// world z up the tile; cameraOffset moves the view and positionOffset the pawn. Every tile
// is drawn at one scale, so the holders compare as they would side by side on a map, and
// shows CellsShown of it: room for an adult from hair to feet and for the largest toy the
// size rows allow, with the crib's art inside it too.
//
// The crib. A crib shows its sleeper's body (bed_showSleeperBody), and a baby in one that
// faces south lies upright facing south, moved down the bed from its middle by the head
// offset, the body type's bedOffset and the crib's bed_pawnDrawOffset
// (PawnRenderer.GetBodyPos and BodyAngle). So the tile is the crib's own south material,
// drawn under the baby at the tile's scale, and the baby rendered standing at that offset:
// a pawn that is not in a bed differs in nothing the tree draws. The material is that of
// a crib made for the purpose and never placed, so it has wood's colour and the sheet
// colour a bed gives its second colour (Building_Bed.DrawColorTwo), drawn under its UI
// shader as Widgets.ThingIcon draws a thing.
//
// Following the settings. PawnRenderNodeWorker_HeldToy.ScaleFor reads the holder's size
// setting on every draw, so a moved slider only needs the tile rendered again. "Show held
// toys" and the held ribbon's toggle are answers a tree keeps (CanDrawNow), so a change of
// either also has the tree ask again (ToyUtility.RecacheHolder). The ribbon's size is read
// on every draw as the toy's is (PawnRenderNodeWorker_ToyRibbon.ScaleFor). The tiles are
// rendered when one of those seven values has changed since the last render, never per
// frame.
//
// The loose toy. The last tile is a husky toy on its own, at the tiles' scale and at the
// "Size of toys not being held" setting, with the lavender ribbon while "Ribbons on toys
// not being held" is ticked. It is no thing and no render: ToyGraphics.DrawInCells draws
// the look's face and the ribbon straight onto the window on every repaint, with the
// materials a toy on the ground is drawn with, so it reads the two rows and the ribbon's
// size as they stand and has nothing to refresh. Its middle is where a standing holder's
// root is in its tile, which is where a toy lying in that holder's cell would be drawn,
// and it is upright, as a toy on the ground is but for its tilt. Nothing clips it: at the
// largest size the corners of its quad, which are empty, reach past the tile.
//
// A colony only, for the holders. With no game loaded there is no tick manager, and
// PawnRenderer.GetDrawParms reads one through the damage flasher's colour, as
// ThingMaker.MakeThing reads the game's id manager; the window shows a line of text in
// their place (PlushToysSettings.Window.cs), over the loose toy, which needs neither. The
// pawns are dropped and the textures destroyed when the window closes
// (PlushToysMod.WriteSettings), and built again for another game should one be loaded in
// between.
//
// Other mods patch pawn rendering freely, so a failure to build a holder, or one that
// escapes the render call, is caught, logged once and leaves the holders out until the
// window is next opened. An error inside the draw itself is caught and logged by
// PawnRenderer.RenderCache, and may leave a tile blank or partial. The loose toy stays.
public static class HeldToyPreview
{
    // A tile's side in the window, and the gap between two.
    public const float TileSize = 150f;
    private const float TileGap = 12f;

    // The side of the square of map a tile shows, in cells.
    private const float CellsShown = 1.4f;

    // How much finer than the window a tile is rendered, as vanilla's portraits are.
    private const float Supersample = 1.25f;

    // How far above a standing holder's root the middle of its tile is, in cells: an
    // adult's head reaches further above the root than the feet do below it.
    private const float StandingLift = 0.08f;

    private const int Seed = 0x504C54;

    private static readonly Color Skin = new Color(1f, 0.94f, 0.82f);
    private static readonly Color GreyHair = new Color(0.78f, 0.78f, 0.78f);
    private static readonly Color BrownHair = new Color(0.36f, 0.24f, 0.15f);
    private static readonly Color BlondHair = new Color(0.85f, 0.68f, 0.38f);

    private sealed class Tile
    {
        public Pawn pawn;
        public RenderTexture texture;
        public Vector3 cameraOffset;
        public Vector3 pawnOffset;

        // The crib under a baby, as a GUI material, its colour for a draw without one and
        // its quad in cells; no crib where cribTexture is null.
        public Texture cribTexture;
        public Material cribMat;
        public Color cribColor;
        public Vector2 cribSize;
    }

    private static List<Tile> tiles;
    private static Game builtFor;
    private static bool failed;
    private static bool rendered;
    private static (bool held, bool ribbon, float ribbonSize, float adult, float preteen, float child, float baby, bool plain) drawn;

    // True while pawns can be built and drawn at all: in a loaded game.
    public static bool InColony => Current.ProgramState == ProgramState.Playing && Current.Game != null;

    // Builds the holders if a game is loaded and has none yet, and says whether there are
    // tiles to draw: the holders, the loose toy or both. Call it before laying the tiles out.
    public static bool Prepare()
    {
        if (!InColony || builtFor != Current.Game)
            Release();
        if (InColony && !failed && tiles == null)
        {
            builtFor = Current.Game;
            Rand.PushState(Seed);
            try
            {
                tiles = Build();
            }
            catch (Exception ex)
            {
                Fail("built", ex);
            }
            finally
            {
                Rand.PopState();
            }
        }
        return (tiles != null && tiles.Count > 0) || LooseLook().IsValid;
    }

    // Draws the tiles in a row, centred in the rect, each straight onto the window with no
    // frame or fill of its own: the holders, then the loose toy. Prepare must have said yes.
    public static void Draw(Rect row)
    {
        if (Event.current.type != EventType.Repaint)
            return;
        if (tiles != null)
        {
            try
            {
                Refresh();
            }
            catch (Exception ex)
            {
                Fail("drawn", ex);
            }
        }
        int holders = tiles?.Count ?? 0;
        ToyLook loose = LooseLook();
        int count = holders + (loose.IsValid ? 1 : 0);
        if (count == 0)
            return;
        float width = count * TileSize + (count - 1) * TileGap;
        float x = Mathf.Round(row.x + (row.width - width) / 2f);
        float pixelsPerCell = TileSize / CellsShown;
        if (loose.IsValid)
        {
            PlushToysSettings settings = PlushToysMod.Settings;
            var middle = new Vector2(x + holders * (TileSize + TileGap) + TileSize / 2f,
                row.y + TileSize / 2f + StandingLift * pixelsPerCell);
            ToyGraphics.DrawInCells(middle, loose, pixelsPerCell * settings.GroundToyScale,
                settings.ribbonOnLooseToys ? ToyRibbon.Lavender : (Color?)null);
        }
        for (int i = 0; i < holders; i++)
        {
            Tile tile = tiles[i];
            var rect = new Rect(x + i * (TileSize + TileGap), row.y, TileSize, TileSize);
            // The crib's quad is wider than a tile, so the tile clips it.
            GUI.BeginGroup(rect);
            if (tile.cribTexture != null)
            {
                Vector2 size = tile.cribSize * pixelsPerCell;
                var crib = new Rect((TileSize - size.x) / 2f,
                    TileSize / 2f + tile.cameraOffset.z * pixelsPerCell - size.y / 2f, size.x, size.y);
                Color old = GUI.color;
                GUI.color = tile.cribColor;
                GenUI.DrawTextureWithMaterial(crib, tile.cribTexture, tile.cribMat);
                GUI.color = old;
            }
            if (tile.texture != null)
                GUI.DrawTexture(new Rect(0f, 0f, TileSize, TileSize), tile.texture);
            GUI.EndGroup();
        }
    }

    // Drops the holders and destroys their textures. The next Prepare builds them again.
    public static void Release()
    {
        if (tiles != null)
        {
            foreach (Tile tile in tiles)
            {
                if (tile.texture != null)
                    UnityEngine.Object.Destroy(tile.texture);
            }
        }
        tiles = null;
        builtFor = null;
        failed = false;
        rendered = false;
    }

    private static void Fail(string what, Exception ex)
    {
        Release();
        builtFor = Current.Game;
        failed = true;
        Log.Warning($"[Plush Toys] The held toy previews could not be {what} and are left out of the settings window: {ex}");
    }

    // Renders every tile whose picture is out of date: all of them after a change to a
    // setting a held toy is drawn by, and any whose texture is new or lost its contents.
    private static void Refresh()
    {
        PlushToysSettings settings = PlushToysMod.Settings;
        var now = (settings.showHeldToys, settings.ribbonOnHeldToys, settings.ribbonSize.Value, settings.heldToySizeAdult.Value,
            settings.heldToySizePreteen.Value, settings.heldToySizeChild.Value, settings.heldToySizeBaby.Value, settings.plainShaders);
        bool stale = !rendered || now != drawn;
        // The one row that gives a held toy another graphic, which a node takes only when
        // its tree is dirtied (ToyGraphics.PlainShaders).
        bool newFaces = rendered && now.plainShaders != drawn.plain;
        int pixels = Mathf.CeilToInt(TileSize * Prefs.UIScale * Supersample);
        foreach (Tile tile in tiles)
        {
            bool fresh = false;
            if (tile.texture == null || tile.texture.width != pixels)
            {
                if (tile.texture != null)
                    UnityEngine.Object.Destroy(tile.texture);
                tile.texture = new RenderTexture(pixels, pixels, 24)
                {
                    name = "PLT_HeldToyPreview",
                    useMipMap = false,
                    filterMode = FilterMode.Bilinear,
                };
                fresh = true;
            }
            if (!tile.texture.IsCreated())
            {
                tile.texture.Create();
                fresh = true;
            }
            if (!stale && !fresh)
                continue;
            if (newFaces)
                tile.pawn.Drawer?.renderer?.SetAllGraphicsDirty();
            if (stale)
                ToyUtility.RecacheHolder(tile.pawn);
            Find.PawnCacheRenderer.RenderPawn(tile.pawn, tile.texture, tile.cameraOffset, 2f / CellsShown, 0f,
                Rot4.South, renderHead: true, renderHeadgear: true, renderClothes: true, portrait: false,
                positionOffset: tile.pawnOffset);
        }
        drawn = now;
        rendered = true;
    }

    // The tiles from left to right, youngest first: the baby, the child and the preteen
    // only with Biotech, then the old adult.
    private static List<Tile> Build()
    {
        var built = new List<Tile>();
        var standing = new Vector3(0f, 0f, StandingLift);
        ThingDef synthread = DefDatabase<ThingDef>.GetNamedSilentFail("Synthread");

        if (ModsConfig.BiotechActive)
        {
            Pawn baby = MakeHolder(DevelopmentalStage.Baby, false, 0.5f, Gender.Male, BodyTypeDefOf.Baby,
                "Male_AverageNormal", null, BrownHair);
            if (baby != null)
            {
                Wear(baby, MakeToy());
                var tile = new Tile { pawn = baby };
                PutInCrib(tile);
                built.Add(tile);
            }

            Pawn child = MakeHolder(DevelopmentalStage.Child, false, 6f, Gender.Female, BodyTypeDefOf.Child,
                "Female_AverageNormal", "Pigtails", BrownHair);
            if (child != null)
            {
                Wear(child, MakeApparel("Apparel_KidRomper", synthread));
                Wear(child, MakeToy());
                built.Add(new Tile { pawn = child, cameraOffset = standing });
            }

            Pawn preteen = MakeHolder(DevelopmentalStage.Child, true, 11f, Gender.Male, BodyTypeDefOf.Child,
                "Male_AverageNormal", "Mop", BlondHair);
            if (preteen != null)
            {
                Wear(preteen, MakeApparel("Apparel_KidRomper", synthread));
                Wear(preteen, MakeToy());
                built.Add(new Tile { pawn = preteen, cameraOffset = standing });
            }
        }

        Pawn elder = MakeHolder(DevelopmentalStage.Adult, false, 72f, Gender.Male, BodyTypeDefOf.Thin,
            "Male_AverageNormal", "Elder", GreyHair);
        if (elder != null)
        {
            Wear(elder, MakeApparel("Apparel_Pants", synthread));
            Wear(elder, MakeApparel("Apparel_CollarShirt", synthread));
            Wear(elder, MakeToy());
            built.Add(new Tile { pawn = elder, cameraOffset = standing });
        }
        return built;
    }

    // A human of a life stage with the given looks, or null where the race has no such
    // stage. older asks for the child stage after the first, a preteen's
    // (ToyUtility.IsOlderChild). Bald where the hair is not named or not loaded.
    private static Pawn MakeHolder(DevelopmentalStage stage, bool older, float ageYears, Gender gender,
        BodyTypeDef bodyType, string headType, string hair, Color hairColor)
    {
        int index = StageIndex(stage, older);
        if (index < 0 || bodyType == null)
            return null;
        var pawn = (Pawn)ThingMaker.MakeThing(ThingDefOf.Human);
        PawnComponentsUtility.CreateInitialComponents(pawn);
        pawn.gender = gender;
        pawn.kindDef = PawnKindDefOf.Colonist;
        if (ModsConfig.BiotechActive)
            pawn.genes.SetXenotype(XenotypeDefOf.Baseliner);
        pawn.ageTracker.LockCurrentLifeStageIndex(index);
        pawn.ageTracker.AgeBiologicalTicks = (long)(ageYears * GenDate.TicksPerYear);
        pawn.story.bodyType = bodyType;
        pawn.story.headType = HeadType(headType, gender);
        pawn.story.SkinColorBase = Skin;
        HairDef hairDef = hair == null ? null : DefDatabase<HairDef>.GetNamedSilentFail(hair);
        pawn.story.hairDef = hairDef ?? HairDefOf.Bald;
        pawn.story.HairColor = hairColor;
        pawn.style.beardDef = BeardDefOf.NoBeard;
        return pawn;
    }

    // The human life stage a holder is locked to: the youngest baby or child stage, the
    // child stage after that one for an older child, or the oldest stage of all for an
    // adult (a teenager counts as one). -1 where there is none.
    private static int StageIndex(DevelopmentalStage stage, bool older)
    {
        List<LifeStageAge> ages = ThingDefOf.Human.race.lifeStageAges;
        if (stage == DevelopmentalStage.Adult)
            return ages.Count - 1;
        for (int i = 0; i < ages.Count; i++)
        {
            if (ages[i].def.developmentalStage != stage)
                continue;
            if (!older)
                return i;
            return i + 1 < ages.Count && ages[i + 1].def.developmentalStage == stage ? i + 1 : -1;
        }
        return -1;
    }

    private static HeadTypeDef HeadType(string defName, Gender gender)
    {
        HeadTypeDef named = DefDatabase<HeadTypeDef>.GetNamedSilentFail(defName);
        if (named != null)
            return named;
        foreach (HeadTypeDef head in DefDatabase<HeadTypeDef>.AllDefsListForReading)
        {
            if (head.randomChosen && (head.gender == Gender.None || head.gender == gender))
                return head;
        }
        return DefDatabase<HeadTypeDef>.AllDefsListForReading[0];
    }

    // A piece of clothing in the given stuff where the def takes it, in the def's default
    // stuff where it does not, or null where the def is not loaded.
    private static Apparel MakeApparel(string defName, ThingDef stuff)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def == null || !def.IsApparel)
            return null;
        if (!def.MadeFromStuff)
            return (Apparel)ThingMaker.MakeThing(def);
        if (stuff?.stuffProps == null || !stuff.stuffProps.CanMake(def))
            stuff = GenStuff.DefaultStuffFor(def);
        return (Apparel)ThingMaker.MakeThing(def, stuff);
    }

    // The look of the loose toy: the husky the holders have, or, where huskies are not
    // loaded, whatever the first holder's toy rolled. Not valid where there is neither,
    // and the tile is then left out. Looked up at every call: a play-data reload replaces
    // the defs.
    private static ToyLook LooseLook()
    {
        PawnKindDef husky = DefDatabase<PawnKindDef>.GetNamedSilentFail("Husky");
        if (husky != null)
            return new ToyLook(husky);
        return tiles != null && tiles.Count > 0 && tiles[0].pawn.HeldToy() is PlushToy toy ? toy.Look : default;
    }

    // A husky toy with a lavender ribbon. Where huskies are not loaded it keeps the animal
    // it rolled.
    private static PlushToy MakeToy()
    {
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        PawnKindDef husky = DefDatabase<PawnKindDef>.GetNamedSilentFail("Husky");
        if (husky != null)
            toy.SetLook(new ToyLook(husky));
        toy.SetColor(ToyRibbon.Lavender, reportFailure: false);
        return toy;
    }

    private static void Wear(Pawn pawn, Apparel apparel)
    {
        if (apparel != null)
            pawn.apparel.WornApparel.Add(apparel);
    }

    // Lays the tile's baby in a wooden crib that faces south, the crib's cell at the middle
    // of the tile. Without the crib's def the baby is drawn alone, as a standing holder is.
    private static void PutInCrib(Tile tile)
    {
        ThingDef crib = DefDatabase<ThingDef>.GetNamedSilentFail("Crib");
        if (crib?.graphicData == null || crib.building == null)
        {
            tile.cameraOffset = new Vector3(0f, 0f, StandingLift);
            return;
        }
        Pawn baby = tile.pawn;
        float down = baby.Drawer.renderer.BaseHeadOffsetAt(Rot4.South).z + baby.story.bodyType.bedOffset
            + crib.building.bed_pawnDrawOffset;
        tile.pawnOffset = new Vector3(0f, 0f, -down);

        ThingDef wood = ThingDefOf.WoodLog;
        if (crib.MadeFromStuff && (wood.stuffProps == null || !wood.stuffProps.CanMake(crib)))
            wood = GenStuff.DefaultStuffFor(crib);
        Thing bed = ThingMaker.MakeThing(crib, crib.MadeFromStuff ? wood : null);
        Material mat = bed.Graphic.ExtractInnerGraphicFor(bed).MatAt(Rot4.South);
        tile.cribTexture = mat.mainTexture;
        tile.cribSize = crib.graphicData.drawSize;
        tile.cribColor = mat.color;
        if (ShaderDatabase.TryGetUIShader(mat.shader, out Shader uiShader)
            && MaterialPool.TryGetRequestForMat(mat, out MaterialRequest request))
        {
            request.shader = uiShader;
            tile.cribMat = MaterialPool.MatFrom(request);
            tile.cribColor = Color.white;
        }
    }
}
