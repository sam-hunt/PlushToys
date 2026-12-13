using Verse;

namespace PlushToys;

// A toy's look as a statue keeps it. CompStatue saves a pawn's worn apparel as defs only, so the
// look of a held toy travels in the statue's additionalSavedPawnDataForMods under Key (see the
// CompStatue_*_HookForMods patches). The dictionary is scribed with LookMode.Deep, which needs
// an IExposable with a public parameterless constructor. The values are the ones
// PlushToy.ExposeData saves; a custom name is not kept.
public class ToySnapshot : IExposable
{
    public const string Key = "PLT_Toy";

    public ToyLook look;

    public ToySnapshot()
    {
    }

    public ToySnapshot(ToyLook look)
    {
        this.look = look;
    }

    public void ExposeData()
    {
        Scribe_Defs.Look(ref look.kind, "toyKind");
        Scribe_Values.Look(ref look.lifeStageIndex, "toyLifeStage", 0);
        Scribe_Values.Look(ref look.female, "toyFemale", false);
        Scribe_Values.Look(ref look.altIndex, "toyAlt", -1);
    }
}
