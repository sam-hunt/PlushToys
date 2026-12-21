using UnityEngine;

namespace PlushToys;

// What the animal picker edits (Dialog_ChooseAnimal): a toy (PlushToy), the unfinished toy a
// crafter is still working on (UnfinishedPlushToy), or the bill that names the animal its
// toys are started as (Bill_PlushToy).
public interface IToyDesign
{
    ToyLook Look { get; }

    // The colour of the ribbon the picker's cells show: the one the toy has or will have
    // once it is finished, or a stand-in for a bill, whose toys each roll their own.
    Color RibbonColor { get; }

    // True once the thing or the bill is gone. The picker pauses the game, but either can
    // still go while it is open (a dev tool), and a look is never written to one that has.
    bool Destroyed { get; }

    void SetLook(ToyLook look);
}

// A thing that carries the Choose animal gizmo (Command_ChooseAnimal): a toy or an
// unfinished toy.
public interface IToyDesignThing : IToyDesign
{
    // True while the player may change the animal.
    bool CanChooseAnimal { get; }

    // True while the settings alone allow it, without god mode, whose gizmo is labelled as
    // a dev one.
    bool AnimalChangeAllowed { get; }

    // Draws the toy large, for a button: the animal it is now.
    void DrawDesignIcon(Rect rect, float scale, bool grayscale);
}
