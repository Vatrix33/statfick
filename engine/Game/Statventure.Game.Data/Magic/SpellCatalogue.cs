using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// The game's spells (GM7 step A3): the entries of <see cref="Spell.Folder"/> by id, in their <c>order</c>. A spell that its checks refuse, or
/// that names a status there isn't, would do something else than it says, so none gets in: <see cref="Read"/> leaves it out, and for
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

    internal SpellCatalogue(IReadOnlyDictionary<string, Spell> spells) => Spells = spells;

    /// <summary>The spells by id, in their order.</summary>
    public IReadOnlyDictionary<string, Spell> Spells { get; }

    /// <summary>The game's: an entry in the folder that isn't a spell, or one with a problem, is the data's <see cref="DataFileException"/>.</summary>
    public static SpellCatalogue Load(VirtualFileSystem data) => From(data, strict: true);

    /// <summary>The checks' and the screens': one bad entry keeps out only itself.</summary>
    public static SpellCatalogue Read(VirtualFileSystem data) => From(data, strict: false);

    static SpellCatalogue From(VirtualFileSystem data, bool strict)
    {
        var statuses = (strict ? BattleElements.Load(data) : BattleElements.Read(data)).Statuses;
        var spells = new OrderedDictionary<string, Spell>(StringComparer.Ordinal);
        foreach (var (id, spell) in ItemCatalogue.Entries<Spell>(data, Spell.Folder, NameRule.Plain, strict, spell => spell.Order))
            if (Problem(spell, statuses) is not { } problem)
                spells.Add(id, spell);
            else if (strict)
                throw data.Problem(NameRule.Plain.PathOf(Spell.Folder, id)!, problem);
        return new(spells);
    }

    // The first thing wrong with it: by itself, then as its statuses are.
    static string? Problem(Spell spell, IReadOnlyDictionary<string, BattleStatus> statuses) =>
        RecordChecks.Check(spell).FirstOrDefault()?.ToString()
        ?? SpellRules.StatusesNamed(spell).Where(named => !statuses.ContainsKey(named.Status)).Select(named => new RecordProblem(named.At, $"no status \"{named.Status}\"").ToString()).FirstOrDefault()
        ?? SpellRules.StatusesWithoutTurns(spell, id => statuses.GetValueOrDefault(id)).Select(found => new RecordProblem(found.At, found.Problem).ToString()).FirstOrDefault();
}
