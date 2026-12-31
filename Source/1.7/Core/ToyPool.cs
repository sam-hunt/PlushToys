using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The settings' animal categories. A kind belongs to the first that matches, in this order.
// Fish is the one category of items, which no kind is in.
public enum ToyCategory
{
    Animal,
    Dryad,
    Insectoid,
    Mechanoid,
    Drone,
    Entity,
    Fish,
}

// The pool of toy types a toy can be modeled on, and the looks each offers: every
// non-humanlike PawnKindDef whose youngest life stage has body art we can borrow, modded kinds
// included, and every fish, which the game has as an item alone ("Fish" below), sorted into
// the settings' categories. A type is the def a toy is named after, a PawnKindDef or a fish's
// ThingDef, and the pool lists the two together.
//
// Read from def data: no graphic is built here (ToyGraphics does that, on demand). Rebuilt on
// every play-data load (Startup.Run), because a reload replaces every def instance, and built
// on demand if something asks first. Main thread only, as the graphics are: DrawsUnstyled
// resolves a ShaderTypeDef's shader through ShaderDatabase's unguarded lookup.
//
// A build reads every modded kind's defs, so each kind is read in its own try/catch: one whose
// defs throw (a null entry in its life stages or alternate skins, say) is left out with an
// error naming it, and the rest of the pool is built. The build fills lists of its own and
// the pool takes them only when it is done, so nothing ever reads a pool that is half built;
// no step of it may ask the pool for anything (EnsureBuilt would start it again).
//
// Category order matters (RaceProperties, 1.7.5028 rev893): Animal is true for every organic
// non-tool-user that is not an Anomaly entity, which takes in insectoids and dryads, so the
// narrower flags are tested first. A non-humanlike kind that fits no category (a modded
// tool-using robot, say) is left out.
//
// A kind whose body graphic class is Graphic_ActivityStaged (the fleshmass nucleus) is left
// out: that graphic needs a live pawn's activity comp.
//
// Fish. A fish is no pawn: Odyssey has each as an item in the thing category Fish, which is
// all that marks one (ThingRequestGroup.Fish tests that category alone; 1.7.5041 rev1065),
// and a mod's fish join the same category, as Vanilla Fishing Expanded's do. Without
// Odyssey that mod keeps its fish in a category of its own (VCEF_RawFishCategory). Every
// item within either category, by its own categories or a parent of one, is a toy type with
// one look (ToyLook.item): the picture of a single fish, where the item's art is a stack's
// (ToyGraphics.Build). The categories are found by name, so neither Odyssey nor the mod has
// to be there. A fish has no race, life stage, sex or alternate skin, so it has no name
// maker either and its toys are made without a nickname (ToyNames). An item whose mod is
// gone leaves its toy with no look, as a kind's does.
//
// Types by reference. Def has an equality of its own, the hash of its def name and its type
// (IEquatable<Def>, 1.7.5041 rev1065), which a collection typed for Def uses where one typed
// for PawnKindDef compares the defs themselves. The pool's dictionaries are keyed by the def
// itself, so two types are never taken for one by a shared hash.
//
// Looks. A kind's looks are its distinct art, in the order the picker shows them: each life
// stage's body and female art from the youngest stage up, wherever that art has not been seen
// at a younger stage, then the alternate skins. Art is told apart by everything a toy draws
// of it (texture, mask, shader, colours, graphic class) and not by its draw size, since every
// toy is drawn at one size: an animal whose stages only scale one texture is one look, while
// an elk is two (the hornless art of its young and females, then the antlered male), a pig
// two (the pale piglet and sow, then the darker boar) and a deer three. A mechanoid's second
// stage is the worn art of one over a hundred years old. Alternate skins are offered on the
// youngest stage's body only, and one that repeats art already listed is left out, as the
// first of the hermit crab's three shells repeats its body. A look left out like that is
// still a valid look (a toy may hold one from an older save or a relic), and Canonical names
// the listed look that draws the same art.
//
// AlternateGraphic keeps what it overrides private (texPath, color, colorTwo; 1.7.5028
// rev893), so its art is told apart through field references. A game that has lost one of
// the three leaves the pool standing: no alternate skin can then be told from another, so
// each is listed as a look of its own.
//
// Kinds drawn in parts. A kind's body art is the whole animal only while its race's render
// tree draws nothing else. Some trees name art of their own on further nodes (the revenant's
// head, a fleshbeast's spikes and tentacles, the nociosphere's shell), and the body art alone
// is then the animal with those parts missing. DrawnInParts tells such a kind by its tree, in
// two ways.
//   - Any node that names a texture. The trees of the game's other kinds name none: their
//     wound, firefoam, pack and carried nodes take their art from code, and a mechanoid's
//     turret node comes from a comp, not the tree (1.7.5041 rev1065).
//     Never on Core's own trees, the two that every ordinary kind shares (Animal and Misc):
//     the game names no texture there, so one that does is a node a mod patched on (a
//     collar, a saddle), an addition to animals that are whole without it, and counting it
//     would take every animal sharing that tree.
//   - On a mod's tree, any graphic node other than the body whose node class is a mod's own:
//     a part whose art that class picks in code, so the tree names no texture for it (a head
//     chosen per pawn, a tail and wings assembled from a pawn's traits). The body is the node
//     tagged Body, as PawnRenderTree.BodyGraphic finds it (1.7.5041 rev1065). Only on a mod's
//     tree, for the same reason: a node patched onto one of the game's own is an addition.
//
// A mod's node class on the body node alone does not make a kind drawn in parts. Such a class
// swaps the whole body for another state of the animal (armour lost to damage, blades grown
// in the cold, a hiding pose in water, an ideology's style, a tint), and the def's body art
// is then the animal as it is normally seen, which is the toy to make.
//
// For a kind drawn in parts the game ships one picture of the whole animal, the race's
// uiIconPath, and draws its own icons from it where it is set, from the body art's east side
// otherwise (ThingDef.ResolveIcon, 1.7.5041 rev1065). A toy borrows the same picture
// (WholeArtOf), and the kind then has one look, whatever stages, female art or alternate
// skins it has: they all draw that picture, and Canonical brings any of them to it. Only a
// kind drawn in parts borrows the icon: for any other the body art is the animal, in its own
// colours, mask and shader, and at the art's full size.
//
// Unsupported looks. Two kinds of look make a poor toy, stay in the pool, and are kept out of
// EnabledLooks and out of the roll while the skipUnsupportedAnimals setting is on; a kind with
// no other look goes from EnabledKinds with them.
//   - An unstyled look (DrawsUnstyled): art shrunk under a shader with no toy counterpart
//     (ToyGraphics, the "anything else" row), which would make a faint toy. The test is on
//     both halves: art authored at toy size is drawn as it is whatever its shader. It reads
//     the graphic data the look draws; an alternate skin copies its body's shader and size
//     (AlternateGraphic.GetGraphic, 1.7.5028 rev893).
//   - Any look of a kind drawn in parts whose race has no picture of the whole animal
//     (LacksParts): the toy would be the body alone.
//
// Undiscovered entities. While the hideUndiscoveredEntities setting is on, an Anomaly entity
// the player has not discovered is kept out of every roll (RandomLook) and out of the
// picker's list (LooksToOffer). The test is the entity codex's record of the kind's race,
// EntityCodex.Discovered(ThingDef) (1.7.5041 rev1065):
//   - The codex records a race when a thing of it is seen: spawned or unfogged where the
//     player can see it, or grown visible (Thing.SpawnSetup, Thing.Notify_Unfogged and
//     HediffComp_Invisibility, each through AnomalyUtility.ShouldNotifyCodex, which turns
//     away a fogged thing, a pawn hidden from the player and a spawn during map
//     generation). The fleshbeasts asleep in an ancient danger are discovered when it is
//     opened, and a sightstealer when it shows itself.
//   - It records under every Anomaly playstyle: the check for study being enabled comes
//     after the record and decides only the message and the letter.
//   - The record is per race and not per codex entry, so of the four fleshbeasts that share
//     an entry only those seen can be toys.
//   - A race no codex entry links (ThingDef.entityCodexEntry is null, as a mod's entity may
//     be) is never recorded, so for it the test is the game's list of hidden defs,
//     HiddenItemsManager.Hidden, which the game clears when the first thing of the race
//     spawns or is unfogged, seen or not. That list is not the test for the rest because
//     of when it is cleared: map generation clears the fleshbeasts of a sealed ancient
//     danger, and a toy would tell the player what is inside. The picker's info card
//     button does read it (Dialog_ChooseAnimal), as the game's own links do, and a race
//     the codex records in play is unhidden in the same call (EntityCodex.SetDiscovered,
//     the overload every such caller uses), so an entity that is offered has a card that
//     opens. The codex's own dev action that discovers everything unhides nothing until
//     the save is loaded again.
//   - The answer is per game, changes while it is played and comes with no signal a cache
//     could trust, so it is asked at each roll and each opening of the picker and never
//     kept: the enabled lists and the counts the settings window shows are the same in
//     every game.
//   - Find.EntityCodex and Find.HiddenItemsManager throw with no game loaded, and either
//     field is null until a save from before the game had it is fully loaded, so both are
//     read through Current.Game and nothing is undiscovered without one.
// Only a kind of the Entity category is asked about, as the setting names: the category
// needs the DLC (RaceProperties.IsAnomalyEntity), so the setting, whose row is not shown
// without it, does nothing there either, and the codex is never asked without the DLC,
// where it logs an error.
public static class ToyPool
{
    // The thing categories whose items are fish: Odyssey's, and the one Vanilla Fishing
    // Expanded has without Odyssey.
    private static readonly string[] FishCategories = { "Fish", "VCEF_RawFishCategory" };

