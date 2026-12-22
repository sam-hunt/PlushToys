using System.Reflection;
using HarmonyLib;

namespace PlushToys.Patches;

// Keeps a plush toy holdable by a baby after Toddlers rewrites which apparel babies may wear
// (ToddlersCompat has the whole story). Toddlers.ApparelSettings.ApplyApparelSettings() is an
// internal static method with no parameters, run at Toddlers' startup and whenever its
// settings are written, and it takes Baby off the toy's stage filter under every one of its
// "Baby apparel" settings but one. The postfix puts it back each time.
//
// The target is found by name, so there is no reference to Toddlers' assembly. Without
// Toddlers there is no such type, Prepare says no and Harmony skips the class.
[HarmonyPatch]
public static class Toddlers_ApparelSettings_ApplyApparelSettings_Patch
{
    public static bool Prepare() => ToddlersCompat.ApplyApparelSettingsMethod() != null;

    public static MethodBase TargetMethod() => ToddlersCompat.ApplyApparelSettingsMethod();

    public static void Postfix() => ToddlersCompat.KeepToyForBabies();
}
