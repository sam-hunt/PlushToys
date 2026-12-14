using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Verse;

namespace PlushToys;

// Mod entry point. Applies every Harmony-attributed class in this assembly, runs the
// def-derived startup work (Startup.Run) for this first load, then logs that the mod loaded.
// Later play-data reloads run Startup.Run from the CallAll postfix.
//
// The classes are patched one by one, each in its own try/catch, where Harmony.PatchAll would
// stop at the first that throws and leave every later class unpatched. PatchAll is this same
// loop over the assembly's types without the catch. Only attributed types are handed to the
// class processor: it takes a static method named Prepare, Prefix, Postfix and the like for a
// patch method on any type it is given, and the game's own Harmony builds filter the same way.
// A failure costs the one class its patch and an error in the log.
[StaticConstructorOnStartup]
public static class ModInit
{
    static ModInit()
    {
        // The Harmony id only needs to be unique; convention is the mod's packageId.
        var harmony = new Harmony("shunter.plushtoys");
        // The assembly is named through a type of ours: Assembly.GetExecutingAssembly() has
        // returned Harmony's own assembly from a constructor another mod patched
        // (HarmonyRimWorld #52).
        foreach (Type type in AccessTools.GetTypesFromAssembly(typeof(ModInit).Assembly))
        {
            if (!type.IsDefined(typeof(HarmonyAttribute), true))
                continue;
            try
            {
                harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception e)
            {
                Log.Error($"[Plush Toys] Patch class {type.FullName} failed and was skipped: {e}");
            }
        }

        Startup.Run();
        Log.Message($"[Plush Toys] Mod loaded. {ToyPool.AllKinds.Count} animals can be made into toys.");
        if (ToyPool.UnstyledKinds.Count > 0)
        {
            // Named so a report of an animal missing from the picker can be read off the log.
            IEnumerable<string> names = ToyPool.UnstyledKinds.Select(k =>
                $"{k.defName} ({k.lifeStages[0].bodyGraphicData.shaderType?.defName})");
            Log.Message($"[Plush Toys] {ToyPool.UnstyledKinds.Count} of them have art the toy shaders cannot restyle, and are "
                + $"left out of new toys while \"Skip animals with faint outlines\" is on: {string.Join(", ", names)}.");
        }
    }
}
