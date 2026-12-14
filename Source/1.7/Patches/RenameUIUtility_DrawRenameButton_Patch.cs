using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys.Patches;

// Points the inspect pane's rename button at the toy's own rename window.
//
// RenameUIUtility.DrawRenameButton(Rect rect, IRenameable renamable) (public static, void;
// 1.7.5028 rev893) is what MainTabWindow_Inspect.DoInspectPaneButtons calls for a single
// selected thing that is IRenameable and nothing more specific (a pawn, a storage building, a
// pen marker, a pilot console). It draws the rename icon with the "Rename" tooltip and opens
// Dialog_RenameBuildingStorage, a text box that refuses an empty name and any name a zone or
// storage group on the map has. The caller has already reserved the button's space in the
// header, and the class has an overload per kind of thing, so the patch names this one by its
// parameter types.
//
// For a toy the prefix draws the same icon in the same place and opens Dialog_RenameToy
// instead; for a relic toy it draws nothing, since the precept's name is the only one a relic
// shows. Anything else falls through to vanilla.
[HarmonyPatch(typeof(RenameUIUtility), nameof(RenameUIUtility.DrawRenameButton), typeof(Rect), typeof(IRenameable))]
public static class RenameUIUtility_DrawRenameButton_Patch
{
    public static bool Prefix(Rect rect, IRenameable renamable)
    {
        if (renamable is not PlushToy toy)
            return true;
        if (toy.IsRelic)
            return false;
        TooltipHandler.TipRegionByKey(rect, "PLT_RenameToy");
        if (Widgets.ButtonImage(rect, TexButton.Rename))
            Find.WindowStack.Add(new Dialog_RenameToy(toy));
        return false;
    }
}
