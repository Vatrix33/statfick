using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// The game's spells (GM7 step A3): the entries of <see cref="Spell.Folder"/> by id, in their <c>order</c>. A spell that its checks refuse, or
/// that names a status or a race there isn't, would do something else than it says, so none gets in: <see cref="Read"/> leaves it out, and for
/// <see cref="Load"/> it is the data's <see cref="DataFileException"/>. The mod check says the same to whoever makes the mod.
/// <para>
/// What a spell summons and who alone can cast it aren't asked: the creatures come with step B3, which is GM9's (from then on one that isn't there is
/// refused as a status is), and a spell whose caster isn't there only has nobody to cast it.
/// </para>
/// </summary>
public sealed class SpellCatalogue
{
    /// <summary>No spells.</summary>
    public static SpellCatalogue None { get; } = new(new Dictionary<string, Spell>());

    /// <summary>The folder of the creatures that spells call; step B3 brings the record and the files, which are GM9's (GM7-10).</summary>
    internal const string Creatures = "data/creatures";

    readonly HashSet<string> _creatures;

    /// <param name="spells">The spells by id.</param>
    /// <param name="creatures">The creatures there are, of those the spells call.</param>
    internal SpellCatalogue(IReadOnlyDictionary<string, Spell> spells, IEnumerable<string>? creatures = null) =>
        (Spells, _creatures) = (spells, new(creatures ?? [], StringComparer.Ordinal));

    /// <summary>The spells by id, in their order.</summary>
    public IReadOnlyDictionary<string, Spell> Spells { get; }

    /// <summary>
    /// Whether the game has every creature the spell calls (one that calls none: yes). While it hasn't, no tower offers the spell and it can't be
    /// learned (GM7-10); with the creatures' files that comes on by itself.
    /// </summary>
    public bool HasCreaturesOf(Spell spell) => SpellRules.CreaturesOf(spell).All(_creatures.Contains);

    /// <summary>
    /// The spells a sheet's bearer knows, in the order they were learned, each with its ranks. One that isn't among the game's is passed over:
    /// its mod is gone, and once the mod is back it is known again as it was (GM7-P14).
    /// </summary>
    public IEnumerable<(KnownSpell Known, Spell Spell)> KnownBy(ActorSheet sheet) =>
        from known in sheet.SpellsOrEmpty where Spells.ContainsKey(known.Id) select (known, Spells[known.Id]);

    /// <summary>The game's: an entry in the folder that isn't a spell, or one with a problem, is the data's <see cref="DataFileException"/>.</summary>
    public static SpellCatalogue Load(VirtualFileSystem data) => From(data, strict: true);

    /// <summary>The checks' and the screens': one bad entry keeps out only itself.</summary>
    public static SpellCatalogue Read(VirtualFileSystem data) => From(data, strict: false);

    static SpellCatalogue From(VirtualFileSystem data, bool strict)
    {
        var statuses = (strict ? BattleElements.Load(data) : BattleElements.Read(data)).Statuses;
        var spells = new OrderedDictionary<string, Spell>(StringComparer.Ordinal);
        foreach (var (id, spell) in ItemCatalogue.Entries<Spell>(data, Spell.Folder, NameRule.Plain, strict, spell => spell.Order))
            if (Problem(spell, statuses, data) is not { } problem)
                spells.Add(id, spell);
            else if (strict)
                throw data.Problem(NameRule.Plain.PathOf(Spell.Folder, id)!, problem);
        return new(spells, spells.Values.SelectMany(SpellRules.CreaturesOf).Distinct().Where(id => NameRule.Plain.PathOf(Creatures, id) is { } path && data.Exists(path) && data.IsRecord(path)));
    }

    // The first thing wrong with it: by itself, then in what it names, then as its statuses are.
    static string? Problem(Spell spell, IReadOnlyDictionary<string, BattleStatus> statuses, VirtualFileSystem data) =>
        RecordChecks.Check(spell).FirstOrDefault()?.ToString()
        ?? First(SpellRules.Named<BattleStatus>(spell).Where(named => !statuses.ContainsKey(named.Id)).Select(named => (named.At, $"no status \"{named.Id}\"")))
        ?? First(SpellRules.Named<Race>(spell).Where(named => !SpellRules.IsThere<Race>(data, named.Id)).Select(named => (named.At, $"no race \"{named.Id}\"")))
        ?? First(SpellRules.OfItsStatuses(spell, id => statuses.GetValueOrDefault(id)));

    static string? First(IEnumerable<(RecordPath At, string Problem)> found) => found.Select(one => new RecordProblem(one.At, one.Problem).ToString()).FirstOrDefault();
}