    private static readonly int CategoryCount = Enum.GetValues(typeof(ToyCategory)).Length;

    private static List<Def> all;
    private static List<Def> enabled;
    private static List<PawnKindDef> allKinds;
    private static List<PawnKindDef> enabledKinds;
    private static int[] present;
    private static int[] offered;
    private static Dictionary<Def, ToyCategory> categories;
    private static Dictionary<Def, List<ToyLook>> looksByType;
    private static List<ToyLook> allLooks;
    private static List<ToyLook> enabledLooks;
    private static HashSet<ToyLook> unsupportedLooks;
    private static List<Def> unsupported;
    private static readonly Dictionary<PawnRenderTreeDef, bool> treesWithParts = new Dictionary<PawnRenderTreeDef, bool>();
    private static readonly List<ToyLook> tmpLooks = new List<ToyLook>();
    private static readonly List<Def> tmpTypes = new List<Def>();

    // Null when the game no longer has the field as named and typed here (AltField).
    private static readonly AccessTools.FieldRef<AlternateGraphic, string> AltTexPath = AltField<string>("texPath");
    private static readonly AccessTools.FieldRef<AlternateGraphic, Color?> AltColor = AltField<Color?>("color");
    private static readonly AccessTools.FieldRef<AlternateGraphic, Color?> AltColorTwo = AltField<Color?>("colorTwo");

