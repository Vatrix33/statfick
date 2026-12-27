using Statventure.Audio;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Audio;

/// <summary>The game's music as the committed audio.pak holds it (engine/Assets/Packs/; Docs/Assets.md, step 6), loaded once for the audio tests.</summary>
internal static class TestMusic
{
    public static string Pack => Path.Combine(TestPaths.Packs, "audio.pak");

    static readonly Lazy<MusicLibrary> s_library = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Pack(Pack)]);
        return MusicLibrary.Load(data);
    });

    /// <summary>The old game's 55 themes and the seven new ones, 34 instruments, 21 percussion voices and 7 rooms of the committed pack, and the game's 65 sound effects.</summary>
    public static MusicLibrary Library => s_library.Value;
}

/// <summary>
/// The game's own themes (Docs/Audio.md, "The game's own themes"; GM4 step B9): the title theme, the three new regions'
/// and their battles', each chosen by the user's ear (GM4-77, GM4-79 to GM4-82, GM4-85 to GM4-87); their sources the
/// JSON forms in engine/Assets/Audio/themes/, packed into audio.pak by make-music-data.sh as audio/themes/&lt;name&gt;.
/// </summary>
internal static class NewThemes
{
    /// <summary>Each by the id the game plays it by, in the library's order (their paths'), with the draft's id the user heard it under.</summary>
    public static readonly (string Id, string Draft)[] All =
    [
        ("combat@hollow-tors", "tors-battle"), ("combat@low-city", "city-battle"), ("combat@starpit-plain", "star-battle"),
        ("hollow-tors", "tors-1"), ("low-city", "city-2"), ("starpit-plain", "star-1"), ("title", "title-c"),
    ];

    /// <summary>engine/Assets/Audio/themes/.</summary>
    public static string Folder => Path.GetFullPath(Path.Combine(TestPaths.Packs, "..", "Audio", "themes"));

    /// <summary>The source of the theme <paramref name="id"/>, its record's JSON form.</summary>
    public static string Source(string id) => File.ReadAllText(Path.Combine(Folder, MusicNames.ToPathName(id) + ".json"));
}

/// <summary>
/// The game's sound effects (Docs/Audio.md, "The game's sound effects"): GM1 step 4's eight interface sounds
/// (Docs/Game/Foundation.md, "The sounds") and GM2 step 12's seven for the hero (Docs/Game/Hero.md, "Sounds"), each
/// approved by the user's ear; their sources the JSON forms in engine/Assets/Audio/effects/, packed into audio.pak by
/// make-music-data.sh as audio/effects/&lt;name&gt;.
/// </summary>
internal static class GameSounds
{
    /// <summary>
    /// GM1's Q13 eight in its order, then GM2's Q38 seven in its, then GM3's five (Q151–Q155) and GM6's eight (step C7) and GM5's 37 (step D5) in theirs (the game names them
    /// in Game/Statventure.Game/Sounds/SoundNames).
    /// </summary>
    public static readonly string[] Names = ["ui-press", "ui-toggle", "ui-open", "ui-close", "game-saved", "game-opened", "ui-refused", "game-deleted",
        "race-chosen", "maker-choice", "maker-random", "point-spent", "level-up", "respec", "hero-confirmed",
        "weapon-equipped", "armor-equipped", "artifact-equipped", "item-unequipped", "item-forged",
        "coins", "piece-laid", "ingredient-added", "potion-brewed", "shop-door", "item-sold", "recipe-learnt", "potion-uncorked",
        "hit-blade", "hit-blunt", "hit-point", "hit-fist", "critical-hit", "blow-guarded", "miss", "bow-release", "guard", "evade", "fall", "potion-drunk",
        "flask-broken", "trap-laid", "trap-sprung", "trap-sprung-cord", "trap-sprung-rune", "trap-sprung-smoke", "battle-begun", "hero-turn", "step", "meditate", "flight", "victory", "defeat", "reaction-resonance",
        "reaction-melt", "reaction-steam", "reaction-topple", "reaction-wildfire", "reaction-electrocute", "reaction-flash-freeze", "reaction-purify",
        "reaction-devour", "reaction-overgrowth", "reaction-exsanguinate", "reaction-blood-harvest"];

    /// <summary>engine/Assets/Audio/effects/.</summary>
    public static string Folder => Path.GetFullPath(Path.Combine(TestPaths.Packs, "..", "Audio", "effects"));

    /// <summary>The source of <paramref name="name"/>: its patch's JSON form.</summary>
    public static string Source(string name) => File.ReadAllText(Path.Combine(Folder, name + ".json"));

    /// <summary>How long any of them may sound, from the play to its last sample (GM1's rule, Q14: each under 0.3 s; GM2's seven keep it), the brew as long as the pot bubbles (GM6 step C7).</summary>
    public static double MaxSeconds(string name) => name switch
    {
        "potion-brewed" => 1.2,
        "potion-uncorked" or "trap-sprung-cord" or "trap-sprung-rune" => 0.4,
        "recipe-learnt" or "trap-sprung-smoke" => 0.5,
        "evade" or "fall" or "potion-drunk" or "flask-broken" or "reaction-melt" or "reaction-steam" or "reaction-devour" or "reaction-overgrowth" or "reaction-blood-harvest" => 0.4,
        "reaction-resonance" or "reaction-topple" or "reaction-wildfire" or "reaction-purify" or "reaction-exsanguinate" => 0.5,
        "battle-begun" => 0.6,
        "flight" => 0.9,
        "meditate" or "victory" or "defeat" => 1.2,
        _ => 0.3,
    };
}
