using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Records;
using static Statventure.Game.Tests.ElementScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The weather in battle by hand (GM5 step A7; Docs/Game/Combat.md, GM5-P9, GM5-P10, GM5-13): each kind's numbers as they come out of
/// the rules, for a hero and for an enemy alike, how long one that is set lasts, and what choosers make of it. Spells are made up until GM7.
/// </summary>
public class BattleWeatherTests
{
    const string Sword = ClassScenes.Sword, Bow = ClassScenes.Bow, PeaceAndBalance = "weapon-masterwork-peace-and-balance-40-elmyt-abrei-x-s1",
        Hexbane = "armor-masterwork-hexbane-coat-40-bbmyt-hmslk-hmsth-s1", GoldenApex = "weapon-masterwork-golden-apex-40-imdia3-hfsta-elwht",
        HellishRebuke = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred", StarfallOrb = "artifact-starfall-orb-artifact",
        Balancer = "armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1";

    static readonly Cause ControlWeather = new(CauseKind.Item, "spell", "Control Weather");

    static BattleWeather Of(string kind) => TestWeatherInBattle.Of(kind);
    static BattleWeather Made(WeatherInBattle does) => new("made-up", "Made Up", does);

    static Table In(BattleWeather? weather, params Fighter[] fighters) => new(Rules, weather, fighters);

    static IReadOnlyList<BattleEvent> Change(Table table, Fighter by, BattleWeather weather, double turns) =>
        table.Do(battle => battle.Happened(() => battle.SetWeather(by, weather, turns, ControlWeather)));

    static double Struck(Table table, Hit hit, Fighter target, params double[] draws) => Losses(table.Strike(hit, target, draws), target.Id).Sum(lost => lost.Amount);

    // ---------- The kinds ----------

    // A battle in some weather: one of 1000 Speed and Dexterity, two friends with a sword and a bow, and another against them.
    static (Table Table, Fighter One, Fighter Blade, Fighter Archer, Fighter Other) Field(BattleWeather? weather, bool hero)
    {
        var (own, theirs) = hero ? (BattleSide.Party, BattleSide.Enemies) : (BattleSide.Enemies, BattleSide.Party);
        var one = One("one", own, 1000);
        one.Sheet = one.Sheet with { Attributes = AttributeSet.From(key => key is AttributeKeys.Speed or AttributeKeys.Dexterity ? 1000 : 50) };
        var (blade, archer) = (One("blade", own, 63, worn: new() { PrimaryHand = Sword }), One("archer", own, 62, worn: new() { PrimaryHand = Bow, OffHand = Bow }));
        // Hard to hit, so a little less Accuracy shows.
        var other = One("other", theirs, 61);
        other.Sheet = other.Sheet with { Bonuses = other.Sheet.Bonuses.With(DefenseKeys.Evasion, 200) };
        return (In(weather, one, blade, archer, other), one, blade, archer, other);
    }

    // What comes of everything a weather may change: spells of 1000, Accuracy in percent of the weapon's own, attributes, a healing, a spell's cost and how many miss.
    static Dictionary<string, double> Measured(BattleWeather? weather, bool hero)
    {
        var (table, one, blade, archer, other) = Field(weather, hero);
        var battle = table.Battle;
        var got = ForgeNames.Elements.ToDictionary(element => element, element => Struck(table, HitOf(one, element), other));
        // The share of its Accuracy each strikes with, told from how often it hits; a shot against half the Evasion.
        foreach (var (what, who, evasion) in new[] { ("melee", blade, battle.ValuesOf(other).Evasion), ("ranged", archer, battle.ValuesOf(other).Evasion / 2) })
        {
            var (accuracy, hits) = (battle.NumbersOf(who, battle.LoadoutOf(who).Primary).Accuracy, battle.OutlookOf(who, other)[0].HitPercent);
            got[what] = Enumerable.Range(14, 10).Select(fifths => 5 * fifths).Single(percent => CombatRules.HitChance(accuracy * percent / 100, evasion) == hits);
        }
        foreach (var key in AttributeKeys.All)
            got[key] = battle.AttributesOf(one)[key];
        Hurt(archer, 1);
        got["healing"] = Healed(table.Help(one, archer, "none", hero ? 1000 : 5000, new()), "archer");
        got["cost less"] = battle.Total<BattleEffect.SpellCostPercent>(one, less => less.Amount);
        got["miss"] = battle.Total<BattleEffect.SpellsMissPercent>(other, miss => miss.Amount);
        // And nobody bears anything.
        Assert.All(battle.Fighters, fighter => Assert.Empty(fighter.Effects));
        return got;
    }

    /// <summary>GM5-13's list, each number as the rules give it.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void EachKindDoesWhatTheListSays(bool hero)
    {
        var usual = Measured(null, hero);
        Assert.All(ForgeNames.Elements.Append("healing"), what => Assert.Equal(1000, usual[what]));
        Assert.Equal((100, 100, 1000, 1000), (usual["melee"], usual["ranged"], usual["speed"], usual["dexterity"]));
        string Said(string kind)
        {
            var changed = Measured(Of(kind), hero).Where(now => now.Value != usual[now.Key]).Select(now => $"{now.Key} {now.Value - usual[now.Key]:+0;-0}").ToList();
            return changed.Count == 0 ? kind : $"{kind}: {string.Join(", ", changed)}";
        }
        Assert.Equal(
            ["clear",
             "overcast",
             "light-rain: fire -50, water +50",
             "heavy-rain: fire -100, water +100",
             "torrential-rain: fire -200, water +200",
             "thunderstorm: water +100, lightning +200, ranged -15",
             "fog: dark +100, ranged -20",
             "gale: wind +150, ranged -20",
             "snowfall: fire -50, ice +100",
             "blizzard: fire -150, ice +250, dexterity -50, speed -50",
             "drought: fire +150, water -150, earth +100, ice -150",
             "sandstorm: earth +150, wind +100, melee -15, ranged -15",
             "hail: earth +100, ice +100, ranged -10",
             "frost: water -100, ice +100",
             "ashfall: fire +100, water -50, earth +50, nature -100",
             "heavy-ash: fire +200, water -150, earth +150, nature -200",
             "abyssal-gloom: holy -100, dark +100, death +100, blood +100",
             "spore-bloom: nature +150, healing +150",
             "marsh-miasma: nature +100, death +150, healing -150",
             "mana-storm: basic +300, fire +300, water +300, earth +300, wind +300, lightning +300, ice +300, holy +300, dark +300, nature +300, death +300, blood +300, cost less +20, miss +5",
             "aurora: ice +100, holy +150, cost less +10",
             "blood-moon: holy -150, dark +150, blood +200",
             "starfall: basic +100, fire +100, water +100, earth +100, wind +100, lightning +100, ice +100, holy +100, dark +100, nature +100, death +100, blood +100"],
            TestWeatherInBattle.Kinds.Keys.Select(Said));
        // They are the world's kinds, in their order and by their names.
        Assert.Equal(WorldDataTests.Committed.Weather.OrderBy(kind => kind.Value.Order).Select(kind => (kind.Key, kind.Value.Name)), TestWeatherInBattle.Kinds.Keys.Select(kind => (kind, Of(kind).Name)));
    }

