#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the toys of fish (ToyPool, "Fish"; ToyGraphics.ItemArt). Compiled only with
// -p:VisualProbe=true; VisualProbe calls it once a map exists and logs the verdict. It places
// nothing on the map; the row under the size ladder shows a few.
//
// Without Odyssey it proves that the pool has no fish. With it:
//   - The fish types are exactly the items within the game's Fish category, each in the Fish
//     category with one look, an item's and no kind's, none of them unsupported, and all of
//     them offered.
//   - Each fish's face is mirrored, wears the texture of a stack of one and not the pile's or
//     the icon's where those differ, and is drawn under a toy shader, which Cutout art gets
//     (not asked while toys are drawn plain).
//   - Each fish's face is turned by ToyGraphics.FishLean. With a toy material it has the room
//     ToyFit.Room gives its art, over 1, and the material carries ToyGraphics.ShaderTurn;
//     without one it has no room. A kind's face is not turned and carries the shader's
//     default turn.
//   - The turn levels the art the game has loaded: the long axis of each fish's opaque
//     pixels, once levelled (ToyFit.Level), lies near the horizontal. The trace gives every
//     fish as angle/elongation, so a run with a fishing mod loaded shows any fish off the
//     category's diagonal. Only the median of the elongated ones is judged: one fish drawn at
//     another angle is not a fault, and a round one has no axis to read.
//   - A few of the game's fish come to the levelled fit their art gives when it is measured
//     at full size outside the game.
//   - A fish toy is labelled and listed by the fish's name, its info card is the fish's own,
//     and it has no namer and no nickname.
//   - A fish's look is its own Canonical look, and Sanitized drops whatever a kind's fields
//     hold.
//   - With the fish setting off no fish is enabled while the picker still lists a toy's own,
//     and with fish alone enabled every roll is a fish. The seven category settings and the
//     pool are restored before the check returns.
//
// Engine facts relied on (1.7.5041 rev1065): an item drawn by its stack has a
// Graphic_StackCount, whose SubGraphicForStackCount(1, def) is the art of a lone one and whose
// MatSingle is the pile's; GraphicData wraps it in a Graphic_RandomRotated for an item turned
// on the ground.
public static class Probe_Fish
{
    private const int Seed = 5150;
    private const int Rolls = 200;

    // Levelled fits from the art measured at full size (1.7.5041 rev1065).
    private static readonly (string item, float fit)[] ExpectedFits =
    {
        ("Fish_Salmon", 1.08f), ("Fish_Guppy", 1.42f), ("Fish_Marlin", 0.89f), ("Fish_Tilapia", 1.31f),
    };

    private const float FitTolerance = 0.05f;

    // A fish this much longer than it is wide has an axis worth judging.
    private const float Elongated = 1.6f;

    // The most the median elongated fish may still lean, in degrees.
    private const float MostLeftOver = 6f;

    private static readonly int TurnId = Shader.PropertyToID("_PLT_Turn");

    private static string Verdict(bool pass, string detail) => (pass ? "PASS " : "FAIL ") + detail;

