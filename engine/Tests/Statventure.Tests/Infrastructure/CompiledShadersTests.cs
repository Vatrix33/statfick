using System.Text;
using Statventure.Tools.ShaderCompiler;

namespace Statventure.Tests.Infrastructure;

/// <summary>
/// A build never runs stale compiled shaders (GM2-P51; Docs/Renderer-3D.md, "The shaders' build"): the shader
/// compiler's rules (<c>Tools/ShaderCompiler/ShaderBuild.cs</c>: what is compiled again, by content; what is removed;
/// the manifest; one compile of a folder at a time), run here on scratch folders with a stand-in for ShaderC, and the
/// tests' check of the engine's embedded shaders (<see cref="CompiledShaders"/>) on this build and on planted
/// differences. The build's own part (the engine's project compiles them before it embeds them) and the test process
/// stopping on a difference are held by the task's runner (Docs/Game/Hero.md, "How it works", "The shaders' build").
/// </summary>
public sealed class CompiledShadersTests : IDisposable
{
    const string Settings = "stand-in 1";
    readonly string _root = Directory.CreateTempSubdirectory("statventure-shaders-").FullName;
    readonly List<string> _compiled = [];
    static readonly DateTime Long = new(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    string Source => Path.Combine(_root, "Source");
    string Bin => Path.Combine(_root, "Bin");

    public CompiledShadersTests()
    {
        Directory.CreateDirectory(Source);
        Put("common.glsl", "const float pi = 3.14;\n");
        Put("lines.glsl", "const float width = 1.8;\n");
        Put("mesh.vert", "#include \"common.glsl\"\nvoid main() { pi; }\n");
        Put("mesh.frag", "#include \"common.glsl\"\n#include \"lines.glsl\"\nvoid main() { width; }\n");
        Put("skin.comp", "void main() { skin(); }\n");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    void Put(string name, string text) => File.WriteAllText(Path.Combine(Source, name), text);

    /// <summary>ShaderC's stand-in: a stage's "SPIR-V" is its text with each include's text in place, nothing for a
    /// source with "#error" in it (a stage that doesn't compile).</summary>
    byte[]? Compile(string path)
    {
        lock (_compiled)
            _compiled.Add(Path.GetFileName(path));
        var text = new StringBuilder("spv:");
        foreach (var line in File.ReadAllLines(path))
        {
            if (line.Contains("#error"))
                return null;
            text.AppendLine(line.StartsWith("#include \"") ? File.ReadAllText(Path.Combine(Source, line[10..^1])) : line);
        }
        return Encoding.UTF8.GetBytes(text.ToString());
    }

    (int Built, int Current, int Failed, int Removed) Run(string settings = Settings, bool force = false)
    {
        _compiled.Clear();
        return ShaderBuild.Run(Source, Bin, settings, Compile, force, TextWriter.Null);
    }

    string BinaryOf(string stage) => Path.Combine(Bin, stage + ".spv");

    void Age()
    {
        foreach (var file in Directory.EnumerateFiles(Bin))
            File.SetLastWriteTimeUtc(file, Long);
    }

    IReadOnlyDictionary<string, byte[]> Binaries() =>
        Directory.EnumerateFiles(Bin, "*.spv").ToDictionary(f => Path.GetFileNameWithoutExtension(f), File.ReadAllBytes);

    string? Check() => ShaderBuild.Check(ShaderBuild.ReadSources(Source), File.ReadAllText(Path.Combine(Bin, ShaderBuild.ManifestName)), Binaries());

    [Fact]
    public void TheEngineEmbedsItsSourcesShaders()
    {
        // This build's engine: what the module initializer let through, held here as a test of its own.
        Assert.Null(CompiledShaders.Problem());
        var sources = ShaderBuild.ReadSources(TestPaths.ShaderSources);
        Assert.Equal(sources.Stages.Keys.Order(StringComparer.Ordinal), CompiledShaders.Binaries().Keys.Order(StringComparer.Ordinal));
        Assert.Contains("mesh.vert", sources.Stages.Keys);
        Assert.Contains("normals.comp", sources.Stages.Keys);
        Assert.NotEmpty(sources.Includes);
        var manifest = ShaderBuild.Parse(CompiledShaders.Manifest());
        Assert.NotNull(manifest);
        // The settings the binaries depend on beside their sources: the ShaderC package's version and the options.
        Assert.Matches(@"^shaderc [0-9][^ ]* Vulkan_1_3 Performance$", manifest.Compiler);
    }

    [Fact]
    public void AFolderWithNoBinariesGetsEveryStageAndAManifest()
    {
        Assert.Equal((3, 0, 0, 0), Run());
        Assert.Equal(["mesh.frag", "mesh.vert", "skin.comp"], _compiled.Order(StringComparer.Ordinal));
        Assert.Equal(Compile(Path.Combine(Source, "mesh.frag")), File.ReadAllBytes(BinaryOf("mesh.frag")));
        var manifest = ShaderBuild.Parse(File.ReadAllText(Path.Combine(Bin, ShaderBuild.ManifestName)))!;
        Assert.Equal(Settings, manifest.Compiler);
        Assert.Equal(["common.glsl", "lines.glsl"], manifest.Includes.Keys);
        Assert.Equal(ShaderBuild.HashOf(Path.Combine(Source, "lines.glsl")), manifest.Includes["lines.glsl"]);
        Assert.Equal((ShaderBuild.HashOf(Path.Combine(Source, "skin.comp"))!, ShaderBuild.HashOf(BinaryOf("skin.comp"))!), manifest.Stages["skin.comp"]);
        Assert.Null(Check());
    }

    [Fact]
    public void NothingChangedCompilesNothingAndWritesNothing()
    {
        Run();
        Age();
        Assert.Equal((0, 3, 0, 0), Run());
        Assert.Empty(_compiled);
        foreach (var file in Directory.EnumerateFiles(Bin, "*.*"))
            Assert.Equal(Long, File.GetLastWriteTimeUtc(file));
    }

    [Fact]
    public void ASourceThatChangedIsCompiledAgainAndOnlyIt()
    {
        Run();
        Put("skin.comp", "void main() { skin(); skin(); }\n");
        Assert.Equal((1, 2, 0, 0), Run());
        Assert.Equal(["skin.comp"], _compiled);
        Assert.Equal(Compile(Path.Combine(Source, "skin.comp")), File.ReadAllBytes(BinaryOf("skin.comp")));
        Assert.Null(Check());
    }

    [Fact]
    public void ASourceTouchedButTheSameIsNotCompiledAgain()
    {
        // By content, not by file times: a checkout touches files it didn't change.
        Run();
        File.SetLastWriteTimeUtc(Path.Combine(Source, "mesh.vert"), DateTime.UtcNow.AddMinutes(5));
        Assert.Equal((0, 3, 0, 0), Run());
    }

    [Fact]
    public void AnIncludeThatChangedCompilesEveryStageAndRewritesOnlyTheBinariesThatChanged()
    {
        Run();
        Age();
        Put("lines.glsl", "const float width = 3.0;\n");
        Assert.Equal((3, 0, 0, 0), Run());
        Assert.Equal(Compile(Path.Combine(Source, "mesh.frag")), File.ReadAllBytes(BinaryOf("mesh.frag")));
        Assert.NotEqual(Long, File.GetLastWriteTimeUtc(BinaryOf("mesh.frag")));
        // mesh.vert and skin.comp don't include it: the same bytes, left as they were (the engine's build stays incremental).
        Assert.Equal(Long, File.GetLastWriteTimeUtc(BinaryOf("mesh.vert")));
        Assert.Equal(Long, File.GetLastWriteTimeUtc(BinaryOf("skin.comp")));
        Assert.Null(Check());
    }

    [Fact]
    public void ABinaryThatIsntTheCompiledOneIsCompiledAgainHoweverNewItIs()
    {
        // The trap of 2026-12-02/03: a binary older in content than its source, newer on disk (a copy, a checkout).
        Run();
        var good = File.ReadAllBytes(BinaryOf("mesh.vert"));
        File.WriteAllBytes(BinaryOf("mesh.vert"), Encoding.UTF8.GetBytes("spv:an older mesh.vert"));
        File.SetLastWriteTimeUtc(BinaryOf("mesh.vert"), DateTime.UtcNow.AddHours(1));
        Assert.Equal((1, 2, 0, 0), Run());
        Assert.Equal(["mesh.vert"], _compiled);
        Assert.Equal(good, File.ReadAllBytes(BinaryOf("mesh.vert")));
    }

    [Fact]
    public void ANewStageIsCompiled()
    {
        Run();
        Put("water.frag", "void main() { water(); }\n");
        Assert.Equal((1, 3, 0, 0), Run());
        Assert.Equal(["water.frag"], _compiled);
        Assert.Equal(Compile(Path.Combine(Source, "water.frag")), File.ReadAllBytes(BinaryOf("water.frag")));
        Assert.Null(Check());
    }

    [Fact]
    public void AMissingBinaryIsCompiledAgain()
    {
        Run();
        File.Delete(BinaryOf("skin.comp"));
        Assert.Equal((1, 2, 0, 0), Run());
        Assert.True(File.Exists(BinaryOf("skin.comp")));
    }

    [Fact]
    public void BinariesWithNoManifestOrOtherSettingsAreAllCompiledAgain()
    {
        // A Shaders/Bin from before GM2-P51 has binaries and no manifest: none of them is known to be its source's.
        Run();
        File.Delete(Path.Combine(Bin, ShaderBuild.ManifestName));
        Assert.Equal((3, 0, 0, 0), Run());
        Assert.Equal((3, 0, 0, 0), Run("stand-in 2"));
        File.WriteAllText(Path.Combine(Bin, ShaderBuild.ManifestName), "compiler stand-in 2\nnot a line of a manifest\n");
        Assert.Equal((3, 0, 0, 0), Run("stand-in 2"));
        Assert.Equal((3, 0, 0, 0), Run("stand-in 2", force: true));
        Assert.Equal((0, 3, 0, 0), Run("stand-in 2"));
    }

    [Fact]
    public void AStageThatIsGoneLosesItsBinaryAndItsRecord()
    {
        Run();
        File.Delete(Path.Combine(Source, "skin.comp"));
        Assert.Equal((0, 2, 0, 1), Run());
        Assert.False(File.Exists(BinaryOf("skin.comp")));
        Assert.DoesNotContain("skin.comp", ShaderBuild.Parse(File.ReadAllText(Path.Combine(Bin, ShaderBuild.ManifestName)))!.Stages.Keys);
        Assert.Null(Check());
    }

    [Fact]
    public void AStageThatDoesntCompileLosesItsBinaryUntilItDoes()
    {
        Run();
        Put("skin.comp", "void main() { #error }\n");
        Assert.Equal((0, 2, 1, 0), Run());
        Assert.False(File.Exists(BinaryOf("skin.comp")));
        Assert.DoesNotContain("skin.comp", ShaderBuild.Parse(File.ReadAllText(Path.Combine(Bin, ShaderBuild.ManifestName)))!.Stages.Keys);
        Assert.Equal((0, 2, 1, 0), Run());
        Put("skin.comp", "void main() { skin(); }\n");
        Assert.Equal((1, 2, 0, 0), Run());
        Assert.Null(Check());
    }

    [Fact]
    public async Task OneCompileOfAFolderAtATime()
    {
        using var entered = new ManualResetEventSlim();
        using var gate = new ManualResetEventSlim();
        var first = Task.Run(() => ShaderBuild.Run(Source, Bin, Settings, path =>
        {
            entered.Set();
            gate.Wait(TimeSpan.FromSeconds(30));
            return Compile(path);
        }, false, TextWriter.Null));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(30)));
        var second = Task.Run(() => ShaderBuild.Run(Source, Bin, Settings, Compile, false, TextWriter.Null));
        Thread.Sleep(500);
        Assert.False(second.IsCompleted, "a second compile ran while the first held the folder");
        gate.Set();
        Assert.Equal((3, 0, 0, 0), await first);
        // It waited, then found the first's binaries current.
        Assert.Equal((0, 3, 0, 0), await second);
    }

