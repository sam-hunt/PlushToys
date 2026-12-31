using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace PlushToys.Tests;

public class ShaderTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    private static readonly string ShaderDir = Path.Combine(RepoRoot, "1.7", "Shaders");

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PlushToys.sln")))
                return dir.FullName;
        }
        throw new InvalidOperationException("PlushToys.sln not found above the test output folder");
    }

    // The game finds shader sources by bare file name across every mod, mod folders before its
    // own, so an unprefixed file here could shadow a vanilla shader for everyone.
    [Fact]
    public void EveryShaderFile_CarriesThePrefix()
    {
        var unprefixed = Directory.EnumerateFiles(ShaderDir, "*.glsl", SearchOption.AllDirectories)
            .Select(Path.GetFileName)
            .Where(name => !name!.StartsWith("PLT_", StringComparison.Ordinal))
            .ToList();
        Assert.True(unprefixed.Count == 0, "shader files without the PLT_ prefix: " + string.Join(", ", unprefixed));
    }

    // A ShaderDef naming a file that is not there only fails in the running game, on first use.
    [Fact]
    public void EveryShaderDef_NamesAFileThatExists()
    {
        var defDir = Path.Combine(RepoRoot, "1.7", "Defs", "ShaderDefs");
        var defs = Directory.EnumerateFiles(defDir, "*.xml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Root!.Elements("ShaderDef"))
            .ToList();
        Assert.NotEmpty(defs);
        foreach (var def in defs)
        {
            string defName = def.Element("defName")!.Value;
            var files = def.Element("shaderProgram")!.Elements()
                .Where(e => e.Name.LocalName.EndsWith("ShaderFileName", StringComparison.Ordinal))
                .Select(e => e.Value.Trim())
                .ToList();
            Assert.True(files.Count > 0, defName + " names no shader file");
            foreach (string file in files)
                Assert.True(File.Exists(Path.Combine(ShaderDir, file)), $"{defName} names {file}, which is not in 1.7/Shaders");
        }
    }

    // ToyShaders test-compiles the shaders it names on every load, and a toy is drawn with
    // one only once it has passed. A ShaderDef it does not name would go unchecked, and a
    // name with no ShaderDef would be reported as broken on every boot.
    [Fact]
    public void ToyShaders_NamesEveryShaderDef()
    {
        var defDir = Path.Combine(RepoRoot, "1.7", "Defs", "ShaderDefs");
        var defNames = Directory.EnumerateFiles(defDir, "*.xml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Root!.Elements("ShaderDef"))
            .Select(def => def.Element("defName")!.Value)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        string source = File.ReadAllText(Path.Combine(RepoRoot, "Source", "1.7", "Core", "ToyShaders.cs"));
        var named = Regex.Matches(source, "public const string \\w+ = \"(PLT_\\w+)\";")
            .Select(m => m.Groups[1].Value)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(named);
        Assert.Equal(defNames, named);
        var listed = Regex.Match(source, @"All = new\[\] \{([^}]*)\}");
        Assert.True(listed.Success, "ToyShaders.All not found");
        Assert.Equal(named.Count, listed.Groups[1].Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().Count());
    }

    // Every toy shader blends its edge and drops a fragment only where the shared test says
    // so (PLT_ToyCut): a bare discard at a threshold of its own would cut that shader's edge
    // out hard, or leave the empty part of the quad writing depth. A toy shader is one that
    // includes PLT_ToyInk.glsl.
    [Fact]
    public void EveryToyShader_DiscardsThroughTheSharedTest()
    {
        var discard = new Regex("^(.*)\\n\\s*discard;", RegexOptions.Multiline);
        var toyShaders = Directory.EnumerateFiles(ShaderDir, "*.frag.glsl", SearchOption.AllDirectories)
            .Select(file => (name: Path.GetFileName(file), source: File.ReadAllText(file).Replace("\r\n", "\n")))
            .Where(shader => shader.source.Contains("#include \"PLT_ToyInk.glsl\"", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(toyShaders);
        foreach (var (name, source) in toyShaders)
        {
            var guards = discard.Matches(source).Select(m => m.Groups[1].Value).ToList();
            Assert.True(guards.Count > 0, name + " never discards");
            foreach (string guard in guards)
                Assert.True(guard.Contains("PLT_ToyCut(", StringComparison.Ordinal), $"{name} discards on '{guard.Trim()}', not on PLT_ToyCut");
        }
    }

    // Every toy shader takes the point of the art to draw at the quad's middle from
    // _PLT_Centre, defaulting to the texture's own middle. One that left the uniform out, or
    // took a zero default, would still compile and would draw its art off-centre or pushed
    // off the quad, which only shows in the running game.
    [Fact]
    public void EveryToyShader_TakesItsCentreFromTheMaterial()
    {
        var declared = new Regex(@"vec4\s+_PLT_Centre\s*;\s*//\s*@default\s*=\s*vec4\(\s*0\.5\s*,\s*0\.5\s*,\s*0(\.0)?\s*,\s*0(\.0)?\s*\)");
        var toyShaders = Directory.EnumerateFiles(ShaderDir, "*.frag.glsl", SearchOption.AllDirectories)
            .Select(file => (name: Path.GetFileName(file), source: File.ReadAllText(file).Replace("\r\n", "\n")))
            .Where(shader => shader.source.Contains("#include \"PLT_ToyInk.glsl\"", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(toyShaders);
        foreach (var (name, source) in toyShaders)
        {
            Assert.True(declared.IsMatch(source), name + " declares no _PLT_Centre defaulting to vec4(0.5, 0.5, 0.0, 0.0)");
            Assert.True(Regex.IsMatch(source, @"PLT_ToyUv\([^;]*uMaterial\._PLT_Centre"), name + " does not hand uMaterial._PLT_Centre to PLT_ToyUv(");
        }
    }

    // Every toy shader takes the turn that levels leaning art from _PLT_Turn, defaulting to
    // no turn on a quad of the art's own size. A zero default would divide by zero and
    // collapse the art, which only shows in the running game.
    [Fact]
    public void EveryToyShader_TakesItsTurnFromTheMaterial()
    {
        var declared = new Regex(@"vec4\s+_PLT_Turn\s*;\s*//\s*@default\s*=\s*vec4\(\s*1(\.0)?\s*,\s*0(\.0)?\s*,\s*1(\.0)?\s*,\s*1(\.0)?\s*\)");
        var toyShaders = Directory.EnumerateFiles(ShaderDir, "*.frag.glsl", SearchOption.AllDirectories)
            .Select(file => (name: Path.GetFileName(file), source: File.ReadAllText(file).Replace("\r\n", "\n")))
            .Where(shader => shader.source.Contains("#include \"PLT_ToyInk.glsl\"", StringComparison.Ordinal))
            .ToList();
        Assert.NotEmpty(toyShaders);
        foreach (var (name, source) in toyShaders)
        {
            Assert.True(declared.IsMatch(source), name + " declares no _PLT_Turn defaulting to vec4(1.0, 0.0, 1.0, 1.0)");
            Assert.True(Regex.IsMatch(source, @"PLT_ToyUv\([^;]*uMaterial\._PLT_Turn"), name + " does not hand uMaterial._PLT_Turn to PLT_ToyUv(");
        }
    }

    // ToyFitTests mirrors the shader's turn in C# to check it against ToyFit, so the line it
    // mirrors must not change unnoticed.
    [Fact]
    public void TheShadersTurn_IsTheOneTheTestsMirror()
    {
        string source = File.ReadAllText(Path.Combine(ShaderDir, "PLT_ToyInk.glsl"));
        string line = "p = vec2(p.x * turn.x + p.y * turn.y, p.y * turn.x - p.x * turn.y) * turn.z;";
        string pattern = Regex.Escape(line).Replace("\\ ", "\\s*");
        Assert.True(Regex.IsMatch(source, pattern), "PLT_ToyInk.glsl no longer turns with: " + line);
    }

    // ToyOutline works the ink width out for the shader's split between the rim outside the
    // silhouette and the share drawn over the art's own outline, so the two numbers must agree.
    [Fact]
    public void RimOut_MirrorsTheShadersOutwardShare()
    {
        string source = File.ReadAllText(Path.Combine(ShaderDir, "PLT_ToyInk.glsl"));
        Match match = Regex.Match(source, @"const\s+float\s+PLT_RIM_OUT\s*=\s*([0-9]*\.?[0-9]+)\s*;");
        Assert.True(match.Success, "PLT_ToyInk.glsl declares no PLT_RIM_OUT");
        Assert.Equal(ToyOutline.RimOut, float.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 5);
    }

    // An include of one of our own files must resolve here; any other name is the game's.
    [Fact]
    public void EveryOwnInclude_Exists()
    {
        foreach (string file in Directory.EnumerateFiles(ShaderDir, "*.glsl", SearchOption.AllDirectories))
        {
            foreach (Match include in Regex.Matches(File.ReadAllText(file), "^\\s*#include\\s+\"([^\"]+)\"", RegexOptions.Multiline))
            {
                string name = include.Groups[1].Value;
                if (name.StartsWith("PLT_", StringComparison.Ordinal))
                    Assert.True(File.Exists(Path.Combine(ShaderDir, name)), $"{Path.GetFileName(file)} includes {name}, which is not in 1.7/Shaders");
            }
        }
    }
}
