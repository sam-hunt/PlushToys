using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The plush toy thing: worn apparel on the PLT_HeldToy layer (Defs/ThingDefs/PlushToy.xml)
// that looks like one animal, chosen per toy.
//
// Look. PostMake rolls it, and PostMake runs for every ThingMaker.MakeThing (crafting, trader
// stock, quest rewards, debug spawn) but not when a save loads. A toy finished at a bench
// then takes the look and the ribbon colour of the unfinished toy it was made from, which
// rolled them when the crafter started and is where the player could still change them
// (UnfinishedPlushToy, GenRecipe_PostProcessProduct_Patch). The kind is saved as a def
// reference, so it survives mod-list changes; if its mod is gone the toy rolls again once on
// load. stackLimit is 1 and CanStackWith is false, so two toys never merge and a toy is never
// split.
//
// Graphic. Thing.Graphic is overridden with the animal's art (ToyGraphics), wrapped the way the
// def's own graphic is so a toy on the ground lies at a slight random angle; the def graphic is
// the fallback when the look cannot be resolved. UIIconOverride is deliberately left alone:
// Widgets.GetIconFor falls through to Graphic and applies the UI shader with masks, so the gear
// tab, trade, info card and float menus all show the right animal. DrawColor follows the art's
// tint for the icon paths that have no UI shader, so the toy's own colour never reaches the
// animal's art; with no art it is the def picture's own colour, rotten on a tainted toy as
// Apparel.DrawColor would make it, so the ribbon's colour does not tint that picture whole
// (Thing.DefaultGraphic colours the def's graphic by DrawColor). HandGraphic is the same art unwrapped, for the in-hand render node;
// StatueGraphic is that art in plain white, for the node when the holder is a statue
// (ToySnapshot carries the look into a statue's rebuilt copy of the toy).
//
// Ribbon. The toy's own colour, the one vanilla dyes (CompColorable), is its ribbon's
// (ToyRibbon). PostMake rolls it, and RibbonColor reads it as Apparel.DrawColor gives it, so
// a tainted toy's ribbon is rotten like the toy. The ground graphic carries the ribbon and
// is built with the colour, so Notify_ColorChanged, which every change of the comp's colour
// ends in, drops it; for a held toy the same call dirties the holder's render tree
// (Apparel.Notify_ColorChanged), which is what gives the ribbon node its new graphic.
//
// Tainted. A toy its holder died holding (WornByCorpse) is drawn rotten wherever it is drawn,
// as vanilla draws tainted apparel: in a hand, on the ground and as an icon, until a
// resurrection clears the flag. Vanilla gets there through Apparel.DrawColor; the toy's art
// does not take a colour that way, so ResolveGraphic picks the Tainted face instead and
// DrawColor follows it (ToyGraphics has the detail). Nothing tells a toy that the flag
// changed, so ResolveGraphic compares it on every call; the holder's render tree is dirtied
// by the death or the resurrection itself. The "Use plain shaders" setting is compared
// there too (ToyGraphics.PlainShaders), so a toy takes its plain face, and its ribbon
// Cutout, with the click that sets it.
//
// Full hands. The in-hand node is not drawn while vanilla draws the holder's weapon or
// Combat Extended or the Vanilla Expanded Framework draws the holder's shield
// (PawnRenderNodeWorker_HeldToy, ToyUtility.HandsFull), and nothing tells a render tree that
// a weapon came out or went away or that the holder was drafted. DrawWornExtras is the watch:
// PawnRenderUtility.DrawEquipmentAndApparelExtras calls it for every worn apparel right after
// it has drawn the weapon or not, each frame, on the main thread, for a zoomed-out holder too
// (1.7.5028 rev893). When the answer differs from the last one seen, the holder's tree is
// asked again (ToyUtility.RecacheHolder), so the toy follows the weapon a frame behind. The
// node decides from the pawn itself, not from handsFull, which only remembers what the watch
// last saw and is not saved.
//
// Carried holder. With "Show toys held by carried people" off the in-hand node is not drawn
// while another pawn carries the holder (ToyUtility.HiddenAsCarried), and nothing tells a
// render tree that its pawn was picked up or put down. hiddenAsCarried is what the node's
// worker last answered for, written by the worker each time the tree asks, and there are two
// watches for it going stale (1.7.5041 rev1065):
//   - the node's RecacheRequested (PawnRenderNode_HeldToy), which the tree reads on every draw
//     of its own. It covers a holder drawn through its tree, which a living carried pawn
//     always is, so the toy goes and comes back in the frame of the pickup and the put-down;
//   - DrawWornExtras, for a holder drawn from an atlas frame, whose tree is not asked at all:
//     a zoomed-out corpse being hauled, or a pawn put down in front of a zoomed-out camera.
//     Vanilla calls it on that path too, the frame is marked dirty, and the bake asks the
//     tree, which brings hiddenAsCarried up to date.
// Vanilla does not call DrawWornExtras for a pawn that is not spawned or is dead and drawn
// through its tree (PawnRenderNodeWorker_Carried.CanDrawNow), so it cannot be the only watch.
// Not saved: a loaded holder's tree is built new and asks.
//
// Cost. While worn the toy keeps the PLT_HoldingToy hediff on its holder (the Manipulation
// factor; Defs/HediffDefs/HoldingToy.xml).
//
// Nickname. PostMake gives the toy one from its animal's namer (ToyNames), where the kind has
// a namer, and the player can change or clear it in the rename window. A nickname the player
// has not touched follows the animal: SetLook rolls it again when the new look calls for a
// different kind of name, so a toy changed from a husky to a lifter is not left with a dog's
// name, while a change between two animals of one namer keeps it. Once the player has typed
// or cleared it, it is theirs and no change of animal touches it. A relic has none: the
// precept names it (Precept_Relic_GenerateRelic_Patch).
//
// Label. "deer plush toy", or "Name, plush toy" with a nickname: the form vanilla gives a
// persona weapon (CompGeneratedNames.TransformLabel, 1.7.5041 rev1065), without the animal. The
// animal's label is the one part of the name with no bound on its length (any mod's animal),
// and the inspect pane's title holds about 33 characters before it is cut short, quality first
// (InspectPaneUtility.AdjustedLabelFor). LabelNoCount rebuilds vanilla's label around that name
// (GenLabel.LabelExtras adds quality and hit points) and then runs the comps' TransformLabel
// as ThingWithComps does, which is where CompStyleable turns a relic's label into the
// precept's name. LabelNoParenthesis is the same name without the extras: vanilla titles the
// item tooltip with it (ThingWithComps.GetTooltip) and adds the extras itself.
//
// Inspect string. Its first line names the animal ("Animal: Husky"), as the line under a
// pet's name does: a named toy's label no longer says, and a relic's never did.
//
// Info card. The same animal is a row of the toy's card, under its hit points, with a link
// to the animal's own card: the one place that names the animal of a toy in a hand, which
// cannot be selected for its inspect string (the Gear tab's info button opens the card of
// the toy itself, as a trade or caravan row's does). The row and its link follow the one a
// Gauranlen tree has for its dryad (CompTreeConnection.SpecialDisplayStats): the link is to
// the kind's race, since a kind has no card (a fish's is to the fish itself), and a race
// still hidden from the player gets the greyed "not yet discovered" link vanilla gives any
// hidden def. A card builds its rows
// once, when it opens, and keeps them until StatsReportUtility is told to drop them
// (cachedDrawEntries, cleared by Notify_QuickSearchChanged; 1.7.5041 rev1065), so SetLook
// tells it: a card open on the toy then shows the new animal on its next draw, with the
// row still selected.
public partial class PlushToy : Apparel
{
    // Where the Animal row stands among the card's first rows: under the description and
    // quality (99999) and the hit points (99998), which vanilla gives every such thing.
    private const int AnimalRowPriority = 99997;

