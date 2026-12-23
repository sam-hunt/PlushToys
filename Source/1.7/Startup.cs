using System;
using Verse;

namespace PlushToys;

// Everything this mod derives from the loaded defs at startup: the pool of animals a toy can be
// modeled on, the cache of graphics borrowed from them with what was measured of their textures
// (ToyFit), the quality part on each stat the toy offsets (StatPart_ToyQuality), what holding
// a toy does as the settings tune it (the defaults read off the new defs, then the player's
// values written onto them: PlushToysSettings.Effects.cs), and the toy def's tainted switch,
// which a setting holds (ToyUtility.ApplyTaintSetting), and what is looked
// up or put right for another mod (CombatExtendedCompat, VanillaExpandedFrameworkCompat,
// ToddlersCompat, SimpleBabyCarryCompat).
// Idempotent, and run on every play-data load, not only the first: ModInit's static constructor
// runs it once per process, and the postfix on StaticConstructorOnStartupUtility.CallAll
// (Patches/StaticConstructorOnStartupUtility_CallAll_Patch.cs) again after every in-process
// reload (a main-menu language switch), which replaces every def instance and kills mod-shipped
// textures, so both caches would otherwise point at dead objects and the new StatDefs would
// lack the part.
//
// Each step runs in its own try/catch, as ModInit patches each class: a step that throws costs
// the mod that step and an error in the log, and the later ones still run. Some steps read
// other mods' defs or call their code (SimpleBabyCarryCompat). Nothing may escape Run either
// way: from the CallAll postfix an exception would leave StaticConstructorOnStartupUtility
// through PlayDataLoader's own delegate and skip what the game does there after the call
// (1.7.5041 rev1065).
public static class Startup
{
    public static void Run()
    {
        Step(ToyPool.Rebuild);
        Step(ToyFit.Clear);
        Step(ToyGraphics.Invalidate);
        Step(InstallQualityPart);
        Step(ApplySettingsToDefs);
        Step(ToyUtility.ApplyTaintSetting);
        Step(CombatExtendedCompat.Resolve);
        Step(VanillaExpandedFrameworkCompat.Resolve);
        Step(ToddlersCompat.Resolve);
        Step(SimpleBabyCarryCompat.Resolve);
    }

    private static void InstallQualityPart() => StatPart_ToyQuality.Install(PLT_DefOf.PLT_PlushToy);

    // One step, so that defaults that failed to read are never written back onto the defs.
    private static void ApplySettingsToDefs()
    {
        PlushToysMod.Settings.LoadDefaultsFromDefs();
        PlushToysMod.Settings.ApplyToDefs();
    }

    private static void Step(Action step)
    {
        try
        {
            step();
        }
        catch (Exception e)
        {
            Log.Error($"[Plush Toys] Startup step {step.Method.DeclaringType?.Name}.{step.Method.Name} failed and was skipped: {e}");
        }
    }
}
