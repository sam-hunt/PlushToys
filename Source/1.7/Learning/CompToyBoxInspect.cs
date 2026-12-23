using Verse;

namespace PlushToys;

// The line on a toy box that tells the player what it does for toy play: "Toy play learning
// rate: +10%", after the line vanilla's blackboard has for lessons ("Learning rate: +20%",
// CompInspectStringBlackboard, 1.7.5041 rev1065). The number is the driver's own constant.
// 1.7/Mods/Biotech/Patches/ToyBox.xml adds the comp to Biotech's def.
public class CompToyBoxInspect : ThingComp
{
    public override string CompInspectStringExtra()
    {
        return "PLT_ToyBoxToyPlay".Translate(JobDriver_ToyPlay.ToyBoxBonus.ToStringPercent());
    }
}
