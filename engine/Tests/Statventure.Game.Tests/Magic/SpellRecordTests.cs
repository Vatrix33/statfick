using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Magic;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The kind "Spell" with its parts (GM7 step A3; Docs/Game/Magic.md, "How it works", step A3): their fixtures for the layout guard, the effects only
/// spells have, the kind as the editor sees it, what its checks refuse, each by a spell that breaks it, the places in its text, and what
/// the catalogue takes and leaves out.
/// </summary>
public class SpellRecordTests
{
    /// <summary>Every part of a spell, those inside others too, its seasons' after its own.</summary>
    internal static IEnumerable<SpellPart> PartsOf(Spell spell) => spell.PartLists.SelectMany(list => list.Parts).SelectMany(WithInside);

    static IEnumerable<SpellPart> WithInside(SpellPart part) => part.Parts.SelectMany(WithInside).Prepend(part);

    /// <summary>The 15 kinds of <c>effect</c> that only spells have (the union's version 5), each field set.</summary>
    static IReadOnlyList<Effect> Version5Kinds { get; } =
    [
        new FleeDisabled(), new StatusImmune { Statuses = ["burning", "chilled"] }, new IncomingElementDamagePercent { Amount = -20, Elements = ["fire", "ice"], AttackKinds = ["spell"] },
        new IncomingAttackMissChance { Amount = 20, AttackKinds = ["ranged"] }, new DamageDealtPercent { Amount = -15, AttackKinds = ["melee", "spell"], AgainstCaster = true, Hits = 2 },
        new SpeedLossImmune(), new Untargetable(), new DrainHealingPercent { Amount = 50 }, new HealingManaPercent { Amount = 10 }, new DefeatChanceTimes { Times = 2 },
        new IncomingDefeatChanceTimes { Times = 3 }, new DefeatImmune(), new StatusFullAt { Status = "chilled", Stacks = 2 }, new DamageImmune(), new DebuffsWait(),
    ];

    /// <summary>A spell with every kind of part and every field of theirs set, as nobody would write one: some of it says a thing twice.</summary>
    internal static Spell EveryPart()
    {
        SpellCondition when = new() { Status = "burning", Without = "frozen", HpBelowPercent = 30, Races = ["devil", "undead"], NoBuff = true, Defeated = true, Resisted = true, Resting = true, AttackKinds = ["melee"] };
        IReadOnlyList<SpellMore> more = [new() { Percent = 50, When = when }, new() { Percent = 15, Per = SpellMore.Stacks, Status = "cracked", Every = 2, Most = 45 }];
        IReadOnlyList<SpellPart> inside = [new SpellPart.Lasting { To = SpellPart.Bearer, Effect = new DamageImmune() }];
        return new()
        {
            Name = "Every part", Element = "fire", Tier = 5, Kind = Spell.Support, Target = Spell.EnemyOrAlly, ActionPoints = 4, Mana = 120, HpPercent = 5, RepeatManaPercent = 10, UsesFallen = 1,
            PriceSilver = 9000, Power = new() { Base = 11, Primary = "intelligence", PrimaryRatio = 0.65, Secondary = "vitality", SecondaryRatio = 0.19 },
            Dragonbreath = true, Augments = [Spell.AugmentPower, Spell.AugmentPenetration, Spell.AugmentStrength, Spell.AugmentDuration, Spell.AugmentChance, Spell.AugmentMana, Spell.AugmentVitality, Spell.AugmentMight, Spell.AugmentSpeed],
            Description = "{power}, {share}", Casters = ["somebody"], InShops = false, InCatalogue = false, Order = 55,
            Parts =
            [
                new SpellPart.Damage { To = SpellPart.Target, When = when, Chance = 40, Percent = 100, DamagePercent = 50, Strikes = 3, Penetration = 30, Ignores = [SpellPart.Resistance, SpellPart.Barriers], Element = SpellPart.Damage.LeastResisted, More = more, ReactionStrength = 2 },
                new SpellPart.Drain { When = when, Chance = 12.5, Percent = 15, ManaPercent = 20 },
                new SpellPart.ManaBurn { To = SpellPart.Target, Percent = 50, Steals = true },
                new SpellPart.Heal { To = SpellPart.Ally, Percent = 100, MaxHpPercent = 10, Amount = 20, DamagePercent = 30, PaidPercent = 200, SurplusPercent = 100, Shared = true, More = more },
                new SpellPart.Mana { To = SpellPart.OtherAllies, Percent = 100, MaxManaPercent = 5, CostPercent = 50, BearerMaxHpPercent = 10 },
                new SpellPart.GiveMana { To = SpellPart.Ally, Percent = 80, GainPercent = 120 },
                new SpellPart.Barrier { To = SpellPart.Ally, Percent = 100, DamagePercent = 30, PaidPercent = 200, SurplusPercent = 100, Turns = 3, While = inside },
                new SpellPart.PutStatus { To = SpellPart.AllEnemies, Status = "burning", Stacks = 2, Turns = 3, SharePercent = 15, Percent = 20, MaxHpPercent = 4, Strength = 2, Ignores = [SpellPart.Immunity, SpellPart.Cures], BossResistsPercent = 50, More = more, OfElement = true, While = inside },
                new SpellPart.ChangeStatus { To = SpellPart.Target, Status = "chilled", MoreTurns = 2, Renews = true, Strength = 2 },
                new SpellPart.SpendStatus { To = SpellPart.Target, Status = "burning", MorePercent = 50 },
                new SpellPart.EndStatuses { To = SpellPart.Ally, Statuses = ["bleeding"] },
                new SpellPart.Cure { To = SpellPart.MostAfflictedAlly, Amount = 2, Newest = true, First = ["hexed", "withered"], Lowers = "speed" },
                new SpellPart.Dispel { To = SpellPart.Target, Amount = 1, Steals = true },
                .. Version5Kinds.Select((effect, i) => new SpellPart.Lasting { To = i % 2 == 0 ? SpellPart.Self : SpellPart.OtherEnemies, Effect = effect, Turns = i % 3 + 1, More = i == 2 ? more : null, Weakening = i == 4 ? true : null }),
                new SpellPart.Lasting { To = SpellPart.Self, Effect = new InterceptAllyAttackChance { Amount = 25, AttackKinds = ["melee", "ranged"], OnlySummoner = true }, Turns = 3 },
                new SpellPart.Lasting { To = SpellPart.Self, Effect = new TurnStartMaxHpLossPercent { Amount = 3, LeavesLastHp = true }, Turns = 3 },
                new SpellPart.Hold { To = SpellPart.Target, As = SpellPart.Hold.Ice, Turns = 1, BossResistsPercent = 50, RestTurns = 3, EndsWhenHit = true, Weakening = true, While = inside },
                new SpellPart.ActionPoints { To = SpellPart.AllEnemies, Amount = -1 },
                new SpellPart.TurnMeter { To = SpellPart.AllAllies, Percent = 25 },
                new SpellPart.Trigger
                {
                    To = SpellPart.Self, At = SpellPart.Trigger.PutsStatus, AttackKinds = ["melee"], Element = "fire", Status = "shocked", Turns = 3, Uses = 2, UsesEachTurn = 1,
                    Then = [new SpellPart.Damage { To = SpellPart.Other, DamagePercent = 50 }],
                },
                new SpellPart.Charge { To = SpellPart.Self, Percent = 90, Attacks = 2, Turns = 3, WeaponType = "unarmed", ArmorPiercePercent = 35, More = more, Then = [new SpellPart.Drain { Percent = 25 }] },
                new SpellPart.NextSpell { To = SpellPart.Self, Turns = 2, PowerPercent = 15, ManaPercent = -30, RepeatPercent = 60, Elements = ["lightning"] },
                new SpellPart.SpellGuard { To = SpellPart.Self, Turns = 3, ReflectPercent = 60, ManaPercent = 100 },
                new SpellPart.HitGuard { To = SpellPart.Ally, Turns = 3, OverMaxHpPercent = 20 },
                new SpellPart.DebuffGuard { To = SpellPart.Ally, Turns = 3 },
                new SpellPart.DeathGuard { To = SpellPart.Ally, Turns = 2, Percent = 80 },
                new SpellPart.Images { To = SpellPart.Self, Turns = 3, Uses = 2, CatchPercent = 40 },
                new SpellPart.DrawSpells { To = SpellPart.Ally, Turns = 3, Elements = ["lightning"], Percent = -50, ManaPercent = 20 },
                new SpellPart.Link { To = SpellPart.Ally, Onto = SpellPart.Self, Turns = 3, Percent = 50, Elements = ["fire"], Moves = true },
                new SpellPart.RiseAgain { To = SpellPart.AllAllies, Turns = 3, Percent = 80 },
                new SpellPart.Revive { To = SpellPart.AllFallenAllies, Percent = 100, MaxHpPercent = 20 },
                new SpellPart.Defeat { To = SpellPart.Target, PerThousand = 20, LuckPercent = 10, HpBelowPercent = 15 },
                new SpellPart.SpellField { Turns = 3, While = [new SpellPart.Trigger { To = SpellPart.AllEnemies, Then = [new SpellPart.Damage { To = SpellPart.Bearer, Percent = 100 }] }] },
                new SpellPart.Weather { Turns = 15 },
                new SpellPart.Summon { Creature = "stone-giant-level-48", Count = 2, MostActive = 4, FromFallen = true, MaxHpOfPower = 200, HitsOfPower = 25, While = [new SpellPart.Trigger { To = SpellPart.Summoned, At = SpellPart.Trigger.Falls, Then = [new SpellPart.Heal { To = SpellPart.AllAllies, Percent = 50 }] }] },
                new SpellPart.Dominate { To = SpellPart.Target, Turns = 2 },
                new SpellPart.Puppet { To = SpellPart.Target },
                new SpellPart.ShadowClone { Turns = 2, AttributesPercent = 50, EndsAtMaxHpPercent = 20 },
                new SpellPart.Shape { Form = "bear", Turns = 3, While = inside },
                new SpellPart.WeaponAttack { To = SpellPart.AllEnemies, WeaponPercent = 50 },
                new SpellPart.SealWound { MaxHpPercent = 5 },
                new SpellPart.StormSurge { Amount = 2 },
            ],
            Seasons = [new() { Season = SpellSeason.Winter, Name = "Hoarfrost", Parts = [new SpellPart.ActionPoints { To = SpellPart.AllEnemies, Amount = -1 }] }],
        };
    }

