using Statventure.Game.Data.Races;
using Statventure.Records;

namespace Statventure.Game.Data.World;

// How the map's models are coloured (GM4 step C7; GM4-11, all data and can grow; GM4-39, GM4-58, GM4-71 and GM4-72, the user):
// a model's materials are slots with names (leaf1, roof1, stone …), and what a slot looks like in a region and a season is
// said by the looks. No code names a slot, a region or a season.

/// <summary>
/// A look (record <c>world.look</c>, the kind at <c>world/looks</c>): the tones it gives to the slots of the map's models, and
/// where and when it holds. Which of two looks goes over the other follows from what they name (<see cref="Step"/>): a look
/// for everywhere and always under a region's, that under a season's, that under one that names both. <see cref="WorldLooks"/>
/// puts them together.
/// </summary>
[Kind("Map look", WorldNames.LooksFolder)]
[Help("Colours for the models on the map: which colours, in which regions and in which seasons. A look that names nothing holds everywhere, a region's look goes over it, a season's over that, and one that names both over all.")]
[Record("world.look", 1)]
public sealed record WorldLook
{
    [Field(1)] [Help("Its name, for the makers of the world.")] public required string Name { get; init; }
    [Field(2)] [Help("The regions that wear it (none: everywhere).")] [References(typeof(WorldRegion))] public IReadOnlyList<string> Regions { get; init; } = [];
    [Field(3)] [Help("The seasons it is seen in (none: all year).")] [References(typeof(WorldSeason))] public IReadOnlyList<string> Seasons { get; init; } = [];

    /// <summary>The look whose tones (and <see cref="Some"/>) it starts from, its own over them; where and when that one holds isn't taken over.</summary>
    [Field(4)] [Help("Another look whose colours it starts from (not set: none). Only its colours: not its regions, its seasons or which seasons it follows.")] [References(typeof(WorldLook))] public string? Like { get; init; }

    /// <summary>
    /// The seasons whose looks go over the region's (GM4-72: where winter turns the land white is said here and nowhere else,
    /// never worked out from the climates); null: every season's, a mod's too; empty: none.
    /// </summary>
    [Field(5)] [Help("On a region's look: the seasons that change the region's colours (not set: all of them; an empty list: none, the region looks the same all year).")] [References(typeof(WorldSeason))] public IReadOnlyList<string>? Follows { get; init; }
    [Field(6)] [Help("The colours, by the name of the models' part they are for (leaf1, roof1, stone …).")] public IReadOnlyDictionary<string, WorldLookTone> Tones { get; init; } = new Dictionary<string, WorldLookTone>();
    [Field(7)] [Help("Colours only some of the things standing on the map have, such as one tree in seven in blossom.")] public IReadOnlyList<WorldLookSome> Some { get; init; } = [];

    /// <summary>What goes over what: 0 a look for everywhere and always, 1 a region's, 2 a season's, 3 one of both.</summary>
    public int Step => (Regions.Count > 0 ? 1 : 0) + (Seasons.Count > 0 ? 2 : 0);

    /// <summary>Whether two looks of one step hold in a region and a season together: neither goes over the other there.</summary>
    internal bool Meets(WorldLook other) => Step == other.Step
        && (Regions.Count == 0 || Regions.Intersect(other.Regions, StringComparer.Ordinal).Any())
        && (Seasons.Count == 0 || Seasons.Intersect(other.Seasons, StringComparer.Ordinal).Any());

    [Check]
    static void Named(WorldLook look, CheckContext check) => WorldNames.CheckName(look.Name, check);

    /// <summary>Which seasons a region follows is its look's for the whole year to say.</summary>
    [Check]
    static void FollowsAsARegions(WorldLook look, CheckContext check)
    {
        if (look.Follows is not null && look.Step != 1)
            check.Report(RecordPath.Root.Field(nameof(Follows)), look.Regions.Count == 0
                ? "it names no region, so there is none whose seasons this could say: name the regions, or leave it out"
                : "it is seen in some seasons only: say which seasons a region follows in a look of the region for the whole year");
    }

    /// <summary>What it is like leads to an end.</summary>
    [Check]
    static void LikeEnds(WorldLook look, CheckContext check)
    {
        if (look.Like is not { } next || check.Data is not { } data)
            return;
        var looks = WorldTables.Read(data).Looks;
        var steps = new List<string>();
        for (var at = next; at is not null && looks.TryGetValue(at, out var there); at = there.Like)
        {
            if (steps.Contains(at, StringComparer.Ordinal))
            {
                check.Report(RecordPath.Root.Field(nameof(Like)), $"it leads in a circle: {string.Join(", then ", steps)}, then {at} again");
                return;
            }
            steps.Add(at);
        }
    }

