using RimWorld;
using Verse;

namespace PlushToys;

// Main-tree defs only. A def that ships from a DLC compat root needs its MayRequire attribute
// here, or the DefOf binder logs an error when the DLC is absent.
[DefOf]
public static class PLT_DefOf
{
    public static ThingDef PLT_PlushToy;
    public static HediffDef PLT_HoldingToy;
    public static ThoughtDef PLT_HoldingToyMood;
    public static ThoughtDef PLT_SleptWithToy;
    public static InteractionDef PLT_ShowOffToy;
    public static RulePackDef PLT_StatueToy;

    static PLT_DefOf()
    {
        DefOfHelper.EnsureInitializedInCtor(typeof(PLT_DefOf));
    }
}