    public static string Check()
    {
        List<ThingDef> types = ToyPool.AllTypes.OfType<ThingDef>().ToList();
        if (!ModsConfig.OdysseyActive)
        {
            bool none = types.Count == 0 && !ToyPool.HasAny(ToyCategory.Fish);
            return Verdict(none, $"no Odyssey: {types.Count} fish types, any offered {ToyPool.HasAny(ToyCategory.Fish)}");
        }

        var problems = new List<string>();
        List<ThingDef> fish = DefDatabase<ThingDef>.AllDefsListForReading
            .Where(d => d.category == ThingCategory.Item && d.IsWithinCategory(ThingCategoryDefOf.Fish))
            .ToList();
        if (fish.Count == 0)
            return Verdict(false, "no item is in the Fish category");
        foreach (ThingDef item in fish.Where(d => !types.Contains(d)))
            problems.Add($"{item.defName} is not a toy type");
        foreach (ThingDef item in types.Where(d => !fish.Contains(d)))
            problems.Add($"{item.defName} is a toy type outside the Fish category");
        if (ToyPool.AllKinds.Count + types.Count != ToyPool.AllTypes.Count)
            problems.Add($"{ToyPool.AllKinds.Count} kinds and {types.Count} fish do not make {ToyPool.AllTypes.Count} toy types");
        if (ToyPool.TypesOffered(ToyCategory.Fish) != fish.Count || !ToyPool.HasAny(ToyCategory.Fish))
            problems.Add($"{ToyPool.TypesOffered(ToyCategory.Fish)} fish offered of {fish.Count}");

        int offPile = 0;
        var leans = new List<string>();
        var judged = new List<float>();
        foreach (ThingDef item in fish)
        {
            if (!ToyPool.TryGetCategory(item, out ToyCategory category) || category != ToyCategory.Fish)
                problems.Add($"{item.defName} is not in the Fish category of the pool");
            if (ToyPool.UnsupportedTypes.Contains(item))
                problems.Add($"{item.defName} is unsupported");
            List<ToyLook> looks = ToyPool.AllLooks.Where(l => l.item == item).ToList();
            if (looks.Count != 1 || looks[0].kind != null)
            {
                problems.Add($"{item.defName} has {looks.Count} looks, or one with a kind");
                continue;
            }
            if (CheckFace(item, looks[0], problems))
                offPile++;
            CheckTurn(item, looks[0], leans, judged, problems);
            CheckNames(item, looks[0], problems);
            CheckStored(item, looks[0], problems);
        }

        judged.Sort();
        float median = judged.Count == 0 ? 0f : (judged[(judged.Count - 1) / 2] + judged[judged.Count / 2]) / 2f;
        if (judged.Count == 0)
            problems.Add("no fish has an axis to read");
        else if (median > MostLeftOver)
            problems.Add($"the median elongated fish still leans {median:0.0} degrees once levelled");

        string unturned = CheckUnturned(problems);
        string fits = CheckFits(problems);
        string setting = CheckSetting(fish[0], problems);

        return Verdict(problems.Count == 0, $"{fish.Count} fish [{string.Join(", ", fish.Select(f => f.defName))}], "
            + $"{offPile} with a lone fish's art apart from the pile's, plain shaders {ToyGraphics.PlainShaders}; "
            + $"median left-over lean {median:0.0} over {judged.Count} elongated fish [{string.Join(", ", leans)}]; "
            + $"{unturned}; {fits}; {setting}"
            + (problems.Count == 0 ? "" : "; problems [" + string.Join("; ", problems) + "]"));
    }

    // True when the face is the lone fish's art and that differs from the pile's.
    private static bool CheckFace(ThingDef item, ToyLook look, List<string> problems)
    {
        Graphic_ToyFace face = ToyGraphics.FaceFor(look);
        if (face == null)
        {
            problems.Add($"{item.defName} has no face");
            return false;
        }
        if (!face.mirrored)
            problems.Add($"{item.defName}'s face is not mirrored");
        if (!ToyGraphics.PlainShaders && face.ToyMat == null)
            problems.Add($"{item.defName}'s face has no toy material");

        Graphic graphic = item.graphicData.Graphic;
        if (graphic is Graphic_RandomRotated rotated)
            graphic = rotated.SubGraphic;
        Graphic lone = graphic is Graphic_StackCount stack ? stack.SubGraphicForStackCount(1, item) : graphic;
        Texture own = lone.MatSingle.mainTexture;
        Texture pile = graphic.MatSingle.mainTexture;
        Texture mainTexture = face.MatSingle.mainTexture;
        if (mainTexture != own)
            problems.Add($"{item.defName}'s face is not the art of a stack of one");
        if (pile != own && mainTexture == pile)
            problems.Add($"{item.defName}'s face is the pile's art");
        if (item.uiIcon != own && mainTexture == item.uiIcon)
            problems.Add($"{item.defName}'s face is the item's icon");
        return mainTexture == own && pile != own;
    }

    private static bool Differs(Vector4 a, Vector4 b) =>
        Mathf.Abs(a.x - b.x) > 0.0001f || Mathf.Abs(a.y - b.y) > 0.0001f
        || Mathf.Abs(a.z - b.z) > 0.0001f || Mathf.Abs(a.w - b.w) > 0.0001f;

