using System.Globalization;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// What each rank bought at the Augmentation Circle is worth (GM7 step A7; SP10, SP14; Spell-Augmentation.md, 5): each of the nine words raises its own
/// numbers and no other, in every kind of part and of lasting effect, wherever in the spell it stands.
/// </summary>
public class SpellRanksTests
{
    static SpellCaster Caster { get; } = new() { Attributes = new(100, 100, 100, 100, 100, 100, 100, 100) };

    static KnownSpell Bought(params (string Word, int Ranks)[] ranks) => new() { Ranks = ranks.ToDictionary(one => one.Word, one => one.Ranks) };

    /// <summary>A spell that offers everything.</summary>
    static Spell With(params SpellPart[] parts) => new() { Name = "Try", Element = "fire", Mana = 100, Power = new() { Base = 100 }, Parts = parts, Augments = Spell.AllAugments };

    static SpellPart Raised(SpellPart part, string word, int ranks = 1) => SpellNumbers.Of(With(part), Caster, Bought((word, ranks))).Spell.Parts[0];

    static bool IsNumber(FieldShape field) => (field.Value.Kind == ValueKind.Nullable ? field.Value.Element! : field.Value).IsNumber;

    /// <summary>Every number of a part, those inside it too, by the kind it stands in and its field there ("spell.damage strikes"); null where it isn't set.</summary>
    static IEnumerable<(string Where, double? Value)> Numbers(object record, string? of = null)
    {
        var shape = RecordShape.Of(record.GetType());
        foreach (var field in shape.Fields)
        {
            var where = of is null ? $"{shape.Name} {field.JsonName}" : $"{of}.{field.JsonName}";
            IEnumerable<(string, double?)> inside = field.Get(record) switch
            {
                IReadOnlyList<SpellPart> parts => parts.SelectMany(part => Numbers(part)),
                IReadOnlyList<SpellMore> more => more.SelectMany(one => Numbers(one, where)),
                Effect effect => Numbers(effect),
                SpellCondition condition => Numbers(condition, where),
                var value when IsNumber(field) => [(where, value is null ? null : Convert.ToDouble(value, CultureInfo.InvariantCulture))],
                _ => [],
            };
            foreach (var found in inside)
                yield return found;
        }
    }

    static List<(string Where, double? Value)> Numbers(Spell spell) => [.. spell.PartLists.SelectMany(list => list.Parts).SelectMany(part => Numbers(part))];