    [Fact]
    public void TwoStagesOfOneNameAreRefused()
    {
        Directory.CreateDirectory(Path.Combine(Source, "more"));
        File.WriteAllText(Path.Combine(Source, "more", "skin.comp"), "void main() {}\n");
        Assert.Throws<InvalidOperationException>(() => ShaderBuild.ReadSources(Source));
    }

    [Fact]
    public void AManifestReadsBackAsWritten()
    {
        var manifest = new ShaderBuild.Manifest("shaderc 1.2 Vulkan_1_3 Performance",
            new Dictionary<string, string> { ["b.glsl"] = "22", ["a.glsl"] = "11" },
            new Dictionary<string, (string, string)> { ["z.frag"] = ("33", "44"), ["m.vert"] = ("55", "66") });
        var text = ShaderBuild.Write(manifest);
        var read = ShaderBuild.Parse(text)!;
        Assert.Equal(manifest.Compiler, read.Compiler);
        Assert.Equal(manifest.Includes.OrderBy(p => p.Key), read.Includes.OrderBy(p => p.Key));
        Assert.Equal(manifest.Stages.OrderBy(p => p.Key), read.Stages.OrderBy(p => p.Key));
        Assert.Equal(text, ShaderBuild.Write(read));
        Assert.Null(ShaderBuild.Parse(null));
        Assert.Null(ShaderBuild.Parse("include a.glsl 11\n"));
        Assert.Null(ShaderBuild.Parse(text + "stage z.frag 33\n"));
        Assert.Null(ShaderBuild.Parse(text + "stage z.frag 77 88\n"));
    }

