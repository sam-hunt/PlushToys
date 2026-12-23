using System;
using Verse;

namespace PlushToys;

// Single place to ask "is mod X active?" from C#, and to look up a type of another mod.
//
// Do NOT use ModsConfig.IsActive(string) for this: it is an exact match against the ids
// stored in ModsConfig.xml, and when the same packageId is installed both locally and from
// the Steam Workshop, ModLister.TryAddMod keeps both by giving the Workshop copy a "_steam"
// postfix (somebody.somemod_steam). With that Workshop copy active, the exact match misses
// it. A Workshop-only install keeps the plain id, so this mostly bites a developer whose
// local dev copies sit beside the subscribed builds (BetterTradersGuild hit it that way).
// The engine's own MayRequire, IfModActive and PatchOperation gates go through ModLister's
// NoSuffix helpers, which is what this wraps, so C# detection agrees with the XML gates.
// Verified on 1.7.4979.
internal static class ModDetection
{
    public static bool IsActive(string packageId)
    {
        return ModLister.GetActiveModWithIdentifier(packageId, ignorePostfix: true) != null;
    }

    // A type of another mod's assembly, for compat code that has no reference to it. Null
    // without the mod, with nothing logged; null with a warning when the mod is active and
    // has no such type, since whatever rests on the type is then silently off. The
    // consequence is the warning's last sentence: what the player loses.
    public static Type ModType(string packageId, string modName, string typeName, string consequence)
    {
        if (!IsActive(packageId))
            return null;
        Type type = GenTypes.GetTypeInAnyAssembly(typeName);
        if (type == null)
            Log.Warning($"[Plush Toys] {modName} is active but {typeName} was not found. {consequence}");
        return type;
    }
}