    // ---------- What a spell's damage is ----------

    /// <summary>GM5-P10: the weather's percentage is of the whole blow, whatever else makes it larger or smaller.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void AWeathersFactorStandsAlone(bool hero)
    {
        double With(BattleWeather? weather, string element = "water", Func<Hit, Hit>? hit = null)
        {
            var (caster, target) = (One("caster", hero ? BattleSide.Party : BattleSide.Enemies, 63), One("target", hero ? BattleSide.Enemies : BattleSide.Party, 61, Resisting("water", 20)));
            var table = In(weather, caster, target);
            Bear(caster, For(99, new BattleEffect.DamagePercent(30)), For(99, new BattleEffect.SpellDamagePercent(20), "more"));
            Bear(target, For(99, new BattleEffect.DamageTakenPercent(50)));
            return Struck(table, (hit ?? (one => one))(HitOf(caster, element)), target);
        }
        // 1000, a fifth resisted, then +30, +20 and +50 % together; and of that the tenth, not +10 % beside them.
        Assert.Equal((1600, 1760, 1600), (With(null), With(Of("heavy-rain")), With(Of("clear"))));
        Assert.Equal(1800, With(Of("heavy-rain"), "fire"));
        // Its own of every spell and that of the element are one percentage.
        Assert.Equal(1600 * 1.3, With(Made(new() { EverySpellDamage = 20, SpellDamage = new Dictionary<string, double> { ["water"] = 10 } })), 9);
        // Nothing is left of a spell a weather forbids; the least a mod can write takes all, and less than nothing is nothing.
        Assert.Equal((0, 0), (With(Made(new() { EverySpellDamage = -100 })), With(Made(new() { EverySpellDamage = -300 }))));
        // A spell of two elements has what is better for it.
        Hit Both(Hit one) => one with { Elements = ["fire", "water"] };
        Assert.Equal((2000, 2200, 2000), (With(null, hit: Both), With(Of("heavy-rain"), hit: Both), With(Of("frost"), hit: Both)));
        // One of none has every spell's alone.
        Assert.Equal((0, 10), (Of("heavy-rain").Does.SpellDamageOf([]), Of("starfall").Does.SpellDamageOf([])));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void OnlySpellsFeelTheirElement(bool hero)
    {
        double[] In(string? kind)
        {
            var (caster, target) = (One("caster", hero ? BattleSide.Party : BattleSide.Enemies, 63), One("target", hero ? BattleSide.Enemies : BattleSide.Party, 61));
            var table = BattleWeatherTests.In(kind is null ? null : Of(kind), caster, target);
            // A blow with a weapon of the element, an answer to damage, what a weapon does beside its blow, and a share that has landed.
            return [.. new[] { HitKind.Melee, HitKind.Ranged, HitKind.Reaction, HitKind.Extra, HitKind.Spell }.Select(kind => Struck(table, HitOf(caster, "fire") with { Kind = kind }, target)),
                Struck(table, HitOf(caster, "fire") with { Settled = true }, target)];
        }
        var usual = In(null);
        Assert.Equal([.. usual[..4], 800, 1000], In("torrential-rain"));
        Assert.Equal([.. usual[..4], 1300, 1000], In("mana-storm"));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void WhatHasTheWeatherInItGetsItOnce(bool hero)
    {
        var (own, theirs) = hero ? (BattleSide.Party, BattleSide.Enemies) : (BattleSide.Enemies, BattleSide.Party);
        // Electrocute's arc: half of what the hit did.
        var (caster, target, third) = (One("caster", own, 63), One("target", theirs, 62), One("third", theirs, 61));
        var table = In(Of("thunderstorm"), caster, target, third);
        table.Lay(caster, target, "soaked");
        table.Lay(caster, third, "soaked");
        var happened = table.Strike(HitOf(caster, "lightning"), target);
        Assert.Equal((1200, 600), (Losses(happened, "target")[0].Amount, Losses(happened, "third")[0].Amount));

        // What a Hexbane Coat sends back is a quarter of the spell as the weather made it.
        double[] Coated(BattleWeather? weather)
        {
            var (caster, target) = (One("caster", own, 63), One("target", theirs, 61, worn: new() { Armor = Hexbane }));
            var happened = In(weather, caster, target).Strike(HitOf(caster, "ice"), target);
            return [Losses(happened, "target")[0].Amount, Losses(happened, "caster")[0].Amount];
        }
        var (usual, blizzard) = (Coated(null), Coated(Of("blizzard")));
        Assert.Equal(Math.Floor(usual[0] * 1.25), blizzard[0], 1.0);
        Assert.Equal(Math.Floor(blizzard[0] * 0.25), blizzard[1]);
        Assert.Equal(Math.Floor(usual[0] * 0.25), usual[1]);

        // Light split by the Golden Apex: each quarter has its own element's.
        var apex = One("caster", own, 63, worn: new() { PrimaryHand = GoldenApex });
        target = One("target", theirs, 61);
        var split = Assert.Single(In(Of("drought"), apex, target).Strike(HitOf(apex, "basic"), target, 0, 0, 0).OfType<LightSplit>());
        Assert.Equal([("basic", 250.0), ("fire", 287), ("water", 212), ("holy", 250)], split.Parts.Select(part => (part.Element, part.Amount)));
    }

    /// <summary>What comes of a spell later has its size of the hit, or none of a spell's: the weather isn't in it again.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void WhatHurtsLaterDoesntFeelTheWeather(bool hero)
    {
        var (caster, target) = (One("caster", hero ? BattleSide.Party : BattleSide.Enemies, 63), One("target", hero ? BattleSide.Enemies : BattleSide.Party, 61));
        var table = In(Of("drought"), caster, target);
        // A fifth of the 1150 burns on, turn after turn, and no more than that.
        table.Strike(HitOf(caster, "fire"), [target], new(new StatusChance("burning", 100, 3) { SharePercent = 20 }), 0);
        Assert.Equal(230, Assert.Single(Losses(table.UntilNextTurnOf(target), "target")).Amount);
        // Neither what bleeds, nor its rest at once (Exsanguinate), nor a poison.
        double[] Lost(string kind)
        {
            var (caster, target) = (One("caster", hero ? BattleSide.Party : BattleSide.Enemies, 63), One("target", hero ? BattleSide.Enemies : BattleSide.Party, 61));
            var table = In(Of(kind), caster, target);
            table.Lay(caster, target, "bleeding");
            Bear(target, For(2, new BattleEffect.Poison(100), "poison"));
            return [.. Losses([.. table.UntilNextTurnOf(target), .. table.Strike(HitOf(caster, "death"), target)], "target").Select(lost => lost.Amount)];
        }
        var usual = Lost("clear");
        Assert.Equal(4, usual.Length);
        Assert.Equal([.. usual[..2], 1000, usual[3]], Lost("blood-moon"));
        Assert.Equal([.. usual[..2], 1150, usual[3]], Lost("marsh-miasma"));
        Assert.Equal(usual, Lost("spore-bloom"));
    }

    /// <summary>One product, floored once; and what gets through at all takes 1 HP in any weather (fault 13).</summary>
    [Fact]
    public void ABlowIsRoundedOnceAndNeverNothing()
    {
        var (caster, target) = (Hero(), Foe());
        var table = In(Of("torrential-rain"), caster, target);
        Assert.Equal((1, 1), (Struck(table, HitOf(caster, "fire", 1), target), Struck(table, HitOf(caster, "water", 1), target)));
        // 133 and half as much again are 199.5, a fifth more 239.4; 199 and a fifth would be 238.
        Bear(target, For(99, new BattleEffect.DamageTakenPercent(50)));
        Assert.Equal(239, Struck(table, HitOf(caster, "water", 133), target));
    }

    /// <summary>World Saver: nothing makes the spell smaller, a bad weather neither; a good one makes it larger.</summary>
    [Fact]
    public void AHitThatNothingLowersIsRaisedAllTheSame()
    {
        double In(string? kind, string element)
        {
            var (hero, foe) = (ClassScenes.Hero(ClassScenes.Skills(ClassScenes.Runs(0, 0, new NextDamageUnreducible()))), ClassScenes.Foe());
            var table = new ClassTable(ClassScenes.Rules, kind is null ? null : Of(kind), hero, foe);
            table.Begin();
            table.Use();
            return table.Do(battle => battle.Happened(() => battle.StrikeWith(HitOf(hero, element, 100), [foe], new()))).OfType<HpLost>().Sum(lost => lost.Amount);
        }
        Assert.Equal((100, 100, 120), (In(null, "fire"), In("torrential-rain", "fire"), In("torrential-rain", "water")));
    }

    /// <summary>What a worn thing does as a spell is one: Starfall Orb's star is Holy.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void AFallingStarIsASpell(bool hero)
    {
        double Star(string? kind)
        {
            var (wearer, target) = (One("wearer", hero ? BattleSide.Party : BattleSide.Enemies, 63, worn: new() { Artifact1 = StarfallOrb }), One("target", hero ? BattleSide.Enemies : BattleSide.Party, 61));
            var battle = new Battle(Rules, [wearer, target], () => 0, kind is null ? null : Of(kind));
            return Losses(battle.Start(), "target")[0].Amount;
        }
        var usual = Star(null);
        Assert.Equal((Math.Floor(usual * 1.15), Math.Floor(usual * 0.85)), (Star("aurora"), Star("blood-moon")));
    }

    /// <summary>What a class's skill does as a spell is one, and what Rootbark's autumn gives back.</summary>
    [Fact]
    public void ASkillsSpellAndAutumnAreSpells()
    {
        double Skill(string kind)
        {
            var (hero, foe) = (ClassScenes.Hero(ClassScenes.Skills(ClassScenes.Does(ClassScenes.Target(new SkillDamage { Power = new() { Base = 100 }, Elements = ["fire"] })))), ClassScenes.Foe());
            var table = new ClassTable(ClassScenes.Rules, Of(kind), hero, foe);
            table.Begin();
            return Losses(table.Use(foe), "foe").Sum(lost => lost.Amount);
        }
        Assert.Equal((100, 80, 110), (Skill("clear"), Skill("torrential-rain"), Skill("starfall")));
        double[] Autumn(string kind)
        {
            var (hero, foe) = (Hero(worn: new() { PrimaryHand = Sword }), Foe());
            var table = In(Of(kind), hero, foe);
            Bear(foe, For(99, new BattleEffect.MeleeRetaliation(100, "nature")));
            var happened = table.Do(battle => battle.Attack(foe), 0, 0.999);
            return [Losses(happened, "foe").Single().Amount, Losses(happened, "hero").Single().Amount];
        }
        var (usual, ash) = (Autumn("clear"), Autumn("heavy-ash"));
        Assert.Equal([usual[0], usual[0], usual[0], Math.Floor(usual[0] * 0.8)], [.. usual, .. ash]);
    }

    /// <summary>What is shown before a spell, and what a chooser expects of light that splits by chance, has the weather in it as the spell has.</summary>
    [Fact]
    public void WhatIsForetoldOfASpellHasTheWeatherInIt()
    {
        var (caster, target) = (Hero(worn: new() { PrimaryHand = GoldenApex }), Foe());
        var table = In(Of("heavy-rain"), caster, target);
        Assert.Equal((900, 1100), (table.Battle.OutlookOf(HitOf(caster, "fire"), target, new()).Damage, table.Battle.OutlookOf(HitOf(caster, "water"), target, new()).Damage));
        // Eleven elements beside Basic; one of them does twice as much: 250, and three times 250 and an eleventh of that.
        table = In(Made(new() { SpellDamage = new Dictionary<string, double> { ["fire"] = 100 } }), caster = Hero(worn: new() { PrimaryHand = GoldenApex }), target = Foe());
        var ways = table.Battle.WaysOf(trying => trying.Happened(() => trying.StrikeWith(HitOf(trying.Find("hero")!, "basic"), [trying.Find("foe")!], new()))).ToList();
        Assert.Equal(Math.Floor(1000 + 750 / 11.0), Math.Floor(ways.Sum(way => way.Chance * way.After.Find("foe")!.DamageSum)));
    }

    // ---------- What it changes besides ----------

    /// <summary>As every percentage of its sort does it adds to the others that last (GM5-9), and it is there for whoever is immune to harm too: nobody bears it.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void ItsPercentagesAddToWhatLastsAndNothingKeepsThemOff(bool hero)
    {
        var (side, others) = hero ? (BattleSide.Party, BattleSide.Enemies) : (BattleSide.Enemies, BattleSide.Party);
        var (bearer, foe) = (One("bearer", side, 100), One("foe", others, 61));
        var table = In(Of("blizzard"), bearer, foe);
        (double Speed, double Dexterity) Now() => (table.Battle.AttributesOf(bearer).Speed, table.Battle.AttributesOf(bearer).Dexterity);
        Assert.Equal((95, 47), Now());
        table.Lay(foe, bearer, "chilled");
        Assert.Equal((85, 47), Now());
        // Neither an immunity nor a cure of everything.
        Bear(bearer, For(99, new BattleEffect.DebuffImmune()), For(99, new BattleEffect.Steadfast(), "steady"));
        Assert.Equal((85, 47), Now());
        bearer.Effects = [];
        Assert.Equal((95, 47), Now());
        // A healing: +15 of the weather and -30 of Withered.
        var (healed, poisoner) = (One("healed", side, 63), One("poisoner", others, 61));
        table = In(Of("spore-bloom"), healed, poisoner);
        table.Lay(poisoner, healed, "withered");
        Hurt(healed, 1);
        Assert.Equal(hero ? 850 : 170, Healed(table.Help(healed, healed, "none", 1000, new()), "healed"));
    }

    /// <summary>A healing a Connected Balancer shares is stronger for each who gets a part of it, once.</summary>
    [Fact]
    public void ASharedHealingIsStrongerOnceForEach()
    {
        double[] Shared(string kind)
        {
            var (healed, friend, foe) = (Hero(worn: new() { Armor = Balancer }), Friend(), Foe());
            var table = In(Of(kind), healed, friend, foe);
            Hurt(healed, 1);
            Hurt(friend, 1);
            var happened = table.Help(friend, healed, "none", 1000, new());
            return [Healed(happened, "hero"), Healed(happened, "friend")];
        }
        Assert.Equal([500, 500], Shared("clear"));
        Assert.Equal([575, 575], Shared("spore-bloom"));
    }

    /// <summary>Who holds Peace and Balance loses no Speed to a blizzard either, but Dexterity.</summary>
    [Fact]
    public void ALockedSpeedIsKept()
    {
        var hero = Hero(worn: new() { PrimaryHand = PeaceAndBalance, OffHand = PeaceAndBalance });
        var (calm, table) = (In(null, hero.Copy(), Foe()).Battle, In(Of("blizzard"), hero, Foe()));
        var (before, now) = (calm.AttributesOf(calm.Fighters[0]), table.Battle.AttributesOf(hero));
        Assert.Equal((before.Speed, Math.Floor(before.Dexterity * 0.95)), (now.Speed, now.Dexterity));
        // A weather that makes everybody quicker counts for them too.
        table = In(Made(new() { Effects = [new StatPercent { Target = "speed", Amount = 10 }] }), Hero(worn: new() { PrimaryHand = PeaceAndBalance, OffHand = PeaceAndBalance }), Foe());
        Assert.Equal(Math.Ceiling(before.Speed * 1.1), table.Battle.AttributesOf(table.Battle.Fighters[0]).Speed);
    }

    /// <summary>What lasts on a fighter and what a weather changes are one sum, each number of them.</summary>
    [Fact]
    public void TwoSumsMakeOne()
    {
        static AttributeValues Each(double from) => AttributeValues.Of(key => from + AttributeKeys.All.ToList().IndexOf(key));
        static TimedTotals From(double from, Stance stance) => new()
        {
            StatPercent = Each(from), SpeedPercentRaised = from + 10, StatPermanentPercent = Each(from + 20), DefensePercent = new(from + 30, from + 31), DefenseFlat = new(from + 40, from + 41),
            DefensePermanentPercent = new(from + 50, from + 51), Accuracy = from + 60, ActionPoints = from + 70, HealingPercent = from + 80, Stance = stance,
        };
        static AttributeValues Sum(AttributeValues one, AttributeValues two) => AttributeValues.Of(key => one[key] + two[key]);
        var (own, weather) = (From(100, Stance.Guard), From(1000, Stance.None));
        Assert.Equal(own with
        {
            StatPercent = Sum(own.StatPercent, weather.StatPercent), SpeedPercentRaised = 1120, StatPermanentPercent = Sum(own.StatPermanentPercent, weather.StatPermanentPercent),
            DefensePercent = new(1160, 1162), DefenseFlat = new(1180, 1182), DefensePermanentPercent = new(1200, 1202), Accuracy = 1220, ActionPoints = 1240, HealingPercent = 1260,
        }, own.And(weather));
    }

    /// <summary>Whatever a mod's kind changes counts wherever the same thing on a fighter would: by hand, one of each.</summary>
    [Fact]
    public void EveryEffectAKindCanHoldCounts()
    {
        double Of(Effect[] effects, Func<Battle, Fighter, Fighter, double> ask)
        {
            var (hero, foe) = (Hero(worn: new() { PrimaryHand = Sword }), Foe(new() { BaseArmor = 1000, Boss = true }));
            return ask(In(Made(new() { Effects = effects }), hero, foe).Battle, hero, foe);
        }
        void Counts(Effect effect, double factor, Func<Battle, Fighter, Fighter, double> ask, double within = 1) => Assert.Equal(Of([], ask) * factor, Of([effect], ask), within);
        Counts(new AllStatsPercent { Amount = 10 }, 1.1, (battle, hero, _) => battle.AttributesOf(hero).Wisdom);
        Counts(new StatPermanentPercent { Target = "wisdom", Amount = 10 }, 1.1, (battle, hero, _) => battle.AttributesOf(hero).Wisdom);
        Counts(new DefensePercent { Target = "armor", Amount = -10 }, 0.9, (battle, _, foe) => battle.ValuesOf(foe).Armor);
        Counts(new DefensePercent { Target = "evasion", Amount = 20 }, 1.2, (battle, _, foe) => battle.ValuesOf(foe).Evasion);
        Counts(new DefensePermanentPercent { Target = "armor", Amount = 10 }, 1.1, (battle, _, foe) => battle.ValuesOf(foe).Armor, 2);
        Counts(new DefensePermanentPercent { Target = "evasion", Amount = 20 }, 1.2, (battle, _, foe) => battle.ValuesOf(foe).Evasion);
        double Blow(Battle battle, Fighter hero, Fighter foe) => battle.OutlookOf(hero, foe)[0].Damage;
        Counts(new OutgoingAttackDamagePercent { Amount = 50 }, 1.5, Blow, 2);
        Counts(new EliteDamagePercent { Amount = 50 }, 1.5, Blow, 2);
        Counts(new IncomingWeaponDamagePercent { Amount = 50 }, 1.5, Blow, 2);
        Assert.True(Of([new ArmorPiercePercent { Amount = 50 }], Blow) > Of([], Blow) * 1.1);
        Assert.True(Of([new CritChancePercent { Amount = 10 }], (battle, hero, foe) => battle.OutlookOf(hero, foe)[0].CriticalPercent) > Of([], (battle, hero, foe) => battle.OutlookOf(hero, foe)[0].CriticalPercent) + 5);
        Assert.True(Of([new CritDamagePercent { Amount = 50 }], (battle, hero, foe) => battle.OutlookOf(hero, foe)[0].CriticalDamage) > Of([], (battle, hero, foe) => battle.OutlookOf(hero, foe)[0].CriticalDamage) * 1.1);
        Assert.Equal(30, Of([new ElementResistancePercent { Elements = ["fire"], Amount = 30 }], (battle, _, foe) => battle.ResistanceOf(foe, "fire", spell: false)));
        Assert.Equal(-30, Of([new IncomingSpellDamagePercent { Element = "fire", Amount = 30 }], (battle, _, foe) => battle.ResistanceOf(foe, "fire", spell: true)));
        // What isn't a change of a number doesn't come, as nothing says whose it would be (the check refuses it).
        var table = In(Made(new() { Effects = [new PoisonDot { Amount = 50 }, new BarrierPercent { Amount = 50 }, new StunChance { Amount = 100 }] }), Hero(), Foe());
        table.UntilNextTurnOf(table.Battle.Fighters[0]);
        Assert.All(table.Battle.Fighters, fighter => Assert.Equal((fighter.MaxHp!.Value, 0.0, 0.0), ((double)fighter.Sheet.Hp, fighter.BarrierTotal, fighter.DamageSum)));
    }

    // ---------- Whose it is, and how long ----------

    /// <summary>GM5-P9, fault 14: who comes later has it as everybody else; and nobody's maxima are the weather's.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void WhoComesLaterHasItToo(bool hero)
    {
        Fighter Called(BattleWeather? weather, bool set = false)
        {
            var wolf = new Creature("wolf", "Wolf", One("wolf", BattleSide.Party, 100).Sheet, new());
            var caller = One("caller", hero ? BattleSide.Party : BattleSide.Enemies, 63);
            var kit = ClassScenes.Skills(ClassScenes.Does(ClassScenes.Self(new SummonCreature { Creature = "wolf" })));
            var rules = new BattleRules(Rules.Items, Rules.Sheets) { Elements = Rules.Elements, Creature = id => id == "wolf" ? wolf : null, Classes = sheet => ReferenceEquals(sheet, caller.Sheet) ? kit : ClassKit.None };
            var table = new Table(rules, set ? null : weather, caller, One("other", hero ? BattleSide.Enemies : BattleSide.Party, 61));
            if (set)
                Change(table, caller, weather!, 3);
            table.Do(battle => battle.UseSkill("test:skill", null));
            var called = table.Battle.Fighters[^1];
            Assert.Equal(("Wolf", 0), (called.Name, called.Effects.Count));
            called.Meter = table.Battle.AttributesOf(called).Speed;
            return called;
        }
        var usual = Called(null);
        Assert.Equal((100, 95, 95), (usual.Meter, Called(Of("blizzard")).Meter, Called(Of("blizzard"), set: true).Meter));
        var weak = Called(Made(new() { Effects = [new AllStatsPercent { Amount = -50 }] }));
        Assert.Equal((50, usual.MaxHp, usual.MaxMana), (weak.Meter, weak.MaxHp, weak.MaxMana));
        // Those who were there from the start neither.
        var (there, calm) = (One("there", BattleSide.Enemies, 63), One("there", BattleSide.Enemies, 63));
        _ = (In(Made(new() { Effects = [new AllStatsPercent { Amount = -50 }] }), there, Hero()), In(null, calm, Hero()));
        Assert.Equal((calm.MaxHp, calm.MaxMana, calm.Sheet.Hp), (there.MaxHp, there.MaxMana, there.Sheet.Hp));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void AWeatherSetLastsItsTurnsAndThePlacesOwnIsBack(bool hero)
    {
        var (setter, other) = (One("setter", hero ? BattleSide.Party : BattleSide.Enemies, 63), One("other", hero ? BattleSide.Enemies : BattleSide.Party, 61));
        var table = In(Of("light-rain"), setter, other);
        Assert.Equal((Of("light-rain"), 1), (table.Battle.Weather, setter.Turns));
        // Set in its own turn, that turn is the first of three (GM5-16).
        var set = Assert.IsType<WeatherSet>(Assert.Single(Change(table, setter, Of("blizzard"), 3)));
        Assert.Equal(("setter", Of("blizzard") with { By = "setter", Ends = 4 }, ControlWeather), (set.Fighter, set.Weather, set.Cause));
        // Over the place's own, not beside it.
        Assert.Equal((set.Weather, 1250, 1000), (table.Battle.Weather, Struck(table, HitOf(other, "ice"), setter), Struck(table, HitOf(other, "water"), setter)));
        // Not the other's turns count, but the setter's own.
        for (var turn = 2; turn <= 3; turn++)
            Assert.Empty(table.UntilNextTurnOf(setter).OfType<WeatherOver>());
        table.Do(battle => battle.EndTurn());
        Assert.Equal((other, "blizzard"), (table.Battle.Current, table.Battle.Weather!.Id));
        var over = Assert.Single(table.UntilNextTurnOf(setter).OfType<WeatherOver>());
        Assert.Equal((set.Weather, Of("light-rain")), (over.Weather, over.Now));
        Assert.Equal((Of("light-rain"), 1050, 1000), (table.Battle.Weather, Struck(table, HitOf(other, "water"), setter), Struck(table, HitOf(other, "ice"), setter)));
        Assert.Equal(63, table.Battle.AttributesOf(setter).Speed);
        // It is over once.
        Assert.Empty(table.UntilNextTurnOf(setter).OfType<WeatherOver>());

        // Out of its own turn the next is the first; less than one turn is one.
        table.UntilNextTurnOf(other);
        Assert.Equal(setter.Turns + 2, Assert.IsType<WeatherSet>(Assert.Single(Change(table, setter, Of("fog"), 0))).Weather.Ends);
        // Another's takes its place, whoever's turn it was to end.
        Change(table, other, Of("gale"), 5);
        Assert.Equal(("gale", "other"), (table.Battle.Weather!.Id, table.Battle.Weather.By));
        Assert.Empty(Enumerable.Range(0, 5).SelectMany(_ => table.UntilNextTurnOf(setter)).OfType<WeatherOver>());
        Assert.Equal("light-rain", Assert.Single(table.UntilNextTurnOf(other).OfType<WeatherOver>()).Now!.Id);
    }

    /// <summary>It ends when a potion's percent of as many turns would: what heals as the turn starts still has it. Part of a turn is none.</summary>
    [Theory, InlineData(1), InlineData(2.9)]
    public void ItEndsWithWhatLastsAsLong(double turns)
    {
        List<double> Heals(bool weather)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = In(null, hero, foe);
            Bear(hero, For(99, new BattleEffect.Regeneration(1, 0), "regeneration"));
            if (weather)
                Change(table, hero, Of("spore-bloom"), turns);
            else
                Bear(hero, table.Battle.Lasting(hero, "potion", "Potion", new BattleEffect.HealingPercent(15), turns, hero));
            Hurt(hero, 1);
            return [.. Enumerable.Range(0, 4).Select(_ => Healed(table.UntilNextTurnOf(hero), "hero"))];
        }
        var heals = Heals(weather: true);
        Assert.Equal(Heals(weather: false), heals);
        Assert.Equal((int)turns, heals.Count(healed => healed > heals[^1]));
    }

    /// <summary>The largest number a mod may write lasts as long as anything does (<see cref="BattleTurnsTests"/>), whoever counts it, and never turns round.</summary>
    [Fact]
    public void OneOfTheMostTurnsLasts()
    {
        foreach (var turns in new[] { 1001, int.MaxValue, 1e300 })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = In(Of("fog"), hero, friend, foe);
            Change(table, hero, Of("gale"), turns);
            Assert.Equal((1001, 1000), (table.Battle.Weather!.Ends, table.Battle.WeatherTurnsLeft));
            Assert.Empty(table.UntilNextTurnOf(hero).OfType<WeatherOver>());
            // Out of its own turn the next is the first of them.
            Change(table, foe, Of("gale"), turns);
            Assert.Equal((foe.Turns + 1000, 999), (table.Battle.Weather!.Ends, table.Battle.WeatherTurnsLeft));
            // One who counts on, not yet in a turn of its own, has no more than that either.
            Change(table, hero, Of("gale"), turns);
            Hurt(hero, 1);
            var had = friend.Turns;
            table.Strike(HitOf(foe, "fire"), hero);
            Assert.Equal(("friend", had + 1000), (table.Battle.Weather!.By, table.Battle.Weather.Ends));
        }
    }

    /// <summary>One out of a save whose last turn is already past (<see cref="BattleState.Corrected"/> lets that be) is over at its setter's next, not never.</summary>
    [Fact]
    public void OneThatIsAlreadyPastEndsAtTheNextTurn()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = In(Of("fog"), hero, foe);
        table.Battle.TakeWeather(Of("fog"), Of("gale") with { By = "hero", Ends = hero.Turns - 1 });
        Assert.Equal("gale", table.Battle.Weather!.Id);
        Assert.Equal("fog", Assert.Single(table.UntilNextTurnOf(hero).OfType<WeatherOver>()).Now!.Id);
        Assert.Equal("fog", table.Battle.Weather!.Id);
        // Or as its setter falls before that: nobody has turns of it left to count, and it doesn't wait for the friend's, which is the last to come.
        table = In(Of("fog"), hero = Hero(), foe = Foe(), One("friend", BattleSide.Party, 60));
        table.Battle.TakeWeather(Of("fog"), Of("gale") with { By = "hero", Ends = hero.Turns - 1 });
        Assert.Equal(0, table.Battle.WeatherTurnsLeft);
        Hurt(hero, 1);
        Assert.Equal("fog", Assert.Single(table.Strike(HitOf(foe, "fire"), hero).OfType<WeatherOver>()).Now!.Id);
        Assert.Equal(foe, table.Battle.Current);
    }

