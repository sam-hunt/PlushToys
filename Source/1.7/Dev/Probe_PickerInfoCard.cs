#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// The animal picker's info card button (Dialog_ChooseAnimal). Compiled only with
// -p:VisualProbe=true. A click cannot be made from here, so Open does what the button does
// when clicked, on the open picker: the card vanilla makes for the def the button was given.
// The shot (PLT_probe_picker_info) has the card over the picker, and the check reads, after
// both have been drawn, that the two are still open with the card above, and which looks get
// a button: an ordinary animal its race's, a race still hidden from the player none, and that
// race's in god mode. Without Anomaly no race in the pool is hidden, and the check says so.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - Widgets.InfoCardButton(Rect, Def) adds new Dialog_InfoCard(def) to the window stack.
//   - HiddenItemsManager starts a new game with every hiddenWhileUndiscovered ThingDef hidden.
public static class Probe_PickerInfoCard
{
    private static Dialog_InfoCard card;
    private static ThingDef opened;

    public static void Open(ToyLook look)
    {
        opened = Dialog_ChooseAnimal.InfoCardDefFor(look, false);
        card = opened == null ? null : new Dialog_InfoCard(opened);
        if (card != null)
            Find.WindowStack.Add(card);
    }

    public static void Close()
    {
        if (card != null && Find.WindowStack.IsOpen(card))
            card.Close(false);
        card = null;
    }

    public static string Check(Window picker, ToyLook look)
    {
        var problems = new List<string>();
        if (look.kind == null || opened != look.kind.race)
            problems.Add($"the picker's {look.kind?.defName ?? "no kind"} gets the card of {opened?.defName ?? "nothing"}");
        IList<Window> windows = Find.WindowStack.Windows;
        int pickerAt = picker == null ? -1 : windows.IndexOf(picker);
        int cardAt = card == null ? -1 : windows.IndexOf(card);
        if (pickerAt < 0 || cardAt < pickerAt)
            problems.Add($"window order is wrong: picker at {pickerAt}, card at {cardAt}");

        string hiddenText = "no hidden race in the pool";
        foreach (ToyLook other in ToyPool.AllLooks.Where(l => l.kind != null))
        {
            ThingDef race = other.kind.race;
            if (race == null || !Find.HiddenItemsManager.Hidden(race))
                continue;
            ThingDef plain = Dialog_ChooseAnimal.InfoCardDefFor(other, false);
            ThingDef god = Dialog_ChooseAnimal.InfoCardDefFor(other, true);
            if (plain != null)
                problems.Add($"hidden {race.defName} gets a button outside god mode");
            if (god != race)
                problems.Add($"hidden {race.defName} gets {god?.defName ?? "no button"} in god mode");
            hiddenText = $"hidden {race.defName} has a button in god mode alone";
            break;
        }

        if (problems.Count > 0)
            return "FAIL " + string.Join("; ", problems);
        return $"PASS card of {opened.defName} open over the picker, {hiddenText}";
    }
}
#endif
