using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The settings' animal categories. A kind belongs to the first that matches, in this order.
public enum ToyCategory
{
    Animal,
    Dryad,
    Insectoid,
    Mechanoid,
    Drone,
    Entity,
}

// The pool of pawn kinds a toy can be modeled on, and the looks each kind offers: every
// non-humanlike PawnKindDef whose youngest life stage has body art we can borrow, modded kinds
// included, sorted into the settings' categories.
//
// Read from def data: no graphic is built here (ToyGraphics does that, on demand). Rebuilt on
// every play-data load (Startup.Run), because a reload replaces every def instance, and built
// on demand if something asks first. Main thread only, as the graphics are: DrawsUnstyled
// resolves a ShaderTypeDef's shader through ShaderDatabase's unguarded lookup.
//
// Category order matters (RaceProperties, 1.7.5028 rev893): Animal is true for every organic
// non-tool-user that is not an Anomaly entity, which takes in insectoids and dryads, so the
// narrower flags are tested first. A non-humanlike kind that fits no category (a modded
// tool-using robot, say) is left out.
//
// A kind whose body graphic class is Graphic_ActivityStaged (the fleshmass nucleus) is left
// out: that graphic needs a live pawn's activity comp.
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
// rev893), so its art is told apart through field references.
//
// Unstyled looks. A look whose art is shrunk under a shader with no toy counterpart
// (ToyGraphics, the "anything else" row) would make a faint toy, so it stays in the pool but
// is kept out of EnabledLooks and out of the roll while the skipUnsupportedAnimals setting is
// on, and a kind with no other look goes from EnabledKinds with it. The test is on both
// halves: art authored at toy size is drawn as it is whatever its shader. It reads the
// graphic data the look draws; an
// alternate skin copies its body's shader and size (AlternateGraphic.GetGraphic,
// 1.7.5028 rev893).
public static class ToyPool
{
    private static List<PawnKindDef> all;
    private static List<PawnKindDef> enabled;
    private static int[] offered;
    private static Dictionary<PawnKindDef, ToyCategory> categories;
    private static Dictionary<PawnKindDef, List<ToyLook>> looksByKind;
    private static List<ToyLook> allLooks;
    private static List<ToyLook> enabledLooks;
    private static HashSet<ToyLook> unstyledLooks;
    private static List<PawnKindDef> unstyled;
    private static readonly List<ToyLook> tmpLooks = new List<ToyLook>();

    private static readonly AccessTools.FieldRef<AlternateGraphic, string> AltTexPath =
        AccessTools.FieldRefAccess<AlternateGraphic, string>("texPath");
    private static readonly AccessTools.FieldRef<AlternateGraphic, Color?> AltColor =
        AccessTools.FieldRefAccess<AlternateGraphic, Color?>("color");
    private static readonly AccessTools.FieldRef<AlternateGraphic, Color?> AltColorTwo =
        AccessTools.FieldRefAccess<AlternateGraphic, Color?>("colorTwo");

    // Every eligible kind, whatever the settings say.
    public static IReadOnlyList<PawnKindDef> AllKinds
    {
        get
        {
            EnsureBuilt();
            return all;
        }
    }

    // The eligible kinds the settings leave at least one look of.
    public static IReadOnlyList<PawnKindDef> EnabledKinds
    {
        get
        {
            EnsureBuilt();
            return enabled;
        }
    }

    // The eligible kinds with a look that would make a faint toy, whatever the settings say.
    public static IReadOnlyList<PawnKindDef> UnstyledKinds
    {
        get
        {
            EnsureBuilt();
            return unstyled;
        }
    }

    // How many kinds a category puts in the pool while it is enabled, whether or not it is: the
    // kinds of that category the unsupported-animals setting leaves a look of. Over the enabled
    // categories these add up to EnabledKinds.
    public static int KindsOffered(ToyCategory category)
    {
        EnsureBuilt();
        return offered[(int)category];
    }

    // Every look of every eligible kind, in the picker's order: by kind, then as LooksOf.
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
        all = new List<PawnKindDef>();
        categories = new Dictionary<PawnKindDef, ToyCategory>();
        foreach (PawnKindDef kind in DefDatabase<PawnKindDef>.AllDefsListForReading)
        {
            if (TryClassify(kind, out ToyCategory category))
            {
                all.Add(kind);
                categories[kind] = category;
            }
        }
        all.Sort(CompareKinds);