    [Fact]
    public void WhereThereIsNoneOneCanBeSetAllTheSame()
    {
        // In a cave: none before and none after.
        var (hero, foe) = (Hero(), Foe());
        var table = In(null, hero, foe);
        Assert.Null(table.Battle.Weather);
        Change(table, hero, Of("fog"), 1);
        Assert.Equal((1100, "fog"), (Struck(table, HitOf(foe, "dark"), hero), table.Battle.Weather!.Id));
        Assert.Null(Assert.Single(table.UntilNextTurnOf(hero).OfType<WeatherOver>()).Now);
        Assert.Null(table.Battle.Weather);
        Assert.Equal(1000, Struck(table, HitOf(foe, "dark"), hero));
    }

    /// <summary>
    /// GM5-153: as who set it falls or goes home it lasts for the turns it has left, as many whole ones of the first of their side who
    /// stands. The number a player reads is the same before and after.
    /// </summary>
    [Theory, InlineData(false, false), InlineData(false, true), InlineData(true, false), InlineData(true, true)]
    public void ItLastsForTheTurnsItHasLeft(bool hero, bool falls)
    {
        var (own, theirs) = hero ? (BattleSide.Party, BattleSide.Enemies) : (BattleSide.Enemies, BattleSide.Party);
        // Turn by turn in this order: a foe of the setter's begins, so the first in the battle isn't one of its side.
        var (foe, first, setter, last) = (One("foe", theirs, 64), One("first", own, 63), One("setter", own, 62, falls ? null : new() { StaysTurns = 1 }), One("last", own, 61));
        var table = In(Of("frost"), foe, first, setter, last);
        table.UntilNextTurnOf(setter);
        Assert.Equal(1, setter.Turns);
        Assert.Null(table.Battle.WeatherTurnsLeft);
        Change(table, setter, Of("gale"), 4);
        Assert.Equal((4, 5), (table.Battle.WeatherTurnsLeft, table.Battle.Weather!.Ends));
        table.UntilNextTurnOf(last);
        Assert.Equal((last, 3), (table.Battle.Current, table.Battle.WeatherTurnsLeft));
        List<BattleEvent> happened;
        if (falls)
        {
            Hurt(setter, 1);
            happened = [.. table.Strike(HitOf(foe, "fire"), setter, hero ? [] : [NoArtifact])];
            Assert.Contains(new Fell("setter", "foe"), happened);
            Assert.Equal(3, table.Battle.WeatherTurnsLeft);
        }
        else
        {
            happened = table.UntilNextTurnOf(setter, hero ? [] : [NoArtifact]);
            Assert.Contains(new WentHome("setter"), happened);
            // One of the three was the one it went in.
            Assert.Equal(2, table.Battle.WeatherTurnsLeft);
        }
        Assert.DoesNotContain(happened, one => one is WeatherOver);
        Assert.Equal((false, Of("gale") with { By = "first", Ends = 5 }), (setter.Alive, table.Battle.Weather));
        // The spells feel it as before, and only the first one's turns count it down, not the last one's.
        Assert.Equal(1150, Struck(table, HitOf(foe, "wind"), last));
        while (first.Turns < 4)
            Assert.DoesNotContain(table.UntilNextTurnOf(first), one => one is WeatherOver);
        Assert.Equal((first, 1), (table.Battle.Current, table.Battle.WeatherTurnsLeft));
        table.Do(battle => battle.EndTurn());
        Assert.Equal((0, "gale"), (table.Battle.WeatherTurnsLeft, table.Battle.Weather!.Id));
        var over = Assert.Single(table.UntilNextTurnOf(first).OfType<WeatherOver>());
        Assert.Equal((Of("gale") with { By = "first", Ends = 5 }, Of("frost"), Of("frost"), (int?)null), (over.Weather, over.Now, table.Battle.Weather, table.Battle.WeatherTurnsLeft));
    }

