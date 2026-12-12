using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace PlushToys.Tests;

public class LoadFolderTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PlushToys.sln")))
                return dir.FullName;
        }
        throw new InvalidOperationException("PlushToys.sln not found above the test output folder");
    }

    // The game keys every Defs/ and Patches/ file by its path relative to the load root and
    // keeps only one file per key across a mod's roots, so two roots holding the same
    // root-relative path silently lose one of them. Checked per version block in LoadFolders.xml.
    [Fact]
    public void NoTwoLoadRoots_ShareADefOrPatchPath()
    {
        var loadFolders = XDocument.Load(Path.Combine(RepoRoot, "LoadFolders.xml"));
        foreach (var version in loadFolders.Root!.Elements())
        {
            var roots = version.Elements("li").Select(li => li.Value.Trim().Trim('/')).ToList();
            Assert.NotEmpty(roots);
            var shared = roots
                .SelectMany(root =>
                {
                    var rootDir = Path.Combine(RepoRoot, root);
                    return new[] { "Defs", "Patches" }
                        .Select(folder => Path.Combine(rootDir, folder))
                        .Where(Directory.Exists)
                        .SelectMany(dir => Directory.EnumerateFiles(dir, "*.xml", SearchOption.AllDirectories))
                        .Select(file => (root, path: Path.GetRelativePath(rootDir, file).Replace('\\', '/')));
                })
                .GroupBy(f => f.path, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => $"{g.Key} in {string.Join(" and ", g.Select(f => f.root.Length == 0 ? "/" : f.root))}")
                .ToList();
            Assert.True(shared.Count == 0, $"{version.Name.LocalName}: load roots share {string.Join("; ", shared)}");
        }
    }
}