    // The face's turn and room, then what is left of the art's lean once levelled.
    private static void CheckTurn(ThingDef item, ToyLook look, List<string> leans, List<float> judged, List<string> problems)
    {
        Graphic_ToyFace face = ToyGraphics.FaceFor(look);
        if (face == null)
            return;
        if (face.turn != ToyGraphics.FishLean)
            problems.Add($"{item.defName}'s face is turned {face.turn}, not {ToyGraphics.FishLean}");
        if (face.ToyMat != null)
        {
            float room = ToyFit.Room(face.ArtSize.x, face.ArtSize.y, face.turn);
            if (Mathf.Abs(face.room - room) > 0.0001f || face.room <= 1f)
                problems.Add($"{item.defName}'s face has a room of {face.room:0.000}, expected {room:0.000}");
            Vector4 carried = face.ToyMat.GetVector(TurnId);
            Vector4 want = ToyGraphics.ShaderTurn(face.ArtSize, face.turn);
            if (Differs(carried, want))
                problems.Add($"{item.defName} carries a turn of {carried}, not {want}");
        }
        else if (face.room != 1f)
            problems.Add($"{item.defName}'s face has a room of {face.room:0.000} and no toy material");

        if (face.MatSingle.mainTexture is not Texture2D texture)
        {
            problems.Add($"{item.defName}'s art is not a Texture2D");
            return;
        }
        (float angle, float elongation) = LeftOver(texture, face.turn, face.ArtSize.x / face.ArtSize.y);
        leans.Add($"{item.defName}={angle:0.0}/{elongation:0.00}");
        if (elongation >= Elongated)
            judged.Add(Mathf.Abs(angle));
    }