    // Every toy type, kinds and fish, whatever the settings say.
    public static IReadOnlyList<Def> AllTypes
    {
        get
        {
            EnsureBuilt();
            return all;
        }
    }

    // The toy types the settings leave at least one look of.
    public static IReadOnlyList<Def> EnabledTypes
    {
        get
        {
            EnsureBuilt();
            return enabled;
        }
    }

    // The toy types with a look that would make a poor toy (Unsupported), whatever the
    // settings say.
    public static IReadOnlyList<Def> UnsupportedTypes
    {
        get
        {
            EnsureBuilt();
            return unsupported;
        }
    }

    // The pawn kinds among AllTypes: every eligible kind, whatever the settings say.
    public static IReadOnlyList<PawnKindDef> AllKinds
    {
        get
        {
            EnsureBuilt();
            return allKinds;
        }
    }

    // The pawn kinds among EnabledTypes.
    public static IReadOnlyList<PawnKindDef> EnabledKinds
    {
        get
        {
            EnsureBuilt();
            return enabledKinds;
        }
    }

    // How many types a category puts in the pool while it is enabled, whether or not it is: the
    // types of that category the unsupported-animals setting leaves a look of. Over the enabled
    // categories these add up to EnabledTypes.
    public static int TypesOffered(ToyCategory category)
    {
        EnsureBuilt();
        return offered[(int)category];
    }

    // True when the game has a toy type of the category at all, whatever the settings say.
    public static bool HasAny(ToyCategory category)
    {
        EnsureBuilt();
        return present[(int)category] > 0;
    }

    // Every look of every toy type, in the picker's order: by type, then as LooksOf.
    public static IReadOnlyList<ToyLook> AllLooks
    {
        get
        {
            EnsureBuilt();
            return allLooks;
        }
    }

    // The looks the settings allow, in the same order.
    public static IReadOnlyList<ToyLook> EnabledLooks
    {
        get
        {
            EnsureBuilt();
            return enabledLooks;
        }
    }

