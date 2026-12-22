namespace PlushToys;

// Everything this mod derives from the loaded defs at startup: the pool of animals a toy can be
// modeled on, the cache of graphics borrowed from them with what was measured of their textures
// (ToyFit), the quality part on each stat the toy offsets (StatPart_ToyQuality), and the toy
// def's tainted switch, which a setting holds (ToyUtility.ApplyTaintSetting), and what is looked
// up or put right for another mod (CombatExtendedCompat, VanillaExpandedFrameworkCompat,
// ToddlersCompat, SimpleBabyCarryCompat).
// Idempotent, and run on every play-data load, not only the first: ModInit's static constructor
// runs it once per process, and the postfix on StaticConstructorOnStartupUtility.CallAll
// (Patches/StaticConstructorOnStartupUtility_CallAll_Patch.cs) again after every in-process
// reload (a main-menu language switch), which replaces every def instance and kills mod-shipped
// textures, so both caches would otherwise point at dead objects and the new StatDefs would
// lack the part.
public static class Startup
{
    public static void Run()
    {
        ToyPool.Rebuild();
        ToyFit.Clear();
        ToyGraphics.Invalidate();
        StatPart_ToyQuality.Install(PLT_DefOf.PLT_PlushToy);
        ToyUtility.ApplyTaintSetting();
        CombatExtendedCompat.Resolve();
        VanillaExpandedFrameworkCompat.Resolve();
        ToddlersCompat.Resolve();
        SimpleBabyCarryCompat.Resolve();
    }
}
