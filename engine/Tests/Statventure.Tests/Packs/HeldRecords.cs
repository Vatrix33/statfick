using Statventure.Packs;
using Statventure.Records;

// In the variants' namespace, which the layout guard leaves out.
namespace Statventure.Tests.Records.Variants;

/// <summary>
/// A record that is counted while it is in memory (<see cref="HeldRecords"/>): its check counts how many are, asks the lookup
/// for the record at <see cref="Names"/> (a problem when there is none) and the data whether <see cref="Asks"/> is there (a
/// problem when it is); <see cref="Refused"/> has a problem alone.
/// </summary>
[Record("variant.held", 1)]
public sealed record Held
{
    public Held() => HeldRecords.Made(this);

    [Field(1)] public string Name { get; init; } = "";
    [Field(2)] public string Asks { get; init; } = "";
    [Field(3)] public string Names { get; init; } = "";
    [Field(4)] public bool Refused { get; init; }

    /// <summary>The engine's kinds and this one.</summary>
    public static readonly RecordTypes Kinds = new(new Dictionary<string, Type>(RecordTypes.Engine.ByName) { ["variant.held"] = typeof(Held) });

    [Check]
    static void Rules(Held value, CheckContext check)
    {
        HeldRecords.Checked(value);
        if (value.Refused)
            check.Report("refused");
        if (value.Names.Length > 0 && check.References is { } references && references.KindAt(value.Names) is null)
            check.Report($"no record at {value.Names}");
        if (value.Asks.Length > 0 && check.Data?.Exists(value.Asks) == true)
            check.Report($"{value.Asks} is there");
    }
}

/// <summary>
/// Counts the <see cref="Held"/> records read while <see cref="During"/> runs: at each one's check, how many of them are still
/// held by anything (by name: an entry's draft builds a second object of the same record), after a collection.
/// </summary>
public sealed class HeldRecords
{
    static readonly AsyncLocal<HeldRecords?> Current = new();
    readonly List<WeakReference<Held>> _made = [];

    /// <summary>The most records held at once, the one being checked among them.</summary>
    public int Most { get; private set; }

    /// <summary>The records checked, by name, each once, in the order they were first checked.</summary>
    public List<string> Names { get; } = [];

    /// <summary>How many records were read while it ran.</summary>
    public int Read => _made.Count;

    /// <summary>The records read while it ran that are still held now, by name.</summary>
    public string[] Now
    {
        get
        {
            GC.Collect();
            return [.. _made.Select(m => m.TryGetTarget(out var held) ? held.Name : "").Where(n => n.Length > 0).Distinct().Order(StringComparer.Ordinal)];
        }
    }

    public static HeldRecords During(Action run) => During(_ => run());

    /// <summary>Counts while <paramref name="run"/> runs, given the count so far.</summary>
    public static HeldRecords During(Action<HeldRecords> run)
    {
        var count = new HeldRecords();
        Current.Value = count;
        try
        {
            run(count);
        }
        finally
        {
            Current.Value = null;
        }
        return count;
    }

    internal static void Made(Held record) => Current.Value?._made.Add(new(record));

    internal static void Checked(Held record)
    {
        if (Current.Value is not { } count)
            return;
        if (!count.Names.Contains(record.Name))
            count.Names.Add(record.Name);
        count.Most = Math.Max(count.Most, count.Now.Length);
    }
}