    public static void Rebuild()
    {
        // Keyed by the def itself (the header's "Types by reference").
        var types = new List<Def>();
        var typeCategories = new Dictionary<Def, ToyCategory>(ReferenceEqualityComparer.Instance);
        var typeLooks = new Dictionary<Def, List<ToyLook>>(ReferenceEqualityComparer.Instance);
        var poorLooks = new HashSet<ToyLook>();
        treesWithParts.Clear();
        foreach (PawnKindDef kind in DefDatabase<PawnKindDef>.AllDefsListForReading)
        {
            try
            {
                if (!TryClassify(kind, out ToyCategory category))
                    continue;
                List<ToyLook> looks = BuildLooks(kind);
                List<ToyLook> poor = looks.FindAll(Unsupported);
                // Kept only once all of it is worked out, so a kind that throws leaves nothing.
                types.Add(kind);
                typeCategories[kind] = category;
                typeLooks[kind] = looks;
                poorLooks.UnionWith(poor);
            }
            catch (Exception e)
            {
                Log.Error($"[Plush Toys] {kind.defName} is left out of the toy pool, since its defs could not be read: {e}");
            }
        }

        var fishCategories = new List<ThingCategoryDef>();
        foreach (string name in FishCategories)
        {
            ThingCategoryDef fishCategory = DefDatabase<ThingCategoryDef>.GetNamedSilentFail(name);
            if (fishCategory != null)
                fishCategories.Add(fishCategory);
        }
        if (fishCategories.Count > 0)
        {
            foreach (ThingDef item in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                try
                {
                    if (!IsFish(item, fishCategories))
                        continue;
                    var look = new ToyLook(item);
                    bool poor = Unsupported(look);
                    types.Add(item);
                    typeCategories[item] = ToyCategory.Fish;
                    typeLooks[item] = new List<ToyLook> { look };
                    if (poor)
                        poorLooks.Add(look);
                }
                catch (Exception e)
                {
                    Log.Error($"[Plush Toys] {item.defName} is left out of the toy pool, since its defs could not be read: {e}");
                }
            }
        }
        types.Sort(CompareTypes);

        var looksInOrder = new List<ToyLook>();
        var poorTypes = new List<Def>();
        var kinds = new List<PawnKindDef>();
        foreach (Def type in types)
        {
            List<ToyLook> looks = typeLooks[type];
            looksInOrder.AddRange(looks);
            if (looks.Exists(poorLooks.Contains))
                poorTypes.Add(type);
            if (type is PawnKindDef kind)
                kinds.Add(kind);
        }

        all = types;
        allKinds = kinds;
        categories = typeCategories;
        looksByType = typeLooks;
        allLooks = looksInOrder;
        unsupportedLooks = poorLooks;
        unsupported = poorTypes;
        RefreshEnabled();
    }

    // Re-applies the settings to the pool. Existing toys keep their animal.
    public static void RefreshEnabled()
    {
        if (all == null)
        {
            Rebuild();
            return;
        }
        PlushToysSettings settings = PlushToysMod.Settings;
        enabled = new List<Def>();
        enabledKinds = new List<PawnKindDef>();
        enabledLooks = new List<ToyLook>();
        present = new int[CategoryCount];
        offered = new int[CategoryCount];
        foreach (Def type in all)
        {
            ToyCategory category = categories[type];
            present[(int)category]++;
            bool categoryOn = settings.CategoryEnabled(category);
            bool anyLook = false;
            foreach (ToyLook look in looksByType[type])
            {
                if (settings.skipUnsupportedAnimals && unsupportedLooks.Contains(look))
                    continue;
                anyLook = true;
                if (categoryOn)
                    enabledLooks.Add(look);
            }
            if (!anyLook)
                continue;
            offered[(int)category]++;
            if (!categoryOn)
                continue;
            enabled.Add(type);
            if (type is PawnKindDef kind)
                enabledKinds.Add(kind);
        }
    }

    // True when the kind's race draws art beyond the body: some node of its render tree names
    // a texture, or is a part a mod's node class draws (the header has both tests and what
    // they leave out, Core's own trees among it). Reads def data alone.
    public static bool DrawnInParts(PawnKindDef kind)
    {
        PawnRenderTreeDef tree = kind?.race?.race?.renderTree;
        if (tree == null)
            return false;
        if (!treesWithParts.TryGetValue(tree, out bool parts))
        {
            parts = tree.modContentPack is not { IsCoreMod: true }
                && DrawsParts(tree.root, tree.modContentPack is { IsOfficialMod: false });
            treesWithParts[tree] = parts;
        }
        return parts;
    }

    // The texture a toy of this kind borrows in place of its body art: the race's picture of
    // the whole animal, for a kind drawn in parts whose race has one. Null for every other
    // kind.
    public static string WholeArtOf(PawnKindDef kind) =>
        DrawnInParts(kind) && !kind.race.uiIconPath.NullOrEmpty() ? kind.race.uiIconPath : null;

