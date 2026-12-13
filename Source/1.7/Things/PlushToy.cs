using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The plush toy thing: worn apparel on the PLT_HeldToy layer (Defs/ThingDefs/PlushToy.xml)
// that looks like one animal, chosen per toy.
//
// Look. PostMake rolls it, and PostMake runs for every ThingMaker.MakeThing (crafting, trader
// stock, quest rewards, debug spawn) but not when a save loads. The kind is saved as a def
// reference, so it survives mod-list changes; if its mod is gone the toy rolls again once on
// load. stackLimit is 1 and CanStackWith is false, so two toys never merge and a toy is never
// split.
//
// Graphic. Thing.Graphic is overridden with the animal's art (ToyGraphics), wrapped the way the
// def's own graphic is so a toy on the ground lies at a slight random angle; the def graphic is
// the fallback when the look cannot be resolved. UIIconOverride is deliberately left alone:
// Widgets.GetIconFor falls through to Graphic and applies the UI shader with masks, so the gear
// tab, trade, inspector and float menus all show the right animal. DrawColor follows the art's
// tint for the icon paths that have no UI shader, which also means dyeing a toy changes nothing
// visible. HandGraphic is the same art unwrapped, for the in-hand render node; StatueGraphic is
// that art as a plain white cutout, for the node when the holder is a statue (ToySnapshot
// carries the look into a statue's rebuilt copy of the toy).
//
// Cost. While worn the toy keeps the PLT_HoldingToy hediff on its holder (the Manipulation
// factor; Defs/HediffDefs/HoldingToy.xml).
//
// Memorial. A toy made into a memorial of a dead bonded animal (Core/ToyMemorial.cs does the
// search and the change of look) remembers three things: that it is one, the animal's name as
// it was then (shown in the inspect pane even after a rename), and the colonists who were bonded
// to the animal then, its mourners, who get PLT_HoldingMemorialToy while holding it. It holds
// no reference to the animal itself, so nothing depends on how long the game keeps a dead
// world pawn. Mourners are saved with saveDestroyedThings, because a dead colonist is a
// destroyed thing that stays deep-saved in WorldPawns for good (WorldPawnGC keeps every pawn
// that was ever a colonist), and Scribe_References would otherwise write it as null and lose it
// for a later resurrection. A discarded pawn cannot be referenced at all (saving one with
// saveDestroyedThings logs a warning), so discarded and null entries are dropped before every
// save and after every load. A rename keeps the memorial; choosing another animal in the
// picker (ChooseLook) ends it.
//
// Label. "deer plush toy", or "Name (deer plush toy)" once renamed. LabelNoCount rebuilds
// vanilla's label around that name (GenLabel.LabelExtras adds quality and hit points) and then
// runs the comps' TransformLabel as ThingWithComps does, which is where CompStyleable turns a
// relic's label into the precept's name.
public partial class PlushToy : Apparel
{
    private ToyLook look;
    private string customName;
    private bool memorial;
    private string memorialName;
    private List<Pawn> mourners;

    private int graphicVersion = -1;
    private Graphic_ToyFace face;
    private Graphic groundGraphic;
    private string cachedName;

    public ToyLook Look => look;

    // The animal the toy is modeled on, or null for a blank toy (no eligible animal).
    public PawnKindDef Kind => look.kind;

    public bool IsRelic => StyleSourcePrecept is Precept_Relic;

    // The player-given name, or null.
    public string CustomName
    {
        get => customName;
        set
        {
            customName = value.NullOrEmpty() ? null : value;
            cachedName = null;
        }
    }

    public bool IsMemorial => memorial;

    // The remembered animal's name as it was when the memorial was made.
    public string MemorialName => memorialName;

    public bool IsMournedBy(Pawn pawn) => memorial && mourners != null && mourners.Contains(pawn);

    public void SetMemorial(string animalName, IEnumerable<Pawn> mournersNow)
    {
        memorial = true;
        memorialName = animalName;
        mourners = new List<Pawn>(mournersNow);
    }

    public void ClearMemorial()
    {
        memorial = false;
        memorialName = null;
        mourners = null;
    }

    // A look picked by the player in the animal picker: the toy stops being a memorial, and
    // keeps its custom name.
    public void ChooseLook(ToyLook newLook)
    {
        ClearMemorial();
        SetLook(newLook);
    }

