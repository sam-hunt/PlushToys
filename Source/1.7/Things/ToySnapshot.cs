using Verse;

namespace PlushToys;

// A toy as a statue keeps it. CompStatue saves a pawn's worn apparel as defs only, so the look
// and the nickname of a held toy travel in the statue's additionalSavedPawnDataForMods under
// Key (see the CompStatue_*_HookForMods patches). The dictionary is scribed with
// LookMode.Deep, which needs an IExposable with a public parameterless constructor. The values
// are the ones PlushToy.ExposeData saves, less whether the nickname was typed: the statue's
// copy of the toy is never renamed.
public class ToySnapshot : IExposable
{
    public const string Key = "PLT_Toy";

    public ToyLook look;

    // The toy's nickname, or null.
    public string nickname;

    public ToySnapshot()
    {
    }

    public ToySnapshot(ToyLook look, string nickname)
    {
        this.look = look;
        this.nickname = nickname;
    }

    public void ExposeData()
    {
        Scribe_Defs.Look(ref look.kind, "toyKind");
        Scribe_Values.Look(ref look.lifeStageIndex, "toyLifeStage", 0);
        Scribe_Values.Look(ref look.female, "toyFemale", false);
        Scribe_Values.Look(ref look.altIndex, "toyAlt", -1);
        Scribe_Values.Look(ref nickname, "toyName");
    }
}