    // True for a kind drawn in parts with no picture of the whole animal to borrow: its toy
    // is the body alone.
    public static bool LacksParts(PawnKindDef kind) => DrawnInParts(kind) && WholeArtOf(kind) == null;

    // True when a toy of this look would be a poor one: faint, or missing parts of its
    // animal. What the skipUnsupportedAnimals setting keeps out of new toys.
    public static bool Unsupported(ToyLook look) => DrawsUnstyled(look) || LacksParts(look.kind);

    // True when a toy of this look would be a faint miniature: its art is authored larger than
    // a toy and no toy shader can add to its outline. Takes any look whose kind has body art,
    // pooled or not, and a fish's. Whole art is drawn under Cutout, so it is never unstyled.
    public static bool DrawsUnstyled(ToyLook look)
    {
        if (WholeArtOf(look.kind) != null)
            return false;
        GraphicData art = ArtOf(look);
        if (art == null)
            return false;
        Vector2 size = art.drawSize;
        return ToyGraphics.IsShrunk(Mathf.Max(size.x, size.y))
            && !ToyGraphics.HasToyShader((art.shaderType ?? ShaderTypeDefOf.Cutout).Shader);
    }

    public static bool Contains(Def type)
    {
        EnsureBuilt();
        return type != null && categories.ContainsKey(type);
    }

    public static bool TryGetCategory(Def type, out ToyCategory category)
    {
        EnsureBuilt();
        category = default;
        return type != null && categories.TryGetValue(type, out category);
    }

    // Every distinct look of a kind, the youngest stage's normal art first (the header has
    // the order). Never empty for a kind; a kind outside the pool has its looks worked out
    // when first asked for, and has the one plain look when its defs cannot be read, as a
    // saved toy's kind may be that the pool build left out for throwing.
    public static IReadOnlyList<ToyLook> LooksOf(PawnKindDef kind)
    {
        EnsureBuilt();
        if (kind == null)
            return Array.Empty<ToyLook>();
        if (!looksByType.TryGetValue(kind, out List<ToyLook> looks))
        {
            try
            {
                looks = BuildLooks(kind);
            }
            catch (Exception e)
            {
                Log.Error($"[Plush Toys] {kind.defName} has one plain look, since its defs could not be read: {e}");
                looks = new List<ToyLook> { new ToyLook(kind) };
            }
            looksByType[kind] = looks;
        }
        return looks;
    }

    // True while the kind is an Anomaly entity the player has not discovered and the
    // settings keep such a kind out of new toys and out of the picker (the header has the
    // test). Never with no game loaded.
    public static bool Undiscovered(PawnKindDef kind)
    {
        EnsureBuilt();
        return Undiscovered((Def)kind, Hiding);
    }

    // The looks the picker offers a toy: the ones the settings allow, less those of an
    // undiscovered entity, or every look in the pool when everything is asked for (god
    // mode), plus the toy's own look where that list has since lost it, so the picker can
    // always show what the toy is now. The toy's look is listed as Canonical gives it.
    public static List<ToyLook> LooksToOffer(ToyLook current, bool everything)
    {
        EnsureBuilt();
        var looks = new List<ToyLook>(everything ? allLooks : enabledLooks);
        Game hiding = everything ? null : Hiding;
        if (hiding != null)
            looks.RemoveAll(look => Undiscovered(look.Source, hiding));
        current = Canonical(current);
        if (current.IsValid && !looks.Contains(current))
            looks.Insert(looks.FindLastIndex(l => CompareTypes(l.Source, current.Source) <= 0) + 1, current);
        return looks;
    }

    // A fresh toy's look: uniform over the enabled types, less the undiscovered entities,
    // then a kind's variant roll (a fish has the one look). Where that leaves none (every
    // category switched off, or entities alone enabled and none discovered) the whole pool is
    // used, unsupported types included and undiscovered entities still left out, so a toy is
    // never left blank by a setting.
    // Every roll comes through here, god mode or not: a trader's toy and an arriving
    // child's as well as a crafter's. A game whose every type is an undiscovered entity
    // rolls one of them all the same.
    // Invalid only when the game has no toy type at all.
    public static ToyLook RandomLook()
    {
        EnsureBuilt();
        Game hiding = Hiding;
        if (TryRandomType(enabled, hiding, out Def type) || TryRandomType(all, hiding, out type)
            || all.TryRandomElement(out type))
            return type is PawnKindDef kind ? RandomLookFor(kind) : new ToyLook((ThingDef)type);
        return default;
    }

