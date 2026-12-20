using UnityEngine;
using Verse;

namespace PlushToys;

// The Mod subclass, for settings only: it loads the settings instance, names the mod in the
// settings list and draws the window. Deliberately free of Harmony patches and def access:
// Mod constructors run before any defs load, and applying a patch JIT-compiles the target and
// runs its declaring type's static constructor, so a target type whose cctor resolves defs
// would be permanently broken. Patches are applied from ModInit, after defs load.
public class PlushToysMod : Mod
{
    public static PlushToysSettings Settings { get; private set; }

    public PlushToysMod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<PlushToysSettings>();
    }

    // Also the Workshop title: the translation checker couples the two.
    public override string SettingsCategory() => "PLT_SettingsCategory".Translate();

    public override void DoSettingsWindowContents(Rect inRect) => Settings.DoWindowContents(inRect);

    // Runs when the settings window closes, which is also when its previews are let go.
    public override void WriteSettings()
    {
        base.WriteSettings();
        HeldToyPreview.Release();
        Settings.Apply();
    }
}