    /// <summary>One after another counts on: whoever can act before a thing that can't, nobody of the other side. Another's weather is none of the fallen one's.</summary>
    [Fact]
    public void WhoCountsOnMayFallToo()
    {
        var (hero, setter, thing, second) = (Hero(), One("setter", BattleSide.Enemies, 62), One("thing", BattleSide.Enemies, 61, new() { Inert = true }), One("second", BattleSide.Enemies, 60));
        var table = In(Of("frost"), hero, setter, thing, second);
        void Fall(Fighter fighter)
        {
            Hurt(fighter, 1);
            table.Strike(HitOf(hero, "fire"), fighter, fighter.Traits.Inert ? [] : [NoArtifact]);
            Assert.False(fighter.Alive);
        }
        Change(table, setter, Of("gale"), 9);
        Assert.Equal((10, 9), (table.Battle.Weather!.Ends, table.Battle.WeatherTurnsLeft));
        Fall(setter);
        Assert.Equal(("gale", "second", 9), (table.Battle.Weather.Id, table.Battle.Weather.By, table.Battle.WeatherTurnsLeft));
        Fall(second);
        Assert.Equal(("gale", "thing", 9), (table.Battle.Weather.Id, table.Battle.Weather.By, table.Battle.WeatherTurnsLeft));
        // The last of them: nobody is left to count, and the battle is over.
        Fall(thing);
        Assert.Equal((BattleOutcome.Victory, "gale", "thing"), (table.Battle.Outcome, table.Battle.Weather.Id, table.Battle.Weather.By));

        var (friend, foe) = (Friend(), Foe());
        table = In(null, hero = Hero(), friend, foe, One("other", BattleSide.Enemies, 60));
        Change(table, hero, Of("fog"), 9);
        var fog = table.Battle.Weather;
        Fall(foe);
        Assert.Equal((fog, "hero"), (table.Battle.Weather, table.Battle.Weather!.By));
        Hurt(friend, 1);
        table.Strike(HitOf(table.Battle.Fighters[^1], "fire"), friend);
        Assert.Equal((fog, "hero", false), (table.Battle.Weather, table.Battle.Weather!.By, friend.Alive));
    }

