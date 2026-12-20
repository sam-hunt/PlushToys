using UnityEngine;

namespace PlushToys;

// What the animal picker edits (Dialog_ChooseAnimal) and the Choose animal gizmo stands on
// (Command_ChooseAnimal): a toy (PlushToy), or the unfinished toy a crafter is still working
// on (UnfinishedPlushToy).
public interface IToyDesign
{
    ToyLook Look { get; }

    // The colour of the ribbon the toy has, or will have once it is finished.
    Color RibbonColor { get; }

    // Thing.Destroyed: the picker pauses the game, but a thing can still go while it is open
    // (a dev tool), and a look is never written to one that has.
    bool Destroyed { get; }

    // True while the player may change the animal.
    bool CanChooseAnimal { get; }

    // True while the settings alone allow it, without god mode, whose gizmo is labelled as
    // a dev one.
    bool AnimalChangeAllowed { get; }

    void SetLook(ToyLook look);

    // Draws the toy large, for a button: the animal it is now.
    void DrawDesignIcon(Rect rect, float scale, bool grayscale);
}