    [Fact]
    public void TheKindsFixturesExist()
    {
        var every = EveryPart();
        Assert.Equal(RecordShape.Of(typeof(SpellPart)).Subtypes.Select(kind => kind.Type).ToHashSet(), PartsOf(every).Select(part => part.GetType()).ToHashSet());
        Assert.Equal(Effect.Types.Values.Skip(244), Version5Kinds.Select(effect => effect.GetType()));
        // Every field of every kind has another value than a new record has, but for the sorts of word that only have one.
        foreach (var part in PartsOf(every).GroupBy(part => part.GetType()))
            foreach (var field in RecordShape.Of(part.Key).Fields)
                Assert.True(field.JsonName is "to" or "when" or "chance" || part.Any(one => !Equals(field.Get(one), field.Get(Activator.CreateInstance(part.Key) ?? one))) || part.Key == typeof(SpellPart.Lasting), $"{part.Key.Name}.{field.JsonName}");
        LibraryRecords.Ensure("every-part", every);
        LibraryRecords.Ensure("wheel-of-the-year", SpellDataTests.Committed().Spells["wheel-of-the-year-nature-unique"]);
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Equal(RecordSerializer.ToJson(every), LibraryRecords.Json(typeof(Spell), LibraryRecords.Load("spell", "every-part", form)));
            Assert.Contains(("effect", 5), LibraryRecords.Table("spell", "every-part", form));
        }
    }

    /// <summary>The union's version 4 (the classes' fixture) read as today's, 5: the same. The new kinds are none of version 4's.</summary>
    [Fact]
    public void TheVersion4EffectsReadAsVersion5()
    {
        foreach (var (type, label) in new[] { ("class.passive", "every-standing-effect"), ("class.skill", "every-class-effect-applied") })
            foreach (var form in new[] { ".json", ".rec" })
            {
                Assert.Contains(("effect", 4), LibraryRecords.Table(type, label, form));
                Assert.Contains("\"effect\": 5", LibraryRecords.Json(LibraryRecords.Types[type], LibraryRecords.Load(type, label, form)));
            }
        var json = RecordSerializer.ToJson(new Spell { Name = "Lure", Parts = [new SpellPart.Lasting { To = SpellPart.Self, Effect = new Untargetable(), Turns = 1 }] });
        Assert.Equal(json, RecordSerializer.ToJson(RecordSerializer.FromJson<Spell>(System.Text.Encoding.UTF8.GetBytes(json))));
        Assert.Contains("\"effect.untargetable\" isn't a subtype of effect version 4", Assert.Throws<RecordFormatException>(() => RecordSerializer.FromJson<Spell>(System.Text.Encoding.UTF8.GetBytes(json.Replace("\"effect\": 5", "\"effect\": 4")))).Message);
    }

    /// <summary>Whoever steps between, as the classes' fixture has it (version 1), does it as before: against every attack, for every ally.</summary>
    [Fact]
    public void AVersion1GuardStepsInForEverybody()
    {
        const string Kind = "effect.intercept-ally-attack-chance";
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Contains((Kind, 1), LibraryRecords.Table("class.passive", "every-standing-effect", form));
            Assert.Contains((Kind, 2), LibraryRecords.Table("spell", "every-part", form));
            var passive = Assert.IsType<Data.Classes.ClassPassive>(LibraryRecords.Load("class.passive", "every-standing-effect", form));
            var guard = Assert.Single(passive.Effects.Select(standing => standing.Effect).OfType<InterceptAllyAttackChance>());
            Assert.NotEqual(0, guard.Amount);
            Assert.Empty(guard.AttackKinds);
            Assert.False(guard.OnlySummoner);
        }
    }

    /// <summary>A loss at each turn's start, as the classes' fixture has it (version 1), still takes the last HP too.</summary>
    [Fact]
    public void AVersion1LossAtEachTurnTakesTheLastHp()
    {
        const string Kind = "effect.turn-start-max-hp-loss-percent";
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Contains((Kind, 1), LibraryRecords.Table("class.passive", "every-standing-effect", form));
            Assert.Contains((Kind, 2), LibraryRecords.Table("spell", "every-part", form));
            var passive = Assert.IsType<Data.Classes.ClassPassive>(LibraryRecords.Load("class.passive", "every-standing-effect", form));
            Assert.Equal(new TurnStartMaxHpLossPercent { Amount = 10 }, Assert.Single(passive.Effects.Select(standing => standing.Effect).OfType<TurnStartMaxHpLossPercent>()));
        }
    }

    [Fact]
    public void TheSpellIsAKindOfTheGamesData()
    {
        var shape = RecordShape.Of(typeof(Spell));
        Assert.Equal(("spell", "Spell", "data/spells", true), (shape.Name, shape.DisplayName, shape.Folder, shape.IsPackKind));
        Assert.Equal(["name", "element", "tier", "kind", "target", "actionPoints", "mana", "hpPercent", "repeatManaPercent", "usesFallen", "priceSilver", "power", "parts", "seasons", "dragonbreath", "augments",
            "description", "casters", "inShops", "inCatalogue", "order"], shape.Fields.Select(field => field.JsonName));
        var parts = RecordShape.Of(typeof(SpellPart));
        Assert.True(parts.IsUnion);
        Assert.Null(parts.Folder);
        Assert.Equal(parts.Subtypes.Count, parts.Subtypes.Select(kind => kind.DisplayName).Distinct().Count());
        // Every word for whom, when and which is offered where it is asked, and each list of elements is the twelve.
        Assert.Equal(["target", "ally", "fallen-ally", "self", "all-enemies", "other-enemies", "random-enemy", "another-enemy", "all-allies", "other-allies", "most-wounded-ally", "most-wounded-other-ally",
            "most-afflicted-ally", "all-fallen-allies", "summon", "bearer", "other"], RecordShape.Of(typeof(SpellPart.Damage)).Field("to")!.Choices);
        Assert.Equal(ForgeNames.Elements, shape.Field("element")!.Choices);
        Assert.Equal([.. ForgeNames.Elements, "least-resisted"], RecordShape.Of(typeof(SpellPart.Damage)).Field("element")!.Choices);
        foreach (var type in RecordShape.Of(typeof(SpellPart)).Subtypes.Select(kind => kind.Type).Except([typeof(SpellPart.Damage)]).Append(typeof(IncomingElementDamagePercent)))
            foreach (var field in RecordShape.Of(type).Fields.Where(field => field.JsonName is "element" or "elements"))
                Assert.Equal(ForgeNames.Elements, field.Choices);
        // Every part says what it is and each field what it holds.
        Assert.All(parts.Subtypes.Select(kind => RecordShape.Of(kind.Type)).Append(shape).Append(RecordShape.Of(typeof(SpellSeason))).Append(RecordShape.Of(typeof(SpellMore))).Append(RecordShape.Of(typeof(SpellCondition))),
            one => Assert.True(one.Help is { Length: > 0 } && one.Fields.All(field => field.Help is { Length: > 0 }), one.Name));
    }

    // ---------- What the checks refuse ----------

    /// <summary>Fire Bolt as it will be (Survey/magic-content.md, 8).</summary>
    static Spell Bolt { get; } = new()
    {
        Name = "Fire Bolt", Element = "fire", Mana = 12, PriceSilver = 650, Power = new() { Base = 6, Primary = "intelligence", PrimaryRatio = 0.33, Secondary = "wisdom", SecondaryRatio = 0.1 },
        Parts = [new SpellPart.Damage { To = SpellPart.Target, Percent = 100 }, new SpellPart.PutStatus { To = SpellPart.Target, Status = "burning", Chance = 20, Turns = 2, SharePercent = 15 }],
        Augments = [Spell.AugmentPower, Spell.AugmentChance],
        Description = "Hurl a bolt of fire at one enemy for {power} Fire damage, with a {chance} chance to set it Burning: it takes {share} of that again at the start of each of its next {turns} turns.",
    };

    /// <summary>A spell for nobody picked with these parts, and what the checks say of it with the game's data.</summary>
    static Spell With(params SpellPart[] parts) => new() { Name = "Try", Target = Spell.Nobody, Power = Bolt.Power, Parts = parts };

    static string[] Problems(Spell spell) => [.. RecordChecks.Check(spell, Game.Value.Data, Game.Value.Entries).Select(problem => problem.ToString())];

    // Read once for them all: some hundred spells are checked here.
    static readonly Lazy<(VirtualFileSystem Data, IReferenceLookup Entries)> Game = new(() =>
    {
        var data = BattleElementsRecordTests.Shipped();
        return (data, TestLooks.Lookup(data));
    });

    static void Refused(Spell spell, params string[] problems) => Assert.Equal(problems, Problems(spell));
    static void Refused(SpellPart part, params string[] problems) => Refused(With(part), problems);

    [Fact]
    public void ASpellCanBeCast()
    {
        Assert.Empty(Problems(Bolt));
        Refused(Bolt with { Name = " " }, "the spell has no name (at $.name)");
        Refused(Bolt with { Element = "light" }, "\"light\" isn't one of the choices: basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood (at $.element)");
        Refused(Bolt with { Tier = 0 }, "must be 1 or more and at most 100 (it is 0) (at $.tier)");
        Assert.Single(Problems(Bolt with { Kind = "healing" }), problem => problem.EndsWith("(at $.kind)", StringComparison.Ordinal));
        Assert.Contains(Problems(Bolt with { Target = "everybody" }), problem => problem.EndsWith("(at $.target)", StringComparison.Ordinal));
        Assert.Single(Problems(Bolt with { ActionPoints = 0 }), problem => problem.EndsWith("(at $.actionPoints)", StringComparison.Ordinal));
        Assert.Single(Problems(Bolt with { Mana = -1 }), problem => problem.EndsWith("(at $.mana)", StringComparison.Ordinal));
        Assert.Single(Problems(Bolt with { HpPercent = 0 }), problem => problem.EndsWith("(at $.hpPercent)", StringComparison.Ordinal));
        Assert.Single(Problems(Bolt with { PriceSilver = -1 }), problem => problem.EndsWith("(at $.priceSilver)", StringComparison.Ordinal));
        Assert.Single(Problems(Bolt with { Augments = ["luck"] }), problem => problem.EndsWith("(at $.augments[0])", StringComparison.Ordinal));
        Refused(Bolt with { Power = Bolt.Power! with { Secondary = "charm" } }, "\"charm\" isn't an attribute: strength, vitality, mind, dexterity, intelligence, wisdom, speed, luck (at $.power.secondary)");
        Assert.Empty(Problems(Bolt with { Power = new() { Base = 5 } }));
        Refused(new Spell { Name = "Nothing", Target = Spell.Nobody }, "it does nothing: give it a part (at $.parts)");
        // Whoever alone can cast it needn't be there: it only has nobody to cast it.
        Assert.Empty(Problems(Bolt with { Casters = ["nobody-we-know"] }));
    }

    [Fact]
    public void EveryPartIsForSomebodyWhoIsThere()
    {
        Refused(new SpellPart.Damage { Percent = 100 }, "whom is it for? Say target, ally, self, all-enemies, all-allies … (at $.parts[0].to)");
        Refused(new SpellPart.Weather { To = SpellPart.Self, Turns = 3 }, "it can only be the caster's: leave it out (at $.parts[0].to)");
        Assert.Single(Problems(With(new SpellPart.Damage { To = "enemies", Percent = 100 })), problem => problem.EndsWith("(at $.parts[0].to)", StringComparison.Ordinal));
        // Whom the caster doesn't pick isn't there.
        Refused(new SpellPart.Damage { To = SpellPart.Target, Percent = 100 }, "the caster picks no enemy (the spell's target is nobody) (at $.parts[0].to)");
        Refused(new SpellPart.Heal { To = SpellPart.Ally, Percent = 100 }, "the caster picks no ally (the spell's target is nobody) (at $.parts[0].to)");
        Refused(new SpellPart.Heal { To = SpellPart.MostWoundedOtherAlly, Percent = 100 }, "the caster picks no ally (the spell's target is nobody) (at $.parts[0].to)");
        Refused(new SpellPart.Revive { To = SpellPart.FallenAlly, Percent = 100 }, "the caster picks no fallen ally (the spell's target is nobody) (at $.parts[0].to)");
        foreach (var to in new[] { SpellPart.OtherEnemies, SpellPart.AnotherEnemy })
            Refused(new SpellPart.Damage { To = to, Percent = 100 }, "other than whom? The caster picks no enemy (the spell's target is nobody) (at $.parts[0].to)");
        Refused(new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.Target, Turns = 3, Percent = 30 }, "the caster picks no enemy (the spell's target is nobody) (at $.parts[0].onto)");
        foreach (var to in new[] { SpellPart.Self, SpellPart.AllEnemies, SpellPart.RandomEnemy, SpellPart.AllAllies, SpellPart.OtherAllies, SpellPart.MostWoundedAlly, SpellPart.MostAfflictedAlly })
            Assert.Empty(Problems(With(new SpellPart.Damage { To = to, Percent = 100 })));
        // And whom the caster picks is meant.
        Refused(Bolt with { Target = Spell.Enemy, Parts = [new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100 }], Description = "" }, "the caster picks an enemy, but no part is for it (target) (at $.target)");
        foreach (var target in new[] { Spell.Ally, Spell.OtherAlly })
            Refused(With(new SpellPart.Heal { To = SpellPart.Self, Percent = 100 }) with { Target = target }, "the caster picks an ally, but no part is for it (ally) (at $.target)");
        Refused(With(new SpellPart.Heal { To = SpellPart.Self, Percent = 100 }) with { Target = Spell.FallenAlly }, "the caster picks a fallen ally, but no part is for it (fallen-ally) (at $.target)");
        // A spell for an enemy or an ally does a thing of its own to each; so does one for a living or a fallen ally.
        Assert.Empty(Problems(With(new SpellPart.Cure { To = SpellPart.Ally }, new SpellPart.Dispel { To = SpellPart.Target, Amount = 1 }) with { Target = Spell.EnemyOrAlly }));
        Assert.Empty(Problems(With(new SpellPart.Heal { To = SpellPart.Ally, Percent = 100 }, new SpellPart.Revive { To = SpellPart.FallenAlly, Percent = 100 }) with { Target = Spell.AnyAlly }));
        // Picking one of whom nothing is said would be for nothing.
        Refused(With(new SpellPart.Dispel { To = SpellPart.Target }) with { Target = Spell.EnemyOrAlly }, "the caster may pick an ally, but no part is for it (ally) (at $.target)");
        Refused(With(new SpellPart.Cure { To = SpellPart.Ally }) with { Target = Spell.EnemyOrAlly }, "the caster may pick an enemy, but no part is for it (target) (at $.target)");
        Refused(With(new SpellPart.Heal { To = SpellPart.Ally, Percent = 100 }) with { Target = Spell.AnyAlly }, "the caster may pick a fallen ally, but no part is for it (fallen-ally) (at $.target)");
        Refused(With(new SpellPart.Revive { To = SpellPart.FallenAlly, Percent = 100 }) with { Target = Spell.AnyAlly }, "the caster may pick an ally, but no part is for it (ally) (at $.target)");
        Refused(With(new SpellPart.Revive { To = SpellPart.Ally, Percent = 100 }) with { Target = Spell.Ally }, "only the fallen rise: fallen-ally or all-fallen-allies (at $.parts[0].to)");
    }

    /// <summary>The words that only a part inside another has: who bears that, the other one of its moment, what was summoned.</summary>
    [Fact]
    public void ThoseInsideAnotherPartAreOnlyThere()
    {
        SpellPart hit = new SpellPart.Damage { To = SpellPart.Other, Percent = 50 };
        Refused(new SpellPart.Heal { To = SpellPart.Bearer, Percent = 50 }, "it isn't inside a part that somebody bears (at $.parts[0].to)");
        Refused(hit, "there is no other one: it isn't inside a part that waits for a blow, a healing or a status (at $.parts[0].to)");
        Refused(new SpellPart.Heal { To = SpellPart.Summoned, Percent = 50 }, "it isn't inside a part that summons (at $.parts[0].to)");
        SpellPart.Trigger At(string moment, params SpellPart[] then) => new() { To = SpellPart.Self, At = moment, Turns = 2, Status = AsksForAStatus(moment) ? "shocked" : null, Then = then };
        string[] withOther = [SpellPart.Trigger.Struck, SpellPart.Trigger.Missed, SpellPart.Trigger.Hits, SpellPart.Trigger.Heals, SpellPart.Trigger.PutsStatus, SpellPart.Trigger.SidePutsStatus,
            SpellPart.Trigger.EnemyFalls];
        foreach (var moment in RecordShape.Of(typeof(SpellPart.Trigger)).Field("at")!.Choices!.Except([SpellPart.Trigger.Ends]))
            if (withOther.Contains(moment))
                Assert.Empty(Problems(With(At(moment, hit))));
            else
                Refused(At(moment, hit), "there is no other one: it isn't inside a part that waits for a blow, a healing or a status (at $.parts[0].then[0].to)");
        Assert.Empty(Problems(With(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, Then = [new SpellPart.PutStatus { To = SpellPart.Other, Status = "cracked", Turns = 3, Chance = 40 }] })));
        SpellPart mana = new SpellPart.Mana { To = SpellPart.Self, BearerMaxHpPercent = 10 };
        Refused(mana, "it isn't inside a part that somebody bears (at $.parts[0].bearerMaxHpPercent)");
        // A summon and what holds while it stands; a moment two parts deep.
        SpellPart.Summon golem = new() { Creature = "golem", While = [new SpellPart.Trigger { To = SpellPart.Summoned, At = SpellPart.Trigger.Falls, Then = [mana] }] };
        Assert.Empty(Problems(With(golem)));
        Assert.Empty(Problems(With(golem with { While = [new SpellPart.Trigger { To = SpellPart.Summoned, At = SpellPart.Trigger.Hits, Then = [new SpellPart.Heal { To = SpellPart.Summoned, MaxHpPercent = 5 }] }] })));
        // Something's end is only waited for inside of it, without turns.
        Refused(At(SpellPart.Trigger.Ends, mana), "it isn't inside a part that could end (at $.parts[0].at)");
        Refused(new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 3, While = [At(SpellPart.Trigger.Ends, mana)] }, "it waits for the end of the part around it, whenever that is: leave its turns out (at $.parts[0].while[0].turns)");
        Assert.Empty(Problems(With(new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 3, While = [At(SpellPart.Trigger.Ends, mana) with { Turns = null }] })));
    }

    /// <summary>What lasts says for how many turns, but inside a part that holds, and a status with a time of its own.</summary>
    [Fact]
    public void WhatLastsHasTurns()
    {
        SpellPart[] lasting =
        [
            new SpellPart.Barrier { To = SpellPart.Self, Percent = 100 }, new SpellPart.Lasting { To = SpellPart.Self, Effect = new DefensePercent { Amount = 20 } }, new SpellPart.Hold { To = SpellPart.AllEnemies },
            new SpellPart.Trigger { To = SpellPart.Self, Then = [new SpellPart.StormSurge()] }, new SpellPart.Charge { To = SpellPart.Self }, new SpellPart.NextSpell { To = SpellPart.Self, PowerPercent = 15 },
            new SpellPart.SpellGuard { To = SpellPart.Self }, new SpellPart.HitGuard { To = SpellPart.Self }, new SpellPart.DebuffGuard { To = SpellPart.Self }, new SpellPart.DeathGuard { To = SpellPart.Self },
            new SpellPart.Images { To = SpellPart.Self }, new SpellPart.DrawSpells { To = SpellPart.Self }, new SpellPart.Link { To = SpellPart.AllEnemies, Onto = SpellPart.OtherEnemies, Percent = 30 },
            new SpellPart.RiseAgain { To = SpellPart.Self }, new SpellPart.SpellField { While = [new SpellPart.PutStatus { To = SpellPart.AllAllies, Status = "blessed", MaxHpPercent = 4 }] },
            new SpellPart.Weather(), new SpellPart.Dominate { To = SpellPart.RandomEnemy }, new SpellPart.ShadowClone(), new SpellPart.Shape { Form = "bear" },
        ];
        // Every kind with turns but the status, which is asked below.
        Assert.Equal(RecordShape.Of(typeof(SpellPart)).Subtypes.Where(kind => RecordShape.Of(kind.Type).Field("turns") is not null).Select(kind => kind.Type).Except([typeof(SpellPart.PutStatus)]).ToHashSet(),
            lasting.Select(part => part.GetType()).ToHashSet());
        foreach (var part in lasting)
        {
            Refused(part, "it lasts: for how many turns? (at $.parts[0].turns)");
            // Inside a part that holds it lasts as long; inside a moment it doesn't.
            Assert.Empty(Problems(With(new SpellPart.Hold { To = SpellPart.Self, Turns = 1, While = [part] })));
            Refused(new SpellPart.Trigger { To = SpellPart.Self, Turns = 2, Then = [part] }, "it lasts: for how many turns? (at $.parts[0].then[0].turns)");
        }
        // Attacks or hits end these instead.
        Assert.Empty(Problems(With(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1 })));
        foreach (var effect in new Effect[] { new IncomingAttackDamagePercent { Amount = -50, Hits = 1 }, new DamageDealtPercent { Amount = -30, Hits = 1 } })
            Assert.Empty(Problems(With(new SpellPart.Lasting { To = SpellPart.Self, Effect = effect })));
        Refused(new SpellPart.Lasting { To = SpellPart.Self, Effect = new DamageDealtPercent { Amount = -30, AgainstCaster = true } }, "it lasts: for how many turns? (at $.parts[0].turns)");
        // Frozen thaws and Shocked goes by themselves; whoever burns must know how long.
        foreach (var (status, name) in new[] { ("frozen", null), ("shocked", null), ("burning", "Burning"), ("chilled", "Chilled") })
        {
            var put = new SpellPart.PutStatus { To = SpellPart.AllEnemies, Status = status, MaxHpPercent = status == "burning" ? 2 : null };
            Refused(put, name is null ? [] : [$"{name} lasts: for how many turns? (at $.parts[0].turns)"]);
            Assert.Empty(Problems(With(put with { Turns = 2 })));
            Assert.Empty(Problems(With(new SpellPart.SpellField { Turns = 3, While = [put] })));
        }
        Assert.Single(Problems(With(new SpellPart.Weather { Turns = 0 })), problem => problem.EndsWith("(at $.parts[0].turns)", StringComparison.Ordinal));
    }

    [Fact]
    public void AChanceIsOne()
    {
        foreach (var chance in new[] { 0, -5, 100.5, double.NaN })
            Assert.Single(Problems(With(new SpellPart.Cure { To = SpellPart.Self, Chance = chance })), problem => problem.EndsWith("(at $.parts[0].chance)", StringComparison.Ordinal));
        foreach (var chance in new[] { 0.5, 2, 100 })
            Assert.Empty(Problems(With(new SpellPart.Cure { To = SpellPart.Self, Chance = chance })));
        Refused(new SpellPart.Cure { To = SpellPart.Self, Chance = 0 }, "must be above 0 and at most 100 (it is 0) (at $.parts[0].chance)");
    }

    /// <summary>A defeat outright is by a chance in 1000, as its texts say.</summary>
    [Fact]
    public void ADefeatOutrightHasAChanceInAThousand()
    {
        SpellPart.Defeat defeat = new() { To = SpellPart.AllEnemies, PerThousand = 20 };
        foreach (var good in new[] { defeat, defeat with { PerThousand = 0, LuckPercent = 10 }, defeat with { PerThousand = null, HpBelowPercent = 15 }, defeat with { PerThousand = 1000 } })
            Assert.Empty(Problems(With(good)));
        Refused(defeat with { Chance = 2 }, "its chance is one in 1000: perThousand (at $.parts[0].chance)");
        Refused(defeat with { PerThousand = null, LuckPercent = 10 }, "the share of Luck is added to a chance in 1000: set it, to 0 if that share is all of it (at $.parts[0].perThousand)");
        Refused(defeat with { PerThousand = 0 }, "it never happens: give it a chance (at $.parts[0].perThousand)");
        Refused(defeat with { PerThousand = 1001 }, "must be 0 or more and at most 1000 (it is 1001) (at $.parts[0].perThousand)");
        Assert.Equal("A 20 in 1000 chance.", SpellDataTests.Shown(With(defeat) with { Description = "A {perThousand} in 1000 chance." }));
    }

    [Fact]
    public void AStatusIsOneTheGameHas()
    {
        Refused(new SpellPart.PutStatus { To = SpellPart.AllEnemies, Status = "sleepy", Turns = 2 }, "no status \"sleepy\" (data/battle/statuses/sleepy) (at $.parts[0].status)");
        Refused(new SpellPart.PutStatus { To = SpellPart.AllEnemies, Turns = 2 }, "which status? Name it (at $.parts[0].status)");
        Assert.Empty(Problems(With(new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100 }, new SpellPart.PutStatus { To = SpellPart.AllEnemies, OfElement = true, Turns = 2, SharePercent = 15 })));
        Refused(new SpellPart.PutStatus { To = SpellPart.AllEnemies, OfElement = true, MaxHpPercent = 2 }, "it lasts: for how many turns? (at $.parts[0].turns)", "it goes by the element of a hit, but none comes before it (at $.parts[0].ofElement)");
        Refused(new SpellPart.PutStatus { To = SpellPart.AllEnemies, OfElement = true, Status = "chilled", Turns = 2 }, "it goes by the element of a hit, but none comes before it (at $.parts[0].ofElement)", "it names a status already: leave one out (at $.parts[0].ofElement)");
        Refused(new SpellPart.SpendStatus { To = SpellPart.AllEnemies }, "\"\" can't name a status in data/battle/statuses (at $.parts[0].status)");
        Refused(new SpellPart.ChangeStatus { To = SpellPart.AllEnemies, Renews = true }, "\"\" can't name a status in data/battle/statuses (at $.parts[0].status)");
        Refused(new SpellPart.ChangeStatus { To = SpellPart.AllEnemies, Status = "burning" }, "it changes nothing: more turns, renewed or stronger? (at $.parts[0])");
        Refused(new SpellPart.EndStatuses { To = SpellPart.AllEnemies }, "it ends nothing: name a status (at $.parts[0].statuses)");
        Refused(new SpellPart.EndStatuses { To = SpellPart.AllEnemies, Statuses = ["burning", "damp"] }, "no status \"damp\" (data/battle/statuses/damp) (at $.parts[0].statuses[1])");
        Refused(new SpellPart.Cure { To = SpellPart.Self, First = ["damp"] }, "no status \"damp\" (data/battle/statuses/damp) (at $.parts[0].first[0])");
        Refused(new SpellPart.Cure { To = SpellPart.Self, When = new() { Status = "damp" } }, "no status \"damp\" (data/battle/statuses/damp) (at $.parts[0].when.status)");
        Refused(new SpellPart.Lasting { To = SpellPart.Self, Turns = 2, Effect = new StatusImmune { Statuses = ["damp"] } }, "no status \"damp\" (data/battle/statuses/damp) (at $.parts[0].effect.statuses[0])");
        Refused(new SpellPart.Lasting { To = SpellPart.Self, Turns = 2, Effect = new StatusImmune() }, "it keeps no status off: name one (at $.parts[0].effect.statuses)");
    }

    /// <summary>The status "of the element it strikes as" is the first one of that element, and does harm. Only Holy has none that does: Exposed instead (GM7-48).</summary>
    [Fact]
    public void AHitOfEachElementLeavesAStatusThatHarms()
    {
        var statuses = BattleElementsRecordTests.Game.Statuses;
        Assert.Equal(ForgeNames.Elements.Order(StringComparer.Ordinal), SpellPart.PutStatus.StatusOfElement.Keys.Order(StringComparer.Ordinal));
        foreach (var (element, status) in SpellPart.PutStatus.StatusOfElement)
            Assert.Equal((element, element == "holy" ? "exposed" : statuses.First(one => one.Value.Element == element && !one.Value.Helps).Key, false), (element, status, statuses[status].Helps));
        Assert.DoesNotContain(statuses.Values, one => one.Element == "holy" && !one.Helps);
        // What it takes each turn is only Burning's: of the others none takes or heals anything.
        Assert.Equal(["burning"], SpellPart.PutStatus.StatusOfElement.Values.Where(status => statuses[status].EachTurn != BattleStatus.Nothing));
    }

    /// <summary>Burning and Blessed are told how much they take or heal each turn, no other status can be, and only what takes HP has some left to spend.</summary>
    [Fact]
    public void AStatusIsToldWhatItTakesEachTurn()
    {
        SpellPart hit = new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100 };
        SpellPart.PutStatus Put(string status) => new() { To = SpellPart.AllEnemies, Status = status, Turns = 2 };
        const string Say = "each turn: say how much (sharePercent, percent or maxHpPercent) (at $.parts[1])";
        Refused(With(hit, Put("burning")), $"Burning takes HP {Say}");
        Refused(With(hit, Put("blessed")), $"Blessed heals {Say}");
        Refused(With(hit, new SpellPart.SpellField { Turns = 3, While = [Put("burning") with { Turns = null }] }), "Burning takes HP each turn: say how much (sharePercent, percent or maxHpPercent) (at $.parts[1].while[0])");
        // It may be Burning.
        Refused(With(hit, Put("") with { Status = null, OfElement = true }), "it may be Burning, which takes HP each turn: say how much (sharePercent, percent or maxHpPercent) (at $.parts[1])");
        foreach (var status in new[] { "burning", "blessed", "chilled", "bleeding" })
        {
            var named = char.ToUpperInvariant(status[0]) + status[1..];
            foreach (var (put, field) in new[] { (Put(status) with { SharePercent = 15 }, "sharePercent"), (Put(status) with { Percent = 15 }, "percent"), (Put(status) with { MaxHpPercent = 4 }, "maxHpPercent") })
                Refused(With(hit, put), status is "burning" or "blessed" ? [] : [$"no spell says how much {named} takes or heals: leave it out (at $.parts[1].{field})"]);
        }
        Refused(With(hit, Put("chilled") with { More = [new() { Percent = 100 }] }), "no spell says how much Chilled takes or heals: leave it out (at $.parts[1].more)");
        Assert.Empty(Problems(With(hit, Put("burning") with { SharePercent = 15, More = [new() { Percent = 100 }] })));
        // Bleeding takes HP of itself.
        foreach (var (status, takes) in new[] { ("burning", true), ("bleeding", true), ("blessed", false), ("chilled", false) })
            Refused(new SpellPart.SpendStatus { To = SpellPart.AllEnemies, Status = status }, takes ? [] : [$"{char.ToUpperInvariant(status[0]) + status[1..]} takes no HP each turn, so nothing is left of it to deal (at $.parts[0].status)"]);
    }

    /// <summary>What goes with a status is held by it: Plague spreads at its bearer's turns while that is Withered, and who was entombed takes half again as it thaws.</summary>
    [Fact]
    public void AStatusHoldsWhatGoesWithIt()
    {
        SpellPart hit = new SpellPart.Damage { To = SpellPart.Target, Percent = 100 };
        SpellPart.Trigger spreads = new() { To = SpellPart.Bearer, Then = [new SpellPart.PutStatus { To = SpellPart.AnotherEnemy, Status = "withered", Turns = 2 }] };
        SpellPart.PutStatus withers = new() { To = SpellPart.Target, Status = "withered", Turns = 3, While = [spreads] };
        Spell One(params SpellPart[] parts) => With(parts) with { Target = Spell.Enemy };
        Assert.Empty(Problems(One(hit, withers)));
        SpellPart.Trigger thaws = new() { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = [new SpellPart.Damage { To = SpellPart.Bearer, Percent = 50 }] };
        SpellPart.PutStatus entombs = new() { To = SpellPart.Target, Status = "frozen", Turns = 2, BossResistsPercent = 50, While = [thaws] };
        Assert.Empty(Problems(One(hit, entombs, new SpellPart.PutStatus { To = SpellPart.Target, When = new() { Resisted = true }, Status = "chilled", Stacks = 2, Turns = 2 })));
        // Beside the status there is nothing whose end it could be.
        Refused(One(hit, entombs with { While = null }, thaws with { To = SpellPart.Target }), "it lasts: for how many turns? (at $.parts[2].turns)", "it isn't inside a part that could end (at $.parts[2].at)");
        Assert.Equal("50% 2", SpellDataTests.Shown(One(hit, entombs) with { Description = "{2.1.percent} {2.turns}" }));
    }

    /// <summary>What a part holds is so as long as it stands: whatever happens once waits there for a moment. A field lies on nobody, and what a summon holds is the creature's.</summary>
    [Fact]
    public void WhatAPartHoldsIsSoMeanwhile()
    {
        (string Name, Func<SpellPart, SpellPart> With)[] holders =
        [
            ("barrier", inside => new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 3, While = [inside] }), ("hold", inside => new SpellPart.Hold { To = SpellPart.AllEnemies, Turns = 1, While = [inside] }),
            ("status", inside => new SpellPart.PutStatus { To = SpellPart.AllEnemies, Status = "chilled", Turns = 2, While = [inside] }), ("shape", inside => new SpellPart.Shape { Form = "bear", Turns = 3, While = [inside] }),
            ("field", inside => new SpellPart.SpellField { Turns = 3, While = [inside] }), ("summon", inside => new SpellPart.Summon { Creature = "golem", While = [inside] }),
        ];
        // They are all that hold others meanwhile.
        Assert.Equal(RecordShape.Of(typeof(SpellPart)).Subtypes.Where(kind => RecordShape.Of(kind.Type).Field("while") is not null).Select(kind => kind.Type).ToHashSet(),
            holders.Select(holder => holder.With(new SpellPart.StormSurge()).GetType()).ToHashSet());
        const string Once = "it happens once: put it in a trigger that says when";
        foreach (var (name, holder) in holders)
        {
            foreach (var part in new SpellPart[]
            {
                new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100 }, new SpellPart.Heal { To = SpellPart.Self, Percent = 10 }, new SpellPart.Mana { To = SpellPart.Self, BearerMaxHpPercent = 10 },
                new SpellPart.Cure { To = SpellPart.Self }, new SpellPart.ActionPoints { To = SpellPart.Self, Amount = 1 }, new SpellPart.Summon { Creature = "imp" }, new SpellPart.Defeat { To = SpellPart.AllEnemies, PerThousand = 20 },
            })
            {
                Refused(holder(part), $"{Once} (at $.parts[0].while[0])");
                Assert.Empty(Problems(With(holder(new SpellPart.Trigger { To = SpellPart.Self, Then = [part] }))));
            }
            foreach (var part in new SpellPart[]
            {
                new SpellPart.Lasting { To = SpellPart.Self, Effect = new DefensePercent { Amount = 20 } }, new SpellPart.Lasting { To = SpellPart.Self, Effect = new IncomingAttackDamagePercent { Amount = -20, Hits = 2 } },
                new SpellPart.PutStatus { To = SpellPart.Self, Status = "blessed", MaxHpPercent = 4 }, new SpellPart.Charge { To = SpellPart.Self }, new SpellPart.Charge { To = SpellPart.Self, Attacks = 1 }, new SpellPart.SpellGuard { To = SpellPart.Self },
            })
                Assert.Empty(Problems(With(holder(part))));
            string[] Who(string at) => name switch
            {
                "field" => [$"a field lies on nobody: say whom it is for (all-allies, all-enemies …) (at $.parts[0].while[0]{at})"],
                "summon" => [$"nobody bears what a summon holds: say the creature (summon) or the caster (self) (at $.parts[0].while[0]{at})"],
                _ => [],
            };
            Refused(holder(new SpellPart.Lasting { To = SpellPart.Bearer, Effect = new DamageImmune() }), Who(".to"));
            Refused(holder(new SpellPart.Trigger { To = SpellPart.Bearer, Then = [new SpellPart.Heal { To = SpellPart.Bearer, Percent = 10 }] }), Who(".to"));
            // Inside a trigger that a field or a summon holds its bearer is whom it waits on.
            Assert.Empty(Problems(With(holder(new SpellPart.Trigger { To = SpellPart.Self, Then = [new SpellPart.Heal { To = SpellPart.Bearer, Percent = 10 }] }))));
        }
    }

    /// <summary>What has an amount says it, and a share of the power needs a power.</summary>
    [Fact]
    public void EveryPartDoesSomething()
    {
        SpellPart hit = new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100 };
        Refused(new SpellPart.Damage { To = SpellPart.Self }, "it deals no damage: say how much (at $.parts[0])");
        Assert.Contains("it has two amounts: leave one out (at $.parts[0].damagePercent)", Problems(With(new SpellPart.Damage { To = SpellPart.Self, Percent = 100, DamagePercent = 50 })));
        Refused(With(hit, new SpellPart.Drain()), "it gives nothing back: say how much (at $.parts[1])");
        Refused(new SpellPart.Heal { To = SpellPart.Self }, "it heals nothing: say how much (at $.parts[0])");
        Refused(new SpellPart.Mana { To = SpellPart.Self }, "it gives no Mana: say how much (at $.parts[0])");
        Refused(new SpellPart.Barrier { To = SpellPart.Self, Turns = 3 }, "the barrier takes no damage: say how much (at $.parts[0])");
        Refused(new SpellPart.NextSpell { To = SpellPart.Self, Turns = 3 }, "it changes nothing of that spell: set its power, its Mana or its repeat (at $.parts[0])");
        Refused(new SpellPart.Revive { To = SpellPart.AllFallenAllies }, "it rises with no HP: say how many (at $.parts[0])");
        Refused(new SpellPart.ActionPoints { To = SpellPart.Self }, "it changes nothing: how many Action Points? (at $.parts[0].amount)");
        Refused(new SpellPart.TurnMeter { To = SpellPart.Self }, "it moves nothing: give it a percentage (at $.parts[0].percent)");
        Refused(new SpellPart.Trigger { To = SpellPart.Self, Turns = 2 }, "nothing happens then: give it a part (at $.parts[0].then)");
        Refused(new SpellPart.SpellField { Turns = 2 }, "the field does nothing: give it a part (at $.parts[0].while)");
        Refused(new SpellPart.Summon(), "which creature? Name it (at $.parts[0].creature)");
        Refused(new SpellPart.Summon { Creature = "imp", Count = 3, MostActive = 2 }, "3 come at once, but only 2 can stand (at $.parts[0].mostActive)");
        Refused(new SpellPart.Link { To = SpellPart.AllEnemies, Turns = 2, Percent = 30 }, "who takes the share? Say self, target or other-enemies (at $.parts[0].onto)");
        Assert.Single(Problems(With(hit, new SpellPart.ManaBurn { To = SpellPart.AllEnemies })), problem => problem.EndsWith("(at $.parts[1].percent)", StringComparison.Ordinal));
        Refused(new SpellPart.Shape { Form = "badger", Turns = 3 }, "no race \"badger\" (data/races/badger) (at $.parts[0].form)");
        Refused(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, WeaponType = "swrod" }, "\"swrod\" isn't a type of weapon: melee, ranged, bow, magic-wand, spell-staff, one-handed, one-handed-or-bow, unarmed, natural (at $.parts[0].weaponType)");
        foreach (var type in Data.Classes.WeaponFit.Types)
            Assert.Empty(Problems(With(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, WeaponType = type })));

        // A share of the power without one.
        (SpellPart Part, string Field)[] shares =
        [
            (new SpellPart.Damage { To = SpellPart.Self, Percent = 100 }, "percent"), (new SpellPart.Heal { To = SpellPart.Self, Percent = 100 }, "percent"), (new SpellPart.Mana { To = SpellPart.Self, Percent = 100 }, "percent"),
            (new SpellPart.GiveMana { To = SpellPart.OtherAllies }, "percent"), (new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 3 }, "percent"),
            (new SpellPart.PutStatus { To = SpellPart.Self, Status = "blessed", Percent = 20, Turns = 3 }, "percent"), (new SpellPart.Charge { To = SpellPart.Self, Attacks = 1 }, "percent"),
            (new SpellPart.DeathGuard { To = SpellPart.Self, Turns = 2, Percent = 100 }, "percent"), (new SpellPart.RiseAgain { To = SpellPart.Self, Turns = 2 }, "percent"),
            (new SpellPart.Revive { To = SpellPart.AllFallenAllies, Percent = 100 }, "percent"), (new SpellPart.Summon { Creature = "golem", MaxHpOfPower = 200, HitsOfPower = 25 }, "maxHpOfPower"),
            (new SpellPart.Summon { Creature = "golem", HitsOfPower = 25 }, "hitsOfPower"),
        ];
        // They are all there are: every field that says so is asked.
        Assert.Equal(RecordShape.Of(typeof(SpellPart)).Subtypes.SelectMany(kind => RecordShape.Of(kind.Type).Fields.Where(field => field.Help?.Contains("share of the spell's power", StringComparison.Ordinal) == true)
            .Select(field => (kind.Type, field.JsonName))).ToHashSet(), shares.Select(share => (share.Part.GetType(), share.Field)).ToHashSet());
        foreach (var (part, field) in shares)
        {
            Refused(With(part) with { Power = null }, $"a share of the spell's power, but it has none: give it a power (at $.parts[0].{field})");
            Assert.Empty(Problems(With(part)));
        }
        // A share of the HP paid for a spell that costs none.
        foreach (var part in new SpellPart[] { new SpellPart.Heal { To = SpellPart.Self, PaidPercent = 200 }, new SpellPart.Barrier { To = SpellPart.Self, PaidPercent = 200, Turns = 3 } })
        {
            Refused(part, "a share of the HP paid, but the spell costs none (hpPercent) (at $.parts[0].paidPercent)");
            Assert.Empty(Problems(With(part) with { HpPercent = 5 }));
        }
    }

    /// <summary>What goes by a hit or a healing comes after one, or inside a part that waits for one.</summary>
    [Fact]
    public void WhatGoesByAHitComesAfterOne()
    {
        SpellPart hit = new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100 }, heal = new SpellPart.Heal { To = SpellPart.AllAllies, Percent = 100 };
        const string NoHit = "it goes by the damage of a hit, but none comes before it";
        (SpellPart Part, string Problem, bool AfterHit, bool AfterHealing)[] parts =
        [
            (new SpellPart.Drain { Percent = 15 }, $"{NoHit} (at $.parts[0]", true, false),
            (new SpellPart.ManaBurn { To = SpellPart.AllEnemies, Percent = 50 }, $"{NoHit} (at $.parts[0]", true, false),
            (new SpellPart.Damage { To = SpellPart.RandomEnemy, DamagePercent = 50 }, $"{NoHit} (at $.parts[0].damagePercent", true, false),
            (new SpellPart.Heal { To = SpellPart.Self, DamagePercent = 30 }, $"{NoHit} (at $.parts[0].damagePercent", true, false),
            (new SpellPart.Barrier { To = SpellPart.Self, DamagePercent = 30, Turns = 2 }, $"{NoHit} (at $.parts[0].damagePercent", true, false),
            (new SpellPart.Heal { To = SpellPart.Self, SurplusPercent = 100 }, "it goes by what a healing left over, but none comes before it (at $.parts[0].surplusPercent", false, true),
            (new SpellPart.Barrier { To = SpellPart.Self, SurplusPercent = 100, Turns = 2 }, "it goes by what a healing left over, but none comes before it (at $.parts[0].surplusPercent", false, true),
            (new SpellPart.PutStatus { To = SpellPart.AllEnemies, OfElement = true, MaxHpPercent = 2, Turns = 2 }, "it goes by the element of a hit, but none comes before it (at $.parts[0].ofElement", true, false),
            (new SpellPart.PutStatus { To = SpellPart.AllEnemies, Status = "burning", SharePercent = 15, Turns = 2 }, "a share of the hit or the healing it comes with, but none comes before it (at $.parts[0].sharePercent", true, true),
        ];
        foreach (var (part, problem, afterHit, afterHealing) in parts)
        {
            Refused(part, problem + ")");
            Assert.Contains(problem + ")", Problems(With(part, hit, heal)));
            Assert.Equal(afterHit, Problems(With(hit, part)).Length == 0);
            Assert.Equal(afterHealing, Problems(With(heal, part)).Length == 0);
            Assert.Equal(afterHit, Problems(With(new SpellPart.WeaponAttack { To = SpellPart.AllEnemies, WeaponPercent = 50 }, part)).Length == 0);
            // Inside what waits for a blow or a healing; a hit before the part around it isn't its own.
            foreach (var at in RecordShape.Of(typeof(SpellPart.Trigger)).Field("at")!.Choices!.Except([SpellPart.Trigger.Ends]))
            {
                var trigger = new SpellPart.Trigger { To = SpellPart.Self, At = at, Turns = 2, Status = AsksForAStatus(at) ? "shocked" : null, Then = [part] };
                Assert.Equal(at is SpellPart.Trigger.Struck or SpellPart.Trigger.Hurt or SpellPart.Trigger.Hits ? afterHit : at == SpellPart.Trigger.Heals && afterHealing, Problems(With(hit, heal, trigger)).Length == 0);
            }
            Assert.Equal(afterHit, Problems(With(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, Then = [part] })).Length == 0);
        }
    }

    static bool AsksForAStatus(string moment) => moment is SpellPart.Trigger.PutsStatus or SpellPart.Trigger.SidePutsStatus;

    [Fact]
    public void AMomentAsksWhatItHas()
    {
        SpellPart[] then = [new SpellPart.Cure { To = SpellPart.Bearer, Amount = 1 }];
        SpellPart.Trigger trigger = new() { To = SpellPart.AllEnemies, Turns = 2, Then = then };
        Assert.Empty(Problems(With(trigger)));
        foreach (var moment in RecordShape.Of(typeof(SpellPart.Trigger)).Field("at")!.Choices!.Where(AsksForAStatus))
        {
            Refused(trigger with { At = moment }, $"{moment}: which status? Name it (at $.parts[0].status)");
            Assert.Empty(Problems(With(trigger with { At = moment, Status = "frozen" })));
        }
        Refused(trigger with { Status = "frozen" }, "turn-start has to do with no status (at $.parts[0].status)");
        Refused(trigger with { AttackKinds = ["melee"] }, "turn-start has to do with no kind of attack (at $.parts[0].attackKinds)");
        foreach (var moment in new[] { SpellPart.Trigger.Struck, SpellPart.Trigger.Missed, SpellPart.Trigger.Hits })
            Assert.Empty(Problems(With(trigger with { At = moment, AttackKinds = ["melee", "ranged"] })));
        Refused(trigger with { Element = "fire" }, "turn-start has to do with no spell's element (at $.parts[0].element)");
        Assert.Empty(Problems(With(trigger with { At = SpellPart.Trigger.Casts, Element = "fire" })));
        Assert.Contains(Problems(With(trigger with { At = "midnight" })), problem => problem.EndsWith("(at $.parts[0].at)", StringComparison.Ordinal));
    }

    [Fact]
    public void AnEffectOfASpellLasts()
    {
        SpellPart.Lasting Has(Effect effect) => new() { To = SpellPart.Self, Turns = 2, Effect = effect };
        foreach (var (kind, lasts) in AppliedEffect.Kinds)
            if (kind == typeof(StunChance) || kind == typeof(StunFor))
                Refused(Has((Effect)Activator.CreateInstance(kind)!), "a lost turn is a part of its own: spell.hold (at $.parts[0].effect)");
            else if (!lasts)
                Assert.Contains($"{Effect.TypeOf(kind)} acts at once: it doesn't last (at $.parts[0].effect)", Problems(With(Has((Effect)Activator.CreateInstance(kind)!))));
        Refused(Has(new StatFlat { Target = "luck", Amount = 5 }), "stat-flat is an effect of a race or of what is worn: it can't be put on somebody for a while (at $.parts[0].effect)");
        // An attribute there isn't, and a number that is none, of a kind items have too and of one that only spells have.
        Assert.EndsWith("(at $.parts[0].effect.target)", Assert.Single(Problems(With(Has(new StatPercent { Target = "charm", Amount = 5 })))));
        Refused(Has(new AllStatsPercent { Amount = double.NaN }), "the amount is a number (at $.parts[0].effect.amount)");
        Refused(Has(new HealingManaPercent { Amount = double.PositiveInfinity }), "the amount is a number (at $.parts[0].effect.amount)");
        // Those the game had, but nobody put on somebody till now.
        Assert.Equal(25, SpellPart.Lasting.OfSpells.Count);
        Assert.Empty(SpellPart.Lasting.OfSpells.Intersect(AppliedEffect.Kinds.Keys));
    }

    /// <summary>What an effect has a number for is told: an amount, a factor other than 1, one of two shares, a chance that is one.</summary>
    [Fact]
    public void AnEffectSaysHowMuch()
    {
        static SpellPart.Lasting Has(Effect effect) => new() { To = SpellPart.Self, Turns = 2, Effect = effect };
        const string Nothing = "it changes nothing: say how much";
        // Those that need words beside their number; the rest are taken as they come.
        Effect[] told =
        [
            new StatPercent { Target = "luck" }, new StatPermanentPercent { Target = "luck" }, new DefensePermanentPercent { Target = "armor" }, new LowHpFury { ThresholdPercent = 50 },
            new DamageDealtPercent { AgainstCaster = true }, new IncomingElementDamagePercent { Elements = ["fire"] }, new IncomingRaceDamagePercent { RaceIds = ["undead"] },
            new StatusImmune { Statuses = ["burning"] }, new StatusFullAt { Status = "chilled", Stacks = 2 },
        ];
        // Either of two numbers is enough, so neither is named; an Undying one's healing comes on top of what it does.
        Type[] either = [typeof(TurnStartRestorePercent), typeof(PoisonDot), typeof(ClassPoison)];
        List<string> withoutANumber = [];
        foreach (var kind in SpellPart.Lasting.OfSpells.Concat(AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key)).Except([typeof(StunChance), typeof(StunFor)]))
        {
            var effect = told.FirstOrDefault(other => other.GetType() == kind) ?? (Effect)Activator.CreateInstance(kind)!;
            string[] numbers = [.. RecordShape.Of(kind).Fields.Select(field => field.JsonName).Where(field => field is "amount" or "times" or "hp" or "healPercent")];
            foreach (var number in numbers)
                SetTo(effect, number, number == "times" ? 1 : 0);
            if (numbers is not [var first, ..])
                withoutANumber.Add(Effect.TypeOf(kind));
            else if (kind != typeof(Undying))
                Refused(Has(effect), $"{Nothing} (at $.parts[0].effect{(either.Contains(kind) ? "" : "." + first)})");
            foreach (var number in numbers)
                SetTo(effect, number, 25);
            Assert.Empty(Problems(With(Has(effect))));
        }
        Assert.Equal(["control-immune", "damage-immune", "debuff-immune", "debuffs-wait", "defeat-immune", "flee-disabled", "guard-ally", "healing-disabled", "incoming-weapon-hit-always", "speed-loss-immune",
            "spellcasting-disabled", "start-duel", "status-full-at", "status-immune", "untargetable"], withoutANumber.Order(StringComparer.Ordinal));
        // The other of two numbers alone, and what is only added.
        foreach (var effect in new Effect[] { new TurnStartRestorePercent { Mana = 5 }, new PoisonDot { PercentMaxHp = 2 }, new ClassPoison { PercentMaxHp = 2 }, new LowHpFury { Evasion = 10, ThresholdPercent = 50 } })
            Assert.Empty(Problems(With(Has(effect))));
        Assert.Empty(Problems(With(Has(new AllStatsPercent()) with { More = [new() { Percent = 1, Per = SpellMore.EnemiesDefeated }] })));
        // A fury that begins below no share of the HP never does, and damage from no race is none.
        Refused(Has(new LowHpFury { Amount = 20 }), $"{Nothing} (at $.parts[0].effect.thresholdPercent)");
        Refused(Has(new IncomingRaceDamagePercent { Amount = -35 }), "whose damage? Name a race (at $.parts[0].effect.raceIds)");
        // A chance is one.
        static Effect[] Chances(double amount) =>
            [new IncomingSpellMissChance { Amount = amount }, new InterceptAllyAttackChance { Amount = amount }, new TauntChance { Amount = amount }, new IncomingAttackMissChance { Amount = amount }];
        foreach (var amount in new[] { 0.5, 100 })
            Assert.All(Chances(amount), effect => Assert.Empty(Problems(With(Has(effect)))));
        foreach (var amount in new[] { -5, 100.5 })
            Assert.All(Chances(amount), effect => Assert.EndsWith("(at $.parts[0].effect.amount)", Assert.Single(Problems(With(Has(effect))))));
        Refused(Has(new TauntChance { Amount = 150 }), "a chance is above 0 and at most 100 (it is 150) (at $.parts[0].effect.amount)");
    }

    // An effect's number, whichever kind it is of.
    static void SetTo(Effect effect, string field, double value) => effect.GetType().GetProperty(char.ToUpperInvariant(field[0]) + field[1..])!.SetValue(effect, value);

    /// <summary>An element, a type of weapon or a race that is misspelt would only make an effect that does nothing.</summary>
    [Fact]
    public void TheWordsOfAnEffectAreKnown()
    {
        SpellPart Has(Effect effect) => new SpellPart.Lasting { To = SpellPart.Self, Turns = 2, Effect = effect };
        const string Elements = "basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood";
        (Func<string, Effect> With, string Field)[] kinds =
        [
            (word => new SpellPowerPercent { Amount = 10, Element = word }, "element"), (word => new SpellPowerPercent { Amount = 10, ExcludeElement = word }, "excludeElement"),
            (word => new SpellCostPercent { Amount = 10, Element = word }, "element"), (word => new SpellCostPercent { Amount = 10, ExcludeElement = word }, "excludeElement"),
            (word => new IncomingSpellDamagePercent { Amount = -30, Element = word }, "element"), (word => new TurnStartRestorePercent { Hp = 5, UnlessDamagedByElement = word }, "unlessDamagedByElement"),
        ];
        foreach (var (with, field) in kinds)
        {
            Refused(Has(with("fyre")), $"\"fyre\" isn't an element: {Elements} (at $.parts[0].effect.{field})");
            foreach (var element in ForgeNames.Elements.Append(""))
                Assert.Empty(Problems(With(Has(with(element)))));
            Assert.Equal(field == "element", Problems(With(Has(with("all")))).Length == 0);
        }
        // Every kind that has such a word is one of them (an ElementResistancePercent's elements are its list).
        Assert.Equal(kinds.Select(kind => (kind.With("").GetType(), kind.Field)).Append((typeof(ElementResistancePercent), "element")).ToHashSet(),
            SpellPart.Lasting.OfSpells.Concat(AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key))
                .SelectMany(kind => RecordShape.Of(kind).Fields.Where(field => field.JsonName.EndsWith("lement", StringComparison.Ordinal)).Select(field => (kind, field.JsonName))).ToHashSet());
        Refused(Has(new ElementResistancePercent { Amount = 20, Element = "fire" }), "the elements of an effect put on somebody are its elements list (none: every element); this field is an artifact's (at $.parts[0].effect.element)");
        // Accuracy somebody has for a while only knows ranged weapons from others; accuracy against somebody knows every type.
        foreach (var type in new[] { "", "melee", "ranged" })
            Assert.Empty(Problems(With(Has(new WeaponHitPercent { Amount = 10, WeaponType = type }))));
        Refused(Has(new WeaponHitPercent { Amount = 10, WeaponType = "bow" }), "\"bow\" isn't a type of weapon it can ask for: melee, ranged (at $.parts[0].effect.weaponType)");
        Assert.Empty(Problems(With(Has(new IncomingWeaponHitPercent { Amount = -30, WeaponType = "bow" }))));
        Refused(Has(new IncomingWeaponHitPercent { Amount = -30, WeaponType = "bwo" }), "\"bwo\" isn't a type of weapon it can ask for: melee, ranged, bow, magic-wand, spell-staff, one-handed, one-handed-or-bow, unarmed, natural (at $.parts[0].effect.weaponType)");
        Refused(Has(new IncomingRaceDamagePercent { Amount = -35, RaceIds = ["undead", "undaed"] }), "no race \"undaed\" (at $.parts[0].effect.raceIds[1])");
    }

    /// <summary>What an older kind of effect says is said by that one alone.</summary>
    [Fact]
    public void AnEffectIsSaidInOneWay()
    {
        SpellPart Has(Effect effect) => new SpellPart.Lasting { To = SpellPart.Self, Turns = 2, Effect = effect };
        Refused(Has(new IncomingElementDamagePercent { Amount = -20 }), "name an element: damage whatever its element is effect.incoming-attack-damage-percent (at $.parts[0].effect.elements)");
        Refused(Has(new IncomingElementDamagePercent { Amount = -20, Elements = ["fire"], AttackKinds = ["spell"] }), "damage from the spells of one element is effect.incoming-spell-damage-percent (at $.parts[0].effect.attackKinds)");
        Refused(Has(new IncomingAttackMissChance { Amount = 20, AttackKinds = ["spell"] }), "a chance that spells miss is effect.incoming-spell-miss-chance (at $.parts[0].effect.attackKinds)");
        Refused(Has(new DamageDealtPercent { Amount = -20, AttackKinds = ["melee"] }), "against everybody and whatever the number of attacks it is effect.outgoing-attack-damage-percent (at $.parts[0].effect)");
        foreach (var effect in new Effect[]
        {
            new IncomingElementDamagePercent { Amount = -20, Elements = ["fire"] }, new IncomingElementDamagePercent { Amount = -20, Elements = ["fire", "ice"], AttackKinds = ["spell"] }, new IncomingElementDamagePercent { Amount = -20, Elements = ["fire"], AttackKinds = ["melee"] },
            new IncomingAttackMissChance { Amount = 20 }, new IncomingAttackMissChance { Amount = 20, AttackKinds = ["ranged", "spell"] }, new DamageDealtPercent { Amount = -20, AgainstCaster = true }, new DamageDealtPercent { Amount = -20, Hits = 1 },
        })
            Assert.Empty(Problems(With(Has(effect))));
    }

    [Fact]
    public void AConditionAndMoreOfSomethingAskAndAdd()
    {
        SpellPart When(SpellCondition condition) => new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100, When = condition };
        Refused(When(new()), "the condition asks nothing: set something, or leave it out (at $.parts[0].when)");
        foreach (var condition in new SpellCondition[] { new() { Status = "burning" }, new() { Without = "burning" }, new() { HpBelowPercent = 30 }, new() { Races = ["undead"] }, new() { NoBuff = true } })
            Assert.Empty(Problems(With(When(condition))));
        Refused(When(new() { Races = ["undead", "robot"] }), "no race \"robot\" (data/races/robot) (at $.parts[0].when.races[1])");
        Assert.Single(Problems(With(When(new() { HpBelowPercent = 0 }))), problem => problem.EndsWith("(at $.parts[0].when.hpBelowPercent)", StringComparison.Ordinal));

        SpellPart More(SpellMore more) => new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100, More = [more] };
        const string At = "(at $.parts[0].more[0]";
        foreach (var percent in new[] { 0, double.NaN })
            Refused(More(new() { Percent = percent }), $"it adds nothing: give it a percentage {At}.percent)");
        Refused(More(new() { Percent = 15, Per = SpellMore.Stacks }), $"stacks of which status? Name it {At}.status)");
        Refused(More(new() { Percent = 15, Per = SpellMore.TargetArmor, Status = "cracked" }), $"a status is only counted by its stacks: per \"stacks\" {At}.status)");
        Refused(More(new() { Percent = 15, Every = 2 }), $"it is added once: say what is counted (per) {At}.every)");
        Refused(More(new() { Percent = 15, Most = 40 }), $"it is added once: say what is counted (per) {At}.most)");
        Assert.Empty(Problems(With(More(new() { Percent = 1, Per = SpellMore.TargetArmor, Every = 2, Most = 40 }))));
        Assert.Empty(Problems(With(More(new() { Percent = 15, Per = SpellMore.Stacks, Status = "cracked" }))));
        Assert.Single(Problems(With(More(new() { Percent = 15, Per = "moon" }))), problem => problem.EndsWith($"{At}.per)", StringComparison.Ordinal));
    }

    /// <summary>Who was defeated and who resisted is known once a part before could have done it, whoever gets something for it.</summary>
    [Fact]
    public void WhatTheSpellHasJustDoneIsAskedAfterwards()
    {
        SpellPart hit = new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100 }, heal = new SpellPart.Heal { To = SpellPart.AllAllies, Percent = 100 };
        SpellCondition defeated = new() { Defeated = true }, resisted = new() { Resisted = true };
        const string Nobody = "nothing before it could have defeated anybody", NoBoss = "no part before it says how likely a boss resists it (bossResistsPercent)";
        SpellPart[] gains = [new SpellPart.ActionPoints { To = SpellPart.Self, Amount = 1, When = defeated }, new SpellPart.Summon { Creature = "undead-thrall", When = defeated }];
        foreach (var gain in gains)
        {
            Refused(With(heal, gain), $"{Nobody} (at $.parts[1].when.defeated)");
            foreach (var deadly in new[] { hit, new SpellPart.WeaponAttack { To = SpellPart.AllEnemies }, new SpellPart.SpendStatus { To = SpellPart.AllEnemies, Status = "burning" }, new SpellPart.Defeat { To = SpellPart.AllEnemies, PerThousand = 30 } })
            {
                Assert.Empty(Problems(With(deadly, gain)));
                Refused(With(gain, deadly), $"{Nobody} (at $.parts[0].when.defeated)");
            }
            // Inside what waits for a blow it is that blow's doing; a hit before the part around it isn't one of its own.
            foreach (var at in RecordShape.Of(typeof(SpellPart.Trigger)).Field("at")!.Choices!.Except([SpellPart.Trigger.Ends]))
                Refused(With(hit, new SpellPart.Trigger { To = SpellPart.Self, At = at, Turns = 2, Status = AsksForAStatus(at) ? "shocked" : null, Then = [gain] }),
                    at is SpellPart.Trigger.Struck or SpellPart.Trigger.Hurt or SpellPart.Trigger.Hits ? [] : [$"{Nobody} (at $.parts[1].then[0].when.defeated)"]);
            Assert.Empty(Problems(With(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, Then = [gain] })));
        }
        // What is added asks the same.
        SpellPart more = new SpellPart.Heal { To = SpellPart.Self, Percent = 100, More = [new() { Percent = 10 }, new() { Percent = 50, When = defeated }] };
        Refused(more, $"{Nobody} (at $.parts[0].more[1].when.defeated)");
        Assert.Empty(Problems(With(hit, more)));

        SpellPart chills = new SpellPart.PutStatus { To = SpellPart.AllEnemies, Status = "chilled", Turns = 2, When = resisted };
        SpellPart.PutStatus freezes = new() { To = SpellPart.AllEnemies, Status = "frozen" };
        SpellPart.Hold holds = new() { To = SpellPart.AllEnemies, Turns = 1 };
        foreach (var (plain, boss) in new (SpellPart, SpellPart)[] { (freezes, freezes with { BossResistsPercent = 50 }), (holds, holds with { BossResistsPercent = 50 }) })
        {
            Refused(With(hit, plain, chills), $"{NoBoss} (at $.parts[2].when.resisted)");
            Refused(With(chills, boss), $"{NoBoss} (at $.parts[0].when.resisted)");
            Assert.Empty(Problems(With(boss, hit, chills)));
        }
        // Who can't be held again yet is known only of a hold that says for how long.
        SpellPart cracks = new SpellPart.PutStatus { To = SpellPart.AllEnemies, Status = "cracked", Turns = 2, When = new() { Resting = true } };
        const string NoRest = "no hold before it can't be put on the same one again for some turns (restTurns)";
        Refused(With(hit, holds with { BossResistsPercent = 50 }, cracks), $"{NoRest} (at $.parts[2].when.resting)");
        Refused(With(cracks, holds with { RestTurns = 3 }), $"{NoRest} (at $.parts[0].when.resting)");
        Assert.Empty(Problems(With(holds with { RestTurns = 3 }, hit, cracks)));
    }

    /// <summary>The kind of the attack is asked where there is one. Ice Shield counts two weapon attacks, and chills whoever made a melee one of them.</summary>
    [Fact]
    public void TheKindOfAnAttackIsAskedWhereThereIsOne()
    {
        SpellCondition melee = new() { AttackKinds = ["melee"] };
        SpellPart chills = new SpellPart.PutStatus { To = SpellPart.Other, When = melee, Chance = 50, Status = "chilled", Turns = 2 };
        Assert.Empty(Problems(With(new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Struck, AttackKinds = ["melee", "ranged"], Turns = 3, Uses = 2, Then = [chills] },
            new SpellPart.Lasting { To = SpellPart.Self, Effect = new IncomingAttackDamagePercent { Amount = -30, AttackKinds = ["melee", "ranged"], Hits = 2 }, Turns = 3 })));
        const string None = "it isn't inside a part that waits for an attack (a trigger at struck, missed or hits, or a weapon charge)";
        SpellPart hit = new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100, When = melee };
        Refused(hit, $"{None} (at $.parts[0].when.attackKinds)");
        foreach (var at in RecordShape.Of(typeof(SpellPart.Trigger)).Field("at")!.Choices!.Except([SpellPart.Trigger.Ends]))
            Refused(new SpellPart.Trigger { To = SpellPart.Self, At = at, Turns = 2, Status = AsksForAStatus(at) ? "shocked" : null, Then = [hit] },
                at is SpellPart.Trigger.Struck or SpellPart.Trigger.Missed or SpellPart.Trigger.Hits ? [] : [$"{None} (at $.parts[0].then[0].when.attackKinds)"]);
        // A charge has one, for what follows and for what it adds.
        SpellMore more = new() { Percent = 20, When = melee };
        Assert.Empty(Problems(With(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, More = [more], Then = [chills] })));
        Refused(new SpellPart.Damage { To = SpellPart.AllEnemies, Percent = 100, More = [more] }, $"{None} (at $.parts[0].more[0].when.attackKinds)");
        // No kind is none asked.
        Refused(new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, When = new() { AttackKinds = [] } }, "the condition asks nothing: set something, or leave it out (at $.parts[0].when)");
    }

    [Fact]
    public void ASeasonsSpellDoesSomethingInEach()
    {
        SpellSeason Season(string season) => new() { Season = season, Name = "It", Parts = [new SpellPart.Heal { To = SpellPart.Self, Percent = 100 }] };
        var wheel = With() with { Seasons = [.. SpellSeason.All.Select(Season)] };
        Assert.Empty(Problems(wheel));
        Refused(wheel with { Parts = [new SpellPart.Cure { To = SpellPart.Self }] }, "its seasons say what it does: these parts would never happen (at $.parts)");
        Refused(wheel with { Seasons = [Season("spring"), Season("summer"), Season("autumn")] }, "what does it do in winter? (at $.seasons)");
        Refused(wheel with { Seasons = [.. wheel.Seasons!, Season("summer")] }, "summer is there 2 times (at $.seasons)");
        Refused(wheel with { Seasons = [Season("spring") with { Name = "" }, .. wheel.Seasons!.Skip(1)] }, "the season's spell has no name (at $.seasons[0].name)");
        Refused(wheel with { Seasons = [Season("spring") with { Parts = [] }, .. wheel.Seasons!.Skip(1)] }, "it does nothing: give it a part (at $.seasons[0].parts)");
        // A season's parts are held to the same.
        Refused(wheel with { Power = null, Seasons = [Season("spring") with { Parts = [new SpellPart.Weather()] }, .. wheel.Seasons!.Skip(1).Select(season => season with { Parts = [new SpellPart.StormSurge()] })] },
            "it lasts: for how many turns? (at $.seasons[0].parts[0].turns)");
    }

    // ---------- The text ----------

    [Fact]
    public void ThePlacesInTheTextAreNumbersOfTheParts()
    {
        string Filled(Spell spell, string text) => SpellDataTests.Shown(spell with { Description = text });
        Assert.Equal("Hurl a bolt of fire at one enemy for [X] Fire damage, with a 20% chance to set it Burning: it takes 15% of that again at the start of each of its next 2 turns.", SpellDataTests.Shown(Bolt));
        var spell = Bolt with
        {
            ActionPoints = 4, HpPercent = 5, RepeatManaPercent = 10,
            Parts =
            [
                new SpellPart.Damage { To = SpellPart.Target, Percent = 80, Strikes = 3, More = [new() { Percent = 15, Per = SpellMore.Stacks, Status = "cracked", Most = 45 }, new() { Percent = 7 }] },
                new SpellPart.PutStatus { To = SpellPart.Target, Status = "burning", Chance = 20, Turns = 2, SharePercent = 12.5 },
                new SpellPart.Lasting { To = SpellPart.Self, Effect = new DefensePercent { Amount = -30 }, Turns = 3, When = new() { HpBelowPercent = 50 } },
                new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 4, While = [new SpellPart.Lasting { To = SpellPart.Bearer, Effect = new AllStatsPercent { Amount = 6 } }, new SpellPart.PutStatus { To = SpellPart.Bearer, Status = "blessed", MaxHpPercent = 2, Turns = 9 }] },
            ],
        };
        // The first part that has it, by its field without "Percent"; what is less loses its sign.
        Assert.Equal("80% 3 15% 45% 20% 2 12.5% 30% 50% 2%", Filled(spell, "{percent} {strikes} {more} {most} {chance} {turns} {share} {amount} {hpBelow} {maxHp}"));
        // The HP the part asks for go before those its "more" does.
        SpellPart cure = new SpellPart.Heal { To = SpellPart.Ally, MaxHpPercent = 5, More = [new() { Percent = 50, When = new() { HpBelowPercent = 30 } }, new() { Percent = 9, When = new() { HpBelowPercent = 8 } }] };
        // What the second adds and asks has a 2 behind.
        Assert.Equal("50% 30% 9% 8%", Filled(With(cure), "{more} {hpBelow} {more2} {hpBelow2}"));
        Assert.Equal("40% 30%", Filled(With(cure with { When = new() { HpBelowPercent = 40 } }, cure), "{hpBelow} {2.hpBelow}"));
        // One part, its own number before those inside it, and a part inside one.
        Assert.Equal("2 3 4 30% 6% 2% 9 6%", Filled(spell, "{2.turns} {3.turns} {4.turns} {3.amount} {4.amount} {4.2.maxHp} {4.2.turns} {4.1.amount}"));
        // The spell's own.
        Assert.Equal("5% 12 4 10%", Filled(spell, "{hp} {mana} {actionPoints} {repeatMana}"));
        // Nothing fills these: no such field, no such part, none there, no part's word, and no number.
        foreach (var place in new[] { "luck", "5.turns", "0.turns", "1.turns", "2.1.turns", "x.turns", "", ".", "turns.2", "sharePercent", "status", "2.mana", "winter.turns", "Turns", "+2.turns", "most2", "more3", "2.more2" })
            Refused(spell with { Description = $"For {{{place}}}." }, $"nothing fills the place {{{place}}} of the text: no part has such a number there (at $.description)");
        Refused(With(new SpellPart.Cure { To = SpellPart.Self, Amount = 2 }) with { Power = null, Description = "{amount} by {power}." }, "the text names the spell's power {power}, but it has none (at $.description)");
        // {power} is the spell's alone: whoever means the next spell's is told how to say it, wherever the part lies.
        SpellPart next = new SpellPart.NextSpell { To = SpellPart.Self, Turns = 2, PowerPercent = 15 };
        var strengthens = With(new SpellPart.Cure { To = SpellPart.Self }, next) with { Power = null };
        Refused(strengthens with { Description = "{power} stronger." }, "the text names the spell's power {power}, but it has none; for the next spell's say {2.power} (at $.description)");
        Assert.Equal("15% stronger.", Filled(strengthens, "{2.power} stronger."));
        Refused(With(new SpellPart.Trigger { To = SpellPart.Self, Turns = 1, Then = [next] }) with { Power = null, Description = "{power}" }, "the text names the spell's power {power}, but it has none; for the next spell's say {1.1.power} (at $.description)");
        Assert.Contains("the text names the spell's power {power}, but it has none; for the next spell's say {summer.2.power} (at $.description)", Problems(With() with
        {
            Power = null, Description = "{power}", Seasons = [.. SpellSeason.All.Select(season => new SpellSeason { Season = season, Name = "It", Parts = season == "summer" ? [new SpellPart.Cure { To = SpellPart.Self }, next] : [new SpellPart.Cure { To = SpellPart.Self }] })],
        }));
        // A place twice is said once.
        Refused(Bolt with { Description = "{luck} {luck}" }, "nothing fills the place {luck} of the text: no part has such a number there (at $.description)");
        // A season's own.
        var wheel = SpellDataTests.Committed().Spells["wheel-of-the-year-nature-unique"];
        Assert.Equal("10% 2 1", Filled(wheel, "{autumn.amount} {autumn.turns} {winter.1.amount}"));
        foreach (var place in new[] { "turns", "winter.mana", "winter.turns" })
            Refused(wheel with { Description = $"{{{place}}}" }, $"nothing fills the place {{{place}}} of the text: no part has such a number there (at $.description)");
    }

    // ---------- The catalogue ----------

    [Fact]
    public void TheCatalogueTakesWhatCanBeCastInItsOrder()
    {
        using var folder = new ScratchFolder();
        void Write(string path, object record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[path])!);
            File.WriteAllText(folder[path], RecordSerializer.ToJson(record.GetType(), record));
        }
        VirtualFileSystem Data() => new([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(folder[""])]);
        SpellCatalogue Read()
        {
            using var data = Data();
            return SpellCatalogue.Read(data);
        }
        string[] Own() => [.. Read().Spells.Keys.Where(id => id.StartsWith("my-", StringComparison.Ordinal))];
        // The strict reader's refusal, and that the other one leaves out that spell alone.
        void Bad(string id, object record, string message)
        {
            Write($"data/spells/{id}.json", record);
            using (var data = Data())
                Assert.Contains(message, Assert.Throws<DataFileException>(() => SpellCatalogue.Load(data)).Message);
            Assert.Equal(["my-c", "my-a", "my-b"], Own());
            File.Delete(folder[$"data/spells/{id}.json"]);
        }
        Write("data/spells/my-a.json", Bolt with { Order = 20 });
        Write("data/spells/my-b.json", Bolt with { Order = 20, Name = "Another" });
        Write("data/spells/my-c.json", Bolt with { Order = -5 });
        Write("data/spells/deeper/my-d.json", Bolt with { Name = "" });
        Assert.Equal(["my-c", "my-a", "my-b"], Own());
        Assert.Equal("Another", Read().Spells["my-b"].Name);
        using (var data = Data())
            Assert.Equal(Read().Spells.Keys, SpellCatalogue.Load(data).Spells.Keys);
        Assert.Empty(SpellCatalogue.None.Spells);

        Bad("my-e", new BattleStatus { Name = "No spell" }, "my-e");
        Bad("my-e", Bolt with { Name = "" }, "the spell has no name (at $.name)");
        Bad("my-e", Bolt with { Description = "", Parts = [Bolt.Parts[0], new SpellPart.PutStatus { To = SpellPart.Target, Status = "sleepy", Turns = 2 }] }, "no status \"sleepy\" (at $.parts[1].status)");
        Bad("my-e", Bolt with { Description = "", Parts = [Bolt.Parts[0], new SpellPart.SpendStatus { To = SpellPart.Target }] }, "no status \"\" (at $.parts[1].status)");
        Bad("my-e", Bolt with { Description = "", Parts = [Bolt.Parts[0], new SpellPart.PutStatus { To = SpellPart.Target, Status = "burning" }] }, "Burning lasts: for how many turns? (at $.parts[1].turns)");
        Bad("my-e", Bolt with { Description = "", Parts = [.. Bolt.Parts, new SpellPart.Lasting { To = SpellPart.Self, Turns = 2, Effect = new StatusFullAt { Status = "damp", Stacks = 2 } }] }, "no status \"damp\" (at $.parts[2].effect.status)");
        Bad("my-e", Bolt with { Description = "", Parts = [.. Bolt.Parts, new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 2, While = [new SpellPart.Trigger { To = SpellPart.Bearer, Then = [new SpellPart.EndStatuses { To = SpellPart.Bearer, Statuses = ["burning", "damp"] }] }] }] },
            "no status \"damp\" (at $.parts[2].while[0].then[0].statuses[1])");
        Bad("my-e", Bolt with { Description = "", Parts = [Bolt.Parts[0], new SpellPart.PutStatus { To = SpellPart.Target, Status = "burning", Turns = 2 }] }, "Burning takes HP each turn: say how much (sharePercent, percent or maxHpPercent) (at $.parts[1])");
        Bad("my-e", Bolt with { Description = "", Parts = [Bolt.Parts[0], new SpellPart.SpendStatus { To = SpellPart.Target, Status = "chilled" }] }, "Chilled takes no HP each turn, so nothing is left of it to deal (at $.parts[1].status)");
        // Nor one that names a race there isn't.
        Bad("my-e", Bolt with { Description = "", Parts = [Bolt.Parts[0] with { When = new() { Races = ["undead", "robot"] } }] }, "no race \"robot\" (at $.parts[0].when.races[1])");
        Bad("my-e", Bolt with { Description = "", Parts = [.. Bolt.Parts, new SpellPart.Shape { Form = "badger", Turns = 3 }] }, "no race \"badger\" (at $.parts[2].form)");
        Bad("my-e", Bolt with { Description = "", Parts = [.. Bolt.Parts, new SpellPart.Shape { Turns = 3 }] }, "no race \"\" (at $.parts[2].form)");
        Bad("my-e", Bolt with { Description = "", Parts = [.. Bolt.Parts, new SpellPart.Lasting { To = SpellPart.Self, Turns = 2, Effect = new IncomingRaceDamagePercent { Amount = -35, RaceIds = ["undaed"] } }] }, "no race \"undaed\" (at $.parts[2].effect.raceIds[0])");
        // A status of the same mod is one like the game's.
        Write("data/battle/statuses/sleepy.json", new BattleStatus { Name = "Sleepy", MostStacks = 1, Effects = [new StatPercent { Target = "speed", Amount = -10 }] });
        Write("data/spells/my-e.json", Bolt with { Order = 30, Description = "", Parts = [Bolt.Parts[0], new SpellPart.PutStatus { To = SpellPart.Target, Status = "sleepy", Chance = 10, Turns = 2 }] });
        Assert.Equal(["my-c", "my-a", "my-b", "my-e"], Own());
    }
}