    [Fact]
    public void TheCheckPassesTheBinariesCompiledFromTheSources()
    {
        Run();
        Assert.Null(Check());
    }

    [Fact]
    public void TheCheckNamesASourceThatChangedSinceTheBuild()
    {
        Run();
        Put("mesh.vert", "#include \"common.glsl\"\nvoid main() { pi; pi; }\n");
        var problem = Check();
        Assert.NotNull(problem);
        Assert.StartsWith("The engine's compiled shaders aren't its sources' (mesh.vert changed).", problem);
        // What to do, and why it matters.
        Assert.Contains("dotnet build", problem);
        Assert.Contains("Tools/Scripts/build.sh", problem);
        Assert.Contains("--no-build", problem);
        Assert.Contains("GM2-P51", problem);
    }

    [Fact]
    public void TheCheckNamesAnIncludeThatChangedCameOrWent()
    {
        Run();
        Put("lines.glsl", "const float width = 3.0;\n");
        Assert.Contains("(lines.glsl changed)", Check());
        Put("lines.glsl", "const float width = 1.8;\n");
        Assert.Null(Check());
        Put("more.glsl", "\n");
        Assert.Contains("(more.glsl is new)", Check());
        File.Delete(Path.Combine(Source, "more.glsl"));
        File.Delete(Path.Combine(Source, "lines.glsl"));
        Assert.Contains("(lines.glsl is gone)", Check());
    }