    /// <summary>Who falls in their own turn had that one still, and who falls as the turn begins that would have ended it had none.</summary>
    [Fact]
    public void ItsTurnsAreCountedAsTheyAreAtTheFall()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = In(null, hero, friend, foe);
        Change(table, hero, Of("gale"), 2);
        Assert.Equal((hero, 2), (table.Battle.Current, table.Battle.WeatherTurnsLeft));
        Hurt(hero, 1);
        table.Strike(HitOf(foe, "fire"), hero);
        // The friend's first has begun with that: it is the first of the two.
        Assert.Equal((1, "friend", 3, 2), (friend.Turns, table.Battle.Weather!.By, table.Battle.Weather.Ends, table.Battle.WeatherTurnsLeft));

        // In the turn of who counts on, that turn is the first of what is left: here the only one.
        table = In(null, hero = Hero(), friend = Friend(), foe = Foe());
        Change(table, hero, Of("gale"), 2);
        table.UntilNextTurnOf(friend);
        Assert.Equal((friend, 1), (table.Battle.Current, table.Battle.WeatherTurnsLeft));
        Hurt(hero, 1);
        table.Strike(HitOf(foe, "fire"), hero);
        Assert.Equal((friend, 1, "friend", 2, 1), (table.Battle.Current, friend.Turns, table.Battle.Weather!.By, table.Battle.Weather.Ends, table.Battle.WeatherTurnsLeft));

