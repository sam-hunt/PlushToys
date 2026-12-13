using UnityEngine;
using Verse;

namespace PlushToys;

// The mod's own UI textures. The attribute keeps the first resolve on the main thread during
// CallAll. Mod-shipped textures are destroyed by an in-process play-data reload (a main-menu
// language switch) while this type's initializer never runs again, so the texture is
// re-resolved through a getter with a Unity-null check (`==`, never `??`). The rename icon is
// vanilla's and persists, so it is read straight from TexButton.
[StaticConstructorOnStartup]
public static class PLT_Textures
{
    private const string ChooseAnimalPath = "PlushToys/UI/ChooseAnimal";

    private static Texture2D chooseAnimal;

    static PLT_Textures()
    {
        chooseAnimal = ContentFinder<Texture2D>.Get(ChooseAnimalPath);
    }

    public static Texture2D ChooseAnimal
    {
        get
        {
            if (chooseAnimal == null)
                chooseAnimal = ContentFinder<Texture2D>.Get(ChooseAnimalPath);
            return chooseAnimal;
        }
    }

    public static Texture2D Rename => TexButton.Rename;
}
