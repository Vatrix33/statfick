// Compiles every shader stage in a folder (*.vert, *.frag, *.comp) to SPIR-V for Vulkan 1.3; *.glsl files are includes.
// Run by the engine's build before it embeds the binaries (Engine/Statventure/Statventure.csproj, the target
// CompileShaders; GM2-P51), so every build of the engine, its tests and its programs has its sources' shaders. A stage is
// compiled again when it, any include, its binary or the compiler's settings differ from what the output folder's
// manifest records (ShaderBuild.cs: by content, not by file times); --force compiles every stage.
//   ShaderCompiler <source folder> <output folder> [--force]
// A stage that fails is reported as MSBuild reads an error (file(line): error GLSL: ...) and loses its binary; the exit
// code is then 1, which fails the build.
using System.Reflection;
using System.Text.RegularExpressions;
using Brutal.ShaderCApi;
using Statventure.Core;
using Statventure.Tools.ShaderCompiler;

NativeLibraries.Install();
if (args.Length < 2)
{
    Console.Error.WriteLine("usage: ShaderCompiler <source folder> <output folder> [--force]");
    return 2;
}
var sourceDir = Path.GetFullPath(args[0]);
var outputDir = Path.GetFullPath(args[1]);
var force = args.Contains("--force");

var stages = new Dictionary<string, ShaderKind>
{
    [".vert"] = ShaderKind.VertexShader,
    [".frag"] = ShaderKind.FragmentShader,
    [".comp"] = ShaderKind.ComputeShader,
};
const EnvVersion target = EnvVersion.Vulkan_1_3;
const OptimizationLevel level = OptimizationLevel.Performance;
// The settings the binaries depend on beside the sources: the ShaderC package's version (its native library comes with
// it) and the options below. The manifest records them; a change compiles every stage again.
var shaderc = typeof(ShaderC).Assembly;
var version = shaderc.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? shaderc.GetName().Version?.ToString();
var settings = $"shaderc {version} {target} {level}";

var compiler = ShaderC.PInvoke.shaderc_compiler_initialize();
var options = ShaderC.PInvoke.shaderc_compile_options_initialize();
options.SetTargetEnv(TargetEnv.Vulkan, (uint)target);
options.SetOptimizationLevel(level);
options.SetDefaultIncludeCallbacks();
var (built, current, failed, removed) = ShaderBuild.Run(sourceDir, outputDir, settings, Compile, force, Console.Out);
options.Dispose();
compiler.Dispose();
Console.WriteLine($"shaders: {built} built, {current} up to date, {failed} failed" + (removed > 0 ? $", {removed} removed" : ""));
return failed == 0 ? 0 : 1;

unsafe byte[]? Compile(string path)
{
    var source = File.ReadAllBytes(path);
    var name = System.Text.Encoding.UTF8.GetBytes(path + "\0");
    fixed (byte* sourcePointer = source)
    fixed (byte* namePointer = name)
    fixed (byte* entryPointer = "main\0"u8)
    {
        using var result = ShaderC.PInvoke.shaderc_compile_into_spv(compiler, sourcePointer, new ByteSize64((ulong)source.Length), stages[Path.GetExtension(path)], namePointer, entryPointer, options);
        if (result.GetCompilationStatus() != CompilationStatus.Success)
        {
            // shaderc's "file:line: error: text" as MSBuild's canonical "file(line): error GLSL: text", so the build shows
            // it as an error at any verbosity; other lines (the count) as they are.
            foreach (var line in result.GetErrorMessage().TrimEnd().Split('\n'))
            {
                var match = Regex.Match(line, @"^(.+?):(\d+): (error|warning): (.*)$");
                Console.Error.WriteLine(match.Success ? $"{match.Groups[1].Value}({match.Groups[2].Value}): {match.Groups[3].Value} GLSL: {match.Groups[4].Value}" : line);
            }
            Console.Error.WriteLine($"{path}: error GLSL: the stage didn't compile; its binary is removed");
            return null;
        }
        return new ReadOnlySpan<byte>(result.GetBytes(), (int)result.GetLength()).ToArray();
    }
}