    /// <summary>What ranks change in the parts, a line for each number that stands somewhere else: "spell.damage penetration: 30 → 40, none → 10".</summary>
    static string Changed(Spell spell, string word, int ranks = 1)
    {
        var (before, after) = (Numbers(SpellNumbers.Of(spell, Caster).Spell), Numbers(SpellNumbers.Of(spell, Caster, Bought((word, ranks))).Spell));
        Assert.Equal(before.Select(one => one.Where), after.Select(one => one.Where));
        static string N(double? value) => value is { } number ? JsValues.ToJsString(number) : "none";
        return string.Join("\n", before.Zip(after).Where(pair => pair.First.Value != pair.Second.Value).GroupBy(pair => pair.First.Where).OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => $"{group.Key}: {string.Join(", ", group.Select(pair => $"{N(pair.First.Value)} → {N(pair.Second.Value)}").Distinct())}"));
    }

    /// <summary>The spell with every kind of part and every field set (SpellRecordTests): which numbers one rank of a word changes, and into what.</summary>
    [Fact]
    public void EachWordRaisesItsOwnNumbersOfEveryPart()
    {
        var every = SpellRecordTests.EveryPart();
        foreach (var word in new[] { Spell.AugmentPower, Spell.AugmentMana, Spell.AugmentVitality, Spell.AugmentMight, Spell.AugmentSpeed })
            Assert.Equal((word, ""), (word, Changed(every, word)));
        Assert.Equal("""
            spell.damage penetration: 30 → 40, none → 10
            """, Changed(every, Spell.AugmentPenetration));
        Assert.Equal("""
            spell.damage chance: 40 → 48
            spell.defeat perThousand: 30 → 36
            spell.drain chance: 12.5 → 15
            """, Changed(every, Spell.AugmentChance));
        Assert.Equal("""
            spell.barrier turns: 3 → 4
            spell.charge turns: 3 → 4
            spell.clone turns: 2 → 3
            spell.death-guard turns: 2 → 3
            spell.debuff-guard turns: 3 → 4
            spell.dominate turns: 2 → 3
            spell.draw-spells turns: 3 → 4
            spell.field turns: 3 → 4
            spell.hit-guard turns: 3 → 4
            spell.images turns: 3 → 4
            spell.lasting turns: 1 → 2, 2 → 3, 3 → 4
            spell.link turns: 3 → 4
            spell.next-spell turns: 2 → 3
            spell.rise-again turns: 3 → 4
            spell.shape turns: 3 → 4
            spell.spell-guard turns: 3 → 4
            spell.status turns: 3 → 4
            spell.trigger turns: 3 → 4
            spell.weather turns: 15 → 16
            """, Changed(every, Spell.AugmentDuration));
        // Not here: what is bad for the caster's side where it stands (GM7-50), less damage dealt by itself, more healing by drains and ranged attacks that miss for its enemies.
        Assert.Equal("""
            effect.healing-mana-percent amount: 10 → 11
            effect.incoming-element-damage-percent amount: -20 → -22
            effect.intercept-ally-attack-chance amount: 25 → 27.5
            spell.barrier damagePercent: 30 → 33
            spell.charge more.most: 45 → 49.5
            spell.charge more.percent: 50 → 55, 15 → 16.5
            spell.draw-spells manaPercent: 20 → 22
            spell.draw-spells percent: -50 → -55
            spell.link percent: 50 → 55
            spell.mana maxManaPercent: 5 → 5.5
            spell.mana-burn percent: 50 → 55
            spell.next-spell manaPercent: -30 → -33
            spell.next-spell powerPercent: 15 → 16.5
            spell.next-spell repeatPercent: 60 → 66
            spell.spell-guard reflectPercent: 60 → 66
            spell.spend-status morePercent: 50 → 55
            spell.status strength: 2 → 2.2
            spell.turn-meter percent: 25 → 27.5
            """, Changed(every, Spell.AugmentStrength));
    }

    /// <summary>Whom a part can be for: one of the caster's side, or an enemy.</summary>
    static IReadOnlyList<(string To, string Side)> Sides { get; } = [(SpellPart.Self, "friend"), (SpellPart.Target, "foe")];

    /// <summary>
    /// Every effect somebody can have for a while, each of its numbers alone 10 and -10, on the caster and on an enemy: a rank of strength makes it 11 where that is good for the caster's side,
    /// and leaves it where it is bad (GM7-50). What stays everywhere is counted (stacks, uses, hits, a limit), a time or a sum of Action Points.
    /// </summary>
    [Fact]
    public void StrengthRaisesWhatIsGoodForTheCastersSideOfEveryLastingEffect()
    {
        var kinds = AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key).Concat(SpellPart.Lasting.OfSpells).ToList();
        var found = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var kind in kinds)
            foreach (var field in RecordShape.Of(kind).Fields.Where(IsNumber))
            {
                Effect Of(double value)
                {
                    var form = JsonNode.Parse(RecordSerializer.ToJson(With(new SpellPart.Lasting { To = SpellPart.Self, Effect = (Effect)Activator.CreateInstance(kind)!, Turns = 1 })))!;
                    form["parts"]![0]!["effect"]![field.JsonName] = value;
                    return ((SpellPart.Lasting)RecordSerializer.FromJson<Spell>(form.ToJsonString()).Parts[0]).Effect;
                }
                var grows = new List<string>();
                foreach (var value in new[] { 10, -10 })
                    foreach (var (to, side) in Sides)
                    {
                        // Stacks and hits are no less than none.
                        if (value < 0 && field.Value is { Kind: ValueKind.Int32 })
                            continue;
                        var effect = Of(value);
                        var now = Convert.ToDouble(field.Get(((SpellPart.Lasting)Raised(new SpellPart.Lasting { To = to, Effect = effect, Turns = 1 }, Spell.AugmentStrength)).Effect), CultureInfo.InvariantCulture);
                        Assert.True(now == value || now == value * 1.1, $"{RecordShape.Of(kind).Name} {field.JsonName}: {now}");
                        if (now != value)
                            grows.Add($"{(value > 0 ? "more" : "less")} on a {side}");
                    }
                var how = grows.Count == 0 ? "nowhere" : string.Join(", ", grows);
                (found.TryGetValue(how, out var list) ? list : found[how] = []).Add($"{RecordShape.Of(kind).Name["effect.".Length..]} {field.JsonName}");
            }
        // 45 numbers of the 62 kinds.
        Assert.Equal((62, 45), (kinds.Count, found.Where(one => one.Key != "nowhere").Sum(one => one.Value.Count)));
        Assert.Equal("""
            more on a foe, less on a foe: class-poison amount
            more on a foe, less on a foe: class-poison percentMaxHp
            more on a foe, less on a foe: poison-dot amount
            more on a foe, less on a foe: poison-dot percentMaxHp
            more on a foe, less on a friend: incoming-attack-damage-percent amount
            more on a foe, less on a friend: incoming-element-damage-percent amount
            more on a foe, less on a friend: incoming-race-damage-percent amount
            more on a foe, less on a friend: incoming-spell-damage-percent amount
            more on a foe, less on a friend: incoming-weapon-damage-percent amount
            more on a foe, less on a friend: incoming-weapon-hit-percent amount
            more on a foe, less on a friend: turn-start-max-hp-loss-percent amount
            more on a friend, less on a foe: all-stats-percent amount
            more on a friend, less on a foe: all-stats-percent-per-blood-supply amount
            more on a friend, less on a foe: armor-pierce-percent amount
            more on a friend, less on a foe: crit-chance-percent amount
            more on a friend, less on a foe: crit-damage-percent amount
            more on a friend, less on a foe: damage-dealt-percent amount
            more on a friend, less on a foe: damage-lifesteal-percent amount
            more on a friend, less on a foe: defense-percent amount
            more on a friend, less on a foe: defense-permanent-percent amount
            more on a friend, less on a foe: drain-healing-percent amount
            more on a friend, less on a foe: element-resistance-percent amount
            more on a friend, less on a foe: elite-damage-percent amount
            more on a friend, less on a foe: healing-given-percent amount
            more on a friend, less on a foe: healing-mana-percent amount
            more on a friend, less on a foe: healing-received-percent amount
            more on a friend, less on a foe: incoming-attack-miss-chance amount
            more on a friend, less on a foe: incoming-spell-miss-chance amount
            more on a friend, less on a foe: intercept-ally-attack-chance amount
            more on a friend, less on a foe: low-hp-fury amount
            more on a friend, less on a foe: low-hp-fury evasion
            more on a friend, less on a foe: max-hp-percent amount
            more on a friend, less on a foe: outgoing-attack-damage-percent amount
            more on a friend, less on a foe: spell-cost-percent amount
            more on a friend, less on a foe: spell-power-percent amount
            more on a friend, less on a foe: stat-percent amount
            more on a friend, less on a foe: stat-permanent-percent amount
            more on a friend, less on a foe: weapon-hit-percent amount
            more on a friend, less on a foe: weapon-lifesteal-percent amount
            more on a friend, less on a friend: barrier-percent amount
            more on a friend, less on a friend: rise-again-percent amount
            more on a friend, less on a friend: taunt-chance amount
            more on a friend, less on a friend: turn-start-restore-percent hp
            more on a friend, less on a friend: turn-start-restore-percent mana
            more on a friend, less on a friend: undying healPercent
            nowhere: damage-dealt-percent hits
            nowhere: defeat-chance-times times
            nowhere: incoming-attack-damage-percent hits
            nowhere: incoming-defeat-chance-times times
            nowhere: low-hp-fury thresholdPercent
            nowhere: spell-cost-percent maxTier
            nowhere: spell-cost-percent minTier
            nowhere: spell-power-percent maxTier
            nowhere: status-full-at stacks
            nowhere: stun-chance amount
            nowhere: target-priority-flat amount
            nowhere: turn-start-ap amount
            nowhere: turn-start-restore-percent lookbackTurns
            """, string.Join("\n", found.SelectMany(one => one.Value.Order(StringComparer.Ordinal).Select(name => $"{one.Key}: {name}"))));
    }

    /// <summary>
    /// What ranks leave as it is on the caster's own side is what a cure takes away there: for every kind a battle puts on somebody, what is on them afterwards says whether it harms.
    /// </summary>
    [Fact]
    public void WhatHarmsIsWhatACureTakesAway()
    {
        var asked = 0;
        foreach (var kind in AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key))
            foreach (var amount in new[] { 20.0, -20 })
            {
                var effect = (Effect)Activator.CreateInstance(kind)!;
                kind.GetProperty("Amount")?.SetValue(effect, amount);
                var (hero, foe) = (ClassScenes.Hero(ClassScenes.Skills(ClassScenes.Does(ClassScenes.Target(effect, 2))) with { BloodSupplies = 3 }), ClassScenes.Foe());
                ClassScenes.Begun(hero, foe).Use(foe, kind == typeof(StunChance) ? [0] : []);
                if (foe.Effects.Count == 0)
                    continue;
                Assert.Equal((Effect.TypeOf(kind), amount, foe.Effects.Any(timed => timed.Effect.Harmful)), (Effect.TypeOf(kind), amount, Battle.Harms(effect)));
                asked++;
            }
        Assert.Equal(73, asked);
        // Two kinds that have no rule yet (A12) and whose number is a factor, so what it is above 1 or below counts.
        Assert.Equal((true, false), (Battle.Harms(new IncomingDefeatChanceTimes { Times = 3 }), Battle.Harms(new IncomingDefeatChanceTimes { Times = 0.5 })));
        Assert.Equal((false, true), (Battle.Harms(new DefeatChanceTimes { Times = 2 }), Battle.Harms(new DefeatChanceTimes { Times = 0.5 })));
    }

    /// <summary>
    /// The approved drafts that take something from the caster or an ally beside what they give, all there are among the 549 (GM7-50): five ranks raise what is given by half and leave what is taken.
    /// Beside them the two whose number looks like one and isn't: a rod's drawn spells do less, and a bond's share is what the ally is spared.
    /// </summary>
    [Fact]
    public void WhatTheDraftsTakeFromTheCastersSideStays()
    {
        static SpellPart.Lasting Has(string to, Effect effect) => new() { To = to, Effect = effect, Turns = 3 };
        (string Name, string[] Says, SpellPart[] Parts, string Raised)[] drafts =
        [
            ("Fortress of Stone", ["Armor +25%", "Evasion −10%"],
                [Has(SpellPart.AllAllies, new DefensePercent { Target = "armor", Amount = 25 }), Has(SpellPart.AllAllies, new DefensePercent { Target = "evasion", Amount = -10 })], "effect.defense-percent amount: 25 → 37.5"),
            ("Stone Bastion", ["Armor +40%", "Evasion −10%"],
                [Has(SpellPart.Ally, new DefensePercent { Target = "armor", Amount = 40 }), Has(SpellPart.Ally, new DefensePercent { Target = "evasion", Amount = -10 })], "effect.defense-percent amount: 40 → 60"),
            ("Crimson Fury", ["deal 20% more", "heal them for 10%", "take 10% more damage"],
                [
                    Has(SpellPart.Ally, new OutgoingAttackDamagePercent { Amount = 20 }), Has(SpellPart.Ally, new DamageLifestealPercent { Amount = 10 }),
                    Has(SpellPart.Ally, new IncomingAttackDamagePercent { Amount = 10 }),
                ],
                "effect.damage-lifesteal-percent amount: 10 → 15\neffect.outgoing-attack-damage-percent amount: 20 → 30"),
            ("Immolate", ["gain 20% power", "lose 3% of your maximum HP"],
                [Has(SpellPart.Self, new SpellPowerPercent { Amount = 20 }), Has(SpellPart.Self, new TurnStartMaxHpLossPercent { Amount = 3 })], "effect.spell-power-percent amount: 20 → 30"),
            ("Supercharge", ["gains 40% power", "costs 30% more Mana"], [new SpellPart.NextSpell { To = SpellPart.Ally, Turns = 2, PowerPercent = 40, ManaPercent = 30 }], "spell.next-spell powerPercent: 40 → 60"),
            ("Lightning Rod", ["for 50% less", "equal to 20% of the damage"],
                [new SpellPart.DrawSpells { To = SpellPart.Ally, Turns = 3, Elements = ["lightning"], Percent = -50, ManaPercent = 20 }], "spell.draw-spells manaPercent: 20 → 30\nspell.draw-spells percent: -50 → -75"),
            ("Sanguine Bond", ["half of the damage they take is moved to you instead"], [new SpellPart.Link { To = SpellPart.Ally, Onto = SpellPart.Self, Turns = 3, Percent = 50, Moves = true }], "spell.link percent: 50 → 75"),
        ];
        foreach (var (name, says, parts, raised) in drafts)
        {
            var draft = Assert.Single(SpellDrafts.All, draft => draft.Name == name);
            Assert.All(says, words => Assert.Contains(words, draft.Rule));
            Assert.Contains("Effect strength", draft.Augments);
            Assert.Equal((name, raised), (name, Changed(With(parts), Spell.AugmentStrength, 5)));
        }
    }

    /// <summary>The parts a rank of strength raises, on the caster's side and on an enemy, their numbers above and below 0: again only what is good for the caster's side (GM7-50).</summary>
    [Fact]
    public void StrengthRaisesWhatIsGoodForTheCastersSideOfEveryPart()
    {
        static SpellPart.Trigger At(string at, SpellPart inside) => new() { To = SpellPart.Self, At = at, Turns = 3, Then = [inside] };
        (string What, Func<string, SpellPart> Part)[] parts =
        [
            ("a status that harms", to => new SpellPart.PutStatus { To = to, Status = "chilled", Turns = 2 }),
            ("a status that helps", to => new SpellPart.PutStatus { To = to, Status = "blessed", Turns = 2 }),
            ("a status of a hit's element", to => new SpellPart.PutStatus { To = to, OfElement = true, Turns = 2 }),
            ("a status nobody knows", to => new SpellPart.PutStatus { To = to, Status = "tarred", Turns = 2 }),
            ("the next spell stronger", to => new SpellPart.NextSpell { To = to, PowerPercent = 20 }),
            ("the next spell weaker", to => new SpellPart.NextSpell { To = to, PowerPercent = -20 }),
            ("the next spell dearer", to => new SpellPart.NextSpell { To = to, ManaPercent = 20 }),
            ("the next spell cheaper", to => new SpellPart.NextSpell { To = to, ManaPercent = -20 }),
            ("the next spell again", to => new SpellPart.NextSpell { To = to, RepeatPercent = 20 }),
            ("a spell sent back", to => new SpellPart.SpellGuard { To = to, ReflectPercent = 20 }),
            ("spells drawn that do more", to => new SpellPart.DrawSpells { To = to, Percent = 20 }),
            ("spells drawn that do less", to => new SpellPart.DrawSpells { To = to, Percent = -20 }),
            ("spells drawn that give Mana", to => new SpellPart.DrawSpells { To = to, ManaPercent = 20 }),
            ("damage shared with an enemy", to => new SpellPart.Link { To = to, Onto = SpellPart.OtherEnemies, Percent = 20 }),
            ("damage shared with the caster", to => new SpellPart.Link { To = to, Onto = SpellPart.Self, Percent = 20 }),
            ("damage moved to the caster", to => new SpellPart.Link { To = to, Onto = SpellPart.Self, Percent = 20, Moves = true }),
            ("Mana burnt", to => new SpellPart.ManaBurn { To = to, Percent = 20 }),
            ("a turn sooner", to => new SpellPart.TurnMeter { To = to, Percent = 20 }),
            ("a turn later", to => new SpellPart.TurnMeter { To = to, Percent = -20 }),
            ("a status spent", to => new SpellPart.SpendStatus { To = to, Status = "burning", MorePercent = 20 }),
            ("a barrier", to => new SpellPart.Barrier { To = to, DamagePercent = 20 }),
            ("Mana", to => new SpellPart.Mana { To = to, MaxManaPercent = 20 }),
            ("a charge that does more", to => new SpellPart.Charge { To = to, More = [new() { Percent = 20 }] }),
            ("a charge that does less", to => new SpellPart.Charge { To = to, More = [new() { Percent = -20 }] }),
            ("healing each turn", to => At(SpellPart.Trigger.TurnStart, new SpellPart.Heal { To = to, MaxHpPercent = 20 })),
            ("damage each turn", to => At(SpellPart.Trigger.TurnStart, new SpellPart.Damage { To = to, Percent = 20 })),
            ("a blow's damage", to => At(SpellPart.Trigger.Struck, new SpellPart.Damage { To = to, DamagePercent = 20 })),
            ("Armor that grows", to => new SpellPart.Lasting { To = to, Effect = new DefensePercent { Target = "armor" }, More = [new() { Percent = 20, Per = SpellMore.EnemiesDefeated, Most = 40 }] }),
            ("Armor that shrinks", to => new SpellPart.Lasting { To = to, Effect = new DefensePercent { Target = "armor" }, More = [new() { Percent = -20, Per = SpellMore.EnemiesDefeated, Most = 40 }] }),
            ("damage taken that grows", to => new SpellPart.Lasting { To = to, Effect = new IncomingAttackDamagePercent(), More = [new() { Percent = 20, Per = SpellMore.EnemiesDefeated, Most = 40 }] }),
        ];
        var caster = Caster with { Statuses = BattleElementsRecordTests.Game.Statuses };
        Assert.Equal((true, false), (caster.Statuses["blessed"].Helps, caster.Statuses["chilled"].Helps));
        string Grows(Func<string, SpellPart> part)
        {
            var sides = Sides.Where(side =>
            {
                string Now(KnownSpell? known) => RecordSerializer.ToJson(SpellNumbers.Of(With(part(side.To)), caster, known).Spell);
                return Now(null) != Now(Bought((Spell.AugmentStrength, 1)));
            }).Select(side => side.Side).ToList();
            return sides.Count == 0 ? "nowhere" : string.Join(" and ", sides);
        }
        Assert.Equal("""
            a status that harms: foe
            a status that helps: friend
            a status of a hit's element: foe
            a status nobody knows: friend and foe
            the next spell stronger: friend
            the next spell weaker: foe
            the next spell dearer: foe
            the next spell cheaper: friend
            the next spell again: friend
            a spell sent back: friend
            spells drawn that do more: foe
            spells drawn that do less: friend
            spells drawn that give Mana: friend
            damage shared with an enemy: friend and foe
            damage shared with the caster: nowhere
            damage moved to the caster: friend
            Mana burnt: foe
            a turn sooner: friend
            a turn later: foe
            a status spent: foe
            a barrier: friend
            Mana: friend
            a charge that does more: friend
            a charge that does less: foe
            healing each turn: friend
            damage each turn: foe
            a blow's damage: foe
            Armor that grows: friend
            Armor that shrinks: foe
            damage taken that grows: foe
            """, string.Join("\n", parts.Select(one => $"{one.What}: {Grows(one.Part)}")));
        // What it comes to at the most goes with it, whichever sign it has.
        SpellMore More(string to, double percent) => ((SpellPart.Lasting)Raised(new SpellPart.Lasting { To = to, Effect = new DefensePercent { Target = "armor", Amount = 25 }, More = [new() { Percent = percent, Per = SpellMore.EnemiesDefeated, Most = 40 }] }, Spell.AugmentStrength)).More![0];
        Assert.Equal((22, 44), (More(SpellPart.Self, 20).Percent, More(SpellPart.Self, 20).Most));
        Assert.Equal((-20, 40), (More(SpellPart.Self, -20).Percent, More(SpellPart.Self, -20).Most));
        // One effect with two numbers: each by itself.
        LowHpFury Fury(string to) => (LowHpFury)((SpellPart.Lasting)Raised(new SpellPart.Lasting { To = to, Effect = new LowHpFury { Amount = 20, Evasion = -10, ThresholdPercent = 50 } }, Spell.AugmentStrength)).Effect;
        Assert.Equal((22, -10, 50), (Fury(SpellPart.Self).Amount, Fury(SpellPart.Self).Evasion, Fury(SpellPart.Self).ThresholdPercent));
        Assert.Equal((20, -11, 50), (Fury(SpellPart.Target).Amount, Fury(SpellPart.Target).Evasion, Fury(SpellPart.Target).ThresholdPercent));
    }

    /// <summary>Whose side a part is for: each word, and inside another part whoever bears that, and the other one of its moment.</summary>
    [Fact]
    public void EveryWordOfWhomSaysASide()
    {
        // 10 more Armor grows on the caster's side, 10 less on an enemy.
        bool IsOwn(Func<SpellPart, SpellPart> around, string to)
        {
            var (more, less) = (Grown(10), Grown(-10));
            Assert.NotEqual(more, less);
            return more;
            bool Grown(double amount)
            {
                var part = SpellNumbers.Of(With(around(new SpellPart.Lasting { To = to, Effect = new DefensePercent { Target = "armor", Amount = amount }, Turns = 2 })), Caster with { Statuses = BattleElementsRecordTests.Game.Statuses }, Bought((Spell.AugmentStrength, 1))).Spell.Parts[0];
                while (part.Parts.Count > 0)
                    part = part.Parts[0];
                return ((DefensePercent)((SpellPart.Lasting)part).Effect).Amount != amount;
            }
        }
        string[] words = [.. RecordShape.Of(typeof(SpellPart.Lasting)).Field("to")!.Choices!];
        string[] foes = [SpellPart.Target, SpellPart.AllEnemies, SpellPart.OtherEnemies, SpellPart.RandomEnemy, SpellPart.AnotherEnemy];
        Assert.Equal(17, words.Length);
        Assert.All(words.Except([SpellPart.Bearer, SpellPart.Other]), word => Assert.Equal((word, !foes.Contains(word)), (word, IsOwn(part => part, word))));
        Func<SpellPart, SpellPart> At(string to, string moment, string? status = null) => part => new SpellPart.Trigger { To = to, At = moment, Status = status, Then = [part] };
        foreach (var to in new[] { SpellPart.Ally, SpellPart.Target })
        {
            var own = to == SpellPart.Ally;
            void Holds(bool expected, Func<SpellPart, SpellPart> around, string word) => Assert.Equal((to, expected), (to, IsOwn(around, word)));
            Holds(own, part => new SpellPart.PutStatus { To = to, While = [part] }, SpellPart.Bearer);
            foreach (var moment in RecordShape.Of(typeof(SpellPart.Trigger)).Field("at")!.Choices!)
                Holds(own, At(to, moment), SpellPart.Bearer);
            foreach (var moment in new[] { SpellPart.Trigger.Struck, SpellPart.Trigger.Missed, SpellPart.Trigger.Hits, SpellPart.Trigger.EnemyFalls })
                Holds(!own, At(to, moment), SpellPart.Other);
            Holds(!own, part => new SpellPart.Charge { To = to, Then = [part] }, SpellPart.Other);
            Holds(own, At(to, SpellPart.Trigger.Heals), SpellPart.Other);
            foreach (var moment in new[] { SpellPart.Trigger.PutsStatus, SpellPart.Trigger.SidePutsStatus })
            {
                Holds(own, At(to, moment, "blessed"), SpellPart.Other);
                Holds(!own, At(to, moment, "chilled"), SpellPart.Other);
            }
            // Deeper down: who bears what is on whoever struck.
            Holds(!own, part => At(to, SpellPart.Trigger.Struck)(new SpellPart.PutStatus { To = SpellPart.Other, While = [part] }), SpellPart.Bearer);
            // The caster's own words mean the caster's side wherever they stand.
            Holds(true, At(to, SpellPart.Trigger.Struck), SpellPart.Self);
            Holds(false, At(to, SpellPart.Trigger.Struck), SpellPart.OtherEnemies);
        }
        Assert.True(IsOwn(part => new SpellPart.Shape { While = [part] }, SpellPart.Bearer));
    }

    /// <summary>What a part is part of says what a share means: an answer to a blow or something that comes every turn is the spell's effect; the same at once is its hit or its healing.</summary>
    [Fact]
    public void StrengthRaisesAShareByWhatItIsInsideOf()
    {
        SpellPart In(string at, SpellPart part) => ((SpellPart.Trigger)Raised(new SpellPart.Trigger { To = SpellPart.Self, At = at, Turns = 2, Then = [part] }, Spell.AugmentStrength)).Then[0];
        SpellPart.Damage thorns = new() { To = SpellPart.Other, Percent = 20 }, whole = new() { To = SpellPart.Other, Percent = 100 }, back = new() { To = SpellPart.Other, DamagePercent = 50 };
        Assert.Equal((22, 100), (((SpellPart.Damage)In(SpellPart.Trigger.TurnStart, thorns)).Percent, ((SpellPart.Damage)In(SpellPart.Trigger.TurnStart, whole)).Percent));
        Assert.Equal((55, 50), (((SpellPart.Damage)In(SpellPart.Trigger.Struck, back)).DamagePercent, ((SpellPart.Damage)In(SpellPart.Trigger.TurnStart, back)).DamagePercent));
        Assert.Equal((20, 20), (((SpellPart.Damage)In(SpellPart.Trigger.Struck, thorns)).Percent, ((SpellPart.Damage)Raised(thorns, Spell.AugmentStrength)).Percent));
        SpellPart.Heal healing = new() { To = SpellPart.Bearer, MaxHpPercent = 10 };
        Assert.Equal((11, 10), (((SpellPart.Heal)In(SpellPart.Trigger.TurnStart, healing)).MaxHpPercent, ((SpellPart.Heal)Raised(healing, Spell.AugmentStrength)).MaxHpPercent));
    }

    /// <summary>Whatever holds parts of its own (every kind that has a list of them), and the seasons: all of them are raised, deep down too.</summary>
    [Fact]
    public void RanksReachEveryPartInsideAnother()
    {
        IReadOnlyList<SpellPart> inside = [new SpellPart.Lasting { To = SpellPart.Bearer, Chance = 50, Turns = 2, Effect = new StatPercent { Target = "speed", Amount = 20 } }];
        SpellPart[] holders =
        [
            new SpellPart.Barrier { While = inside }, new SpellPart.PutStatus { While = inside }, new SpellPart.Hold { While = inside }, new SpellPart.Summon { While = inside }, new SpellPart.Shape { While = inside },
            new SpellPart.SpellField { While = inside }, new SpellPart.Charge { Then = inside }, new SpellPart.Trigger { Then = inside },
        ];
        static bool Holds(Type kind) => RecordShape.Of(kind).Fields.Any(field => kind.GetProperty(field.Name)!.PropertyType == typeof(IReadOnlyList<SpellPart>));
        Assert.Equal(RecordShape.Of(typeof(SpellPart)).Subtypes.Select(kind => kind.Type).Where(Holds).ToHashSet(), holders.Select(part => part.GetType()).ToHashSet());
        void All(SpellPart holder)
        {
            var ranks = Bought((Spell.AugmentChance, 1), (Spell.AugmentDuration, 1), (Spell.AugmentStrength, 1));
            void Same(IReadOnlyList<SpellPart> parts)
            {
                var one = Assert.IsType<SpellPart.Lasting>(Assert.Single(parts));
                Assert.Equal((holder.GetType(), 60, 3, 22), (holder.GetType(), one.Chance, one.Turns, Assert.IsType<StatPercent>(one.Effect).Amount));
            }
            Same(SpellNumbers.Of(With(holder), Caster, ranks).Spell.Parts[0].Parts);
            var deep = With(new SpellPart.Trigger { Then = [holder] });
            Same(SpellNumbers.Of(deep, Caster, ranks).Spell.Parts[0].Parts[0].Parts);
            Same(SpellNumbers.Of(deep with { Seasons = [new() { Season = "winter", Parts = deep.Parts }] }, Caster, ranks).Spell.Seasons![0].Parts[0].Parts[0].Parts);
        }
        Assert.All(holders, All);
    }

    [Fact]
    public void TheMostRanksAndWhatNoNumberPasses()
    {
        double? Chance(double chance, int ranks) => Raised(new SpellPart.ActionPoints { Chance = chance }, Spell.AugmentChance, ranks).Chance;
        // 30 %: 36, 42, … 60; never above 100.
        Assert.Equal([36, 42, 48, 54, 60, 100], new double?[] { Chance(30, 1), Chance(30, 2), Chance(30, 3), Chance(30, 4), Chance(30, 5), Chance(90, 5) });
        double? Sudden(double perThousand, int ranks, double? luck = null) => ((SpellPart.Defeat)Raised(new SpellPart.Defeat { PerThousand = perThousand, LuckPercent = luck }, Spell.AugmentChance, ranks)).PerThousand;
        // In 1000; with a share of the caster's 100 Luck a whole number.
        Assert.Equal([24, 40, 1000, 28, 13, 10], new[] { Sudden(20, 1), Sudden(20, 5), Sudden(900, 5), Sudden(20, 1, 3.5), Sudden(0, 1, 10.9), Sudden(0, 0, 10.4) });
        Assert.Null(((SpellPart.Defeat)Raised(new SpellPart.Defeat { HpBelowPercent = 15 }, Spell.AugmentChance)).PerThousand);
        double? Past(double? points, int ranks) => ((SpellPart.Damage)Raised(new SpellPart.Damage { Percent = 100, Penetration = points }, Spell.AugmentPenetration, ranks)).Penetration;
        Assert.Equal([10, 50, 60, 100], new[] { Past(null, 1), Past(null, 5), Past(30, 3), Past(60, 5) });
        // A share of all there is, and what a turn has of Speed.
        static T Strong<T>(T part) where T : SpellPart => (T)Raised(part, Spell.AugmentStrength, 5);
        Assert.Equal((100, 100, -100), (Strong(new SpellPart.Mana { MaxManaPercent = 80 }).MaxManaPercent, Strong(new SpellPart.TurnMeter { Percent = 80 }).Percent, Strong(new SpellPart.TurnMeter { To = SpellPart.Target, Percent = -80 }).Percent));
        Assert.Equal((-100, -100), (Strong(new SpellPart.NextSpell { ManaPercent = -80 }).ManaPercent, Strong(new SpellPart.DrawSpells { Percent = -80 }).Percent));
        // What is moved is gone from where it was; what is only answered isn't.
        Assert.Equal((100, 150), (Strong(new SpellPart.Link { Percent = 100, Moves = true }).Percent, Strong(new SpellPart.Link { Percent = 100 }).Percent));
        double Of<T>(T effect, Func<T, double> amount, string to = SpellPart.Self) where T : Effect => amount((T)Strong(new SpellPart.Lasting { To = to, Effect = effect }).Effect);
        Assert.Equal([100, 100, 100, 100, -45], new[]
        {
            Of(new TauntChance { Amount = 80 }, effect => effect.Amount), Of(new IncomingAttackMissChance { Amount = 80 }, effect => effect.Amount), Of(new SpellCostPercent { Amount = 80 }, effect => effect.Amount),
            Of(new TurnStartRestorePercent { Hp = 80 }, effect => effect.Hp), Of(new SpellCostPercent { Amount = -30 }, effect => effect.Amount, SpellPart.Target),
        });
    }

    [Fact]
    public void PowerManaAndASummonsThreeAreFactors()
    {
        SpellNumbers Of(string word, int ranks) => SpellNumbers.Of(With(), Caster, Bought((word, ranks)));
        Assert.Equal([106, 112, 118, 124, 130], Enumerable.Range(1, 5).Select(ranks => Of(Spell.AugmentPower, ranks).Power));
        Assert.Equal([95, 90, 85, 80, 75], Enumerable.Range(1, 5).Select(ranks => Of(Spell.AugmentMana, ranks).Mana));
        Assert.Equal([10, 20, 30, 40, 50], Enumerable.Range(1, 5).Select(ranks => Of(Spell.AugmentPenetration, ranks).ChargePenetration));
        foreach (var ranks in new[] { 1, 5 })
            foreach (var word in Spell.AllAugments)
            {
                var numbers = Of(word, ranks);
                (string, double, int, int, double, double, double, double) Only(double power, int mana, double past, double hp, double damage, double speed) => (word, power, mana, 3, past, hp, damage, speed);
                Assert.Equal(word switch
                {
                    Spell.AugmentPower => Only(100 + 6 * ranks, 100, 0, 0, 0, 0),
                    Spell.AugmentMana => Only(100, 100 - 5 * ranks, 0, 0, 0, 0),
                    Spell.AugmentPenetration => Only(100, 100, 10 * ranks, 0, 0, 0),
                    Spell.AugmentVitality => Only(100, 100, 0, 10 * ranks, 0, 0),
                    Spell.AugmentMight => Only(100, 100, 0, 0, 10 * ranks, 0),
                    Spell.AugmentSpeed => Only(100, 100, 0, 0, 0, 10 * ranks),
                    _ => Only(100, 100, 0, 0, 0, 0),
                }, (word, numbers.Power, numbers.Mana, numbers.ActionPoints, numbers.ChargePenetration, numbers.SummonHpPercent, numbers.SummonDamagePercent, numbers.SummonSpeedPercent));
            }
    }

    /// <summary>Ranks in something the spell doesn't offer (a mod or a new version changed it) do nothing; who has bought none has the spell as it is.</summary>
    [Fact]
    public void RanksInWhatASpellDoesntOfferDoNothing()
    {
        var every = SpellRecordTests.EveryPart();
        foreach (var word in Spell.AllAugments)
        {
            var (offered, not) = (every with { Augments = [word] }, every with { Augments = [.. Spell.AllAugments.Where(other => other != word)] });
            string Seen(Spell spell, KnownSpell? known)
            {
                var numbers = SpellNumbers.Of(spell, Caster, known);
                return RecordSerializer.ToJson(numbers.Spell) + (numbers.Power, numbers.ChargePenetration, numbers.SummonHpPercent, numbers.SummonDamagePercent, numbers.SummonSpeedPercent);
            }
            Assert.Equal(Seen(not, null), Seen(not, Bought((word, 3))));
            Assert.NotEqual(Seen(offered, null), Seen(offered, Bought((word, 3))));
            Assert.Equal(Seen(offered, null), Seen(offered, Bought()));
            // But for the chance that goes by Luck, which is worked out, the spell as it is.
            static IEnumerable<(string, double?)> ButTheChance(Spell spell) => Numbers(spell).Where(one => !one.Where.StartsWith("spell.defeat", StringComparison.Ordinal));
            Assert.Equal(ButTheChance(offered), ButTheChance(SpellNumbers.Of(offered, Caster).Spell));
        }
    }
}
