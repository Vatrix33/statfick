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
    /// Whether a models pack's file name is one of the items' families' (GM3 step 18, the user's Q138 and Q190: a pack per
    /// family, the garments' split by category, maker and sex or body, made by Tools/Scripts/make-parts.sh from the families'
    /// Blender scripts, not from Assets/Models): <c>models-weapons.pak</c>, <c>models-casters.pak</c>, <c>models-shields.pak</c>,
    /// <c>models-garments-&lt;…&gt;.pak</c>, and what a town sells and works with (GM6), <c>models-things.pak</c>; or the world map's (GM4 step C7,
    /// made by make-map-models.sh the same way), <c>models-map.pak</c>.
    /// </summary>
    public static bool IsFamilyPack(string fileName) =>
        fileName is "models-casters.pak" or "models-weapons.pak" or "models-shields.pak" or "models-things.pak" or "models-map.pak" ||
        fileName.StartsWith("models-garments-", StringComparison.Ordinal) && fileName.EndsWith(".pak", StringComparison.Ordinal);

    /// <summary>The items' and the map's family packs among the committed models packs, by file name in their order (<see cref="IsFamilyPack"/>).</summary>
    public static IReadOnlyList<string> FamilyPackNames => [.. ModelsPacks.Select(f => Path.GetFileName(f)).Where(IsFamilyPack)];

    /// <summary>
    /// The models packs made of Assets/Models' shares (<c>models.pak</c>, the races', the fit bodies' <c>models-mannequins.pak</c>):
    /// <see cref="ModelsPacks"/> but the families'.
    /// </summary>
    public static IReadOnlyList<string> HumanoidPacks => [.. ModelsPacks.Where(f => !IsFamilyPack(Path.GetFileName(f)))];
}
