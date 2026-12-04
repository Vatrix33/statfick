// The engine's compiled shaders and what they were compiled from (GM2-P51; Docs/Renderer-3D.md, "The shaders'
// build"). The compiler (Program.cs) runs as part of every build of the engine, before the binaries are embedded; this
// file is its bookkeeping, without ShaderC, so the tests link it too: they check the engine's embedded shaders against
// the repo's sources with it (Tests/Statventure.Tests/Infrastructure/CompiledShaders.cs).
//
// The output folder holds one <stage>.spv per stage (*.vert, *.frag, *.comp in the source folder; *.glsl files are
// includes) and manifest.txt, which pairs each binary's SHA-256 with its source's, under the includes' hashes and the
// compiler's settings as they were. A stage is compiled again when its binary is missing, or its source, its binary,
// any include or the settings differ from the manifest: by content, never by file times (a checkout or a copy can leave
// a binary newer than a source it doesn't belong to). A binary whose stage is gone is removed, a stage that fails
// loses its binary, and a binary or the manifest is only rewritten when its bytes change (the engine's build stays
// incremental). One compile of a folder at a time: a lock file in it.
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace Statventure.Tools.ShaderCompiler;

static class ShaderBuild
{
    /// <summary>The manifest's file name in the output folder (the engine embeds it as Statventure.Shaders.manifest.txt).</summary>
    public const string ManifestName = "manifest.txt";

    /// <summary>The lock file's name in the output folder.</summary>
    public const string LockName = ".lock";

    /// <summary>The source extensions that are stages, each compiled to &lt;file name&gt;.spv.</summary>
    public static readonly IReadOnlyList<string> StageExtensions = [".vert", ".frag", ".comp"];

    /// <summary>The source extension of includes (compiled into every stage that includes them).</summary>
    public const string IncludeExtension = ".glsl";

    /// <summary>
    /// The sources' hashes: each stage by its file name (the binary's name less ".spv"), each include by its path in
    /// the folder ('/' between folders).
    /// </summary>
    public sealed record Sources(IReadOnlyDictionary<string, string> Stages, IReadOnlyDictionary<string, string> Includes, IReadOnlyDictionary<string, string> Paths);

    /// <summary>What the output folder's binaries were compiled from: the settings, the includes, and each stage's
    /// source and binary hashes.</summary>
    public sealed record Manifest(string Compiler, IReadOnlyDictionary<string, string> Includes, IReadOnlyDictionary<string, (string Source, string Binary)> Stages);

    public static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    public static string? HashOf(string path) => File.Exists(path) ? Hash(File.ReadAllBytes(path)) : null;

