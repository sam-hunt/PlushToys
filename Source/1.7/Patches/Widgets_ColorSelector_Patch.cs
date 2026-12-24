using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys.Patches;

// Shows a toy as itself on the styling station's apparel colour tab, with its ribbon in the
// colour being picked, and offers it the pastels a new toy's ribbon is rolled from.
//
// Dialog_StylingStation.DrawApparelColor (1.7.5041 rev1065) lists every worn apparel that has
// a CompColorable, the toy included, and for each calls
// Widgets.ColorSelector(Rect rect, ref Color color, List<Color> colors, out float height,
// Texture icon, int colorSize, int colorPadding, Action<Color, Rect> extraOnGUI) (public
// static, bool; the only overload) with the def's icon, Widgets.GetIconFor(def, stuff, style).
// ColorSelector draws that icon whole in the picked colour, in a square of four colour boxes
// 5 px inside rect, and lays its palette out beside it whenever the icon is not null. That
// suits a garment, which takes its colour all over. A toy takes it on the ribbon alone, and
// the def's icon is a stand-in for no animal in particular.
//
// Nothing there is per thing, so the prefix finds the toy the long way: the icon is the toy
// def's (a pawn holds at most one toy), and the open styling station's pawn holds it. It
// draws the toy in the icon's square with its ribbon in the picked colour, then swaps the
// icon for a clear texture, so vanilla draws nothing over it and still leaves the square
// free. A relic whose style has an icon of its own is not matched and keeps vanilla's row,
// and so does any other caller that passes the def's icon. The row vanilla draws for
// apparel the pawn may not recolour (locked by a quest) does not come through here.
//
// The pastels. The list every row is handed is the station's one list for all apparel
// (Dialog_StylingStation.AllColors: the pawn's ideoligion colour and every ColorDef of type
// Ideo or Misc, sorted), and no colour in the game's own is near a pastel, so a toy dyed
// once could never be dyed back. The prefix hands the toy's row a list of its own, the
// station's with ToyRibbon.Pastels after it, while the "Pastel ribbon colors at styling
// stations" setting is on. After and not before, so every colour the station has stays in
// the place it has on the rows of the pawn's clothes above and below. ColorSelector wraps
// its boxes to the row's width, 17 to a line in the station's window, and the station's
// row has room for three lines, so the game's 36 colours and the five pastels end part way
// along the third. The list is refilled on every call, cheaper than knowing when the
// station's has changed, and is one list for every caller: main thread only, as all GUI
// is.
//
// Rejected: the pastels as ColorDefs of type Misc, which the station would list with no
// code. It lists them for every garment, pawn generation picks favourite colours from the
// same defs (PawnGenerator, Pawn_StoryTracker), and the hair colours take any ColorDef that
// does not opt out.
[HarmonyPatch(typeof(Widgets), nameof(Widgets.ColorSelector))]
public static class Widgets_ColorSelector_Patch
{
    // ColorSelector's own inset for its icon.
    private const float IconInset = 5f;

    // Null when the game no longer has the field as named and typed here (StationPawnField),
    // and the class is then not patched at all (Prepare).
    private static readonly AccessTools.FieldRef<Dialog_StylingStation, Pawn> StationPawn = StationPawnField();

    // The colours the toy's row was last handed: the station's, then the pastels. Public for
    // the visual probe's check (Probe_Ribbon).
    private static readonly List<Color> rowColors = new List<Color>();

    public static IReadOnlyList<Color> RowColors => rowColors;

    // Harmony asks before it patches and skips the class on a no, so a station whose pawn
    // cannot be read costs the toy its row and nothing else: the prefix runs for every colour
    // selector in the game, and a throw from it would break them all.
    public static bool Prepare() => StationPawn != null;

    // A reference to the station's private pawn field, or null with a warning when the game
    // has none of that name and type. Run from the type initializer, which Prepare sets off
    // inside ModInit's catch; a throw from there would come back out of every later use of
    // the class.
    private static AccessTools.FieldRef<Dialog_StylingStation, Pawn> StationPawnField()
    {
        try
        {
            return AccessTools.FieldRefAccess<Dialog_StylingStation, Pawn>("pawn");
        }
        catch (Exception e)
        {
            Log.Warning("[Plush Toys] Dialog_StylingStation.pawn could not be read, so the styling station shows a plush toy "
                + $"as any other apparel, with no ribbon in the picked colour and no pastels: {e.Message}");
            return null;
        }
    }

    public static void Prefix(Rect rect, ref Color color, ref List<Color> colors, ref Texture icon, int colorSize)
    {
        if (icon == null || icon != PLT_DefOf.PLT_PlushToy.uiIcon)
            return;
        Dialog_StylingStation station = Find.WindowStack?.WindowOfType<Dialog_StylingStation>();
        PlushToy toy = station == null ? null : StationPawn(station).HeldToy();
        if (toy == null)
            return;
        float side = colorSize * 4;
        ToyGraphics.DrawIcon(new Rect(rect.x + IconInset, rect.y + IconInset, side, side), toy, ribbon: color);
        icon = BaseContent.ClearTex;
        if (colors != null && PlushToysMod.Settings.pastelRibbonColors)
            colors = WithPastels(colors);
    }

    // The station's colours with every pastel it does not already have after them.
    private static List<Color> WithPastels(List<Color> station)
    {
        rowColors.Clear();
        rowColors.AddRange(station);
        foreach (Color pastel in ToyRibbon.Pastels)
        {
            bool listed = false;
            foreach (Color known in station)
            {
                if (known.IndistinguishableFrom(pastel))
                {
                    listed = true;
                    break;
                }
            }
            if (!listed)
                rowColors.Add(pastel);
        }
        return rowColors;
    }
}
