using System.Runtime.CompilerServices;

namespace Statventure.Tests.Infrastructure;

/// <summary>Folders the tests read outside their project.</summary>
public static class TestPaths
{
    static string ProjectDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(Path.GetDirectoryName(path)!)!;

    /// <summary>
    /// The old JavaScript game (its stylesheets, scripts and images for the game screens): the repo's
    /// old-game/ next to engine/, or $STATVENTURE_OLD_GAME.
    /// </summary>
    public static string OldGame =>
        Environment.GetEnvironmentVariable("STATVENTURE_OLD_GAME") is { Length: > 0 } folder
            ? folder
            : Path.GetFullPath(Path.Combine(ProjectDirectory(), "..", "..", "..", "old-game"));

    /// <summary>
    /// The game's committed packs, the source of truth (Docs/Assets.md, "Packs are the source of
    /// truth"): the repo's engine/Assets/Packs/ (made by the first step that commits a pack).
    /// </summary>
    public static string Packs => Path.GetFullPath(Path.Combine(ProjectDirectory(), "..", "..", "Assets", "Packs"));

    /// <summary>
    /// The engine's shader sources, which its build compiles and embeds (GM2-P51): the repo's
    /// engine/Engine/Statventure/Shaders/Source/.
    /// </summary>
    public static string ShaderSources => Path.GetFullPath(Path.Combine(ProjectDirectory(), "..", "..", "Engine", "Statventure", "Shaders", "Source"));

    /// <summary>
    /// The committed models packs in the order the game mounts them (the user's Q77 of GM2: <c>models.pak</c>, then a
    /// <c>models-&lt;race&gt;.pak</c> for each race with models of its own; <see cref="Statventure.Core.Application.GamePackFiles"/>).
    /// </summary>
    public static IReadOnlyList<string> ModelsPacks =>
        [.. Statventure.Core.Application.GamePackFiles(Packs).Where(f => Path.GetFileName(f) == "models.pak" || Statventure.Core.Application.IsModelsPackName(Path.GetFileName(f)))];

    /// <summary>
    /// The forged items' family packs among the models packs (GM3 step 18, the user's Q138: a pack per family, made by
    /// Tools/Scripts/make-parts.sh from the families' Blender scripts, not from Assets/Models).
    /// </summary>
    public static readonly IReadOnlyList<string> FamilyPackNames = ["models-casters.pak", "models-weapons.pak"];

    /// <summary>The humanoid family's models packs (<c>models.pak</c> and the races', Assets/Models' shares): <see cref="ModelsPacks"/> but the families'.</summary>
    public static IReadOnlyList<string> HumanoidPacks => [.. ModelsPacks.Where(f => !FamilyPackNames.Contains(Path.GetFileName(f)))];
}
