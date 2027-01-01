using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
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
        ["call-the-storm-lightning-unique"] = "GM13", ["stonecrust-earth-unique"] = "GM13", ["summon-imp-retinue-dark-summon"] = "", ["thunderbolt-of-talos-lightning-unique"] = "",
        ["vulcanic-charge-fire-unique"] = "", ["war-horn-basic-unique"] = "", ["wheel-of-the-year-nature-unique"] = "",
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
            // Whom a spell calls isn't there yet, which is refused first: B3 brings the creatures (with some made up: BattleSpellSummonsTests).
            var why = Tried(id, spell, unfinished: false, out var happened);
            if (why != (PartsOf(spell).Any(part => part is SpellPart.Summon) ? Refusal.NoSuchCreature : waits ? Refusal.SpellUnfinished : null))
                wrong.Add($"{id}: {why}");
            else if (why is null && !happened.Any(one => one is HpLost { Cause.Kind: CauseKind.Spell } or HpRestored or ManaRestored or EffectBegan or BarrierRaised or EffectCured or EffectDispelled or NothingToDispel or MeterPushed))
                wrong.Add($"{id}: nothing but {Told(happened)}");
        }
        Assert.Equal([], wrong);
    }

    // Parts that wait, by their kind or by what they say beside it: hits, healing and statuses that would strike, draw a miss or bring a status, were they played.
    static readonly IReadOnlyList<SpellPart> Waiting =
    [
        new SpellPart.Defeat { To = SpellPart.Target, PerThousand = 1000 }, Strikes(SpellPart.AllEnemies) with { When = new() { Resisted = true } }, Strikes(SpellPart.Target) with { More = [More(50, per: SpellMore.EnemiesDefeated)] },
        Puts(SpellPart.Target, "soaked") with { While = [new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = [Strikes(SpellPart.AllEnemies)] }] },
        new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Falls, Turns = 2, Then = [Heals(SpellPart.Other)] }, Puts(SpellPart.Target, "exposed") with { BossResistsPercent = 50 }, Lasts(SpellPart.Target, new DrainHealingPercent { Amount = 20 }),
    ];

    /// <summary>
    /// What waits is passed over as if it weren't there: every spell, and one here with a part of each kind that is played, does with its own such parts, and with others before and behind each
    /// of its parts, what the rest of it does alone.
    /// </summary>
    [Fact]
    public void TheRestOfASpellThatWaitsPlaysWithoutIt()
    {
        Assert.All(Waiting, part => Assert.NotNull(LaterSteps.Of(part)));
        var all = Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "exposed") with { Chance = 50 }, Strikes(SpellPart.AllEnemies, 10), Puts(SpellPart.AllEnemies, "soaked") with { Chance = 50 }, Heals(SpellPart.Self),
            Puts(SpellPart.Self, "blessed") with { SharePercent = 10 }, new SpellPart.Barrier { To = SpellPart.AllAllies, Percent = 10, Turns = 2 }, new SpellPart.Cure { To = SpellPart.Self, Amount = 1 },
            new SpellPart.EndStatuses { To = SpellPart.Target, Statuses = ["chilled"] }, Slows(SpellPart.Target));
        foreach (var (id, spell) in Spells.Where(spell => !PartsOf(spell.Value).Any(part => part is SpellPart.Summon)).Append(KeyValuePair.Create(Id, all)))
        {
            Assert.Null(Tried(id, With(spell, [.. PartsOf(spell).SelectMany(part => Waiting.Append(part)), .. Waiting]), unfinished: true, out var happened));
            Assert.Null(Tried(id, With(spell, [.. PartsOf(spell).Where(part => LaterSteps.Of(part) is null)]), unfinished: true, out var alone));
            Assert.True(BattleWhole.Difference(alone, happened) is null, $"{id}: {Told(happened)}, not {Told(alone)}");
        }
    }

    static Spell With(Spell spell, IReadOnlyList<SpellPart> parts) => spell.Seasons is { Count: > 0 } seasons ? spell with { Seasons = [seasons[0] with { Parts = parts }] } : spell with { Parts = parts };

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
            Knowing(fighter, new KnownSpell { Id = id }).Sheet = fighter.Sheet with { Hp = fighter.Sheet.Hp / 3 + 1, Mana = fighter == all[0] ? 1000 : 10 };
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
