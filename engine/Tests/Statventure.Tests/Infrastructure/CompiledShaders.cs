using System.Diagnostics;
using System.Runtime.CompilerServices;
using Statventure.Graphics;
using Statventure.Tools.ShaderCompiler;

namespace Statventure.Tests.Infrastructure;

/// <summary>
/// The tests never drive the GPU with compiled shaders that aren't the engine's sources' (GM2-P51; Docs/Renderer-3D.md,
/// "The shaders' build"). Every build of the engine compiles them first, so this only stops what skips the build: a
/// test run with <c>--no-build</c> after a shader source changed, or an engine built some other way. Before any test of
/// the process runs (a module initializer: no test runs before it, only the assembly's other module initializers, which
/// make no device), the shaders the engine embeds are
/// held to the manifest the compiler embedded with them and the manifest to the repo's sources
/// (<c>Tools/ShaderCompiler/ShaderBuild.cs</c>, <see cref="ShaderBuild.Check"/>); when they differ, the process writes
/// one message saying what differs and what to run, and ends at once, before any GPU device is made: a test with a
/// stale shader can fault the GPU and hang it (2026-12-02 and 03: every 3D test lost the device on the PC's GPU, and
/// the test host crashed on lavapipe). Linked into the game's tests too.
/// </summary>
static class CompiledShaders
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        if (Problem() is not { } problem)
            return;
        // dotnet test shows it as "The active test run was aborted. Reason: Test host process crashed : <problem>".
        Console.Error.WriteLine(problem);
        // Killed, not ended with Environment.Exit: that runs the process's exit handlers on the finalizer thread and waits
        // for them, and a handler of this assembly waits for this module initializer to end, so the process hangs (the
        // game's tests, where PerUserFolders' initializer runs first and adds one). Its one handler that matters is done
        // here: the run's scratch per-user folder removed (empty when its initializer hasn't run yet).
        if (PerUserFolders.Root.Length > 0)
        {
            try
            {
                Directory.Delete(PerUserFolders.Root, recursive: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Left in the temporary folder.
            }
        }
        Process.GetCurrentProcess().Kill();
    }

    /// <summary>The difference between the engine's embedded shaders and the repo's sources, or null when there is none.</summary>
    public static string? Problem() => ShaderBuild.Check(ShaderBuild.ReadSources(TestPaths.ShaderSources), Manifest(), Binaries());

    /// <summary>The manifest the engine embeds (Statventure.Shaders.manifest.txt), or null.</summary>
    public static string? Manifest()
    {
        using var stream = typeof(ShaderLibrary).Assembly.GetManifestResourceStream(Prefix + ShaderBuild.ManifestName);
        return stream is null ? null : new StreamReader(stream).ReadToEnd();
    }

    /// <summary>The binaries the engine embeds, by stage ("blur.frag" for Statventure.Shaders.blur.frag.spv).</summary>
    public static IReadOnlyDictionary<string, byte[]> Binaries()
    {
        var assembly = typeof(ShaderLibrary).Assembly;
        var binaries = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (!name.StartsWith(Prefix, StringComparison.Ordinal) || !name.EndsWith(".spv", StringComparison.Ordinal))
                continue;
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            binaries[name[Prefix.Length..^".spv".Length]] = bytes.ToArray();
        }
        return binaries;
    }

    const string Prefix = "Statventure.Shaders.";
}