        // The friend's turn is the last to come: what is over ends at once and doesn't wait for it.
        foreach (var turns in new[] { 1, 2 })
        {
            table = In(null, hero = Hero(), foe = Foe(), friend = One("friend", BattleSide.Party, 60));
            Change(table, hero, Of("gale"), turns);
            table.UntilNextTurnOf(foe);
            table.Lay(foe, hero, "burning");
            Hurt(hero, 1);
            var happened = table.UntilNextTurnOf(foe);
            Assert.False(hero.Alive);
            Assert.Equal(turns == 1 ? [typeof(Fell), typeof(WeatherOver)] : new[] { typeof(Fell) }, happened.Where(one => one is Fell or WeatherOver).Select(one => one.GetType()));
            Assert.Equal(turns == 1 ? null : "friend", table.Battle.Weather?.By);
        }
    }

    [Fact]
    public void ACopyHasTheWeatherAndChangesOnlyItsOwn()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = In(Of("light-rain"), hero, foe);
        Change(table, hero, Of("blizzard"), 1);
        var copy = table.Battle.Copy();
        Assert.Equal((table.Battle.Weather, 59), (copy.Weather, copy.AttributesOf(copy.Fighters[0]).Speed));
        copy.EndTurn();
        copy.EndTurn();
        Assert.Equal(("light-rain", 63), (copy.Weather!.Id, copy.AttributesOf(copy.Fighters[0]).Speed));
        Assert.Equal(("blizzard", 59), (table.Battle.Weather!.Id, table.Battle.AttributesOf(hero).Speed));
    }

    // ---------- What is told before ----------

    /// <summary>GM5-17: the order ahead is the real one, with the end of a weather in it.</summary>
    [Fact]
    public void TheForecastKnowsWhenItEnds()
    {
        // The other's Speed can't be lowered, so a weather that slows everybody holds the hero back alone.
        static Battle Begun(BattleWeather weather, out Fighter quick)
        {
            quick = One("quick", BattleSide.Party, 100);
            var steady = One("steady", BattleSide.Enemies, 60, worn: new() { PrimaryHand = PeaceAndBalance, OffHand = PeaceAndBalance });
            var table = In(null, quick, steady);
            Change(table, quick, weather, 4);
            return table.Battle;
        }
        var slow = Made(new() { Effects = [new StatPercent { Target = "speed", Amount = -80 }] });
        foreach (var weather in new[] { slow, Of("clear"), Of("blizzard") })
        {
            var battle = Begun(weather, out var quick);
            var ahead = battle.Forecast(30);
            Assert.Equal(weather, battle.Weather! with { By = null, Ends = null });
            var came = new List<string>();
            while (came.Count < 30)
            {
                battle.EndTurn();
                came.Add(battle.Current!.Id);
            }
            Assert.Equal(came, ahead);
            Assert.True(quick.Turns > 4);
        }
        // While it is slow the other has turn after turn, and afterwards again as many as ever.
        var order = string.Concat(Begun(slow, out _).Forecast(30).Select(id => id[0]));
        Assert.Contains("sss", order[..10]);
        Assert.DoesNotContain("ss", order[^10..]);
    }

    /// <summary>Whoever chooses tries the real rules, so what a blow or a shot is worth is what it is in this weather.</summary>
    [Fact]
    public void WhoeverChoosesCountsWithIt()
    {
        double Worth(BattleWeather? weather, string held)
        {
            var foe = ClassScenes.Foe(worn: new() { PrimaryHand = held, OffHand = held == Bow ? Bow : null });
            var table = new ClassTable(ClassScenes.Rules, weather, ClassScenes.Hero(), foe);
            table.Begin();
            var battle = table.Battle.InTurnOf(foe, 5);
            var blow = battle.OutlookOf(battle.Current!, battle.Find("hero")!)[0];
            var attack = Mind.Attacks(new(battle, battle.Current!)).Single();
            // What it does on average, as the real blow would.
            Assert.Equal(blow.HitPercent / 100 * (blow.Damage + blow.CriticalPercent / 100 * (blow.CriticalDamage - blow.Damage)),
                battle.WaysOf(trying => trying.Attack(trying.Find("hero")!)).Sum(way => way.Chance * way.After.Find("hero")!.DamageSum), 6);
            return attack.Score;
        }
        Assert.True(Worth(Of("gale"), Bow) < Worth(null, Bow) * 0.97);
        Assert.Equal(Worth(null, Sword), Worth(Of("gale"), Sword));
        Assert.True(Worth(Of("sandstorm"), Sword) < Worth(null, Sword) * 0.97);
        Assert.Equal(Worth(null, Bow), Worth(Of("light-rain"), Bow));
    }
}