    private ToyLook look;
    private string nickname;
    private bool nicknameTyped;

    private int graphicVersion = -1;
    private bool graphicTainted;
    private bool graphicPlain;
    private Graphic_ToyFace face;
    private Graphic groundGraphic;
    private string cachedName;
    private bool handsFull;

    // Set by Pawn_ApparelTracker_Notify_LostBodyPart_Patch around its drop of the toy: the
    // hediff is then left for the health tracker to remove (Notify_Unequipped).
    internal bool leaveHediffToExpire;

    // Written by PawnRenderNodeWorker_HeldToy.CanDrawNow, in the parallel pre-draw of the
    // holder's own tree ("Carried holder" above).
    internal bool hiddenAsCarried;

    public bool CarriedAnswerStale(Pawn holder) => ToyUtility.HiddenAsCarried(holder) != hiddenAsCarried;

    public ToyLook Look => look;

    // The animal kind the toy is modeled on, or null for a toy of a fish (ToyLook.item) and
    // for a blank toy (no eligible animal).
    public PawnKindDef Kind => look.kind;

    public bool IsRelic => StyleSourcePrecept is Precept_Relic;

    // The toy's nickname, or null.
    public string Nickname => nickname;

    // True once the player has typed or cleared the nickname; false while it is as the toy's
    // namer left it.
    public bool NicknameTyped => nicknameTyped;

