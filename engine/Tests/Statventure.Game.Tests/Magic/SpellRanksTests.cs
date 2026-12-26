using System.Globalization;
using System.Text.Json.Nodes;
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
        Assert.Equal("""
            effect.damage-dealt-percent amount: -15 → -16.5
            effect.drain-healing-percent amount: 50 → 55
            effect.healing-mana-percent amount: 10 → 11
            effect.incoming-attack-miss-chance amount: 20 → 22
            effect.incoming-element-damage-percent amount: -20 → -22
            effect.intercept-ally-attack-chance amount: 25 → 27.5
            spell.barrier damagePercent: 30 → 33
            spell.charge more.most: 45 → 49.5
            spell.charge more.percent: 50 → 55, 15 → 16.5
            spell.draw-spells manaPercent: 20 → 22
            spell.draw-spells percent: -50 → -55
            spell.lasting more.most: 45 → 49.5
            spell.lasting more.percent: 50 → 55, 15 → 16.5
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

    /// <summary>
    /// Every effect somebody can have for a while, each of its numbers 10: a rank of strength makes it 11. What stays 10 is counted (stacks, uses, hits, a limit), a
    /// time or a sum of Action Points.
    /// </summary>
    [Fact]
    public void StrengthRaisesTheAmountsOfEveryLastingEffect()
    {
        var kinds = AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key).Concat(SpellPart.Lasting.OfSpells).ToList();
        var (raised, kept) = (0, new List<string>());
        foreach (var kind in kinds)
        {
            var form = JsonNode.Parse(RecordSerializer.ToJson(With(new SpellPart.Lasting { To = SpellPart.Self, Effect = (Effect)Activator.CreateInstance(kind)!, Turns = 1 })))!;
            foreach (var field in RecordShape.Of(kind).Fields.Where(IsNumber))
                form["parts"]![0]!["effect"]![field.JsonName] = 10;
            var ten = (SpellPart.Lasting)RecordSerializer.FromJson<Spell>(form.ToJsonString()).Parts[0];
            foreach (var ((where, before), (_, after)) in Numbers(ten.Effect).Zip(Numbers(((SpellPart.Lasting)Raised(ten, Spell.AugmentStrength)).Effect)))
            {
                Assert.Equal(10, before);
                if (after == 11)
                    raised++;
                else
                {
                    Assert.Equal((where, 10), (where, after));
                    kept.Add(where);
                }
            }
        }
        Assert.Equal((62, 45), (kinds.Count, raised));
        // A spell has no chance to stun of this kind: a hold is a part of its own.
        Assert.Equal("""
            effect.damage-dealt-percent hits
            effect.defeat-chance-times times
            effect.incoming-attack-damage-percent hits
            effect.incoming-defeat-chance-times times
            effect.low-hp-fury thresholdPercent
            effect.spell-cost-percent maxTier
            effect.spell-cost-percent minTier
            effect.spell-power-percent maxTier
            effect.status-full-at stacks
            effect.stun-chance amount
            effect.target-priority-flat amount
            effect.turn-start-ap amount
            effect.turn-start-restore-percent lookbackTurns
            """, string.Join("\n", kept.Order(StringComparer.Ordinal)));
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
        Assert.Equal((100, 100, -100), (Strong(new SpellPart.Mana { MaxManaPercent = 80 }).MaxManaPercent, Strong(new SpellPart.TurnMeter { Percent = 80 }).Percent, Strong(new SpellPart.TurnMeter { Percent = -80 }).Percent));
        Assert.Equal((-100, -100), (Strong(new SpellPart.NextSpell { ManaPercent = -80 }).ManaPercent, Strong(new SpellPart.DrawSpells { Percent = -80 }).Percent));
        // What is moved is gone from where it was; what is only answered isn't.
        Assert.Equal((100, 150), (Strong(new SpellPart.Link { Percent = 100, Moves = true }).Percent, Strong(new SpellPart.Link { Percent = 100 }).Percent));
        double Of<T>(T effect, Func<T, double> amount) where T : Effect => amount((T)Strong(new SpellPart.Lasting { Effect = effect }).Effect);
        Assert.Equal([100, 100, 100, 100, -45], new[]
        {
            Of(new TauntChance { Amount = 80 }, effect => effect.Amount), Of(new IncomingAttackMissChance { Amount = 80 }, effect => effect.Amount), Of(new SpellCostPercent { Amount = 80 }, effect => effect.Amount),
            Of(new TurnStartRestorePercent { Hp = 80 }, effect => effect.Hp), Of(new SpellCostPercent { Amount = -30 }, effect => effect.Amount),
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