        looksByKind = new Dictionary<PawnKindDef, List<ToyLook>>();
        allLooks = new List<ToyLook>();
        unstyledLooks = new HashSet<ToyLook>();
        unstyled = new List<PawnKindDef>();
        foreach (PawnKindDef kind in all)
        {
            List<ToyLook> looks = BuildLooks(kind);
            looksByKind[kind] = looks;
            allLooks.AddRange(looks);
            int before = unstyledLooks.Count;
            foreach (ToyLook look in looks)
            {
                if (DrawsUnstyled(look))
                    unstyledLooks.Add(look);
            }
            if (unstyledLooks.Count > before)
                unstyled.Add(kind);
        }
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
        enabled = new List<PawnKindDef>();
        enabledLooks = new List<ToyLook>();
        offered = new int[(int)ToyCategory.Entity + 1];
        foreach (PawnKindDef kind in all)
        {
            ToyCategory category = categories[kind];
            bool categoryOn = settings.CategoryEnabled(category);
            bool anyLook = false;
            foreach (ToyLook look in looksByKind[kind])
            {
                if (settings.skipUnsupportedAnimals && unstyledLooks.Contains(look))
                    continue;
                anyLook = true;
                if (categoryOn)
                    enabledLooks.Add(look);
            }
            if (!anyLook)
                continue;
            offered[(int)category]++;
            if (categoryOn)
                enabled.Add(kind);
        }
    }

    // True when a toy of this look would be a faint miniature: its art is authored larger than
    // a toy and no toy shader can add to its outline. Takes any look whose kind has body art,
    // pooled or not.
    public static bool DrawsUnstyled(ToyLook look)
    {
        GraphicData art = ArtOf(look);
        if (art == null)
            return false;
        Vector2 size = art.drawSize;
        return ToyGraphics.IsShrunk(Mathf.Max(size.x, size.y))
            && !ToyGraphics.HasToyShader((art.shaderType ?? ShaderTypeDefOf.Cutout).Shader);
    }

    public static bool Contains(PawnKindDef kind)
    {
        EnsureBuilt();
        return kind != null && categories.ContainsKey(kind);
    }

    public static bool TryGetCategory(PawnKindDef kind, out ToyCategory category)
    {
        EnsureBuilt();
        category = default;
        return kind != null && categories.TryGetValue(kind, out category);
    }

    // Every distinct look of a kind, the youngest stage's normal art first (the header has
    // the order). Never empty for a kind; a kind outside the pool has its looks worked out
    // when first asked for.
    public static IReadOnlyList<ToyLook> LooksOf(PawnKindDef kind)
    {
        EnsureBuilt();
        if (kind == null)
            return Array.Empty<ToyLook>();
        if (!looksByKind.TryGetValue(kind, out List<ToyLook> looks))
        {
            looks = BuildLooks(kind);
            looksByKind[kind] = looks;
        }
        return looks;
    }

    // The looks the picker offers a toy: the ones the settings allow, or every look in the
    // pool when everything is asked for (god mode), plus the toy's own look where that list
    // has since lost it, so the picker can always show what the toy is now. The toy's look is
    // listed as Canonical gives it.
    public static List<ToyLook> LooksToOffer(ToyLook current, bool everything)
    {
        EnsureBuilt();
        var looks = new List<ToyLook>(everything ? allLooks : enabledLooks);
        current = Canonical(current);
        if (current.IsValid && !looks.Contains(current))
            looks.Insert(looks.FindLastIndex(l => CompareKinds(l.kind, current.kind) <= 0) + 1, current);
        return looks;
    }

    // A fresh toy's look: uniform over the enabled kinds, then a variant roll. With every
    // category switched off the whole pool is used, unstyled kinds included, so a toy is never
    // left blank by a setting.
    // Invalid only when the game has no eligible kind at all.
    public static ToyLook RandomLook()
    {
        EnsureBuilt();
        List<PawnKindDef> from = enabled.Count > 0 ? enabled : all;
        return from.Count == 0 ? default : RandomLookFor(from.RandomElement());
    }

    // The variant roll for one kind: an alternate skin by the kind's own chance and weights,
    // as a real pawn of the kind gets one, otherwise an even roll over the kind's other
    // looks. That is male or female art where the kind has both, and it takes in the art of
    // older life stages, so an elk toy is antlered half the time. Unstyled looks are left out
    // while the setting skips them, unless the kind has no other.
    public static ToyLook RandomLookFor(PawnKindDef kind)
    {
        IReadOnlyList<ToyLook> looks = LooksOf(kind);
        bool skipUnstyled = PlushToysMod.Settings.skipUnsupportedAnimals && HasStyledLook(looks);
        if (!kind.alternateGraphics.NullOrEmpty() && Rand.Chance(kind.alternateGraphicChance))
        {
            int alt = Rand.Range(0, kind.alternateGraphics.Count);
            if (kind.alternateGraphics.TryRandomElementByWeight(a => a.Weight, out AlternateGraphic picked))
                alt = kind.alternateGraphics.IndexOf(picked);
            ToyLook look = Canonical(new ToyLook(kind, altIndex: alt));
            if (!(skipUnstyled && unstyledLooks.Contains(look)))
                return look;
        }
        tmpLooks.Clear();
        foreach (ToyLook look in looks)
        {
            if (look.altIndex < 0 && !(skipUnstyled && unstyledLooks.Contains(look)))
                tmpLooks.Add(look);
        }
        return tmpLooks.Count > 0 ? tmpLooks.RandomElement() : looks[0];
    }

    // The look LooksOf lists for the art this look draws: the look itself where it is listed,
    // otherwise the listed one it repeats (an alternate skin that is the body's own art, a
    // stage's female art that a younger stage already has).
    public static ToyLook Canonical(ToyLook look)
    {
        if (!look.IsValid)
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
    // index the kind no longer has, or a life stage it no longer has art for.
    public static ToyLook Sanitized(ToyLook look)
    {
        if (look.kind == null)
            return default;
        if (look.lifeStageIndex < 0 || look.lifeStageIndex >= (look.kind.lifeStages?.Count ?? 0)
            || !Borrowable(look.kind.lifeStages[look.lifeStageIndex].bodyGraphicData))
            look.lifeStageIndex = 0;
        if (look.altIndex < -1 || look.altIndex >= (look.kind.alternateGraphics?.Count ?? 0))
            look.altIndex = -1;
        return look;
    }

    // True when the life stage a look draws from has female art of its own, which makes the
    // stage's body art the male's.
    public static bool HasFemaleArt(PawnKindDef kind, int lifeStageIndex = 0) =>
        lifeStageIndex >= 0 && lifeStageIndex < (kind.lifeStages?.Count ?? 0)
        && Borrowable(kind.lifeStages[lifeStageIndex].femaleGraphicData);

    // The oldest life stage that draws the look's art, as its body or its female art: the
    // stage the look is best named by, where lifeStageIndex is the youngest. An elk's
    // antlered art first shows on the juvenile and is the adult male's.
    public static int OldestStageOf(ToyLook look)
    {
        if (look.altIndex >= 0 || !TryKeyOf(look, out var key))
            return look.lifeStageIndex;
        for (int i = look.kind.lifeStages.Count - 1; i > look.lifeStageIndex; i--)
        {
            PawnKindLifeStage stage = look.kind.lifeStages[i];
            if (!Borrowable(stage.bodyGraphicData))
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

    // The pool's order, and the picker's: by label as the player reads it, then by def name
    // so two kinds of one label keep their places.
    private static int CompareKinds(PawnKindDef a, PawnKindDef b)
    {
        int byLabel = string.Compare(a.label ?? a.defName, b.label ?? b.defName, StringComparison.CurrentCulture);
        return byLabel != 0 ? byLabel : string.CompareOrdinal(a.defName, b.defName);
    }

    private static bool HasStyledLook(IReadOnlyList<ToyLook> looks)
    {
        foreach (ToyLook look in looks)
        {
            if (!unstyledLooks.Contains(look))
                return true;
        }
        return false;
    }

    private static List<ToyLook> BuildLooks(PawnKindDef kind)
    {
        var looks = new List<ToyLook>();
        var seen = new HashSet<(string, string, ShaderTypeDef, Color, Color, Type)>();
        for (int i = 0; i < (kind.lifeStages?.Count ?? 0); i++)
        {
            PawnKindLifeStage stage = kind.lifeStages[i];
            if (!Borrowable(stage.bodyGraphicData))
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
    // otherwise its body, which is also what an alternate skin is built from. Null when the
    // kind has no such stage.
    private static GraphicData ArtOf(ToyLook look)
    {
        if (look.kind == null || look.lifeStageIndex < 0 || look.lifeStageIndex >= (look.kind.lifeStages?.Count ?? 0))
            return null;
        PawnKindLifeStage stage = look.kind.lifeStages[look.lifeStageIndex];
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
    // the skin overrides, which is how AlternateGraphic.GetGraphic builds it. False when the
    // kind has no art for the look.
    private static bool TryKeyOf(ToyLook look, out (string, string, ShaderTypeDef, Color, Color, Type) key)
    {
        key = default;
        GraphicData art = ArtOf(look);
        if (!Borrowable(art))
            return false;
        key = KeyOf(art);
        if (look.altIndex >= 0)
        {
            if (look.altIndex >= (look.kind.alternateGraphics?.Count ?? 0))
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

    private static bool TryClassify(PawnKindDef kind, out ToyCategory category)
    {
        category = default;
        RaceProperties race = kind.race?.race;
        if (race == null || race.Humanlike || kind.lifeStages.NullOrEmpty())
            return false;
        if (!Borrowable(kind.lifeStages[0].bodyGraphicData))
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