    // The unnamed label, "deer plush toy".
    public string PlainLabel => PlainLabelFor(look, def);

    // The unnamed label of a toy of that look, or the toy def's own for no look.
    public static string PlainLabelFor(ToyLook look, ThingDef toyDef) =>
        look.IsValid ? (string)"PLT_ToyLabel".Translate(ToyUtility.LabelOf(look)) : toyDef.label;

    public void SetNickname(string name, bool typed)
    {
        name = name?.Trim();
        nickname = name.NullOrEmpty() ? null : name;
        nicknameTyped = typed;
        cachedName = null;
    }

    public void SetLook(ToyLook newLook)
    {
        ToyLook oldLook = look;
        look = ToyPool.Sanitized(newLook);
        if (!nicknameTyped && ToyNames.NamedDifferently(oldLook, look))
            nickname = ToyNames.Generate(look);
        graphicVersion = -1;
        cachedName = null;
        // Has an open info card build its rows again ("Info card" above).
        StatsReportUtility.Notify_QuickSearchChanged();
        // Refreshes the map mesh and selection state the way a recolour does.
        Notify_ColorChanged();
        Wearer?.Drawer?.renderer?.SetAllGraphicsDirty();
    }

    public override Graphic Graphic
    {
        get
        {
            ResolveGraphic();
            return groundGraphic ?? base.Graphic;
        }
    }

    // The toy's art for the in-hand node: one material for every facing.
    public Graphic HandGraphic
    {
        get
        {
            ResolveGraphic();
            return face ?? base.Graphic;
        }
    }

    // True when the toy is drawn with its animal's art. False for a blank toy and for one
    // whose animal's art could not be built (ToyGraphics.FaceFor): both are drawn with the
    // def's own picture, bow included.
    public bool HasArt
    {
        get
        {
            ResolveGraphic();
            return face != null;
        }
    }

    // The toy's art for the in-hand node on a statue.
    public Graphic StatueGraphic => ToyGraphics.FaceFor(look, ToyFaceKind.Statue) ?? HandGraphic;

    // The scale an icon of the toy takes to show its body at the size its fit gives it
    // (Graphic_ToyFace.IconScale); 1 for a blank toy, which shows the def's own icon.
    public float IconScale
    {
        get
        {
            ResolveGraphic();
            return face?.IconScale ?? 1f;
        }
    }

    // The quad the toy is drawn on in the world, the "Size of toys not being held" setting
    // included: vanilla culls a thing off screen by it (GenAdj.OccupiedDrawRect, 1.7.5041
    // rev1065) and takes an icon's proportions from it.
    public override Vector2 DrawSize
    {
        get
        {
            ResolveGraphic();
            return groundGraphic?.drawSize ?? base.DrawSize;
        }
    }

    public override Color DrawColor
    {
        get
        {
            ResolveGraphic();
            if (face != null)
                return face.color;
            Color own = def.graphicData?.color ?? Color.white;
            return WornByCorpse ? PawnRenderUtility.GetRottenColor(own) : own;
        }
        set => base.DrawColor = value;
    }

    // The colour of the toy's ribbon: the toy's own apparel colour as vanilla would draw it
    // (the rotten mix on a tainted toy).
    public Color RibbonColor => base.DrawColor;

    // "deer plush toy", or "Name, plush toy".
    public string ToyName
    {
        get
        {
            if (cachedName == null)
            {
                cachedName = nickname == null
                    ? PlainLabel
                    : (string)"PLT_ToyLabelNamed".Translate(nickname, def.label);
            }
            return cachedName;
        }
    }

    public override string LabelNoCount => TransformedByComps(ToyName + GenLabel.LabelExtras(this, true, true));

    public override string LabelNoParenthesis => ToyName;

    public override string GetCustomLabelNoCount(bool includeHp = true) =>
        TransformedByComps(ToyName + GenLabel.LabelExtras(this, includeHp, true));

    public override string GetInspectString()
    {
        string rest = base.GetInspectString();
        if (!look.IsValid)
            return rest;
        string animal = "PLT_ToyAnimal".Translate() + ": " + ToyUtility.LabelOf(look).CapitalizeFirst();
        return rest.NullOrEmpty() ? animal : animal + "\n" + rest;
    }

