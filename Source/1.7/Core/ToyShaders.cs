using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using Verse;
using Waylith.Rendering;

namespace PlushToys;

// Whether the game can draw with the toy shaders, found out once per play-data load
// (Startup.Run), before any toy material is built. While one of them is broken every toy is
// drawn without the toy shaders, as under the "Use plain shaders" setting
// (ToyGraphics.PlainShaders): each face with its animal's own material and the ribbon under
// Cutout. All of them and not only the toys of the broken shader, so that toys do not lie
// inked and faint side by side, and so that the setting's row can say what happened: it
// is shown ticked and locked (PlushToysSettings.Window.cs). Without this a broken toy
// shader draws every toy that uses it as a solid magenta quad.
//
// Decompile-verified on 1.7.5041 rev1065, in Waylith.dll but for the first. A ShaderDef's
// shader is never null and never unsupported, whatever became of its source
// (ShaderDatabase.TryLoadShader, UnityEngine.Shader.CreateLateBound), so nothing on the
// Unity side of the API says a shader is broken. The engine knows it in three places, and
// each is asked here as the engine asks itself:
//
//   not registered      ShaderRegistry.TryResolve fails, and a material of the shader is
//                       drawn with the engine's default shader (ShaderRegistry.Resolve).
//   interface errors    Shader.HasErrors, set when the def is registered
//                       (ShaderDefRegistry.RegisterAll, which PlayDataLoader runs before the
//                       static constructors): the uniforms or the vertex inputs did not
//                       parse, or the fragment stage reads what the vertex stage does not
//                       write. MeshPipelineCache.GetOrCreatePipeline draws such a shader
//                       magenta without compiling it.
//   compile failure     The source is compiled to SPIR-V when a pipeline first needs it
//                       (ShaderModuleCache.GetOrCreateFragmentShader), and a failure is
//                       kept in a private set and drawn magenta. The compile itself is
//                       RuntimeShaderCompiler.Compile, which needs no graphics device and
//                       throws on a failure, so the same call is made here, on the source
//                       ShaderSourceLoader.ReadShaderSource hands the engine (includes
//                       expanded) and under the engine's own name for it
//                       (ShaderModuleCache.BuildVariantSource). The engine keeps compiled
//                       SPIR-V on disk by source and name, so this call and the engine's
//                       own share one entry: after the first boot on a source the check is
//                       a read of that entry. On that first boot the two may each compile
//                       it, since the engine compiles every registered shader in the
//                       background once the first load is done (ShaderWarmup, once per
//                       process and not when the game runs headless).
//
// The compile is the same on every machine: it is the game's own compiler turning text into
// SPIR-V, with no graphics driver in it. What differs from one player to the next is the
// text. A game update can change what a fragment shader is handed or a file the toy shaders
// include (MaskGate.glsl), and another mod can ship a file of the same name as an include,
// which the game then reads in its place.
//
// Not caught: a variant of a shader that fails where the plain one compiles (the engine
// adds a define for an instanced draw, for a second colour target and for each keyword, to
// a source that mentions one, and neither the toy shaders nor MaskGate.glsl mention any),
// the vertex stage, which is the engine's own default and every Cutout's, and a driver
// that turns down the compiled module or the finished pipeline. The "Use plain shaders"
// setting is for those (ToyGraphics.PlainShaders).
//
// FOOTGUN: this is the one file that names engine types, which an update of the game may
// move, rename or close off with no notice. A member that is gone or no longer public
// throws a MemberAccessException (MissingMethodException, MethodAccessException and their
// like) and a type that is gone a TypeLoadException, where it is first reached, so
// everything that touches the engine sits in FaultOf and CompileFault, which are never
// inlined, and Check takes either exception to mean the check could not be made: the
// shaders are then taken to work, and the setting is what is left. The catches in those two
// must keep letting both through (IsFault), or a renamed method would read as a shader that
// failed to compile.
public static class ToyShaders
{
    public const string Cutout = "PLT_ToyCutout";
    public const string CutoutComplex = "PLT_ToyCutoutComplex";
    public const string CutoutSkin = "PLT_ToyCutoutSkin";

    // Every toy shader, by its ShaderDef's name (Defs/ShaderDefs).
    public static readonly IReadOnlyList<string> All = new[] { Cutout, CutoutComplex, CutoutSkin };

    private static readonly HashSet<string> broken = new HashSet<string>();

    // True while the last check found a toy shader the game cannot draw with. False when
    // every one passed, when the check could not be made and before any check.
    public static bool AnyBroken => broken.Count > 0;

    // Checks every toy shader again. One error per broken shader, on every load.
    public static void Check()
    {
        broken.Clear();
        foreach (string defName in All)
        {
            string fault;
            try
            {
                fault = FaultOf(defName);
            }
            catch (Exception e) when (!IsFault(e))
            {
                Log.Warning("[Plush Toys] Could not check the toy shaders on this version of the game, so they are taken "
                    + "to work. If toys are drawn as solid magenta shapes, turn on \"Use plain shaders\" in the mod's "
                    + $"settings. {e.GetType().Name}: {e.Message}");
                return;
            }
            if (fault == null)
                continue;
            broken.Add(defName);
            Log.Error($"[Plush Toys] The game cannot draw with the toy shader {defName}, so every toy is drawn with its "
                + $"animal's own shader, as under \"Use plain shaders\": {fault}");
        }
    }

    // What is wrong with a toy shader, or null when the game can draw with it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static string FaultOf(string defName)
    {
        if (!ShaderRegistry.TryResolve(defName, out Shader shader))
            return "the game has not registered it.";
        if (shader.HasErrors)
        {
            string errors = string.Join(" ", shader.ConfigErrors());
            return errors.Length > 0 ? errors : "its uniforms or its vertex inputs could not be read.";
        }
        string file = shader.FragmentShaderFileName;
        string source;
        try
        {
            source = ShaderSourceLoader.ReadShaderSource(file);
        }
        catch (Exception e) when (IsFault(e))
        {
            return e.Message;
        }
        return CompileFault(source, EngineSourceName(file));
    }

    // What the game's compiler says of a fragment shader's source, or null when it compiles.
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static string CompileFault(string source, string sourceName)
    {
        try
        {
            RuntimeShaderCompiler.Compile(source, sourceName, "main", RuntimeShaderLanguage.Glsl, RuntimeShaderStage.Fragment);
            return null;
        }
        catch (Exception e) when (IsFault(e))
        {
            return e.Message;
        }
    }

    // Anything thrown while a shader is read or compiled is a fault of the shader (a file
    // that cannot be found or read is as broken as one that does not compile) but the two
    // exceptions of the header's FOOTGUN.
    private static bool IsFault(Exception e) => e is not (MemberAccessException or TypeLoadException);

    // The name the engine compiles a fragment shader file under when it adds no define to
    // the source: "Mesh.", the file's name without its two extensions, ".frag". Any name
    // would compile; this one makes the check and the engine share a cache entry.
    internal static string EngineSourceName(string fileName) =>
        "Mesh." + Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(fileName)) + ".frag";
}