    // The variant roll for one kind: an alternate skin by the kind's own chance and weights,
    // as a real pawn of the kind gets one, otherwise an even roll over the kind's other
    // looks. That is male or female art where the kind has both, and it takes in the art of
    // older life stages, so an elk toy is antlered half the time. Unsupported looks are left
    // out while the setting skips them, unless the kind has no other.
    public static ToyLook RandomLookFor(PawnKindDef kind)
    {
        IReadOnlyList<ToyLook> looks = LooksOf(kind);
        bool skip = PlushToysMod.Settings.skipUnsupportedAnimals && HasSupportedLook(looks);
        if (!kind.alternateGraphics.NullOrEmpty() && Rand.Chance(kind.alternateGraphicChance))
        {
            int alt = Rand.Range(0, kind.alternateGraphics.Count);
            if (kind.alternateGraphics.TryRandomElementByWeight(a => a.Weight, out AlternateGraphic picked))
                alt = kind.alternateGraphics.IndexOf(picked);
            ToyLook look = Canonical(new ToyLook(kind, altIndex: alt));
            if (!(skip && unsupportedLooks.Contains(look)))
                return look;
        }
        tmpLooks.Clear();
        foreach (ToyLook look in looks)
        {
            if (look.altIndex < 0 && !(skip && unsupportedLooks.Contains(look)))
                tmpLooks.Add(look);
        }
        return tmpLooks.Count > 0 ? tmpLooks.RandomElement() : looks[0];
    }

    // The look LooksOf lists for the art this look draws: the look itself where it is listed,
    // otherwise the listed one it repeats (an alternate skin that is the body's own art, a
    // stage's female art that a younger stage already has, any look of a kind that borrows
    // its whole art). A fish's one look is itself.
    public static ToyLook Canonical(ToyLook look)
    {
        if (look.kind == null)
            return look;
        bool keyed = TryKeyOf(look, out var key);
        ToyLook same = look;
        bool found = false;
        foreach (ToyLook listed in LooksOf(look.kind))
        {
            if (listed == look)
                return look;
            if (keyed && !found && TryKeyOf(listed, out var listedKey) && listedKey == key)
            {
                same = listed;
                found = true;
            }
        }
        return same;
    }

    // Brings a look loaded from a save back in range after a mod-list change: an alternate
    // index the kind no longer has, or a life stage it no longer has art for. A fish's look
    // has the item alone.
    public static ToyLook Sanitized(ToyLook look)
    {
        if (look.kind == null)
            return look.item == null ? default : new ToyLook(look.item);
        look.item = null;
        if (look.lifeStageIndex < 0 || look.lifeStageIndex >= (look.kind.lifeStages?.Count ?? 0)
            || !Borrowable(look.kind.lifeStages[look.lifeStageIndex]?.bodyGraphicData))
            look.lifeStageIndex = 0;
        if (look.altIndex < -1 || look.altIndex >= (look.kind.alternateGraphics?.Count ?? 0))
            look.altIndex = -1;
        return look;
    }

    // True when the life stage a look draws from has female art of its own, which makes the
    // stage's body art the male's. Never for a kind that borrows its whole art, which is one
    // picture for both.
    public static bool HasFemaleArt(PawnKindDef kind, int lifeStageIndex = 0) =>
        kind != null && lifeStageIndex >= 0 && lifeStageIndex < (kind.lifeStages?.Count ?? 0)
        && Borrowable(kind.lifeStages[lifeStageIndex]?.femaleGraphicData)
        && WholeArtOf(kind) == null;

    // The oldest life stage that draws the look's art, as its body or its female art: the
    // stage the look is best named by, where lifeStageIndex is the youngest. An elk's
    // antlered art first shows on the juvenile and is the adult male's.
    public static int OldestStageOf(ToyLook look)
    {
        if (look.kind == null || look.altIndex >= 0 || !TryKeyOf(look, out var key))
            return look.lifeStageIndex;
        for (int i = look.kind.lifeStages.Count - 1; i > look.lifeStageIndex; i--)
        {
            PawnKindLifeStage stage = look.kind.lifeStages[i];
            if (!Borrowable(stage?.bodyGraphicData))
                continue;
            if (KeyOf(stage.bodyGraphicData) == key
                || (Borrowable(stage.femaleGraphicData) && KeyOf(stage.femaleGraphicData) == key))
                return i;
        }
        return look.lifeStageIndex;
    }

    private static void EnsureBuilt()
    {
        if (all == null)
            Rebuild();
    }

    // The game whose records say what is discovered, while the settings keep undiscovered
    // entities back and a game is there to ask; null otherwise, when no kind is undiscovered.
    private static Game Hiding => PlushToysMod.Settings.hideUndiscoveredEntities ? Current.Game : null;

