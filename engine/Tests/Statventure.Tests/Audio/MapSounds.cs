namespace Statventure.Tests.Audio;

/// <summary>
/// The open map's and the weather's sounds (Docs/Audio.md, "The map's and the weather's sounds"; GM4 step C9), chosen by the user
/// by ear (GM4-109 to GM4-119): their sources beside the interface's in engine/Assets/Audio/effects/ (<see cref="GameSounds.Source"/>).
/// The game names them in Game/Statventure.Game/Sounds/MapSoundNames.
/// </summary>
internal static class MapSounds
{
    /// <summary>
    /// Each sound; whether it is held; and how many seconds it sounds at most, from its play to its last sample (a held
    /// one's from when it is let go).
    /// </summary>
    public static readonly (string Name, bool Held, double Seconds)[] All =
    [
        ("travel-step", false, 0.23), ("travel-hoof", false, 0.1),
        ("boat-waves", true, 1.25), ("boat-swell", false, 1.78), ("boat-creak", false, 0.74),
        ("caravan-wheels", true, 0.55), ("caravan-goods", false, 0.2),
        ("rain", true, 1.55), ("rain-heavy", true, 1.55), ("rain-drop", false, 0.07),
        ("thunder", false, 4.36),
        ("wind", true, 2.05), ("wind-gale", true, 2.05),
        ("hail", true, 1.05), ("hail-grain", false, 0.07),
        ("destination-set", false, 0.27), ("arrival", false, 0.72), ("region-entered", false, 1.25),
    ];

    public static IEnumerable<string> Names => All.Select(s => s.Name);
}