    /// <summary>
    /// No two looks of one step give one slot its tones in one region and season, nor say which seasons one region follows,
    /// nor give some of one model tones of their own: neither would go over the other by a rule. (The map takes the later by the entry's name then,
    /// so it never depends on chance.)
    /// </summary>
    [Check]
    static void MeetsNoOther(WorldLook look, CheckContext check)
    {
        if (check.Data is not { } data)
            return;
        var looks = new WorldLooks(WorldTables.Read(data).Looks);
        // (It is among them itself.)
        var meeting = looks.Looks.Where(l => l.Value.Meets(look)).ToList();
        if (meeting.Count < 2)
            return;
        const string settle = "leave it out of all but one, or let one name fewer regions or seasons";
        foreach (var slot in looks.TonesOf(look).Keys)
            if (meeting.Where(l => looks.TonesOf(l.Value).ContainsKey(slot)).Select(l => l.Key).ToList() is { Count: > 1 } same)
                check.Report(look.Tones.ContainsKey(slot) ? RecordPath.Root.Field(nameof(Tones)).Key(slot) : RecordPath.Root.Field(nameof(Like)),
                    $"{same.Count} looks colour \"{slot}\" in the same regions and seasons ({string.Join(", ", same)}): {settle}");
        if (look.Follows is not null && meeting.Where(l => l.Value.Follows is not null).Select(l => l.Key).ToList() is { Count: > 1 } following)
            check.Report(RecordPath.Root.Field(nameof(Follows)), $"{following.Count} looks say which seasons the same regions follow ({string.Join(", ", following)}): {settle}");
        foreach (var model in looks.SomeOf(look).SelectMany(s => s.Models).Distinct(StringComparer.Ordinal))
            if (meeting.Where(l => looks.SomeOf(l.Value).Any(s => s.Models.Contains(model, StringComparer.Ordinal))).Select(l => l.Key).ToList() is { Count: > 1 } same)
                check.Report(RecordPath.Root.Field(look.Some.Any(s => s.Models.Contains(model, StringComparer.Ordinal)) ? nameof(Some) : nameof(Like)),
                    $"{same.Count} looks give some of \"{model}\" colours of their own in the same regions and seasons ({string.Join(", ", same)}): {settle}");
    }

    /// <summary>A model is among the look's own <see cref="Some"/> once.</summary>
    [Check]
    static void SomeOfAModelOnce(WorldLook look, CheckContext check)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < look.Some.Count; i++)
            for (var m = 0; m < look.Some[i].Models.Count; m++)
                if (!seen.Add(look.Some[i].Models[m]))
                    check.Report(RecordPath.Root.Field(nameof(Some)).Index(i).Field(nameof(WorldLookSome.Models)).Index(m), $"\"{look.Some[i].Models[m]}\" is named twice: a model has one such share in a look");
    }

    /// <summary>Slots have names.</summary>
    internal static void CheckSlots(IReadOnlyDictionary<string, WorldLookTone> tones, RecordPath at, CheckContext check)
    {
        foreach (var slot in tones.Keys)
            if (string.IsNullOrWhiteSpace(slot))
                check.Report(at.Key(slot), "a colour without the name of the part it is for");
    }

    [Check]
    static void SlotsNamed(WorldLook look, CheckContext check) => CheckSlots(look.Tones, RecordPath.Root.Field(nameof(Tones)), check);
}

/// <summary>What a slot of the map's models looks like (record <c>world.look-tone</c>): its colour lit and in shadow, and the glow of what glows.</summary>
[Record("world.look-tone", 1)]
[Help("A colour of the map's models: lit, in shadow, and its glow.")]
public sealed record WorldLookTone
{
    [Field(1)] [Help("The colour where the light falls (#rrggbb).")] [Colour] public required string Lit { get; init; }
    [Field(2)] [Help("The colour in shadow (#rrggbb; not set: made from the lit one).")] [Colour] public string? Shadow { get; init; }
    [Field(3)] [Help("The colour it glows in (#rrggbb; not set: it doesn't glow).")] [Colour] public string? Glow { get; init; }
    [Field(4)] [Help("How strongly it glows, with a glow colour.")] [Limits(0, 10)] public double Strength { get; init; } = 1;

    [Check]
    static void Colours(WorldLookTone tone, CheckContext check)
    {
        foreach (var (name, colour) in new[] { (nameof(Lit), tone.Lit), (nameof(Shadow), tone.Shadow), (nameof(Glow), tone.Glow) })
            if (colour is not null && !Race.IsColour(colour))
                check.Report(RecordPath.Root.Field(name), $"\"{colour}\" isn't a colour (#rrggbb)");
    }
}

/// <summary>Tones only some of a model's placements have (record <c>world.look-some</c>): the blossom of GM4-60, one broadleaf tree in seven.</summary>
[Record("world.look-some", 1)]
[Help("Colours only some of a model's places on the map have: one in so many.")]
public sealed record WorldLookSome
{
    [Field(1)] [Help("One in how many has them (1: every one).")] [Limits(1, double.PositiveInfinity)] public required int OneIn { get; init; }
    [Field(2)] [Help("The models.")] [References(typeof(WorldModel))] public required IReadOnlyList<string> Models { get; init; }
    [Field(3)] [Help("The colours, by the name of the models' part they are for.")] public required IReadOnlyDictionary<string, WorldLookTone> Tones { get; init; }

    [Check]
    static void SaysSomething(WorldLookSome some, CheckContext check)
    {
        if (some.Models.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Models)), "no model is named that these colours are for");
        if (some.Tones.Count == 0)
            check.Report(RecordPath.Root.Field(nameof(Tones)), "there is no colour");
        WorldLook.CheckSlots(some.Tones, RecordPath.Root.Field(nameof(Tones)), check);
    }
}
