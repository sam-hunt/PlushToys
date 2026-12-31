#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys;

// The Animal row of a toy's info card (PlushToy.SpecialDisplayStats). Compiled only with
// -p:VisualProbe=true. Open makes the card of a toy that is not spawned, as a toy in a hand
// is not when the Gear tab's info button opens its card. A click cannot be made from here,
// so SelectRow selects the Animal row once the card has drawn and built its rows, and the
// shot (PLT_probe_toy_info) has the row's explanation and its link in the card's right-hand
// pane. CheckShown reads the row the toy gives (one, with the animal's name and a link to
// its race, and none for a blank toy) and that the open card lists it, selected.
// ChangeAnimal then gives the toy another animal under the open card, and CheckFollowed
// reads that the card's row names the new one and is still selected.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - Dialog_InfoCard(Thing) draws its rows through StatsReportUtility.DrawStatsReport(Rect,
//     Thing), which fills the private static cachedDrawEntries on a draw that finds it empty.
//   - StatsReportUtility.SelectEntry(int) selects by index into that list, and
//     SelectedStatIndex reads the selection back.
public static class Probe_ToyInfoCard
{
    private static readonly FieldInfo CardRowsField = AccessTools.Field(typeof(StatsReportUtility), "cachedDrawEntries");

    private static PlushToy toy;
    private static Dialog_InfoCard card;
    private static ToyLook changedTo;

    public static Window Open(PlushToy subject)
    {
        toy = subject;
        card = new Dialog_InfoCard(toy);
        return card;
    }

    public static void SelectRow()
    {
        int at = RowIndex(CardRows());
        if (at >= 0)
            StatsReportUtility.SelectEntry(at);
    }

    public static string CheckShown()
    {
        var problems = new List<string>();
        string value = ValueFor(toy.Look);
        ThingDef race = toy.Kind?.race;

        // The open card first: making the blank toy below has every card build its rows again.
        List<StatDrawEntry> rows = CardRows();
        int rowCount = rows.Count;
        int at = RowIndex(rows);
        if (card == null || !Find.WindowStack.IsOpen(card))
            problems.Add("the card is not open");
        else if (at < 0)
            problems.Add($"the open card has no Animal row among its {rowCount}");
        else
        {
            if (rows[at].ValueString != value)
                problems.Add($"the open card's row reads {rows[at].ValueString}, not {value}");
            if (StatsReportUtility.SelectedStatIndex != at)
                problems.Add($"the row is at {at} and the selection at {StatsReportUtility.SelectedStatIndex}");
        }

        List<StatDrawEntry> own = toy.SpecialDisplayStats().Where(IsAnimalRow).ToList();
        if (own.Count != 1)
            problems.Add($"the toy gives {own.Count} Animal rows");
        else
        {
            if (own[0].ValueString != value)
                problems.Add($"the toy's row reads {own[0].ValueString}, not {value}");
            List<Dialog_InfoCard.Hyperlink> links = own[0].GetHyperlinks(StatRequest.For(toy))?.ToList();
            if (race == null || links == null || links.Count != 1 || links[0].def != race)
                problems.Add($"the row links to {links?.Count ?? 0} card(s), not the one of {race?.defName ?? "no race"}");
        }

        var blank = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        blank.SetLook(default);
        if (blank.Look.IsValid || blank.SpecialDisplayStats().Any(IsAnimalRow))
            problems.Add("a blank toy has an Animal row");

        if (problems.Count > 0)
            return "FAIL " + string.Join("; ", problems);
        return $"PASS row \"{RowLabel}: {value}\" is row {at} of {rowCount} and selected, links to {race.defName}; a blank toy has none";
    }

    public static void ChangeAnimal()
    {
        string now = ValueFor(toy.Look);
        changedTo = ToyPool.AllLooks.FirstOrDefault(l => l.kind != null && l.kind != toy.Kind && ValueFor(l) != now);
        if (changedTo.IsValid)
            toy.SetLook(changedTo);
    }

    public static string CheckFollowed()
    {
        if (!changedTo.IsValid)
            return "FAIL no other animal in the pool to change to";
        string value = ValueFor(changedTo);
        List<StatDrawEntry> rows = CardRows();
        int at = RowIndex(rows);
        if (at < 0)
            return $"FAIL the open card has no Animal row among its {rows.Count} after the change";
        if (rows[at].ValueString != value)
            return $"FAIL the open card's row still reads {rows[at].ValueString} after the change to {value}";
        if (StatsReportUtility.SelectedStatIndex != at)
            return $"FAIL the row is at {at} and the selection at {StatsReportUtility.SelectedStatIndex} after the change";
        return $"PASS the open card's row reads {value} after the change, still selected";
    }

    private static string RowLabel => ((string)"PLT_ToyAnimal".Translate()).CapitalizeFirst();

    private static string ValueFor(ToyLook look) =>
        look.IsValid ? ToyUtility.LabelOf(look).CapitalizeFirst() : "none";

    private static bool IsAnimalRow(StatDrawEntry entry) => entry.stat == null && entry.LabelCap == RowLabel;

    private static List<StatDrawEntry> CardRows() =>
        CardRowsField?.GetValue(null) as List<StatDrawEntry> ?? new List<StatDrawEntry>();

    private static int RowIndex(List<StatDrawEntry> rows) => rows.FindIndex(IsAnimalRow);
}
#endif
