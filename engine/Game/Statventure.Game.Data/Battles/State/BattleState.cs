using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// A battle as it stands, for a save to hold (<c>battle.state</c>; GM5 step A11, GM5-2; Docs/Game/Combat.md, "How it works"): all the
/// rules need to go on as if nothing had happened. <see cref="Battle.ToState"/> writes it, <see cref="Battle.Open"/> makes the
/// battle of it again.
/// <para>What isn't in it: the draws (every opening draws afresh, GM1-5), what the data says (a status's numbers, the classes a sheet
/// has: asked again, so a changed mod counts at once) and what only holds within one action. The battle's names for things are in
/// it as they were given, the log's lines too.</para>
/// </summary>
[NotAPackKind]
[Help("A battle as it stands.")]
[Record("battle.state", 1)]
public sealed partial record BattleState
{
    /// <summary>Everybody, the fallen and those who went home too, in the order they came: the first ones first in every tie.</summary>
    [Field(1)] [Help("Everybody in the battle, the fallen too, in the order they came.")]
    public IReadOnlyList<FighterState> Fighters { get; init; } = [];

    /// <summary>Whose turn it is; none before the battle begins and once it is over.</summary>
    [Field(2)] [Help("The id of the one whose turn it is (none: the battle hasn't begun, or is over).")]
    public string? Current { get; init; }

    /// <summary>The Action Points left; more than a turn starts with stay (the old game's fault 17).</summary>
    [Field(3)] [Help("The Action Points left in this turn.")]
    public double ActionPoints { get; init; }

    [Field(4)] [Help("What a banner gives a side's damage and Armor, in percent.")]
    public IReadOnlyDictionary<BattleSide, DefenseBanner> Banners { get; init; } = new Dictionary<BattleSide, DefenseBanner>();

    [Field(5)] [Help("The Phoenix Plumes that have claimed a fallen hero, by their wearer's id.")]
    public IReadOnlyDictionary<string, Plume> Plumes { get; init; } = new Dictionary<string, Plume>();

    /// <summary>The answers to damage not decided yet: the first is the one the player is asked about.</summary>
    [Field(6)] [Help("The answers to damage that aren't decided yet, the first asked first.")]
    public IReadOnlyList<Reaction> Answers { get; init; } = [];

    /// <summary>How many were called in, so that the next one's id is nobody's.</summary>
    [Field(7)] [Help("How many were called into the battle so far.")]
    public int Summoned { get; init; }

    /// <summary>How many times Armor was broken, for the same reason.</summary>
    [Field(8)] [Help("How many times Armor was broken so far.")]
    public int ArmorBreaks { get; init; }

    /// <summary>How it ended; none: it goes on. One that is over stays until its rewards are taken or left.</summary>
    [Field(9)] [Help("How the battle ended (none: it goes on).")]
    public BattleOutcome? Outcome { get; init; }

    [Field(10)] [Help("What the battle has brought so far.")]
    public BattleSpoils Spoils { get; init; } = BattleSpoils.None;

    /// <summary>The weather it is fought in (GM5-P9), by the ids of its kinds: what they do is the data's; none: there is none (a cave, a house).</summary>
    [Field(11)] [Help("The weather the battle is fought in (none: indoors, or none was there).")]
    public WeatherState? Weather { get; init; }

    /// <summary>The fields spells have laid over it, in the order they came.</summary>
    [Field(19)] [Help("The fields that spells have laid over the battle.")]
    public IReadOnlyList<BattleField> Fields { get; init; } = [];

    [Field(12)] [Help("What the battle's page shows beside the fighters.")]
    public BattlePage Page { get; init; } = BattlePage.Empty;

    /// <summary>Of the same content, whichever lists hold it: as it is written.</summary>
    public bool Equals(BattleState? other) => ReferenceEquals(this, other) || other is not null && RecordSerializer.ToBinary(this).AsSpan().SequenceEqual(RecordSerializer.ToBinary(other));

    public override int GetHashCode() => HashCode.Combine(Fighters.Count, Current, ActionPoints, Answers.Count, Summoned, ArmorBreaks, Outcome);
}

/// <summary>A battle's weather, by the ids of its kinds. One of the two is there, or there is none of it.</summary>
[NotAPackKind]
[Help("The weather a battle is fought in.")]
[Record("battle.weather-state", 1)]
public sealed record WeatherState
{
    [Field(1)] [Help("The kind that was there as the battle began (none: there was no weather).")]
    public string? Place { get; init; }

    [Field(2)] [Help("The one somebody set over it (none: nobody has).")]
    public SetWeather? Set { get; init; }
}

/// <summary>
/// A weather somebody set (Control Weather): its kind, whose own turns count it down (who set it, or another of its side since that one fell,
/// GM5-153) and the number of the turn at whose start it is over.
/// </summary>
[NotAPackKind]
[Record("battle.weather-state.set", 1)]
public sealed record SetWeather([property: Field(1)] string Kind, [property: Field(2)] string By, [property: Field(3)] int Ends);

/// <summary>What Banners of Kings give a side for the battle, in percent.</summary>
[NotAPackKind]
[Record("battle.banner", 1)]
public readonly record struct DefenseBanner([property: Field(1)] double Damage, [property: Field(2)] double Armor);

/// <summary>A Phoenix Plume's one chance: whom it raises, at what share of their maximum HP, and whether that is still to come.</summary>
[NotAPackKind]
[Record("battle.plume", 1)]
public sealed record Plume([property: Field(1)] string Fallen, [property: Field(2)] double Percent, [property: Field(3)] Cause Cause, [property: Field(4)] bool Waits);