    // The long axis of a texture's opaque pixels once levelled from a lean of `turn` degrees
    // on a quad `aspect` times as wide as it is high: its angle from the horizontal in
    // degrees, counter-clockwise, and how many times longer than wide the body is along it,
    // both from the second moments. (0, 0) for art with no opaque pixel. Main thread only.
    private static (float angle, float elongation) LeftOver(Texture2D source, float turn, float aspect)
    {
        Texture2D readable = TextureAtlasHelper.MakeReadableTextureInstance(source);
        try
        {
            Color32[] pixels = readable.GetPixels32();
            int width = readable.width, height = readable.height;
            double n = 0d, sx = 0d, sy = 0d, sxx = 0d, syy = 0d, sxy = 0d;
            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    if (pixels[row * width + column].a < 128)
                        continue;
                    // Row 0 is the bottom of the texture, as ToyFit.BodyIn takes it, so v
                    // runs up.
                    (float u, float v) = ToyFit.Level((column + 0.5f) / width, (row + 0.5f) / height, turn, aspect);
                    double x = u * aspect, y = v;
                    n++;
                    sx += x;
                    sy += y;
                    sxx += x * x;
                    syy += y * y;
                    sxy += x * y;
                }
            }
            if (n == 0d)
                return (0f, 0f);
            double mx = sx / n, my = sy / n;
            double cxx = sxx / n - mx * mx, cyy = syy / n - my * my, cxy = sxy / n - mx * my;
            double half = (cxx + cyy) / 2d;
            double spread = System.Math.Sqrt((cxx - cyy) * (cxx - cyy) / 4d + cxy * cxy);
            double angle = 0.5d * System.Math.Atan2(2d * cxy, cxx - cyy) * 180d / System.Math.PI;
            double elongation = half > spread ? System.Math.Sqrt((half + spread) / (half - spread)) : 0d;
            return ((float)angle, (float)elongation);
        }
        finally
        {
            UnityEngine.Object.Destroy(readable);
        }
    }

    // One kind's face, for comparison: no turn, no room, the shader's default turn.
    private static string CheckUnturned(List<string> problems)
    {
        foreach (ToyLook look in ToyPool.AllLooks)
        {
            if (look.kind == null)
                continue;
            Graphic_ToyFace face = ToyGraphics.FaceFor(look);
            if (face?.ToyMat == null)
                continue;
            string name = look.kind.defName;
            Vector4 carried = face.ToyMat.GetVector(TurnId);
            if (face.turn != 0f || face.room != 1f || Differs(carried, new Vector4(1f, 0f, 1f, face.ArtSize.x / face.ArtSize.y)))
                problems.Add($"{name}'s face has a turn of {face.turn}, a room of {face.room:0.000} and carries {carried}");
            return $"{name} unturned";
        }
        return "no kind has a toy material to compare";
    }

    private static string CheckFits(List<string> problems)
    {
        var seen = new List<string>();
        foreach ((string defName, float want) in ExpectedFits)
        {
            ThingDef item = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
            Graphic_ToyFace face = item == null ? null : ToyGraphics.FaceFor(new ToyLook(item));
            if (face == null)
                continue;
            seen.Add($"{defName} {face.fit:0.000}");
            if (Mathf.Abs(face.fit - want) > FitTolerance)
                problems.Add($"{defName} has a fit of {face.fit:0.000}, expected {want:0.00}");
        }
        return $"fits {string.Join(", ", seen)}";
    }

    private static void CheckNames(ThingDef item, ToyLook look, List<string> problems)
    {
        string label = PlushToy.PlainLabelFor(look, PLT_DefOf.PLT_PlushToy);
        if (!label.Contains(item.label))
            problems.Add($"{item.defName}'s toy is labelled '{label}'");
        string listed = Dialog_ChooseAnimal.LabelFor(look);
        if (listed != item.label.CapitalizeFirst())
            problems.Add($"the picker lists {item.defName} as '{listed}'");
        ThingDef card = Dialog_ChooseAnimal.InfoCardDefFor(look, godMode: false);
        if (card != item)
            problems.Add($"{item.defName} gets the card of {card?.defName ?? "nothing"}");
        if (ToyNames.HasNamer(look) || ToyNames.Generate(look) != null)
            problems.Add($"{item.defName} has a namer or a nickname");
    }

    private static void CheckStored(ThingDef item, ToyLook look, List<string> problems)
    {
        if (ToyPool.Canonical(look) != look)
            problems.Add($"Canonical changes {item.defName}'s look");
        if (ToyPool.Sanitized(look) != look)
            problems.Add($"Sanitized changes {item.defName}'s look");
        ToyLook junk = look;
        junk.lifeStageIndex = 3;
        junk.female = true;
        junk.altIndex = 2;
        if (ToyPool.Sanitized(junk) != new ToyLook(item))
            problems.Add($"Sanitized leaves a kind's fields on {item.defName}'s look");
    }

    // The fish setting off, then fish alone on.
    private static string CheckSetting(ThingDef item, List<string> problems)
    {
        PlushToysSettings settings = PlushToysMod.Settings;
        bool wasAnimals = settings.animals;
        bool wasDryads = settings.dryads;
        bool wasInsectoids = settings.insectoids;
        bool wasMechanoids = settings.mechanoids;
        bool wasDrones = settings.drones;
        bool wasEntities = settings.entities;
        bool wasFish = settings.fish;
        int fishRolls = 0;
        try
        {
            settings.fish = false;
            ToyPool.RefreshEnabled();
            if (ToyPool.EnabledTypes.Any(t => t is ThingDef))
                problems.Add("a fish is enabled with the setting off");
            if (ToyPool.EnabledLooks.Any(l => l.item != null))
                problems.Add("a fish look is enabled with the setting off");
            var own = new ToyLook(item);
            if (!ToyPool.LooksToOffer(own, everything: false).Contains(own))
                problems.Add($"the picker leaves out a toy's own {item.defName} with the setting off");

            settings.animals = false;
            settings.dryads = false;
            settings.insectoids = false;
            settings.mechanoids = false;
            settings.drones = false;
            settings.entities = false;
            settings.fish = true;
            ToyPool.RefreshEnabled();
            if (ToyPool.EnabledTypes.Count == 0 || ToyPool.EnabledTypes.Any(t => t is not ThingDef))
                problems.Add("fish alone enabled does not leave fish alone in the enabled types");
            Rand.PushState(Seed);
            try
            {
                for (int i = 0; i < Rolls; i++)
                {
                    if (ToyPool.RandomLook().item != null)
                        fishRolls++;
                }
            }
            finally
            {
                Rand.PopState();
            }
            if (fishRolls != Rolls)
                problems.Add($"with fish alone enabled {Rolls - fishRolls} of {Rolls} rolls were not a fish");
        }
        finally
        {
            settings.animals = wasAnimals;
            settings.dryads = wasDryads;
            settings.insectoids = wasInsectoids;
            settings.mechanoids = wasMechanoids;
            settings.drones = wasDrones;
            settings.entities = wasEntities;
            settings.fish = wasFish;
            ToyPool.RefreshEnabled();
        }
        return $"{fishRolls} of {Rolls} rolls a fish with fish alone enabled";
    }
}
#endif
