using System.Collections.Generic;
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

// The pool of pawn kinds a toy can be modeled on: every non-humanlike PawnKindDef whose
// youngest life stage has body art we can borrow, modded kinds included, sorted into the
// settings' categories.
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
// Unstyled kinds. A kind whose art is owed line weight under a shader with no toy counterpart
// (ToyGraphics, the "anything else" row) would make a faint toy, so it stays in the pool but
// is kept out of EnabledKinds while the skipUnsupportedAnimals setting is on. The test is on both
// halves: art authored at toy size is drawn as it is whatever its shader, so vanilla's piglet
// and kid (CutoutSkin, 0.6 cells) stay in. It reads the youngest stage's body data, the one
// ToyLook draws; an alternate skin copies its body's shader (AlternateGraphic.GetGraphic,
// 1.7.5028 rev893), and female art on another shader than the body's is not looked for.
public static class ToyPool
{
    private static List<PawnKindDef> all;
    private static List<PawnKindDef> enabled;
    private static Dictionary<PawnKindDef, ToyCategory> categories;
    private static List<PawnKindDef> unstyled;

    // Every eligible kind, whatever the category settings say.
    public static IReadOnlyList<PawnKindDef> AllKinds
    {
        get
        {
            EnsureBuilt();
            return all;
        }
    }

    // The eligible kinds whose category is switched on in the settings.
    public static IReadOnlyList<PawnKindDef> EnabledKinds
    {
        get
        {
            EnsureBuilt();
            return enabled;
        }
    }

    // The eligible kinds that would make a faint toy, whatever the settings say.
    public static IReadOnlyList<PawnKindDef> UnstyledKinds
    {
        get
        {
            EnsureBuilt();
            return unstyled;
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
        all.SortBy(k => k.label ?? k.defName, k => k.defName);
        unstyled = all.FindAll(DrawsUnstyled);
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
        enabled = all.FindAll(k => settings.CategoryEnabled(categories[k])
            && !(settings.skipUnsupportedAnimals && unstyled.Contains(k)));
    }

    // True when a toy of this kind is owed line weight that no toy shader can give it. Takes
    // any kind with body art, pooled or not.
    public static bool DrawsUnstyled(PawnKindDef kind)
    {
        GraphicData body = kind.lifeStages[0].bodyGraphicData;
        Vector2 size = body.drawSize;
        return ToyGraphics.OwesLineWeight(Mathf.Max(size.x, size.y))
            && !ToyGraphics.HasToyShader((body.shaderType ?? ShaderTypeDefOf.Cutout).Shader);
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

    // The variant roll for one kind, the way a real pawn of the kind gets its look: an
    // alternate skin by the kind's own chance and weights, otherwise male or female art.
    public static ToyLook RandomLookFor(PawnKindDef kind)
    {
        if (!kind.alternateGraphics.NullOrEmpty() && Rand.Chance(kind.alternateGraphicChance))
        {
            int alt = Rand.Range(0, kind.alternateGraphics.Count);
            if (kind.alternateGraphics.TryRandomElementByWeight(a => a.Weight, out AlternateGraphic picked))
                alt = kind.alternateGraphics.IndexOf(picked);
            return new ToyLook(kind, altIndex: alt);
        }
        return new ToyLook(kind, female: HasFemaleArt(kind) && Rand.Bool);
    }

    // Every distinct look of a kind, the normal skin first: for the picker's variant strip.
    public static List<ToyLook> VariantsOf(PawnKindDef kind)
    {
        var looks = new List<ToyLook> { new ToyLook(kind) };
        if (HasFemaleArt(kind))
            looks.Add(new ToyLook(kind, female: true));
        if (kind.alternateGraphics != null)
        {
            for (int i = 0; i < kind.alternateGraphics.Count; i++)
                looks.Add(new ToyLook(kind, altIndex: i));
        }
        return looks;
    }

    // Brings a look loaded from a save back in range after a mod-list change: an alternate
    // index the kind no longer has, or a life stage it no longer has.
    public static ToyLook Sanitized(ToyLook look)
    {
        if (look.kind == null)
            return default;
        if (look.lifeStageIndex < 0 || look.lifeStageIndex >= look.kind.lifeStages.Count)
            look.lifeStageIndex = 0;
        if (look.altIndex < -1 || look.altIndex >= (look.kind.alternateGraphics?.Count ?? 0))
            look.altIndex = -1;
        return look;
    }

    private static bool HasFemaleArt(PawnKindDef kind) =>
        kind.lifeStages[0].femaleGraphicData != null;

    private static void EnsureBuilt()
    {
        if (all == null)
            Rebuild();
    }

    private static bool TryClassify(PawnKindDef kind, out ToyCategory category)
    {
        category = default;
        RaceProperties race = kind.race?.race;
        if (race == null || race.Humanlike || kind.lifeStages.NullOrEmpty())
            return false;
        GraphicData body = kind.lifeStages[0].bodyGraphicData;
        if (body == null || body.texPath.NullOrEmpty())
            return false;
        if (body.graphicClass != null && typeof(Graphic_ActivityStaged).IsAssignableFrom(body.graphicClass))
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