    [Fact]
    public void TheCheckNamesAStageThatCameOrWent()
    {
        Run();
        Put("water.frag", "void main() {}\n");
        Assert.Contains("(water.frag is new)", Check());
        File.Delete(Path.Combine(Source, "water.frag"));
        File.Delete(Path.Combine(Source, "skin.comp"));
        Assert.Contains("(skin.comp is gone)", Check());
    }

    [Fact]
    public void TheCheckNamesABinaryThatIsntTheCompiledOneOrIsMissingOrHasNoSource()
    {
        Run();
        var sources = ShaderBuild.ReadSources(Source);
        var manifest = File.ReadAllText(Path.Combine(Bin, ShaderBuild.ManifestName));
        var binaries = new Dictionary<string, byte[]>(Binaries()) { ["mesh.frag"] = Encoding.UTF8.GetBytes("spv:an older mesh.frag") };
        Assert.Contains("(mesh.frag.spv isn't the binary compiled from it)", ShaderBuild.Check(sources, manifest, binaries));
        binaries.Remove("mesh.frag");
        Assert.Contains("(mesh.frag.spv isn't embedded)", ShaderBuild.Check(sources, manifest, binaries));
        binaries = new Dictionary<string, byte[]>(Binaries()) { ["old.frag"] = [1, 2, 3] };
        Assert.Contains("(old.frag.spv has no source)", ShaderBuild.Check(sources, manifest, binaries));
    }

    [Fact]
    public void TheCheckRefusesAnEngineWithNoReadableManifest()
    {
        Run();
        var sources = ShaderBuild.ReadSources(Source);
        Assert.Contains("(the engine embeds no shader manifest)", ShaderBuild.Check(sources, null, Binaries()));
        Assert.Contains("(the engine's shader manifest can't be read)", ShaderBuild.Check(sources, "stage x", Binaries()));
    }
}
