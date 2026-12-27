using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>Every spell the game has, cast in a battle (GM7 step A8): what can be cast does something, and what waits for a later step's rule is refused for that alone.</summary>
public class GameSpellsCastTests
{
    /// <summary>What the seven spells the game keeps as they were wait for (<see cref="LaterSteps"/>); none: they are whole.</summary>
    static readonly IReadOnlyDictionary<string, string> Kept = new Dictionary<string, string>
    {
        ["call-the-storm-lightning-unique"] = "GM13", ["stonecrust-earth-unique"] = "GM13", ["summon-imp-retinue-dark-summon"] = "A14 A24", ["thunderbolt-of-talos-lightning-unique"] = "",
        ["vulcanic-charge-fire-unique"] = "A9", ["war-horn-basic-unique"] = "A14", ["wheel-of-the-year-nature-unique"] = "",
    };

    static IReadOnlyDictionary<string, Spell> Spells => SpellDataTests.Committed().Spells;

    static IReadOnlyList<SpellPart> PartsOf(Spell spell) => spell.Seasons is { Count: > 0 } seasons ? seasons[0].Parts : spell.Parts;

    [Fact]
    public void WhatTheSevenKeptOnesWaitForIsKnown() =>
        Assert.Equal(Kept.OrderBy(one => one.Key, StringComparer.Ordinal),
            Spells.Where(spell => OldSpells.Kept.Contains(spell.Key)).Select(spell => KeyValuePair.Create(spell.Key, string.Join(" ", LaterSteps.Of(spell.Value, PartsOf(spell.Value))))).OrderBy(one => one.Key, StringComparer.Ordinal));

    [Fact]
    public void ASpellIsCastWholeOrWaitsForItsStep()
    {
        var wrong = new List<string>();
        foreach (var (id, spell) in Spells)
        {
            var waits = LaterSteps.Of(spell, PartsOf(spell)).Count > 0;
            // Whoever isn't there yet is refused first: B3 brings the creatures.
            var why = Tried(id, spell, unfinished: false, out var happened);
            if (why != (waits ? PartsOf(spell).Any(part => part is SpellPart.Summon) ? Refusal.NoSuchCreature : Refusal.SpellUnfinished : null))
                wrong.Add($"{id}: {why}");
            else if (why is null && !happened.Any(one => one is HpLost { Cause.Kind: CauseKind.Spell } or HpRestored or EffectBegan or BarrierRaised or EffectCured))
                wrong.Add($"{id}: nothing but {Told(happened)}");
        }
        Assert.Equal([], wrong);
    }

    /// <summary>The rest of a spell that waits can be played by the tests, with nothing of what waits.</summary>
    [Fact]
    public void TheRestOfASpellThatWaitsPlaysWithoutIt()
    {
        foreach (var (id, spell) in Spells.Where(spell => !PartsOf(spell.Value).Any(part => part is SpellPart.Summon)))
        {
            Assert.Null(Tried(id, spell, unfinished: true, out var happened));
            Assert.Contains(happened, one => one is SpellCast { ActionPoints: >= 0 });
        }
    }

    // Three against three, everybody wounded and with something good and something bad on them, one of each side fallen.
    static Refusal? Tried(string id, Spell spell, bool unfinished, out IReadOnlyList<BattleEvent> happened)
    {
        List<Fighter> all = [Hero(), Friend(), Friend(id: "second"), Friend(id: "fallen"), Foe(), Foe(id: "other"), Foe(id: "third"), Foe(id: "slain")];
        if (spell.Casters is { Count: > 0 } casters)
            all[0] = new("hero", "Hero", BattleSide.Party, all[0].Sheet) { CalledAs = casters[0] };
        var rules = RulesWith(new Dictionary<string, Spell> { [id] = spell }, unfinished);
        // Whatever may happen does: Whistling Wind has nothing but a chance.
        var battle = new Battle(rules, all, () => 0);
        battle.Start();
        foreach (var fighter in all)
        {
            Knowing(fighter, new KnownSpell { Id = id }).Sheet = fighter.Sheet with { Hp = fighter.Sheet.Hp / 3 + 1, Mana = 1000 };
            foreach (var status in new[] { "bleeding", "blessed", "chilled" })
                Bear(fighter, new TimedEffect($"status:{status}", status, new BattleEffect.Status(status, Rules.Elements.Statuses[status], 1, 1, 5, [])) { Ends = 9 });
        }
        foreach (var fallen in new[] { "fallen", "slain" })
            Hurt(battle.Find(fallen)!, 0);
        var target = battle.Find(spell.Target switch { Spell.Enemy or Spell.EnemyOrAlly => "foe", Spell.FallenAlly => "fallen", _ => "friend" });
        var why = battle.WhyNotCast(id, target);
        happened = why is null ? battle.Cast(id, target) : [];
        return why;
    }
}