    // The codex's record for a race it has an entry for, the game's hidden defs for any
    // other (the header has why).
    private static bool Undiscovered(Def type, Game hiding)
    {
        if (hiding == null || type is not PawnKindDef { race: not null } kind
            || !categories.TryGetValue(kind, out ToyCategory category) || category != ToyCategory.Entity)
            return false;
        if (kind.race.entityCodexEntry != null && hiding.entityCodex != null)
            return !hiding.entityCodex.Discovered(kind.race);
        return hiding.hiddenItemsManager != null && hiding.hiddenItemsManager.Hidden(kind.race);
    }

    // A uniform pick among the types of a list that are not undiscovered. False when it has
    // none.
    private static bool TryRandomType(List<Def> from, Game hiding, out Def type)
    {
        if (hiding == null)
            return from.TryRandomElement(out type);
        tmpTypes.Clear();
        foreach (Def candidate in from)
        {
            if (!Undiscovered(candidate, hiding))
                tmpTypes.Add(candidate);
        }
        return tmpTypes.TryRandomElement(out type);
    }

    // The pool's order, and the picker's: by label as the player reads it, then by def name
    // so two types of one label keep their places, a kind before a fish of its def name.
    private static int CompareTypes(Def a, Def b)
    {
        int byLabel = string.Compare(ToyUtility.LabelOf(a), ToyUtility.LabelOf(b), StringComparison.CurrentCulture);
        if (byLabel != 0)
            return byLabel;
        int byName = string.CompareOrdinal(a.defName, b.defName);
        return byName != 0 ? byName : (a is PawnKindDef ? 0 : 1) - (b is PawnKindDef ? 0 : 1);
    }

    private static bool HasSupportedLook(IReadOnlyList<ToyLook> looks)
    {
        foreach (ToyLook look in looks)
        {
            if (!unsupportedLooks.Contains(look))
                return true;
        }
        return false;
    }

    // True when a render tree node, or one under it, draws a part of the animal: it names a
    // texture of its own, or, on a mod's tree, it is not the body and its node class is a
    // mod's.
    private static bool DrawsParts(PawnRenderNodeProperties node, bool modTree)
    {
        if (node == null)
            return false;
        if (node.useGraphic)
        {
            if (!node.texPath.NullOrEmpty() || !node.texPaths.NullOrEmpty()
                || !node.texPathFemale.NullOrEmpty() || !node.texPathsFemale.NullOrEmpty()
                || !node.bodyTypeGraphicPaths.NullOrEmpty())
                return true;
            if (modTree && node.tagDef != PawnRenderNodeTagDefOf.Body && node.nodeClass != null
                && node.nodeClass.Assembly != typeof(PawnRenderNode).Assembly)
                return true;
        }
        if (node.children != null)
        {
            foreach (PawnRenderNodeProperties child in node.children)
            {
                if (DrawsParts(child, modTree))
                    return true;
            }
        }
        return false;
    }

    private static List<ToyLook> BuildLooks(PawnKindDef kind)
    {
        var looks = new List<ToyLook>();
        if (WholeArtOf(kind) != null)
        {
            looks.Add(new ToyLook(kind));
            return looks;
        }
        var seen = new HashSet<(string, string, ShaderTypeDef, Color, Color, Type)>();
        for (int i = 0; i < (kind.lifeStages?.Count ?? 0); i++)
        {
            PawnKindLifeStage stage = kind.lifeStages[i];
            if (!Borrowable(stage?.bodyGraphicData))
                continue;
            if (seen.Add(KeyOf(stage.bodyGraphicData)))
                looks.Add(new ToyLook(kind, lifeStageIndex: i));
            if (Borrowable(stage.femaleGraphicData) && seen.Add(KeyOf(stage.femaleGraphicData)))
                looks.Add(new ToyLook(kind, female: true, lifeStageIndex: i));
        }
        if (looks.Count == 0)
            looks.Add(new ToyLook(kind));
        for (int i = 0; i < (kind.alternateGraphics?.Count ?? 0); i++)
        {
            var look = new ToyLook(kind, altIndex: i);
            if (!TryKeyOf(look, out var key) || seen.Add(key))
                looks.Add(look);
        }
        return looks;
    }