    /// <summary>The sources in a folder (all of its folders; stages by file name, as their binaries are named).</summary>
    public static Sources ReadSources(string folder)
    {
        var stages = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var includes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var paths = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            var extension = Path.GetExtension(path);
            if (StageExtensions.Contains(extension))
            {
                var name = Path.GetFileName(path);
                if (!stages.TryAdd(name, HashOf(path)!))
                    throw new InvalidOperationException($"two shader stages are named {name} (their binaries would be one file)");
                paths[name] = path;
            }
            else if (extension == IncludeExtension)
                includes[Path.GetRelativePath(folder, path).Replace('\\', '/')] = HashOf(path)!;
        }
        return new Sources(stages, includes, paths);
    }

    public static string Write(Manifest manifest)
    {
        var text = new StringBuilder();
        text.Append("# The engine's compiled shaders: what each binary here was compiled from (written by Tools/ShaderCompiler;\n");
        text.Append("# Docs/Renderer-3D.md, \"The shaders' build\"). Embedded with the binaries; the tests hold it to the sources.\n");
        text.Append("compiler ").Append(manifest.Compiler).Append('\n');
        foreach (var (name, hash) in manifest.Includes.OrderBy(p => p.Key, StringComparer.Ordinal))
            text.Append("include ").Append(name).Append(' ').Append(hash).Append('\n');
        foreach (var (name, (source, binary)) in manifest.Stages.OrderBy(p => p.Key, StringComparer.Ordinal))
            text.Append("stage ").Append(name).Append(' ').Append(source).Append(' ').Append(binary).Append('\n');
        return text.ToString();
    }

    /// <summary>A manifest's text read back; null when it isn't one (then nothing in its folder counts as current).</summary>
    public static Manifest? Parse(string? text)
    {
        if (text is null)
            return null;
        string? compiler = null;
        var includes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var stages = new SortedDictionary<string, (string, string)>(StringComparer.Ordinal);
        foreach (var line in text.Split('\n'))
        {
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            if (line.StartsWith("compiler ", StringComparison.Ordinal) && compiler is null)
            {
                compiler = line["compiler ".Length..];
                continue;
            }
            var parts = line.Split(' ');
            if (parts is ["include", var include, var hash] && includes.TryAdd(include, hash))
                continue;
            if (parts is ["stage", var stage, var source, var binary] && stages.TryAdd(stage, (source, binary)))
                continue;
            return null;
        }
        return compiler is null ? null : new Manifest(compiler, includes, stages);
    }

    static bool SameIncludes(IReadOnlyDictionary<string, string> a, IReadOnlyDictionary<string, string> b) =>
        a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var hash) && hash == p.Value);

    /// <summary>
    /// The stages to compile: those whose binary isn't the one the manifest pairs with their source as it is now (every
    /// stage when the manifest is missing, or the includes or the compiler's settings differ).
    /// </summary>
    public static IReadOnlyList<string> Stale(Sources sources, Manifest? manifest, string compiler, Func<string, string?> binaryHash)
    {
        var all = manifest is null || manifest.Compiler != compiler || !SameIncludes(manifest.Includes, sources.Includes);
        return [.. sources.Stages.Where(stage => all
            || !manifest!.Stages.TryGetValue(stage.Key, out var recorded)
            || recorded.Source != stage.Value
            || binaryHash(stage.Key) is not { } binary
            || recorded.Binary != binary).Select(stage => stage.Key)];
    }

    /// <summary>Compiles a source folder's stages into an output folder as the rules above say. `compile` gives a stage's
    /// SPIR-V from its source's path, or null when it fails (it reports why itself).</summary>
    public static (int Built, int Current, int Failed, int Removed) Run(string sourceFolder, string outputFolder, string compiler, Func<string, byte[]?> compile, bool force, TextWriter log)
    {
        Directory.CreateDirectory(outputFolder);
        using var held = Lock(outputFolder, log);
        var sources = ReadSources(sourceFolder);
        var manifestPath = Path.Combine(outputFolder, ManifestName);
        var oldText = File.Exists(manifestPath) ? File.ReadAllText(manifestPath) : null;
        var manifest = Parse(oldText);
        string BinaryPath(string stage) => Path.Combine(outputFolder, stage + ".spv");
        IReadOnlyList<string> stale = force ? [.. sources.Stages.Keys] : Stale(sources, manifest, compiler, stage => HashOf(BinaryPath(stage)));

        var stages = new SortedDictionary<string, (string, string)>(StringComparer.Ordinal);
        int built = 0, failed = 0, removed = 0;
        foreach (var (stage, source) in sources.Stages)
        {
            var output = BinaryPath(stage);
            if (!stale.Contains(stage))
            {
                stages[stage] = (source, HashOf(output)!);
                continue;
            }
            var bytes = compile(sources.Paths[stage]);
            if (bytes is null)
            {
                // A binary that isn't its source's must not lie here to be embedded.
                File.Delete(output);
                failed++;
                continue;
            }
            WriteIfChanged(output, bytes);
            stages[stage] = (source, Hash(bytes));
            built++;
        }
        // Binaries of stages that are gone.
        foreach (var binary in Directory.EnumerateFiles(outputFolder, "*.spv"))
        {
            if (!sources.Stages.ContainsKey(Path.GetFileNameWithoutExtension(binary)))
            {
                File.Delete(binary);
                removed++;
            }
        }
        var text = Write(new Manifest(compiler, sources.Includes, stages));
        if (text != oldText)
            WriteIfChanged(manifestPath, Encoding.UTF8.GetBytes(text));
        return (built, sources.Stages.Count - built - failed, failed, removed);
    }

    /// <summary>Writes a file through a temporary one moved over it, and only when its bytes change.</summary>
    public static void WriteIfChanged(string path, byte[] bytes)
    {
        if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
            return;
        var temporary = $"{path}.{Environment.ProcessId}.tmp";
        File.WriteAllBytes(temporary, bytes);
        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>The output folder's lock: one compile of a folder at a time (two builds of the engine at once).</summary>
    static FileStream Lock(string folder, TextWriter log)
    {
        var path = Path.Combine(folder, LockName);
        var waited = Stopwatch.StartNew();
        var told = false;
        while (true)
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException) when (waited.Elapsed < TimeSpan.FromMinutes(10))
            {
                if (!told && waited.Elapsed > TimeSpan.FromSeconds(2))
                {
                    log.WriteLine($"shaders: waiting for another compile into {folder}");
                    told = true;
                }
                Thread.Sleep(50);
            }
        }
    }

    /// <summary>
    /// Whether an engine's embedded shaders are the sources' (the tests' check, before any GPU work): its manifest and
    /// binaries (by name: "blur.frag" for blur.frag.spv) against the sources as they are. Null when they are, else the
    /// first difference and what to do.
    /// </summary>
    public static string? Check(Sources sources, string? manifestText, IReadOnlyDictionary<string, byte[]> binaries)
    {
        var problem = Difference(sources, manifestText, binaries);
        return problem is null ? null
            : $"The engine's compiled shaders aren't its sources' ({problem}). Build the engine again before testing " +
              "(dotnet build or dotnet test without --no-build, or Tools/Scripts/build.sh): it compiles them. Tests with " +
              "stale shaders can fault the GPU (GM2-P51).";
    }

    static string? Difference(Sources sources, string? manifestText, IReadOnlyDictionary<string, byte[]> binaries)
    {
        if (Parse(manifestText) is not { } manifest)
            return manifestText is null ? "the engine embeds no shader manifest" : "the engine's shader manifest can't be read";
        foreach (var (include, hash) in sources.Includes)
            if (!manifest.Includes.TryGetValue(include, out var recorded))
                return $"{include} is new";
            else if (recorded != hash)
                return $"{include} changed";
        foreach (var include in manifest.Includes.Keys)
            if (!sources.Includes.ContainsKey(include))
                return $"{include} is gone";
        foreach (var (stage, hash) in sources.Stages)
            if (!manifest.Stages.TryGetValue(stage, out var recorded))
                return $"{stage} is new";
            else if (recorded.Source != hash)
                return $"{stage} changed";
            else if (!binaries.TryGetValue(stage, out var binary))
                return $"{stage}.spv isn't embedded";
            else if (Hash(binary) != recorded.Binary)
                return $"{stage}.spv isn't the binary compiled from it";
        foreach (var stage in manifest.Stages.Keys)
            if (!sources.Stages.ContainsKey(stage))
                return $"{stage} is gone";
        foreach (var stage in binaries.Keys)
            if (!sources.Stages.ContainsKey(stage))
                return $"{stage}.spv has no source";
        return null;
    }
}