    public void SetLook(ToyLook newLook)
    {
        look = ToyPool.Sanitized(newLook);
        graphicVersion = -1;
        cachedName = null;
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

    // The toy's art for the in-hand node on a statue. Looked up on demand (ToyGraphics caches
    // it per look), so only toys that end up on a statue ever build the extra material.
    public Graphic StatueGraphic => ToyGraphics.StatueFaceFor(look) ?? HandGraphic;

    public override Vector2 DrawSize
    {
        get
        {
            ResolveGraphic();
            return face?.drawSize ?? base.DrawSize;
        }
    }

    public override Color DrawColor
    {
        get
        {
            ResolveGraphic();
            return face?.color ?? base.DrawColor;
        }
        set => base.DrawColor = value;
    }

    // "deer plush toy", or "Name (deer plush toy)".
    public string ToyName
    {
        get
        {
            if (cachedName == null)
            {
                string plain = look.IsValid
                    ? (string)"PLT_ToyLabel".Translate(look.kind.label)
                    : def.label;
                cachedName = customName == null
                    ? plain
                    : (string)"PLT_ToyLabelNamed".Translate(customName, plain);
            }
            return cachedName;
        }
    }

    public override string LabelNoCount => TransformedByComps(ToyName + GenLabel.LabelExtras(this, true, true));

    public override string LabelNoParenthesis => ToyName;

    public override string GetCustomLabelNoCount(bool includeHp = true) =>
        TransformedByComps(ToyName + GenLabel.LabelExtras(this, includeHp, true));

    public override void PostMake()
    {
        base.PostMake();
        look = ToyPool.RandomLook();
    }

    public override bool CanStackWith(Thing other) => false;

    // Apparel.GetInspectString appends its lines with a single newline, only when there is
    // text before; the memorial line follows the same rule.
    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        if (memorial && !memorialName.NullOrEmpty())
        {
            if (text.Length > 0)
                text += "\n";
            text += "PLT_MemorialInspect".Translate(memorialName);
        }
        return text;
    }

    // The wear hooks (virtual on Thing; Pawn_ApparelTracker calls them for every add and every
    // removal, destruction included, and never when a save loads: the hediff is saved with the
    // pawn). pawn.health is null while a pawn is being destroyed.
    public override void Notify_Equipped(Pawn pawn)
    {
        base.Notify_Equipped(pawn);
        if (pawn.health != null && !pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy))
            pawn.health.AddHediff(PLT_DefOf.PLT_HoldingToy);
    }

    public override void Notify_Unequipped(Pawn pawn)
    {
        base.Notify_Unequipped(pawn);
        Hediff holding = pawn.health?.hediffSet?.GetFirstHediffOfDef(PLT_DefOf.PLT_HoldingToy);
        if (holding != null)
            pawn.health.RemoveHediff(holding);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref look.kind, "toyKind");
        Scribe_Values.Look(ref look.lifeStageIndex, "toyLifeStage", 0);
        Scribe_Values.Look(ref look.female, "toyFemale", false);
        Scribe_Values.Look(ref look.altIndex, "toyAlt", -1);
        Scribe_Values.Look(ref customName, "toyName");
        if (Scribe.mode == LoadSaveMode.Saving)
            mourners?.RemoveAll(p => p == null || p.Discarded);
        Scribe_Values.Look(ref memorial, "toyMemorial", false);
        Scribe_Values.Look(ref memorialName, "toyMemorialName");
        Scribe_Collections.Look(ref mourners, "toyMourners", true, LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            if (memorial)
            {
                mourners ??= new List<Pawn>();
                mourners.RemoveAll(p => p == null || p.Discarded);
            }

            if (look.kind == null)
            {
                look = ToyPool.RandomLook();
                Log.Message($"[Plush Toys] {ThingID} lost its animal (its mod was removed?) and was given a new one: {look.kind?.defName ?? "none"}.");
            }
            else
            {
                look = ToyPool.Sanitized(look);
            }
        }
    }

    private void ResolveGraphic()
    {
        if (graphicVersion == ToyGraphics.Version)
            return;
        graphicVersion = ToyGraphics.Version;
        face = ToyGraphics.FaceFor(look);
        float angle = def.graphicData?.onGroundRandomRotateAngle ?? 0f;
        groundGraphic = face == null || angle <= 0.01f ? face : new Graphic_RandomRotated(face, angle);
    }

    private string TransformedByComps(string label)
    {
        List<ThingComp> comps = AllComps;
        for (int i = 0; i < comps.Count; i++)
            label = comps[i].TransformLabel(label);
        return label;
    }
}
