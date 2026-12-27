namespace Statventure.Game.Data.World;

/// <summary>
/// The looks put together (GM4 step C7): what every slot of the map's models looks like in a region and a season. From the
/// lowest up: the looks for everywhere and always (a slot's own tones), the region's, the season's where the region follows
/// it, and those that name both. Two of one step on one slot, which the checks report, are settled by their names: the later
/// one. Everything comes from the records, so a mod's region, season and slots are put together like the game's.
/// </summary>
public sealed class WorldLooks
{
    readonly (string Name, WorldLook Look)[] _inOrder;

    /// <param name="looks">The looks by id (<see cref="WorldTables.Looks"/>).</param>
    public WorldLooks(IReadOnlyDictionary<string, WorldLook> looks)
    {
        Looks = looks;
        _inOrder = [.. looks.Select(l => (l.Key, l.Value)).OrderBy(l => l.Value.Step).ThenBy(l => l.Key, StringComparer.Ordinal)];
    }

    /// <summary>The looks by id.</summary>
    public IReadOnlyDictionary<string, WorldLook> Looks { get; }

    /// <summary>
    /// The seasons whose looks a region's colours follow, or null for all of them (the later look by name of those that say it).
    /// </summary>
    public IReadOnlyList<string>? FollowedBy(string? region) =>
        region is null ? null : _inOrder.LastOrDefault(l => l.Look is { Step: 1, Follows: not null } && l.Look.Regions.Contains(region, StringComparer.Ordinal)).Look?.Follows;

    /// <summary>The colours in a region (null: in none) and a season (null: in none).</summary>
    public WorldColours In(string? region, string? season)
    {
        var follows = FollowedBy(region);
        var holding = _inOrder.Select(l => l.Look).Where(l =>
            (l.Regions.Count == 0 || region is not null && l.Regions.Contains(region, StringComparer.Ordinal))
            && (l.Seasons.Count == 0 || season is not null && l.Seasons.Contains(season, StringComparer.Ordinal))
            && (l.Step != 2 || follows is null || follows.Contains(season, StringComparer.Ordinal))).ToList();
        var tones = Over(holding.Select(TonesOf));
        // What some of a model's placements have: the last look's that says it, laid in where that look lies, so what goes over the look goes over it too.
        var some = new Dictionary<string, WorldSomeColours>(StringComparer.Ordinal);
        for (var i = 0; i < holding.Count; i++)
            foreach (var own in SomeOf(holding[i]))
                foreach (var model in own.Models)
                    some[model] = new(own.OneIn, Over([.. holding.Take(i + 1).Select(TonesOf), own.Tones, .. holding.Skip(i + 1).Select(TonesOf)]));
        return new(tones, some);
    }

    /// <summary>A look's tones with those of the looks it is like under them (a circle, which the checks report, ends where it closes).</summary>
    internal IReadOnlyDictionary<string, WorldLookTone> TonesOf(WorldLook look) => Over(Chain(look).Reverse().Select(l => l.Tones));

    /// <summary>A look's shares with those of the looks it is like, a model's by the nearest look that has it.</summary>
    internal IReadOnlyList<WorldLookSome> SomeOf(WorldLook look)
    {
        var some = new List<WorldLookSome>();
        foreach (var from in Chain(look))
        {
            var had = some.SelectMany(s => s.Models).ToHashSet(StringComparer.Ordinal);
            some.AddRange(from.Some.Select(s => s with { Models = [.. s.Models.Where(m => !had.Contains(m))] }).Where(s => s.Models.Count > 0));
        }
        return some;
    }

    /// <summary>A look and the looks it is like, itself first.</summary>
    IEnumerable<WorldLook> Chain(WorldLook look)
    {
        yield return look;
        var passed = new HashSet<string>(StringComparer.Ordinal);
        for (var at = look.Like; at is not null && passed.Add(at) && Looks.TryGetValue(at, out var next); at = next.Like)
            yield return next;
    }

    static IReadOnlyDictionary<string, WorldLookTone> Over(IEnumerable<IReadOnlyDictionary<string, WorldLookTone>> layers)
    {
        var tones = new SortedDictionary<string, WorldLookTone>(StringComparer.Ordinal);
        foreach (var layer in layers)
            foreach (var (slot, tone) in layer)
                tones[slot] = tone;
        return tones;
    }
}

/// <summary>What the map's models look like in a region and a season (<see cref="WorldLooks.In"/>).</summary>
/// <param name="Tones">Every slot's tones; a slot that isn't here keeps its model's own colour.</param>
/// <param name="Some">By model, the colours some of its placements have instead.</param>
public sealed record WorldColours(IReadOnlyDictionary<string, WorldLookTone> Tones, IReadOnlyDictionary<string, WorldSomeColours> Some);

/// <summary>The colours one in so many of a model's placements have.</summary>
/// <param name="OneIn">One in how many.</param>
/// <param name="Tones">Every slot's tones, whole as <see cref="WorldColours.Tones"/>.</param>
public sealed record WorldSomeColours(int OneIn, IReadOnlyDictionary<string, WorldLookTone> Tones);