    // The graphic data a look draws: the stage's female art when asked for and present,
    // otherwise its body, which is also what an alternate skin is built from, or a fish's
    // own. Null when the kind has no such stage.
    private static GraphicData ArtOf(ToyLook look)
    {
        if (look.kind == null && look.item != null)
            return look.item.graphicData;
        if (look.kind == null || look.lifeStageIndex < 0 || look.lifeStageIndex >= (look.kind.lifeStages?.Count ?? 0))
            return null;
        PawnKindLifeStage stage = look.kind.lifeStages[look.lifeStageIndex];
        if (stage == null)
            return null;
        if (look.altIndex < 0 && look.female && Borrowable(stage.femaleGraphicData))
            return stage.femaleGraphicData;
        return stage.bodyGraphicData;
    }

    // Art a toy can borrow: it names a texture, and its graphic does not need a live pawn.
    private static bool Borrowable(GraphicData art) =>
        art != null && !art.texPath.NullOrEmpty()
        && !(art.graphicClass != null && typeof(Graphic_ActivityStaged).IsAssignableFrom(art.graphicClass));

    // What tells one look's art from another's. The draw size is left out on purpose.
    private static (string, string, ShaderTypeDef, Color, Color, Type) KeyOf(GraphicData art) =>
        (art.texPath, art.maskPath, art.shaderType ?? ShaderTypeDefOf.Cutout, art.color, art.colorTwo, art.graphicClass);

    // The same for a look. An alternate skin is its stage's body with the texture and colours
    // the skin overrides, which is how AlternateGraphic.GetGraphic builds it. Every look of a
    // kind that borrows its whole art has that picture's key. False when the kind has no art
    // for the look, and for every alternate skin when the game's fields for one cannot be
    // read, which leaves each skin a look of its own.
    private static bool TryKeyOf(ToyLook look, out (string, string, ShaderTypeDef, Color, Color, Type) key)
    {
        key = default;
        string whole = WholeArtOf(look.kind);
        if (whole != null)
        {
            key = (whole, null, ShaderTypeDefOf.Cutout, look.kind.race.uiIconColor, Color.white, typeof(Graphic_Single));
            return true;
        }
        GraphicData art = ArtOf(look);
        if (!Borrowable(art))
            return false;
        key = KeyOf(art);
        if (look.altIndex >= 0)
        {
            if (look.altIndex >= (look.kind.alternateGraphics?.Count ?? 0))
                return false;
            if (AltTexPath == null || AltColor == null || AltColorTwo == null)
                return false;
            AlternateGraphic alt = look.kind.alternateGraphics[look.altIndex];
            string texPath = AltTexPath(alt);
            if (!texPath.NullOrEmpty())
                key.Item1 = texPath;
            key.Item4 = AltColor(alt) ?? key.Item4;
            key.Item5 = AltColorTwo(alt) ?? key.Item5;
        }
        return true;
    }

    // A reference to one of AlternateGraphic's private fields, or null with a warning when
    // the game has none of that name and type. Run from the type initializer, where a throw
    // would take the whole pool with it for the session.
    private static AccessTools.FieldRef<AlternateGraphic, T> AltField<T>(string name)
    {
        try
        {
            return AccessTools.FieldRefAccess<AlternateGraphic, T>(name);
        }
        catch (Exception e)
        {
            Log.Warning($"[Plush Toys] AlternateGraphic.{name} could not be read, so every alternate skin of an animal is "
                + $"listed as a toy of its own, alike or not: {e.Message}");
            return null;
        }
    }

    // True for an item of one of the fish categories with art a toy can borrow.
    private static bool IsFish(ThingDef item, List<ThingCategoryDef> fishCategories)
    {
        if (item.category != ThingCategory.Item || !Borrowable(item.graphicData))
            return false;
        foreach (ThingCategoryDef fishCategory in fishCategories)
        {
            if (item.IsWithinCategory(fishCategory))
                return true;
        }
        return false;
    }

    private static bool TryClassify(PawnKindDef kind, out ToyCategory category)
    {
        category = default;
        RaceProperties race = kind.race?.race;
        if (race == null || race.Humanlike || kind.lifeStages.NullOrEmpty())
            return false;
        if (!Borrowable(kind.lifeStages[0]?.bodyGraphicData))
            return false;

        if (race.IsAnomalyEntity)
            category = ToyCategory.Entity;
        else if (race.IsDrone)
            category = ToyCategory.Drone;
        else if (race.IsMechanoid)
            category = ToyCategory.Mechanoid;
        else if (race.Insect)
            category = ToyCategory.Insectoid;
        else if (race.Dryad)
            category = ToyCategory.Dryad;
        else if (race.Animal)
            category = ToyCategory.Animal;
        else
            return false;
        return true;
    }
}