    public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
    {
        foreach (StatDrawEntry entry in base.SpecialDisplayStats())
            yield return entry;
        if (!look.IsValid)
            yield break;
        ThingDef animal = ToyUtility.InfoCardDefOf(look);
        yield return new StatDrawEntry(StatCategoryDefOf.BasicsImportant, "PLT_ToyAnimal".Translate(),
            ToyUtility.LabelOf(look).CapitalizeFirst(), "PLT_ToyAnimalDesc".Translate(), AnimalRowPriority,
            hyperlinks: animal == null ? null : new[] { new Dialog_InfoCard.Hyperlink(animal) });
    }

    public override void PostMake()
    {
        base.PostMake();
        look = ToyPool.RandomLook();
        nickname = ToyNames.Generate(look);
        this.SetColor(ToyRibbon.RandomColor(), reportFailure: false);
    }

    public override void Notify_ColorChanged()
    {
        graphicVersion = -1;
        base.Notify_ColorChanged();
    }

    public override bool CanStackWith(Thing other) => false;

    public override void DrawWornExtras()
    {
        base.DrawWornExtras();
        Pawn holder = Wearer;
        if (holder == null)
            return;
        bool full = ToyUtility.HandsFull(holder);
        if (full == handsFull && !CarriedAnswerStale(holder))
            return;
        handsFull = full;
        ToyUtility.RecacheHolder(holder);
    }

    // The wear hooks (virtual on Thing; Pawn_ApparelTracker calls them for every add and every
    // removal, destruction included, and never when a save loads: the hediff is saved with the
    // pawn). pawn.health is null while a pawn is being destroyed.
    //
    // Not vanilla's CompCauseHediff_Apparel: that comp adds nothing while the hediff is still
    // there and leaves removal to a later health tick, so a swap made in one call
    // (JobDriver_UseOutfitStand's) would end with a toy in hand and no hediff.
    //
    // One removal is left to the later tick all the same: a toy dropped because its holder
    // lost the last hand part (leaveHediffToExpire). That drop runs inside the adding of the
    // injury, before the health tracker has checked what the injury did to the pawn
    // (HediffSet.AddDirect, then Pawn_HealthTracker.CheckForStateChange with the damage;
    // 1.7.5041 rev1065), and removing a hediff runs the same check with no damage and the
    // removed hediff as the cause. A holder the injury downs would go down "from holding a
    // plush toy": no credit to the attacker, and no death-on-downed roll for a raider.
    // Hediff_HoldingToy.ShouldRemove has the tracker remove it on its next pass.
    public override void Notify_Equipped(Pawn pawn)
    {
        base.Notify_Equipped(pawn);
        if (pawn.health != null && !pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy))
            pawn.health.AddHediff(PLT_DefOf.PLT_HoldingToy);
    }

    public override void Notify_Unequipped(Pawn pawn)
    {
        base.Notify_Unequipped(pawn);
        if (leaveHediffToExpire)
            return;
        Hediff holding = pawn.health?.hediffSet?.GetFirstHediffOfDef(PLT_DefOf.PLT_HoldingToy);
        if (holding != null)
            pawn.health.RemoveHediff(holding);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        ToyLook.Expose(ref look);
        Scribe_Values.Look(ref nickname, "toyName");
        Scribe_Values.Look(ref nicknameTyped, "toyNameTyped", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            if (!look.IsValid)
            {
                look = ToyPool.RandomLook();
                Log.Message($"[Plush Toys] {ThingID} lost its animal (its mod was removed?) and was given a new one: {look.Source?.defName ?? "none"}.");
            }
            else
            {
                look = ToyPool.Sanitized(look);
            }
        }
    }

    private void ResolveGraphic()
    {
        if (graphicVersion == ToyGraphics.Version && graphicTainted == WornByCorpse && graphicPlain == ToyGraphics.PlainShaders)
            return;
        graphicVersion = ToyGraphics.Version;
        graphicTainted = WornByCorpse;
        graphicPlain = ToyGraphics.PlainShaders;
        face = ToyGraphics.FaceFor(look, graphicTainted ? ToyFaceKind.Tainted : ToyFaceKind.Plain);
        groundGraphic = face == null
            ? null
            : new Graphic_ToyOnGround(face, ToyRibbon.GroundGraphicFor(RibbonColor),
                def.graphicData?.onGroundRandomRotateAngle ?? 0f, PlushToysMod.Settings.GroundToyScale);
    }

    private string TransformedByComps(string label)
    {
        List<ThingComp> comps = AllComps;
        for (int i = 0; i < comps.Count; i++)
            label = comps[i].TransformLabel(label);
        return label;
    }
}
