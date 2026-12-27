namespace Statventure.Game.Sounds;

/// <summary>
/// The names of the open map's and the weather's sounds (GM4-30, GM4-31; Docs/Game/World.md, "The sounds" and "How it works",
/// C9): the eleven the user chose by ear (GM4-109 to GM4-119), some of several patches, each an effect patch at
/// <c>audio/effects/&lt;name&gt;</c> in <c>audio.pak</c>. The map plays them itself (<c>SoundEffects.Start</c> and <c>Play</c>),
/// not as an action's sound through <c>GameUi.Sound</c>, which plays one and can't hold any.
/// </summary>
public static class MapSoundNames
{
    /// <summary>A step on foot: boots on a dirt road.</summary>
    public const string Step = "travel-step";
    /// <summary>One hoof of the carriage's horse on a hard road.</summary>
    public const string Hoof = "travel-hoof";

    /// <summary>The boat under sail: the bow cuts the water, all the crossing long (held).</summary>
    public const string BoatWaves = "boat-waves";
    /// <summary>The bow goes into a wave.</summary>
    public const string BoatSwell = "boat-swell";
    /// <summary>The boat's wood creaks.</summary>
    public const string BoatCreak = "boat-creak";

    /// <summary>The caravan's wagon rolls, all the trip long (held).</summary>
    public const string CaravanWheels = "caravan-wheels";
    /// <summary>A bump: the caravan's harness and goods clink.</summary>
    public const string CaravanGoods = "caravan-goods";

    /// <summary>Rain on leaves (held); its drops are <see cref="RainDrop"/>'s.</summary>
    public const string Rain = "rain";
    /// <summary>What heavier rain adds to <see cref="Rain"/> (held).</summary>
    public const string RainHeavy = "rain-heavy";
    /// <summary>One drop on a leaf.</summary>
    public const string RainDrop = "rain-drop";

    /// <summary>Thunder: a long roll.</summary>
    public const string Thunder = "thunder";

    /// <summary>The wind, broad and low (held).</summary>
    public const string Wind = "wind";
    /// <summary>What a gale adds to <see cref="Wind"/> (held).</summary>
    public const string WindGale = "wind-gale";

    /// <summary>Hail coming down (held); its grains are <see cref="HailGrain"/>'s.</summary>
    public const string Hail = "hail";
    /// <summary>One grain of hail on stone.</summary>
    public const string HailGrain = "hail-grain";

    /// <summary>A destination set: two pen strokes that make a cross.</summary>
    public const string DestinationSet = "destination-set";
    /// <summary>A journey ends: the pack set down.</summary>
    public const string Arrival = "arrival";
    /// <summary>A region entered for the first time: the parchment pulled back and laid flat.</summary>
    public const string RegionEntered = "region-entered";

    /// <summary>Those that go on until the map lets them go: started, never played once.</summary>
    public static IReadOnlyList<string> Held { get; } = [BoatWaves, CaravanWheels, Rain, RainHeavy, Wind, WindGale, Hail];

    /// <summary>All of them, in the order the user was asked.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Step, Hoof, BoatWaves, BoatSwell, BoatCreak, CaravanWheels, CaravanGoods, Rain, RainHeavy, RainDrop, Thunder,
        Wind, WindGale, Hail, HailGrain, DestinationSet, Arrival, RegionEntered,
    ];
}
