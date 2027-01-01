using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Packs;

namespace Statventure.Game.Tests;

/// <summary>
/// Items, traps, stances, Meditate and Run by hand (GM5 step A5): what the port does on purpose unlike the old game
/// (Docs/Game/Combat.md, the faults 8, 9, 10, 11, 12, 18, 20, 24 and 27, and GM5-16's whole turns), each with the old answer
/// beside it, what is kept on purpose (GM5-10), and what <see cref="OldItemsTests"/>' scenes never show.
/// </summary>
public class BattleItemsTests
{
    const string Sword = "weapon-forged-longsword-30-abdam-hfoak-hfque-s0";
    const string Dagger = "weapon-forged-dagger-30-abdam-hfoak-hfque-s0";
    const string Longbow = "weapon-forged-longbow-30-rtrei-bboak-elelv-s0";
    const string Moneyshot = "weapon-masterwork-moneyshot-40-olmyt-abrei-hmsth-s1";
    const string HellishRebuke = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred";
    const string Balancer = "armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1";
    static string Artifact(string name) => $"artifact-{name}-artifact";
    static string Id(string name) => $"consumable-{name.ToLowerInvariant().Replace("'", "").Replace(' ', '-')}";
    static Cause CauseOf(string name) => new(CauseKind.Item, Id(name), name);

    static Fighter One(string id, BattleSide side, int speed, string? race = null, ActorEquipment? worn = null, FighterTraits? traits = null, int strength = 50, params string[] pack)
    {
        worn ??= new();
        var sheet = new ActorSheet
        {
            Race = race, Level = 40, Hp = int.MaxValue, Mana = int.MaxValue,
            Attributes = AttributeSet.From(key => key switch { AttributeKeys.Speed => speed, AttributeKeys.Strength => strength, AttributeKeys.Vitality => 600, _ => 50 }),
            Gear = new() { Equipment = worn, Items = [.. pack.Select(name => name.Contains('-') ? name : Id(name)), .. EquipmentSlots.All.Select(slot => worn[slot]).OfType<string>().Distinct()] },
        };
        return new(id, id, side, ActorRules.Settle(sheet, OldScenes.Rules.Sheets)) { Traits = traits ?? new() };
    }

    // The hero is the quickest, then the friend, then the foes: each has one turn after the other, as their Speeds are near.
    static Fighter Hero(string[]? pack = null, ActorEquipment? worn = null, string? race = null, int strength = 50, string id = "hero") => One(id, BattleSide.Party, 63, race, worn, null, strength, pack ?? []);
    static Fighter Friend(string[]? pack = null, ActorEquipment? worn = null, string? race = null, string id = "friend") => One(id, BattleSide.Party, 62, race, worn, null, 50, pack ?? []);
    static Fighter Foe(ActorEquipment? worn = null, string? race = null, string id = "foe", FighterTraits? traits = null, int strength = 50, int speed = 61, string[]? pack = null) =>
        // It keeps what it has, so its fall takes one draw alone: whether it leaves an artifact (a boss's none).
        One(id, BattleSide.Enemies, speed, race, worn, (traits ?? new()) with { Bounty = new() { Keeps = [.. (pack ?? []).Select(Id), .. EquipmentSlots.All.Select(slot => worn?[slot]).OfType<string>()] } }, strength, pack ?? []);

    // The draw of a foe's fall that leaves nothing.
    const double NoArtifact = 0.99;

    /// <summary>A battle whose draws are given with what is done: one that takes more or fewer of them fails.</summary>
    sealed class Table
    {
        readonly Queue<double> _draws = new();

        public Table(params Fighter[] fighters) : this(OldScenes.Rules, fighters) { }

        public Table(BattleRules rules, params Fighter[] fighters)
        {
            Battle = new(rules, fighters, () => _draws.Dequeue());
            Battle.Start();
        }

        public Battle Battle { get; }

        public IReadOnlyList<BattleEvent> Do(Func<Battle, IReadOnlyList<BattleEvent>> action, params double[] draws)
        {
            foreach (var draw in draws)
                _draws.Enqueue(draw);
            var happened = action(Battle);
            Assert.Empty(_draws);
            return happened;
        }

        // An item takes a draw for whether it is kept, which nobody's is yet, and then its own.
        public IReadOnlyList<BattleEvent> Use(string name, Fighter? target = null, params double[] draws) => Do(battle => battle.Use(Id(name), target), [0, .. draws]);

        // A blow that hits and isn't critical, with one weapon.
        public IReadOnlyList<BattleEvent> Strike(Fighter target) => Do(battle => battle.Attack(target), 0, 0.999);

        // Ends turns until it is the fighter's again; gives what happened.
        public List<BattleEvent> UntilTurnOf(Fighter fighter, params double[] draws)
        {
            var happened = new List<BattleEvent>();
            foreach (var draw in draws)
                _draws.Enqueue(draw);
            for (var turn = 0; turn < 100; turn++)
            {
                happened.AddRange(Battle.EndTurn());
                if (Battle.Current == fighter)
                {
                    Assert.Empty(_draws);
                    return happened;
                }
            }
            throw new InvalidOperationException($"{fighter.Id} never has a turn");
        }
    }

    static void Hurt(Fighter fighter, double hp) => fighter.Sheet = fighter.Sheet with { Hp = (int)hp };
    static void Bear(Fighter fighter, params TimedEffect[] effects) => fighter.Effects = [.. fighter.Effects, .. effects];
    static TimedEffect For(int ends, BattleEffect effect, string key = "test", string name = "Test") => new(key, name, effect) { Ends = ends };
    static List<HpLost> Losses(IEnumerable<BattleEvent> happened, string id) => [.. happened.OfType<HpLost>().Where(lost => lost.Fighter == id)];
    static double Healed(IEnumerable<BattleEvent> happened, string id) => happened.OfType<HpRestored>().Where(restored => restored.Fighter == id).Sum(restored => restored.Amount);
    static T Has<T>(Fighter fighter) where T : BattleEffect => Assert.IsType<T>(Assert.Single(fighter.Effects, timed => timed.Effect is T).Effect);
    static double Share(double of, double percent) => Math.Floor(of * percent / 100);

    [Fact]
    public void ARefusedItemDrawsAndChangesNothing()
    {
        var hero = Hero(["Toxic Vial", "Plague Bomb", "Potion of Health", "Sentry Trap", "Tripwire", "Camping Supplies", "ingredient-bear-fat"], new() { PrimaryHand = Sword });
        var (friend, foe, second) = (Friend(["Mending Draught"]), Foe(), Foe(id: "second"));
        var before = new Battle(OldScenes.Rules, [Hero(["Potion of Health"]), Foe()]);
        Assert.Equal(Refusal.NotItsTurn, before.WhyNotUse(Id("Potion of Health"), before.Fighters[0]));

        var table = new Table(hero, friend, foe, second);
        void Refused(Refusal why, string item, Fighter? target)
        {
            var (points, pack) = (table.Battle.ActionPoints, hero.Sheet);
            Assert.Equal(why, table.Battle.WhyNotUse(item, target));
            // Not one draw is there to take.
            Assert.Contains(why.ToString(), Assert.Throws<InvalidOperationException>(() => table.Battle.Use(item, target)).Message);
            Assert.Equal((points, pack), (table.Battle.ActionPoints, hero.Sheet));
            Assert.Empty(friend.Effects);
        }

        // What is in another's pack isn't one's own; a sword, a camp and an ingredient do nothing in a battle.
        Refused(Refusal.NotCarried, Id("Mending Draught"), hero);
        Refused(Refusal.NotCarried, "no-such-item", hero);
        Refused(Refusal.NotForBattle, Id("Camping Supplies"), hero);
        Refused(Refusal.NotForBattle, "ingredient-bear-fat", hero);
        Refused(Refusal.NotForBattle, Sword, hero);
        // A poison for an enemy that stands, a potion and a Sentry Trap for one of the own side who does.
        Hurt(second, 0);
        foreach (var target in new[] { null, hero, friend, second })
            Refused(Refusal.NoTarget, Id("Toxic Vial"), target);
        foreach (var item in new[] { "Potion of Health", "Sentry Trap" })
            foreach (var target in new[] { null, foe })
                Refused(Refusal.NoTarget, Id(item), target);
        var hp = friend.Sheet.Hp;
        Hurt(friend, 0);
        Refused(Refusal.NoTarget, Id("Potion of Health"), friend);
        Hurt(friend, hp);
        // One trap for the whole side; a trap for oneself and a poison for all ask for nobody.
        Assert.Null(table.Battle.WhyNotUse(Id("Tripwire")));
        Assert.Null(table.Battle.WhyNotUse(Id("Plague Bomb"), hero));
        Bear(hero, new TimedEffect("trap:Smoke", "Smoke Trap", new BattleEffect.Trap(TrapKind.Smoke, 20)));
        Refused(Refusal.TooManyTraps, Id("Tripwire"), null);
        Refused(Refusal.TooManyTraps, Id("Sentry Trap"), friend);
        // Two attacks of 2 Action Points leave 1, and an item takes it. (The first one's end is the first the battle knows of the second foe's.)
        table.Do(battle => battle.Attack(foe), 0, 0.999, NoArtifact);
        table.Strike(foe);
        Assert.Null(table.Battle.WhyNotUse(Id("Potion of Health"), hero));
        table.Use("Potion of Health", hero);
        Refused(Refusal.TooFewActionPoints, Id("Toxic Vial"), foe);
        // The first reason is told: nobody has the turn after the battle.
        Hurt(foe, 0);
        table.Do(battle => battle.EndTurn(), NoArtifact);
        Assert.Equal((BattleOutcome.Victory, null), (table.Battle.Outcome, table.Battle.Current));
        Assert.Equal(Refusal.NotItsTurn, table.Battle.WhyNotUse(Id("Toxic Vial"), foe));
    }

    [Fact]
    public void AnAnswerComesBeforeAnythingElse()
    {
        var (hero, foe) = (Hero(["Potion of Health"], new() { PrimaryHand = HellishRebuke }), Foe(new() { PrimaryHand = Sword }, strength: 300));
        var table = new Table(hero, foe);
        table.Do(battle => battle.EndTurn());
        table.Strike(hero);
        var battle = table.Battle;
        Assert.NotNull(battle.Waiting);
        Assert.Equal((Refusal.AnswerFirst, Refusal.AnswerFirst, Refusal.AnswerFirst, Refusal.AnswerFirst, Refusal.AnswerFirst),
            (battle.WhyNotUse(Id("Potion of Health"), hero), battle.WhyNotGuard, battle.WhyNotEvade, battle.WhyNotMeditate, battle.WhyNotRun));
    }

    [Fact]
    public void AnItemIsUsedUpCopyByCopy()
    {
        var hero = Hero(["Tripwire", "Draught of Vigor", "Potion of Mana", "Draught of Vigor"]);
        hero.Sheet = hero.Sheet with { Gear = hero.Sheet.Gear! with { Favourites = [Id("Draught of Vigor")] } };
        var friend = Friend();
        var table = new Table(hero, friend, Foe());
        // The draw for keeping it is taken though nobody can yet (GM5-P4), and even the best one keeps nothing.
        var happened = table.Use("Draught of Vigor", friend);
        Assert.Equal(new ItemUsed("hero", "friend", CauseOf("Draught of Vigor"), 4), happened[0]);
        Assert.Equal([Id("Tripwire"), Id("Potion of Mana"), Id("Draught of Vigor")], hero.Sheet.Gear!.Items);
        Assert.Equal([Id("Draught of Vigor")], hero.Sheet.Gear.Favourites);
        table.Use("Draught of Vigor", hero);
        // The star goes with the last copy, as everywhere (GM6's faults T 12 and A 18); in the old battle it stayed.
        Assert.Equal([Id("Tripwire"), Id("Potion of Mana")], hero.Sheet.Gear!.Items);
        Assert.Empty(hero.Sheet.Gear.Favourites);
        Assert.Equal(Refusal.NotCarried, table.Battle.WhyNotUse(Id("Draught of Vigor"), hero));
        // A trap for oneself names nobody.
        Assert.Equal(new ItemUsed("hero", null, CauseOf("Tripwire"), 2), table.Use("Tripwire", friend)[0]);
        Assert.DoesNotContain(friend.Effects, timed => timed.Effect is BattleEffect.Trap);
        Assert.Equal((2.0, 1), (table.Battle.ActionPoints, table.Battle.TrapsOf(BattleSide.Party)));
    }

    [Fact]
    public void WhatDoesNothingIsAllowed()
    {
        // Kept as it was (GM5-10): paid for, used up.
        var hero = Hero(["Potion of Health", "Potion of Mana", "Antidote"]);
        var foe = Foe();
        var table = new Table(hero, foe);
        Assert.Equal([new ItemUsed("hero", "hero", CauseOf("Potion of Health"), 4)], table.Use("Potion of Health", hero));
        Assert.Equal([new ItemUsed("hero", "hero", CauseOf("Potion of Mana"), 3)], table.Use("Potion of Mana", hero));
        Assert.Equal([new ItemUsed("hero", "hero", CauseOf("Antidote"), 2), new NothingToCure("hero", CauseOf("Antidote"))], table.Use("Antidote", hero));
        Assert.Empty(hero.Sheet.Gear!.Items);
        table.UntilTurnOf(hero);
        Assert.Equal([new Meditated("hero", 1)], table.Do(battle => battle.Meditate()));
        Assert.Equal((Refusal.TooFewActionPoints, Refusal.TooFewActionPoints, Refusal.TooFewActionPoints, null),
            (table.Battle.WhyNotMeditate, table.Battle.WhyNotGuard, table.Battle.WhyNotEvade, table.Battle.WhyNotRun));
        Assert.Throws<InvalidOperationException>(() => table.Battle.Meditate());
        Assert.Throws<InvalidOperationException>(() => table.Battle.Guard());
        Assert.Throws<InvalidOperationException>(() => table.Battle.Evade());
        table.UntilTurnOf(hero);
        table.Do(battle => battle.Guard());
        Assert.Equal((3.0, Refusal.TooFewActionPoints), (table.Battle.ActionPoints, table.Battle.WhyNotMeditate));
        table.Do(battle => battle.Guard());
        Assert.Equal((1.0, 1), (table.Battle.ActionPoints, hero.Effects.Count));
    }

    /// <summary>A stance somebody has already is paid like any other and said to be one they had (GM5-201); the other one, or the same in their next turn, isn't.</summary>
    [Theory]
    [InlineData(Stance.Guard, Stance.Evade)]
    [InlineData(Stance.Evade, Stance.Guard)]
    public void AStanceTakenAgainInTheSameTurnIsPaidAndSaidToBeTheSame(Stance stance, Stance other)
    {
        var (hero, foe) = (Hero(), Foe(new() { PrimaryHand = Sword }));
        var table = new Table(hero, foe);
        StanceTaken Takes(Stance takes) => Assert.IsType<StanceTaken>(table.Do(battle => takes == Stance.Guard ? battle.Guard() : battle.Evade())[0]);
        void NextTurn()
        {
            table.Do(battle => battle.EndTurn());
            table.Do(battle => battle.EndTurn());
            Assert.Equal(("hero", Stance.None), (table.Battle.Current!.Id, hero.Stance));
        }
        var points = table.Battle.ActionPoints;
        Assert.Equal(new StanceTaken("hero", stance, points - 2), Takes(stance));
        Assert.Equal(new StanceTaken("hero", stance, points - 4) { Again = true }, Takes(stance));
        Assert.Equal(new BattleEffect.Stanced(stance), Assert.Single(hero.Effects).Effect);
        NextTurn();
        Assert.False(Takes(stance).Again);
        // Back from the other one, it is taken anew.
        NextTurn();
        Assert.False(Takes(other).Again);
        Assert.False(Takes(stance).Again);
    }

    [Fact]
    public void AStanceHoldsUntilItsOwnNextTurn()
    {
        var (hero, foe) = (Hero(), Foe(new() { PrimaryHand = Sword }, strength: 300));
        var table = new Table(hero, foe);
        (double Hit, double Damage) Blow() => table.Battle.OutlookOf(foe, hero)[0] is var look ? (look.HitPercent, look.Damage) : default;
        var open = Blow();
        var happened = table.Do(battle => battle.Guard());
        Assert.Equal((new StanceTaken("hero", Stance.Guard, 3), 2), (happened[0], happened.Count));
        // Half as much Armor again and half the Evasion; the other stance the other way round.
        var guarded = Blow();
        Assert.True(guarded.Hit > open.Hit && guarded.Damage < open.Damage);
        // Another stance takes its place.
        Assert.Equal(new StanceTaken("hero", Stance.Evade, 1), table.Do(battle => battle.Evade())[0]);
        var evading = Blow();
        Assert.True(evading.Hit < open.Hit && evading.Damage > open.Damage);
        Assert.Equal(new BattleEffect.Stanced(Stance.Evade), Assert.Single(hero.Effects).Effect);
        // (None of them was the stance they had already.)
        // It holds in the foe's turn and is over as the hero's own starts.
        table.Do(battle => battle.EndTurn());
        Assert.Equal((foe, evading), (table.Battle.Current, Blow()));
        table.UntilTurnOf(hero);
        Assert.Equal((0, open), (hero.Effects.Count, Blow()));
    }

    [Fact]
    public void MeditateRestoresManaByWhatOneIsNow()
    {
        var hero = Hero();
        var table = new Table(hero, Foe());
        hero.Sheet = hero.Sheet with { Mana = 0 };
        // A fifth of the maximum, half of Mind, a fifth of Luck; Mind raised for a while counts.
        Bear(hero, For(9, new BattleEffect.AttributePercent(AttributeKeys.Mind, 100)));
        var values = table.Battle.ValuesOf(hero);
        Assert.Equal((100, 50), (values.Attributes.Mind, values.Attributes.Luck));
        var gain = Math.Floor(values.MaxMana * 0.2 + 100 * 0.5 + 50 * 0.2);
        Assert.Equal([new Meditated("hero", 1), new ManaRestored("hero", gain, new(CauseKind.Nature, "hero", "hero"))], table.Do(battle => battle.Meditate()));
        Assert.Equal(gain, hero.Sheet.Mana);
    }

    [Fact]
    public void RunningIsOneDrawAgainstTheQuickestFoe()
    {
        Fighter hero = Hero(), friend = Friend(), slow = Foe(id: "slow", speed: 30), quick = Foe(id: "quick", speed: 61), fallen = Foe(id: "fallen");
        var table = new Table(hero, friend, slow, quick, fallen);
        Hurt(fallen, 0);
        Bear(fallen, For(9, new BattleEffect.AttributePercent(AttributeKeys.Speed, 500)));
        // 50 and half of the own Speed and a fifth of the Luck, less 0.4 of the quickest living foe's Speed.
        var chance = 50 + 63 * 0.5 + 50 * 0.2 - 61 * 0.4;
        Assert.Equal(chance, table.Battle.EscapeChanceOf(hero), 9);
        Assert.Equal(new EscapeTried("hero", table.Battle.EscapeChanceOf(hero), false, 4), table.Do(battle => battle.Run(), chance / 100 + 0.0001, NoArtifact)[0]);
        Assert.Equal((null, hero), (table.Battle.Outcome, table.Battle.Current));
        // Slowed, one is caught sooner; everybody else's Speed is as it is now too.
        Bear(quick, For(9, new BattleEffect.AttributePercent(AttributeKeys.Speed, -50)));
        Assert.True(table.Battle.EscapeChanceOf(hero) > chance + 10);
        quick.Effects = [];
        // Any of the side gets all of it out, and then nobody does anything more.
        table.Do(battle => battle.EndTurn());
        var copy = table.Battle.Copy();
        chance = table.Battle.EscapeChanceOf(friend);
        var happened = table.Do(battle => battle.Run(), chance / 100 - 0.0001);
        Assert.Equal([new EscapeTried("friend", chance, true, 4), new BattleEnded(BattleOutcome.Escaped, table.Battle.Spoils.Experience, table.Battle.Spoils.Silver)], happened);
        var battle = table.Battle;
        Assert.Equal((BattleOutcome.Escaped, null, 0.0), (battle.Outcome, battle.Current, battle.ActionPoints));
        Assert.Equal((Refusal.NotItsTurn, Refusal.NotItsTurn, Refusal.NotItsTurn, Refusal.NotItsTurn), (battle.WhyNotRun, battle.WhyNotGuard, battle.WhyNotMeditate, battle.WhyNotAttack(slow)));
        Assert.Throws<InvalidOperationException>(() => battle.EndTurn());
        Assert.Equal((null, BattleOutcome.Escaped), (copy.Outcome, battle.Copy().Outcome));
        // With no foe left standing nobody holds them.
        copy.Find("slow")!.Sheet = slow.Sheet with { Hp = 0 };
        copy.Find("quick")!.Sheet = slow.Sheet with { Hp = 0 };
        Assert.Equal(CombatRules.EscapeChance(63, 50, 0), copy.EscapeChanceOf(copy.Find("hero")!));
        // No more Action Points, no more attempts.
        table = new(Hero(), Foe());
        for (var attempt = 0; attempt < 5; attempt++)
            table.Do(battle => battle.Run(), 0.999);
        Assert.Equal(Refusal.TooFewActionPoints, table.Battle.WhyNotRun);
        Assert.Throws<InvalidOperationException>(() => table.Battle.Run());
    }

    [Fact]
    public void APotionLastsWholeTurnsWhoeverDrinksIt()
    {
        // How many of its own turns the bearer has it, the one it was drunk in too.
        int TurnsWith(Fighter bearer, Table table)
        {
            for (var turns = table.Battle.Current == bearer ? 1 : 0; ; turns++)
            {
                table.UntilTurnOf(bearer);
                if (bearer.Effects.Count == 0)
                    return turns;
            }
        }

        // Drunk oneself, three turns with this one, as always. Handed to an ally it is as long: the old game's ended as the
        // third turn began, so the ally had it for two (GM5-16).
        foreach (var (toAlly, later) in new[] { (false, 0), (true, 1) })
        {
            var (hero, friend) = (Hero(["Draught of Vigor"]), Friend());
            var table = new Table(hero, friend, Foe());
            var bearer = toAlly ? friend : hero;
            table.Use("Draught of Vigor", bearer);
            Assert.Equal(new BattleEffect.AttributePercent(AttributeKeys.Strength, 10), Has<BattleEffect.AttributePercent>(bearer));
            var old = bearer.Turns + 3;
            Assert.Equal(old + later, bearer.Effects.Single().Ends);
            Assert.Equal(3, TurnsWith(bearer, table));
        }

        // Drunk again it counts anew and isn't there twice; another potion for the same adds up.
        {
            var hero = Hero(["Draught of Vigor", "Draught of Vigor", "Elixir of Might"]);
            var table = new Table(hero, Foe());
            table.Use("Draught of Vigor", hero);
            table.UntilTurnOf(hero);
            table.Use("Draught of Vigor", hero);
            Assert.Equal(hero.Turns + 3, Assert.Single(hero.Effects).Ends);
            table.Use("Elixir of Might", hero);
            Assert.Equal((2, 65), (hero.Effects.Count, table.Battle.ValuesOf(hero).Attributes.Strength));
        }

        // A Draught of Haste: three turns that start with a point more. The old game's drinker had two.
        {
            var hero = Hero(["Draught of Haste"]);
            var table = new Table(hero, Foe());
            table.Use("Draught of Haste", hero);
            Assert.Equal(4, table.Battle.ActionPoints);
            var points = Enumerable.Range(0, 4).Select(_ => { table.UntilTurnOf(hero); return table.Battle.ActionPoints; });
            Assert.Equal([6, 6, 6, 5], points);
        }
    }

    [Fact]
    public void AHealOverTimeAndAPoisonActSoOften()
    {
        var hero = Hero(["Mending Draught", "Manaflow Tonic", "Toxic Vial"]);
        var foe = Foe();
        var table = new Table(hero, foe);
        table.Use("Mending Draught", hero);
        table.Use("Manaflow Tonic", hero);
        var thrown = table.Use("Toxic Vial", foe);
        Assert.Equal((new ItemUsed("hero", "foe", CauseOf("Toxic Vial"), 2), 2), (thrown[0], thrown.Count));
        Hurt(hero, 1);
        hero.Sheet = hero.Sheet with { Mana = 0 };
        var happened = new List<BattleEvent>();
        for (var turn = 0; turn < 6; turn++)
            happened.AddRange(table.UntilTurnOf(hero));
        // 4 % of the HP and 5 % of the Mana at the start of each of four turns.
        Assert.Equal(Enumerable.Repeat(new HpRestored("hero", Share(hero.MaxHp!.Value, 4), new(CauseKind.Effect, $"item:{Id("Mending Draught")}", "Mending Draught"), "hero"), 4), happened.OfType<HpRestored>());
        Assert.Equal(Enumerable.Repeat(Share(hero.MaxMana!.Value, 5), 4), happened.OfType<ManaRestored>().Select(restored => restored.Amount));
        // 6 and 2 % of the maximum, as nature's damage, at the start of each of three.
        var bitten = Losses(happened, "foe");
        Assert.Equal((3, 6 + Share(foe.MaxHp!.Value, 2), "nature", "hero"), (bitten.Count, bitten[0].Amount, bitten[0].Element, bitten[0].By));
        Assert.Single(bitten.Select(lost => lost.Amount).Distinct());
        Assert.Empty(foe.Effects);
        // Resisted, it does less.
        (hero, foe) = (Hero(["Toxic Vial"]), Foe(traits: new() { Resistances = new Dictionary<string, double> { ["nature"] = 50 } }));
        table = new(hero, foe);
        table.Use("Toxic Vial", foe);
        Assert.Equal(Math.Floor(bitten[0].Amount / 2), Losses(table.UntilTurnOf(hero), "foe").Single().Amount);
    }

    [Fact]
    public void APoisonDoesHalfToABoss()
    {
        string[] pack = ["Wyrmbane Venom", "Viper Flask", "Deathcap Essence", "Corrosive Flask", "Paralytic Toxin", "Blinding Powder"];
        List<TimedEffect> On(FighterTraits traits, string poison, params double[] draws)
        {
            var (hero, foe) = (Hero(pack), Foe(traits: traits));
            var table = new Table(hero, foe);
            Assert.Equal(CauseOf(poison), table.Use(poison, foe, draws).OfType<ItemUsed>().Single().Item);
            return [.. foe.Effects];
        }

        var (boss, sparkling) = (new FighterTraits { Boss = true }, new FighterTraits { Sparkling = true, Empowered = true });
        // Half of every number, up from the half, below 0 too: 10 and 2 % for two turns, the healing down by 13, the
        // attributes by 8. Only a boss's; a Sparkling and an Empowered enemy take all of it.
        Assert.Equal(new BattleEffect.Poison(10, 2, true), Assert.Single(On(boss, "Wyrmbane Venom")).Effect);
        Assert.Equal(new BattleEffect.Poison(20, 4, true), Assert.Single(On(sparkling, "Wyrmbane Venom")).Effect);
        Assert.Equal([new BattleEffect.Poison(6, 2, true), new BattleEffect.HealingPercent(-13)], On(boss, "Viper Flask").Select(timed => timed.Effect));
        Assert.Equal([new BattleEffect.Poison(18, 3, true), new BattleEffect.HealingPercent(-25), new BattleEffect.AttributePercent(null, -8)], On(boss, "Deathcap Essence").Select(timed => timed.Effect));
        var halved = On(boss, "Corrosive Flask")[0];
        var whole = On(sparkling, "Corrosive Flask")[0];
        Assert.Equal(("Corrosive Flask (half strength)", new BattleEffect.DefensePercent(DefenseKeys.Armor, -10)), (halved.Name, halved.Effect));
        Assert.Equal(("Corrosive Flask", new BattleEffect.DefensePercent(DefenseKeys.Armor, -20)), (whole.Name, whole.Effect));
        Assert.NotEqual(whole.Key, halved.Key);
        // Two turns for three, and the one it is in the middle of none of them (GM5-16).
        Assert.Equal((3, 4), (halved.Ends, whole.Ends));
        // One turn stays one: half of two for the powder, half of one for the toxin, whose stun comes at 18 % for 35.
        Assert.Equal(2, On(boss, "Blinding Powder")[0].Ends);
        var stun = Assert.Single(On(boss, "Paralytic Toxin", 0.1799));
        Assert.Equal((typeof(BattleEffect.Stun), "hero"), (stun.Effect.GetType(), stun.By));
        Assert.Empty(On(boss, "Paralytic Toxin", 0.18));
        Assert.IsType<BattleEffect.Stun>(Assert.Single(On(sparkling, "Paralytic Toxin", 0.3499)).Effect);
        Assert.Empty(On(sparkling, "Paralytic Toxin", 0.35));
    }

    [Fact]
    public void AToxinRootsWhoeverItStrikes()
    {
        // Two Action Points off the next turn (GM5-193), of a boss too: a loss of them isn't halved, nor said to be (GM5-194). Two flasks take them twice (GM7-98).
        var hero = Hero(["Paralytic Toxin", "Paralytic Toxin"]);
        var foe = Foe(traits: new() { Boss = true });
        var table = new Table(hero, foe);
        var happened = table.Use("Paralytic Toxin", foe, 0.999);
        Assert.Equal([new ItemUsed("hero", "foe", CauseOf("Paralytic Toxin"), 4), new LossAwaits("foe", 2, ActionPointLoss.Roots, CauseOf("Paralytic Toxin"))], happened);
        table.Use("Paralytic Toxin", foe, 0.999);
        Assert.Equal(new WaitingLosses(Roots: 4), foe.Waiting);
        Assert.Equal([new ActionPointsLost("foe", 4, ActionPointLoss.Roots), new TurnBegan("foe", 1)], table.Do(battle => battle.EndTurn()).Skip(1));

        // A longer stun stays (GM5-8): nothing was refused.
        (hero, foe) = (Hero(["Paralytic Toxin"]), Foe());
        table = new(hero, foe);
        Bear(foe, For(9, new BattleEffect.Stun()));
        Assert.Empty(table.Use("Paralytic Toxin", foe, 0).OfType<EffectRefused>());
        Assert.Equal(9, Assert.Single(foe.Effects).Ends);

        // Neither its stun nor its roots hold one who is steadfast or immune, and each is told.
        foreach (var kept in new BattleEffect[] { new BattleEffect.Steadfast(), new BattleEffect.DebuffImmune() })
        {
            (hero, foe) = (Hero(["Paralytic Toxin"]), Foe());
            table = new(hero, foe);
            Bear(foe, For(9, kept));
            happened = table.Use("Paralytic Toxin", foe, 0);
            Assert.Equal((CauseOf("Paralytic Toxin"), typeof(BattleEffect.Stun)), (Assert.Single(happened.OfType<EffectRefused>()).Cause, happened.OfType<EffectRefused>().Single().Effect.Effect.GetType()));
            Assert.Equal(new LossRefused("foe", ActionPointLoss.Roots, CauseOf("Paralytic Toxin")), happened[^1]);
            Assert.Equal((1, WaitingLosses.None), (foe.Effects.Count, foe.Waiting));
        }
    }

    [Fact]
    public void ABombStrikesEveryEnemyWhoCanAct()
    {
        // The boss at half strength, the others whole; not the fallen, nor what only stands there. It asks for nobody.
        Fighter hero = Hero(["Plague Bomb"]), boss = Foe(id: "boss", traits: new() { Boss = true }), foe = Foe(), stone = Foe(id: "stone", traits: new() { Inert = true }), fallen = Foe(id: "fallen");
        var table = new Table(hero, Friend(), boss, foe, stone, fallen);
        Hurt(fallen, 0);
        var happened = table.Use("Plague Bomb", null, NoArtifact);
        Assert.Equal(new ItemUsed("hero", null, CauseOf("Plague Bomb"), 4), happened[0]);
        Assert.Equal(["boss", "boss", "foe", "foe"], happened.OfType<EffectBegan>().Select(began => began.Fighter));
        Assert.Equal((new BattleEffect.Poison(8, 1, true), new BattleEffect.Poison(15, 2, true)), (Has<BattleEffect.Poison>(boss), Has<BattleEffect.Poison>(foe)));
        Assert.Empty(stone.Effects);
        Assert.Empty(fallen.Effects);
        Assert.Empty(hero.Effects);
    }

    [Fact]
    public void ImmunityRefusesHarmAndNoBetterHealing()
    {
        // The old game's Satyr, and whoever had drunk an Elixir of the Unbroken, drank a Bloodroot Tonic for nothing (fault 8).
        foreach (var satyr in new[] { true, false })
        {
            var hero = Hero(["Elixir of the Unbroken", "Bloodroot Tonic", "Berserker's Brew"], race: satyr ? "satyr" : null);
            var table = new Table(hero, Foe());
            if (!satyr)
                table.Use("Elixir of the Unbroken", hero);
            table.Use("Bloodroot Tonic", hero);
            Assert.Equal(20, Has<BattleEffect.HealingPercent>(hero).Amount);
            // The brew's loss of Armor is refused, and said so; its strength isn't.
            var happened = table.Use("Berserker's Brew", hero);
            Assert.Equal(new BattleEffect.WeaponDamagePercent(25), Has<BattleEffect.WeaponDamagePercent>(hero));
            var refused = Assert.Single(happened.OfType<EffectRefused>());
            Assert.Equal(("hero", new BattleEffect.DefensePercent(DefenseKeys.Armor, -10), CauseOf("Berserker's Brew")), (refused.Fighter, refused.Effect.Effect, refused.Cause));
            Assert.False(hero.Bears<BattleEffect.DefensePercent>());
        }
    }

    [Fact]
    public void PanaceaTakesEveryHarmAway()
    {
        BattleEffect[] harms =
        [
            new BattleEffect.WeaponDamagePercent(-15), new BattleEffect.DamagePercent(-15), new BattleEffect.SpellPowerPercent(-15), new BattleEffect.SpellCostPercent(-20),
            new BattleEffect.SpellDamagePercent(-5), new BattleEffect.EliteDamagePercent(-5), new BattleEffect.RaceDamageTakenPercent(["orc"], 5), new BattleEffect.SpellsMissPercent(-5),
            new BattleEffect.ResistancePercent([], -20), new BattleEffect.Poison(5), new BattleEffect.AttributePercent(null, -5), new BattleEffect.HealingPercent(-50),
        ];
        BattleEffect[] boons =
        [
            new BattleEffect.SpellDamagePercent(5), new BattleEffect.EliteDamagePercent(5), new BattleEffect.RaceDamageTakenPercent(["orc"], -5), new BattleEffect.SpellsMissPercent(5),
            new BattleEffect.ResistancePercent([], 20), new BattleEffect.SpellPowerPercent(5), new BattleEffect.Trap(TrapKind.Smoke, 20),
        ];
        var hero = Hero(["Panacea", "Purging Elixir"]);
        var table = new Table(hero, Foe());
        Bear(hero, [.. harms.Select((effect, i) => For(9, effect, $"harm:{i}")), .. boons.Select((effect, i) => For(9, effect, $"boon:{i}"))]);
        Hurt(hero, 1);
        hero.Sheet = hero.Sheet with { Mana = 0 };
        var happened = table.Use("Panacea", hero, [.. harms.Select(_ => 0.0)]);
        // The first four stayed in the old game: it had two lists of what a debuff is (fault 9).
        Assert.Equal(harms, happened.OfType<EffectCured>().Select(cured => cured.Effect.Effect));
        Assert.Equal([.. boons, new BattleEffect.DebuffImmune()], hero.Effects.Select(timed => timed.Effect));
        // The harm to its healing counted while it was there: the potion heals before it cures, as it says.
        Assert.Equal((1 + Math.Floor(Share(hero.MaxHp!.Value, 40) / 2), Share(hero.MaxMana!.Value, 40)), (hero.Sheet.Hp, (double)hero.Sheet.Mana));
        // And for this turn and the next nothing new takes hold.
        table.UntilTurnOf(hero);
        Assert.False(table.Battle.Put(hero, For(9, new BattleEffect.Poison(5))));
        table.UntilTurnOf(hero);
        Assert.True(table.Battle.Put(hero, For(9, new BattleEffect.Poison(5))));
        // Purging Elixir: until the next turn.
        Assert.Equal(new EffectCured("hero", For(9, new BattleEffect.Poison(5)), CauseOf("Purging Elixir")), table.Use("Purging Elixir", hero, 0)[1]);
        Assert.False(table.Battle.Put(hero, For(9, new BattleEffect.Poison(5))));
        table.UntilTurnOf(hero);
        Assert.True(table.Battle.Put(hero, For(9, new BattleEffect.Poison(5))));
    }

    [Fact]
    public void ACureDrawsAmongWhatHarms()
    {
        var hero = Hero(["Antidote", "Clarity Draught", "Antidote", "Clarity Draught"]);
        var friend = Friend();
        var table = new Table(hero, friend, Foe());
        TimedEffect[] harms =
        [
            For(9, new BattleEffect.AttributePercent(AttributeKeys.Strength, -10), "weak"), For(9, new BattleEffect.Poison(5), "poison"), For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -10), "frail"),
            For(9, new BattleEffect.Poison(6), "venom"), For(9, new BattleEffect.AttributePercent(null, -15), "toll") with { Incurable = true },
        ];
        Bear(friend, [.. harms, For(9, new BattleEffect.AttributePercent(AttributeKeys.Speed, 10), "swift")]);
        string[] Cured(string potion, params double[] draws) => [.. table.Use(potion, friend, draws).OfType<EffectCured>().Select(cured => cured.Effect.Key)];
        // An Antidote takes a poison before anything else, whichever the draw says; a Clarity Draught any two.
        Assert.Equal(["venom"], Cured("Antidote", 0.5));
        Assert.Equal(["frail", "weak"], Cured("Clarity Draught", 0.67, 0.49));
        Assert.Equal(["poison"], Cured("Antidote", 0.999));
        // With one harm left that can't be cured there is nothing to do, and nothing is drawn.
        Assert.Equal(new NothingToCure("friend", CauseOf("Clarity Draught")), table.Use("Clarity Draught", friend)[^1]);
        Assert.Equal(["toll", "swift"], friend.Effects.Select(timed => timed.Key));
        // Fewer harms than it may take: it stops.
        hero.Sheet = hero.Sheet with { Gear = Hero(["Clarity Draught"]).Sheet.Gear };
        Bear(friend, harms[0]);
        table.UntilTurnOf(hero);
        var happened = table.Use("Clarity Draught", friend, 0);
        Assert.Single(happened.OfType<EffectCured>());
        Assert.Empty(happened.OfType<NothingToCure>());
    }

    [Fact]
    public void BetterHealingIsForAllHealing()
    {
        // An Elixir of Renewal heals 7 % each turn, and 15 % more of all healing: the old game's own regeneration went without
        // it, 0.07 × the maximum (fault 10).
        var (hero, foe) = (Hero(["Elixir of Renewal", "Viper Flask"]), Foe());
        var table = new Table(hero, foe);
        table.Use("Elixir of Renewal", hero);
        table.Use("Viper Flask", foe);
        Hurt(hero, 1);
        var old = Share(hero.MaxHp!.Value, 7);
        var healed = Healed(table.UntilTurnOf(hero), "hero");
        Assert.Equal(Math.Floor(old * 1.15), healed);
        Assert.True(healed > old);
        // And a quarter less of an enemy's, which has a fifth of everybody's already.
        Hurt(foe, 1);
        Bear(foe, For(9, new BattleEffect.Regeneration(50, 0), "own"));
        foe.Effects = [.. foe.Effects.Where(timed => timed.Effect is not BattleEffect.Poison)];
        Assert.Equal(Math.Floor(Math.Floor(Share(foe.MaxHp!.Value, 50) * 0.75) / 5), Healed(table.UntilTurnOf(hero), "foe"));
    }

    [Fact]
    public void ABulwarkTakesNoOtherBarrierWithIt()
    {
        var hero = Hero(["Bulwark Potion", "Bulwark Potion"]);
        var table = new Table(hero, Foe());
        var barrier = Share(hero.MaxHp!.Value, 15);
        table.Use("Bulwark Potion", hero);
        Assert.Equal((barrier, new BattleEffect.TimedBarrier(barrier)), (hero.BarrierTotal, Has<BattleEffect.TimedBarrier>(hero)));
        // Another beside it: as the potion ended the old game's hero had none left (fault 12).
        hero.Barrier = 40;
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        Assert.Equal(barrier + 40, hero.BarrierTotal);
        table.UntilTurnOf(hero);
        Assert.Equal((40.0, 0), (hero.BarrierTotal, hero.Effects.Count));
        // Drunk while the first still holds, it is whole again and no more than that.
        table.Use("Bulwark Potion", hero);
        table.Do(battle => battle.EndTurn());
        Assert.Equal(barrier + 40, hero.BarrierTotal);
    }

    [Fact]
    public void ABalancerSharesAPotionsHealing()
    {
        // It gives half of all healing away, as its text says; the old game's drank its potions whole (fault 27).
        var (hero, friend) = (Hero(["Potion of Superior Health"], new() { Armor = Balancer }), Friend());
        var table = new Table(hero, friend, Foe());
        Hurt(hero, 1);
        Hurt(friend, 1);
        var old = 100 + Share(hero.MaxHp!.Value, 20);
        var happened = table.Use("Potion of Superior Health", hero);
        var given = Assert.Single(happened.OfType<BurdenShared>());
        Assert.True(given.Healing);
        Assert.Equal((old - given.Amount, given.Each), (Healed(happened, "hero"), Healed(happened, "friend")));
        Assert.Equal((Math.Floor(old * 0.5), 1), (given.Amount, given.Allies));
        Assert.Equal(CauseOf("Potion of Superior Health"), happened.OfType<HpRestored>().First().Cause);
    }

    [Fact]
    public void AnElixirsTollFollowsOnce()
    {
        // Three effects, one toll, and neither an immunity nor a cure helps against it.
        var hero = Hero(["Elixir of Ascendance", "Panacea"]);
        var table = new Table(hero, Foe());
        table.Use("Elixir of Ascendance", hero);
        Assert.Equal([new BattleEffect.AttributePercent(null, 35), new BattleEffect.DamagePercent(15), new BattleEffect.SpellPowerPercent(15)], hero.Effects.Select(timed => timed.Effect));
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        table.Use("Panacea", hero);
        table.UntilTurnOf(hero);
        Assert.Equal([new BattleEffect.DebuffImmune(), new BattleEffect.AttributePercent(null, -15)], hero.Effects.Select(timed => timed.Effect));
        table.UntilTurnOf(hero);
        Assert.Equal(new BattleEffect.AttributePercent(null, -15), Assert.Single(hero.Effects).Effect);
        table.UntilTurnOf(hero);
        Assert.Empty(hero.Effects);
    }

    [Fact]
    public void KinshipIsForTheLivingOfTheSide()
    {
        Fighter hero = Hero(["Elixir of Kinship"]), friend = Friend(), fallen = Friend(id: "fallen"), foe = Foe();
        var table = new Table(hero, friend, fallen, foe);
        Hurt(hero, 1);
        Hurt(friend, 1);
        Hurt(fallen, 0);
        var happened = table.Use("Elixir of Kinship");
        Assert.Equal(new ItemUsed("hero", null, CauseOf("Elixir of Kinship"), 4), happened[0]);
        Assert.All(happened.OfType<HpRestored>(), restored => Assert.Equal("hero", restored.By));
        Assert.Equal((1 + Share(hero.MaxHp!.Value, 25), 1 + Share(friend.MaxHp!.Value, 25), 0), (hero.Sheet.Hp, friend.Sheet.Hp, fallen.Sheet.Hp));
        Assert.Equal(["hero", "friend"], happened.OfType<EffectBegan>().Select(began => began.Fighter));
        Assert.Equal(new BattleEffect.AttributePercent(null, 15), Has<BattleEffect.AttributePercent>(friend));
    }

    [Fact]
    public void WhatADraughtAddsIsInTheBlowAndItsOutlook()
    {
        // The blow with what lasts on both, against it without: the forecast and the real one the same (GM5-P5).
        double Blow(BattleEffect? striker, BattleEffect? struck, FighterTraits? traits = null, string race = "human", bool ranged = false)
        {
            var hero = Hero(worn: new() { PrimaryHand = ranged ? Longbow : Sword }, strength: 300, race: race);
            var foe = Foe(traits: traits);
            var table = new Table(hero, foe);
            Bear(foe, For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100), "bare"));
            if (striker is not null)
                Bear(hero, For(9, striker));
            if (struck is not null)
                Bear(foe, For(9, struck));
            var look = table.Battle.OutlookOf(hero, foe)[0].Damage;
            var weapon = table.Battle.LoadoutOf(hero).Primary;
            Assert.Equal(ranged, ArtifactFold.NormalizeWeaponType(weapon.Type) == "ranged");
            if (!ranged)
                Assert.Equal(look, Losses(table.Strike(foe), "foe").Single().Amount);
            return look;
        }

        void Times(double factor, double with, double without) => Assert.InRange(with, without * factor - 2, without * factor + 1);
        var plain = Blow(null, null);
        // Giantsbane: bosses, Empowered and Sparkling enemies, no other.
        var bane = new BattleEffect.EliteDamagePercent(30);
        Assert.Equal(plain, Blow(bane, null));
        foreach (var elite in new FighterTraits[] { new() { Boss = true }, new() { Empowered = true }, new() { Sparkling = true } })
            Times(1.3, Blow(bane, null, elite), Blow(null, null, elite));
        // For blows alone or for shots alone.
        var shot = Blow(null, null, ranged: true);
        Times(1.5, Blow(new BattleEffect.WeaponDamagePercent(50, Ranged: false), null), plain);
        Times(1.5, Blow(new BattleEffect.WeaponDamagePercent(50, Ranged: true), null, ranged: true), shot);
        Times(1.5, Blow(new BattleEffect.WeaponDamagePercent(50), null, ranged: true), shot);
        Assert.Equal(plain, Blow(new BattleEffect.WeaponDamagePercent(50, Ranged: true), null));
        Assert.Equal(shot, Blow(new BattleEffect.WeaponDamagePercent(50, Ranged: false), null, ranged: true));
        Assert.Equal(plain, Blow(new BattleEffect.SpellDamagePercent(50), null));
        // Less from some races.
        Times(0.5, Blow(null, new BattleEffect.RaceDamageTakenPercent(["orc", "human"], -50)), plain);
        Assert.Equal(plain, Blow(null, new BattleEffect.RaceDamageTakenPercent(["orc"], -50)));
        // A ward against the blade's element, or every one.
        Times(0.75, Blow(null, new BattleEffect.ResistancePercent(["physical"], 25)), plain);
        Times(1.2, Blow(null, new BattleEffect.ResistancePercent([], -20)), plain);
        Assert.Equal(plain, Blow(null, new BattleEffect.ResistancePercent(["fire", "ice"], 25)));
    }

    [Fact]
    public void OneItemsEffectsForSeveralElementsStandSideBySide()
    {
        // The same source's same effect takes the place of the one before; for another element, another race, it is another.
        var (hero, foe) = (Hero(), Foe());
        var battle = new Table(hero, foe).Battle;
        (Func<double, BattleEffect> One, Func<double, BattleEffect> Other)[] pairs =
        [
            (amount => new BattleEffect.ResistancePercent(["fire"], amount), amount => new BattleEffect.ResistancePercent(["ice"], amount)),
            (amount => new BattleEffect.RaceDamageTakenPercent(["orc"], -amount), amount => new BattleEffect.RaceDamageTakenPercent(["elf"], -amount)),
            (amount => new BattleEffect.SpellPowerPercent(amount, "fire"), amount => new BattleEffect.SpellPowerPercent(amount)),
            (amount => new BattleEffect.SpellCostPercent(amount, "fire"), amount => new BattleEffect.SpellCostPercent(amount)),
            (amount => new BattleEffect.SpellPowerPercent(amount) { MaxTier = 3 }, amount => new BattleEffect.SpellPowerPercent(amount) { ExcludeElement = "ice" }),
            (amount => new BattleEffect.SpellPowerPercent(amount) { Categories = ["damage", "summon"] }, amount => new BattleEffect.SpellPowerPercent(amount) { Categories = ["damage"] }),
            (amount => new BattleEffect.SpellCostPercent(amount) { SummonOnly = true }, amount => new BattleEffect.SpellCostPercent(amount) { NamePrefix = "summon" }),
            (amount => new BattleEffect.SpellCostPercent(amount) { MinTier = 3 }, amount => new BattleEffect.SpellCostPercent(amount) { MaxTier = 3 }),
            (amount => new BattleEffect.SpellDamageTakenPercent(-amount, "fire"), amount => new BattleEffect.SpellDamageTakenPercent(-amount)),
            (amount => new BattleEffect.WeaponDamagePercent(amount, true), amount => new BattleEffect.WeaponDamagePercent(amount, false)),
        ];
        foreach (var (one, other) in pairs)
        {
            hero.Effects = [];
            var (first, second) = (one(6), other(7));
            foreach (var effect in new[] { one(5), second, first })
                Assert.True(battle.Put(hero, For(9, effect)));
            Assert.Equal([second, first], hero.Effects.Select(timed => timed.Effect));
        }
    }

    // A foe with a Starfall Orb: as its turn starts a star falls on one of the hero's side, which is a spell.
    static Fighter Starry(string id = "foe", FighterTraits? traits = null) => Foe(new() { Artifact1 = Artifact("starfall-orb") }, id: id, traits: traits);

    [Fact]
    public void WhatADraughtDoesForSpells()
    {
        double Star(BattleEffect? caster = null, BattleEffect? struck = null)
        {
            var (hero, foe) = (Hero(), Starry());
            var table = new Table(hero, foe);
            if (caster is not null)
                Bear(foe, For(9, caster));
            if (struck is not null)
                Bear(hero, For(9, struck));
            return Losses(table.Do(battle => battle.EndTurn(), 0), "hero").Single().Amount;
        }

        void Times(double factor, double with, double without) => Assert.InRange(with, without * factor - 2, without * factor + 1);
        var plain = Star();
        Times(1.5, Star(new BattleEffect.SpellDamagePercent(50)), plain);
        Assert.Equal(plain, Star(new BattleEffect.WeaponDamagePercent(50)));
        // A Spellward, against every spell or those of one element.
        Times(0.85, Star(struck: new BattleEffect.SpellDamageTakenPercent(-15)), plain);
        Times(0.85, Star(struck: new BattleEffect.SpellDamageTakenPercent(-15, "holy")), plain);
        Assert.Equal(plain, Star(struck: new BattleEffect.SpellDamageTakenPercent(-15, "fire")));
        Times(0.8, Star(struck: new BattleEffect.ResistancePercent(["holy"], 20)), plain);
    }

    [Fact]
    public void EveryKindOfEffectIsPutAsWhatItIs()
    {
        // The kinds no shipped item has too, as a mod may brew them; its poison does half to a boss.
        (string Type, string More, BattleEffect Whole, BattleEffect Half)[] kinds =
        [
            ("stat-permanent-percent", "\"target\": \"luck\", \"amount\": 5", new BattleEffect.PermanentAttributePercent("luck", 5), new BattleEffect.PermanentAttributePercent("luck", 3)),
            ("defense-permanent-percent", "\"target\": \"evasion\", \"amount\": 5", new BattleEffect.PermanentDefensePercent("evasion", 5), new BattleEffect.PermanentDefensePercent("evasion", 3)),
            ("weapon-hit-percent", "\"weaponType\": \"ranged\", \"amount\": 10", new BattleEffect.AccuracyPercent(10, true), new BattleEffect.AccuracyPercent(5, true)),
            ("weapon-hit-percent", "\"weaponType\": \"melee\", \"amount\": 10", new BattleEffect.AccuracyPercent(10, false), new BattleEffect.AccuracyPercent(5, false)),
            ("weapon-hit-percent", "\"amount\": 10", new BattleEffect.AccuracyPercent(10), new BattleEffect.AccuracyPercent(5)),
            ("crit-chance-percent", "\"amount\": 7", new BattleEffect.CritChancePoints(7), new BattleEffect.CritChancePoints(4)),
            ("crit-damage-percent", "\"amount\": 7", new BattleEffect.CritDamagePercent(7), new BattleEffect.CritDamagePercent(4)),
            ("armor-pierce-percent", "\"amount\": 7", new BattleEffect.ArmorPiercePercent(7), new BattleEffect.ArmorPiercePercent(4)),
            ("outgoing-attack-damage-percent", "\"attackKinds\": [\"melee\"], \"amount\": 7", new BattleEffect.WeaponDamagePercent(7, false), new BattleEffect.WeaponDamagePercent(4, false)),
            ("outgoing-attack-damage-percent", "\"attackKinds\": [\"ranged\"], \"amount\": 7", new BattleEffect.WeaponDamagePercent(7, true), new BattleEffect.WeaponDamagePercent(4, true)),
            ("outgoing-attack-damage-percent", "\"attackKinds\": [\"spell\"], \"amount\": 7", new BattleEffect.SpellDamagePercent(7), new BattleEffect.SpellDamagePercent(4)),
            ("elite-damage-percent", "\"amount\": 7", new BattleEffect.EliteDamagePercent(7), new BattleEffect.EliteDamagePercent(4)),
            ("incoming-weapon-damage-percent", "\"amount\": 7", new BattleEffect.WeaponPowerTakenPercent(7), new BattleEffect.WeaponPowerTakenPercent(4)),
            ("incoming-spell-damage-percent", "\"element\": \"fire\", \"amount\": 7", new BattleEffect.SpellDamageTakenPercent(7, "fire"), new BattleEffect.SpellDamageTakenPercent(4, "fire")),
            ("incoming-spell-damage-percent", "\"element\": \"all\", \"amount\": 7", new BattleEffect.SpellDamageTakenPercent(7), new BattleEffect.SpellDamageTakenPercent(4)),
            ("incoming-spell-miss-chance", "\"amount\": 7", new BattleEffect.SpellsMissPercent(7), new BattleEffect.SpellsMissPercent(4)),
            ("spell-power-percent", "\"element\": \"ice\", \"amount\": 7", new BattleEffect.SpellPowerPercent(7, "ice"), new BattleEffect.SpellPowerPercent(4, "ice")),
            ("spell-cost-percent", "\"element\": \"ice\", \"amount\": 7", new BattleEffect.SpellCostPercent(7, "ice"), new BattleEffect.SpellCostPercent(4, "ice")),
            ("turn-start-restore-percent", "\"hp\": 7, \"mana\": 5", new BattleEffect.Regeneration(7, 5), new BattleEffect.Regeneration(4, 3)),
            ("turn-start-ap", "\"amount\": -2", new BattleEffect.TurnActionPoints(-2), new BattleEffect.TurnActionPoints(-1)),
            ("rise-again-percent", "\"amount\": 30", new BattleEffect.RiseAgain(30), new BattleEffect.RiseAgain(15)),
            ("undying", "\"healPercent\": 25", new BattleEffect.Undying(25), new BattleEffect.Undying(13)),
            ("control-immune", "", new BattleEffect.Steadfast(), new BattleEffect.Steadfast()),
            ("debuff-immune", "", new BattleEffect.DebuffImmune(), new BattleEffect.DebuffImmune()),
        ];
        Modded(rules =>
        {
            foreach (var boss in new[] { false, true })
            {
                var (hero, foe) = (Hero(["Mod Brew"]), Foe(traits: new() { Boss = boss }));
                var table = new Table(rules, hero, foe);
                table.Use("Mod Brew", foe);
                Assert.Equal(kinds.Select(kind => boss ? kind.Half : kind.Whole), foe.Effects.Select(timed => timed.Effect));
            }
        }, "poison", [.. kinds.Select(kind => new Brewed(kind.Type, kind.More))]);

        // A race's name isn't compared by an effect itself: a list has no value of its own. Its bearer is hurt more, by it alone.
        Modded(rules =>
        {
            var (hero, foe) = (Hero(["Mod Brew"], race: "human"), Foe());
            var table = new Table(rules, hero, foe);
            table.Use("Mod Brew", foe);
            var races = Has<BattleEffect.RaceDamageTakenPercent>(foe);
            Assert.Equal(("human orc", 9.0), (string.Join(' ', races.Races), races.Amount));
            var ward = Has<BattleEffect.ResistancePercent>(foe);
            Assert.Equal(("fire ice", -9.0), (string.Join(' ', ward.Elements), ward.Amount));
        }, "poison", new Brewed("incoming-race-damage-percent", "\"raceIds\": [\"human\", \"orc\"], \"amount\": 9"), new Brewed("element-resistance-percent", "\"elements\": [\"fire\", \"ice\"], \"amount\": -9"));

        // Each limit a brew's percentage on spells has, it has in a battle too, its elements in any case (GM7 step A7).
        Modded(rules =>
        {
            var (hero, foe) = (Hero(["Mod Brew"]), Foe());
            var table = new Table(rules, hero, foe);
            table.Use("Mod Brew", foe);
            var (power, cost) = (Has<BattleEffect.SpellPowerPercent>(foe), Has<BattleEffect.SpellCostPercent>(foe));
            Assert.Equal((9, new SpellScope { Element = "fire", MaxTier = 4, Categories = ["damage", "support"], ExcludeElement = "ice" }), (power.Amount, power.Spells));
            Assert.Equal((-9, new SpellScope { Element = "fire", NamePrefix = "great", MinTier = 2, MaxTier = 4, SummonOnly = true, Categories = ["summon"], ExcludeElement = "ice" }), (cost.Amount, cost.Spells));
            Assert.Equal(new BattleEffect.SpellDamageTakenPercent(9, "fire"), Has<BattleEffect.SpellDamageTakenPercent>(foe));
        }, "poison", new Brewed("spell-power-percent", "\"element\": \"Fire\", \"amount\": 9, \"maxTier\": 4, \"categories\": [\"damage\", \"support\"], \"excludeElement\": \"Ice\""),
            new Brewed("spell-cost-percent", "\"amount\": -9, \"element\": \"Fire\", \"namePrefix\": \"Great\", \"minTier\": 2, \"maxTier\": 4, \"summonOnly\": true, \"categories\": [\"summon\"], \"excludeElement\": \"Ice\""),
            new Brewed("incoming-spell-damage-percent", "\"element\": \"Fire\", \"amount\": 9"));

        // What is healed, restored and cured at once is halved too, and what follows an effect with its turns; roots aren't,
        // and one cure is one. A stun lasts as long as it says.
        Modded(rules =>
        {
            foreach (var boss in new[] { false, true })
            {
                double Of(double whole) => boss ? Math.Ceiling(whole / 2) : whole;
                var (hero, foe) = (Hero(["Mod Brew"]), Foe(traits: new() { Boss = boss }));
                var table = new Table(rules, hero, foe);
                Hurt(foe, 1);
                foe.Sheet = foe.Sheet with { Mana = 0 };
                Bear(foe, [.. Enumerable.Range(0, 5).Select(i => For(9, new BattleEffect.AccuracyFlat(-1), $"harm:{i}"))]);
                var happened = table.Use("Mod Brew", foe, [.. Enumerable.Repeat(0.0, (int)Of(3)), 0]);
                // An enemy is healed a fifth.
                Assert.Equal(1 + Math.Floor(Math.Floor(Of(11) + foe.MaxHp!.Value * Of(5) / 100) / 5), foe.Sheet.Hp);
                Assert.Equal(Math.Floor(Of(21) + foe.MaxMana!.Value * Of(5) / 100), foe.Sheet.Mana);
                Assert.Equal((5 - Of(3), 3.0), (foe.Effects.Count(timed => timed.Effect is BattleEffect.AccuracyFlat), foe.Waiting.Roots));
                Assert.Equal(foe.Turns + (int)Of(5), foe.Effects.Single(timed => timed.Effect is BattleEffect.Stun).Ends);
                // Two effects of one, and after them one toll.
                var both = foe.Effects.Where(timed => timed.Effect is BattleEffect.WeaponDamagePercent or BattleEffect.SpellDamagePercent).ToList();
                Assert.Equal([new BattleEffect.WeaponDamagePercent(-Of(7), false), new BattleEffect.SpellDamagePercent(-Of(7))], both.Select(timed => timed.Effect));
                Assert.Equal([new Aftermath(new BattleEffect.AccuracyPercent(-Of(9)), (int)Of(3))], both[0].Aftermath);
                Assert.Empty(both[1].Aftermath);
            }
        }, "poison", new Brewed("heal", "\"amount\": 11, \"maxPercent\": 5", Lasts: false), new Brewed("restore-mana", "\"amount\": 21, \"maxPercent\": 5", Lasts: false),
            new Brewed("cure", "\"amount\": 3", Lasts: false), new Brewed("root-ap", "\"amount\": 3", Lasts: false), new Brewed("stun-chance", "\"amount\": 100", Turns: 5),
            new Brewed("outgoing-attack-damage-percent", "\"attackKinds\": [\"melee\", \"spell\"], \"amount\": -7", Aftermath: "{ \"effect\": { \"$type\": \"effect.weapon-hit-percent\", \"amount\": -9 }, \"durationTurns\": 3 }"));

        // A potion that harms every enemy, and one for its drinker alone.
        Modded(rules =>
        {
            var (hero, friend, foe, second) = (Hero(["Mod Brew"]), Friend(), Foe(), Foe(id: "second"));
            var table = new Table(rules, hero, friend, foe, second);
            Assert.Null(table.Use("Mod Brew", friend).OfType<ItemUsed>().Single().Target);
            Assert.Equal((1, 0, 1, 1), (hero.Effects.Count, friend.Effects.Count, foe.Effects.Count, second.Effects.Count));
            Assert.Equal((new BattleEffect.CritChancePoints(5), new BattleEffect.CritChancePoints(-5)), (hero.Effects[0].Effect, foe.Effects[0].Effect));
        }, "potion", new Brewed("crit-chance-percent", "\"amount\": 5", "self"), new Brewed("crit-chance-percent", "\"amount\": -5", "all-enemies"));
    }

    // An effect of a mod's item: its kind and that one's fields, who receives it, for how long and what follows.
    sealed record Brewed(string Type, string More, string Recipient = "target", bool Lasts = true, int Turns = 3, string Aftermath = "");

    // The game's rules with one more item, as a mod may have it.
    static void Modded(Action<BattleRules> check, string use, params Brewed[] effects)
    {
        var folder = Directory.CreateTempSubdirectory("statventure-battle-");
        try
        {
            var types = string.Join(", ", effects.Select(effect => effect.Type).Distinct().Where(type => type != "weapon-hit-percent").Select(type => $"\"effect.{type}\": {(type is "turn-start-restore-percent" or "spell-power-percent" or "spell-cost-percent" or "element-resistance-percent" ? 2 : 1)}"));
            var applied = effects.Select(effect => $$"""{ "effect": { "$type": "effect.{{effect.Type}}"{{(effect.More.Length > 0 ? ", " + effect.More : "")}} }, "recipient": "{{effect.Recipient}}"{{(effect.Lasts ? $", \"durationTurns\": {effect.Turns}" : "")}}, "aftermath": [{{effect.Aftermath}}] }""");
            var path = Path.Combine(folder.FullName, "data", "items", "consumables", Id("Mod Brew") + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, $$"""
                { "$types": { "item.consumable": 1, "effect.applied": 1, "effect.aftermath": 1, "effect.weapon-hit-percent": 1, "effect": 3, {{types}} }, "name": "Mod Brew", "rarity": "common", "description": "A brew.",
                  "priceSilver": 1, "use": "{{use}}", "effects": [ {{string.Join(", ", applied)}} ], "order": 9999 }
                """);
            using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(folder.FullName)]);
            check(new(ItemRules.Load(data), OldScenes.Rules.Sheets));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    // The hero's side with a trap laid by the hero (around the friend if so), and it is the foe's turn.
    static Table Laid(string trap, Fighter hero, Fighter friend, Fighter foe, bool aroundFriend = false, params Fighter[] more)
    {
        hero.Sheet = hero.Sheet with { Gear = hero.Sheet.GearOrEmpty with { Items = [Id(trap), .. hero.Sheet.GearOrEmpty.Items] } };
        var table = new Table([hero, friend, foe, .. more]);
        table.Use(trap, aroundFriend ? friend : hero);
        table.Do(battle => battle.EndTurn());
        table.Do(battle => battle.EndTurn(), foe.Sheet.GearOrEmpty.Equipment.Artifact1 is null ? [] : [0]);
        Assert.Equal(foe, table.Battle.Current);
        return table;
    }

    static ActorEquipment Armed(bool ranged = false) => new() { PrimaryHand = ranged ? Longbow : Sword };

    static double Bitten(Table table, Fighter foe, double percent, double cap) =>
        CombatRules.Damage(CombatRules.TrapDamage(foe.MaxHp!.Value, cap, percent), table.Battle.ValuesOf(foe).Armor);

    [Fact]
    public void ASpringTrapGuardsTheWholeSideAgainstMelee()
    {
        // The one around the hero bites whoever strikes the friend, once; hit or miss.
        foreach (var miss in new[] { false, true })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
            var table = Laid("Spring Trap", hero, friend, foe);
            var happened = miss ? table.Do(battle => battle.Attack(friend), 0.999) : table.Strike(friend);
            Assert.Equal(miss ? 1 : 0, happened.OfType<StrikeMissed>().Count());
            Assert.Equal(new TrapSprung("hero", "foe", TrapKind.Spring, new(CauseKind.Effect, "trap:Spring", "Spring Trap")), Assert.Single(happened.OfType<TrapSprung>()));
            var lost = Assert.Single(Losses(happened, "foe"));
            Assert.Equal((Bitten(table, foe, 10, 20), "hero", "physical"), (lost.Amount, lost.By, lost.Element));
            Assert.Empty(hero.Effects);
            Assert.Empty(Losses(table.Strike(friend), "foe"));
        }

        // The target's own goes first; the other's waits.
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
            var table = Laid("Spring Trap", hero, friend, foe);
            Bear(friend, new TimedEffect("trap:Spring", "Spring Trap", new BattleEffect.Trap(TrapKind.Spring, 10, 20)));
            Assert.Equal("friend", Assert.Single(table.Strike(friend).OfType<TrapSprung>()).Fighter);
            Assert.Equal((1, 0), (hero.Effects.Count, friend.Effects.Count));
        }

        // Its bearer's artifacts and side add to what it does, as to all else.
        {
            var (hero, friend, foe) = (Hero(worn: new() { Artifact1 = Artifact("banner-of-kings") }), Friend(), Foe(Armed()));
            var table = Laid("Spring Trap", hero, friend, foe);
            var percent = table.Battle.ArtifactDamagePercent(hero, foe);
            Assert.True(percent > 0);
            Assert.Equal(Math.Floor(Bitten(table, foe, 10, 20) * (1 + percent / 100)), Losses(table.Strike(hero), "foe").Single().Amount);
        }

        // A shot doesn't step into it.
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed(ranged: true)));
            var table = Laid("Spring Trap", hero, friend, foe);
            Assert.Empty(table.Do(battle => battle.Attack(hero), 0, 0.999).OfType<TrapSprung>());
            Assert.Single(hero.Effects);
        }
    }

    [Fact]
    public void ASentryTrapStrikesWhoeverAttacksItsBearer()
    {
        foreach (var kind in new[] { "blow", "shot", "miss", "spell" })
        {
            var (hero, friend, foe) = (Hero(), Friend(), kind == "spell" ? Starry() : Foe(Armed(kind == "shot")));
            hero.Sheet = hero.Sheet with { Gear = hero.Sheet.GearOrEmpty with { Items = [Id("Sentry Trap")] } };
            var table = new Table(hero, friend, foe);
            // Around the friend: an attack on the hero leaves it alone.
            table.Use("Sentry Trap", friend);
            Assert.Equal((0, 1), (hero.Effects.Count, friend.Effects.Count));
            table.Do(battle => battle.EndTurn());
            IReadOnlyList<BattleEvent> happened;
            if (kind == "spell")
                happened = table.Do(battle => battle.EndTurn(), 0.5);
            else
            {
                table.Do(battle => battle.EndTurn());
                Assert.Empty(table.Do(battle => battle.Attack(hero), 0, 0.999).OfType<TrapSprung>());
                happened = kind == "miss" ? table.Do(battle => battle.Attack(friend), 0.999) : table.Do(battle => battle.Attack(friend), 0, 0.999);
            }
            Assert.Equal(new TrapSprung("friend", "foe", TrapKind.Sentry, new(CauseKind.Effect, "trap:Sentry", "Sentry Trap")), Assert.Single(happened.OfType<TrapSprung>()));
            // Its bearer has the credit.
            var lost = Assert.Single(Losses(happened, "foe"));
            Assert.Equal((Bitten(table, foe, 10, 25), "friend"), (lost.Amount, lost.By));
            Assert.Empty(friend.Effects);
        }
    }

    [Fact]
    public void ARuneTurnsAPartOfAShotOrASpellBack()
    {
        // A shot: a tenth is prevented, and that part strikes back through the shooter's Armor. The outlook knows (fault 24).
        var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed(ranged: true), strength: 300));
        foe.Sheet = foe.Sheet with { Attributes = AttributeSet.From(key => key switch { AttributeKeys.Speed => 61, AttributeKeys.Vitality => 600, _ => 300 }) };
        var table = Laid("Spell Rune Trap", hero, friend, foe);
        var foreseen = table.Battle.OutlookOf(foe, hero)[0].Damage;
        Assert.True(hero.Effects.Count == 1 && table.Battle.OutlookOf(foe, friend)[0].Damage > foreseen);
        var happened = table.Do(battle => battle.Attack(hero), 0, 0.999);
        var kept = Assert.Single(happened.OfType<DamageSoftened>());
        var landed = Losses(happened, "hero").Single().Amount;
        Assert.Equal((foreseen, new Cause(CauseKind.Effect, "trap:SpellRune", "Spell Rune Trap")), (landed, kept.Cause));
        Assert.Equal(Math.Floor((landed + kept.Amount) * 0.9), landed);
        var back = Assert.Single(Losses(happened, "foe"));
        Assert.Equal((CombatRules.Damage(kept.Amount, table.Battle.ValuesOf(foe).Armor), "hero"), (back.Amount, back.By));
        Assert.True(kept.Amount > back.Amount);
        Assert.Empty(hero.Effects);

        // Nothing comes through: there is nothing to turn back, and it waits.
        (hero, friend, foe) = (Hero(), Friend(), Foe(Armed(ranged: true)));
        table = Laid("Spell Rune Trap", hero, friend, foe);
        Bear(hero, For(99, new BattleEffect.ResistancePercent([], 100)));
        Assert.Empty(table.Do(battle => battle.Attack(hero), 0, 0.999).OfType<TrapSprung>());
        Assert.Equal(2, hero.Effects.Count);

        // A star too. Not a blow, and not a shot at another.
        (hero, friend, foe) = (Hero(["Spell Rune Trap"]), Friend(), Starry());
        table = new(hero, friend, foe);
        table.Use("Spell Rune Trap");
        table.Do(battle => battle.EndTurn());
        Assert.Equal(TrapKind.SpellRune, Assert.Single(table.Do(battle => battle.EndTurn(), 0).OfType<TrapSprung>()).Trap);
        (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
        table = Laid("Spell Rune Trap", hero, friend, foe);
        Assert.Equal(table.Battle.OutlookOf(foe, friend)[0].Damage, table.Battle.OutlookOf(foe, hero)[0].Damage);
        Assert.Empty(table.Strike(hero).OfType<TrapSprung>());
        Assert.Single(hero.Effects);
    }

    [Fact]
    public void AShooterFelledByItsOwnShotStrikesNoMore()
    {
        // What a rune sends back fells it; the shot has struck already. An arrow's rain falls no more, and nobody steps into the
        // next trap (GM5-7).
        var worn = new ActorEquipment { PrimaryHand = Longbow, Artifact1 = Artifact("arrowtip-rain") };
        var (hero, friend, foe) = (Hero(), Friend(), Foe(worn, strength: 300));
        var table = new Table(hero, friend, foe, Foe(id: "second"));
        Bear(hero, new TimedEffect("trap:SpellRune", "Spell Rune Trap", new BattleEffect.Trap(TrapKind.SpellRune, 10)), new TimedEffect("trap:Sentry", "Sentry Trap", new BattleEffect.Trap(TrapKind.Sentry, 10, 25)));
        table.Do(battle => battle.EndTurn());
        table.Do(battle => battle.EndTurn());
        Hurt(foe, 1);
        var happened = table.Do(battle => battle.Attack(hero), 0, 0.999, NoArtifact);
        Assert.Equal(new Fell("foe", "hero"), Assert.Single(happened.OfType<Fell>()));
        Assert.Single(Losses(happened, "hero"));
        Assert.Empty(Losses(happened, "friend"));
        Assert.Single(Losses(happened, "foe"));

        // Nor does a Moneyshot's fifth attack pay out to the others.
        (hero, friend, foe) = (Hero(), Friend(), Foe(new() { PrimaryHand = Moneyshot }, strength: 300));
        table = Laid("Spell Rune Trap", hero, friend, foe);
        foe.Tally = foe.Tally with { CountedAttacks = 4 };
        Hurt(foe, 1);
        happened = table.Do(battle => battle.Attack(hero), 0, 0.999, NoArtifact);
        Assert.Single(happened.OfType<PowerReleased>());
        Assert.Equal(new Fell("foe", "hero"), Assert.Single(happened.OfType<Fell>()));
        Assert.Empty(Losses(happened, "friend"));
    }

    [Fact]
    public void ATripwireAndANetCatchWhoeverComesNear()
    {
        foreach (var (trap, kind) in new[] { ("Tripwire", TrapKind.Tripwire), ("Weighted Net", TrapKind.WeightedNet) })
        {
            foreach (var way in new[] { "blow", "miss", "shot", "missed shot", "at another" })
            {
                var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed(way.EndsWith("shot"))));
                var table = Laid(trap, hero, friend, foe);
                var happened = table.Do(battle => battle.Attack(way == "at another" ? friend : hero), way.StartsWith("miss") ? [0.999] : [0, 0.999]);
                var caught = way is "blow" or "miss";
                Assert.Equal(caught ? [kind] : [], happened.OfType<TrapSprung>().Select(sprung => sprung.Trap));
                Assert.Equal(caught ? 0 : 1, hero.Effects.Count);
                if (!caught)
                    continue;
                if (kind == TrapKind.Tripwire)
                {
                    // Two points (GM5-193): of 5 AP one attack less.
                    Assert.Equal(new LossAwaits("foe", 2, ActionPointLoss.Traps, new(CauseKind.Effect, "trap:Tripwire", "Tripwire")), happened[^1]);
                    // It adds to a stagger.
                    foe.Waiting = foe.Waiting with { Stagger = 2 };
                    table.UntilTurnOf(foe);
                    Assert.Equal((1.0, WaitingLosses.None), (table.Battle.ActionPoints, foe.Waiting));
                }
                else
                {
                    var stun = Assert.IsType<EffectBegan>(happened[^1]).Effect;
                    Assert.Equal(("Stunned", typeof(BattleEffect.Stun), "hero"), (stun.Name, stun.Effect.GetType(), stun.By));
                    // The foe's next turn is lost, and only that.
                    var turns = foe.Turns;
                    Assert.Equal(new TurnLost("foe"), Assert.Single(table.UntilTurnOf(foe).OfType<TurnLost>()));
                    Assert.Equal(turns + 2, foe.Turns);
                }
            }
        }
    }

    [Fact]
    public void AStarStepsIntoNothing()
    {
        // A spell comes from afar: it sets off no wire, no net and no Spring Trap.
        var (hero, foe) = (Hero(), Starry());
        var table = new Table(hero, foe);
        Bear(hero, [.. new[] { TrapKind.Spring, TrapKind.Tripwire, TrapKind.WeightedNet }.Select(kind => new TimedEffect($"trap:{kind}", kind.ToString(), new BattleEffect.Trap(kind, 1, 1)))]);
        var happened = table.Do(battle => battle.EndTurn(), 0);
        Assert.Single(Losses(happened, "hero"));
        Assert.Empty(happened.OfType<TrapSprung>());
        Assert.Equal(3, hero.Effects.Count);
    }

    [Fact]
    public void ATrapsHarmIsRefusedLikeAnyOther()
    {
        // An Elixir of the Unbroken keeps every negative effect off; the old game's still lost its Action Points to a wire. The
        // steadfast keep their footing as their turn starts, and tear out of a net at once.
        foreach (var kept in new BattleEffect[] { new BattleEffect.DebuffImmune(), new BattleEffect.Steadfast() })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
            var table = Laid("Weighted Net", hero, friend, foe);
            Bear(foe, For(9, kept));
            Assert.Equal(new Cause(CauseKind.Effect, "trap:WeightedNet", "Weighted Net"), Assert.IsType<EffectRefused>(table.Strike(hero)[^1]).Cause);
            Assert.Single(foe.Effects);

            (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
            table = Laid("Tripwire", hero, friend, foe);
            Bear(foe, For(9, kept));
            var happened = table.Strike(hero);
            var immune = kept is BattleEffect.DebuffImmune;
            Assert.IsType(immune ? typeof(LossRefused) : typeof(LossAwaits), happened[^1]);
            Assert.Equal(new WaitingLosses(Traps: immune ? 0 : 2), foe.Waiting);
            Assert.Equal(immune ? 0 : 1, table.UntilTurnOf(foe).OfType<FootingKept>().Count());
            Assert.Equal(5, table.Battle.ActionPoints);
        }
    }

    [Fact]
    public void SmokeHidesTheSideUntilItsOwnersTurn()
    {
        foreach (var way in new[] { "blow", "shot", "miss", "spell" })
        {
            var (hero, friend, foe) = (Hero(["Smoke Trap"]), Friend(), way == "spell" ? Starry() : Foe(Armed(way == "shot")));
            var fallen = Friend(id: "fallen");
            var table = new Table(hero, friend, fallen, foe);
            Hurt(fallen, 0);
            table.Use("Smoke Trap");
            table.Do(battle => battle.EndTurn());
            if (way != "spell")
                table.Do(battle => battle.EndTurn());
            var happened = way switch
            {
                "spell" => table.Do(battle => battle.EndTurn(), 0),
                "miss" => table.Do(battle => battle.Attack(hero), 0.999),
                _ => table.Do(battle => battle.Attack(hero), 0, 0.999),
            };
            Assert.Equal(new TrapSprung("hero", "foe", TrapKind.Smoke, new(CauseKind.Effect, "trap:Smoke", "Smoke Trap")), Assert.Single(happened.OfType<TrapSprung>()));
            foreach (var hidden in new[] { hero, friend })
                Assert.Equal((new BattleEffect.DefensePercent(DefenseKeys.Evasion, 20), "hero", "hero", null), (hidden.Effects.Single().Effect, hidden.Effects.Single().UntilTurnOf, hidden.Effects.Single().By, hidden.Effects.Single().Ends));
            Assert.Empty(fallen.Effects);
            Assert.Empty(foe.Effects);
            table.Do(battle => battle.EndTurn());
            Assert.Equal((hero, 0, 0), (table.Battle.Current, hero.Effects.Count, friend.Effects.Count));
        }

        // Its owner fallen, it lifts from each ally as their own turn starts.
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
            var table = Laid("Smoke Trap", hero, friend, foe);
            table.Strike(hero);
            Hurt(hero, 0);
            Assert.Single(friend.Effects);
            table.Do(battle => battle.EndTurn());
            Assert.Equal((friend, 0), (table.Battle.Current, friend.Effects.Count));
        }
    }

    [Fact]
    public void TwoSmokesEachHaveTheirOwner()
    {
        // The hero's and the friend's hide both of them, and each lifts as its own owner's turn starts.
        var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
        var table = Laid("Smoke Trap", hero, friend, foe);
        Bear(friend, new TimedEffect("trap:Smoke", "Smoke Trap", new BattleEffect.Trap(TrapKind.Smoke, 20)));
        table.Strike(hero);
        table.Strike(friend);
        Assert.Equal((2, 2), (hero.Effects.Count, friend.Effects.Count));
        table.Do(battle => battle.EndTurn());
        Assert.Equal((hero, "friend", "friend"), (table.Battle.Current, hero.Effects.Single().UntilTurnOf, friend.Effects.Single().UntilTurnOf));
        table.Do(battle => battle.EndTurn());
        Assert.Equal((friend, 0, 0), (table.Battle.Current, hero.Effects.Count, friend.Effects.Count));
    }

    [Fact]
    public void AFrostGlyphSlowsWhoeverCasts()
    {
        // A blow, a shot leave it; a star doesn't, also where a barrier takes all of it. Two whole turns of the caster's.
        foreach (var ranged in new[] { false, true })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed(ranged)));
            Assert.Empty(Laid("Frost Glyph", hero, friend, foe).Do(battle => battle.Attack(hero), 0, 0.999).OfType<TrapSprung>());
            Assert.Single(hero.Effects);
        }
        {
            var (hero, friend, foe) = (Hero(["Frost Glyph"]), Friend(), Starry());
            var table = new Table(hero, friend, foe);
            table.Use("Frost Glyph");
            hero.Barrier = 1e6;
            table.Do(battle => battle.EndTurn());
            var (speed, hp) = (table.Battle.ValuesOf(foe).Attributes.Speed, hero.Sheet.Hp);
            // Cast as its turn starts, that is the first of the two (GM5-16), as in the old game.
            var happened = table.Do(battle => battle.EndTurn(), 0);
            Assert.Equal((TrapKind.FrostGlyph, hp), (Assert.Single(happened.OfType<TrapSprung>()).Trap, hero.Sheet.Hp));
            var slow = Assert.Single(foe.Effects);
            Assert.Equal((new BattleEffect.AttributePercent(AttributeKeys.Speed, -25), "Frost Glyph", "hero", foe.Turns + 2), (slow.Effect, slow.Name, slow.By, slow.Ends));
            Assert.True(table.Battle.ValuesOf(foe).Attributes.Speed < speed);
        }
        // Whoever nothing harms isn't slowed, and it is told.
        {
            var (hero, friend, foe) = (Hero(["Frost Glyph"]), Friend(), Starry());
            var table = new Table(hero, friend, foe);
            table.Use("Frost Glyph");
            Bear(foe, For(9, new BattleEffect.DebuffImmune()));
            table.Do(battle => battle.EndTurn());
            Assert.Equal("Frost Glyph", Assert.Single(table.Do(battle => battle.EndTurn(), 0).OfType<EffectRefused>()).Cause.Name);
        }
    }

    [Fact]
    public void AGravityWellPullsEveryEnemyDown()
    {
        foreach (var way in new[] { "blow", "shot", "miss", "spell" })
        {
            Fighter hero = Hero(["Gravity Well"]), friend = Friend(), foe = way == "spell" ? Starry() : Foe(Armed(way == "shot"));
            Fighter second = Foe(id: "second"), stone = Foe(id: "stone", traits: new() { Inert = true }), fallen = Foe(id: "fallen");
            var table = new Table(hero, friend, foe, second, stone, fallen);
            table.Use("Gravity Well");
            Hurt(fallen, 0);
            table.Do(battle => battle.EndTurn(), NoArtifact);
            if (way != "spell")
                table.Do(battle => battle.EndTurn());
            var happened = way switch
            {
                "spell" => table.Do(battle => battle.EndTurn(), 0),
                "miss" => table.Do(battle => battle.Attack(hero), 0.999),
                _ => table.Do(battle => battle.Attack(hero), 0, 0.999),
            };
            Assert.Equal(TrapKind.GravityWell, Assert.Single(happened.OfType<TrapSprung>()).Trap);
            Assert.Equal(["foe", "second"], happened.OfType<LossAwaits>().Select(lost => lost.Fighter));
            Assert.Equal((2.0, 0.0, 0.0), (second.Waiting.Traps, stone.Waiting.Traps, fallen.Waiting.Traps));
            // A wire on top of it: both are taken.
            if (way == "blow")
            {
                Bear(hero, new TimedEffect("trap:Tripwire", "Tripwire", new BattleEffect.Trap(TrapKind.Tripwire, 1)));
                table.Strike(hero);
                Assert.Equal(3, foe.Waiting.Traps);
            }
        }
    }

    [Fact]
    public void TheFallensTrapsAreStillAndNobodyFallsTwice()
    {
        // The blow that fells the bearer: its own traps stay unsprung, which bit in the old game; the friend's Spring Trap bites.
        var (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
        var table = Laid("Sentry Trap", hero, friend, foe);
        Bear(friend, new TimedEffect("trap:Spring", "Spring Trap", new BattleEffect.Trap(TrapKind.Spring, 10, 20)));
        Hurt(hero, 1);
        var happened = table.Strike(hero);
        Assert.Equal(("friend", TrapKind.Spring), Assert.Single(happened.OfType<TrapSprung>()) is var sprung ? (sprung.Fighter, sprung.Trap) : default);
        Assert.Equal(new Fell("hero", "foe"), Assert.Single(happened.OfType<Fell>()));

        // One trap fells the attacker: the next goes off, and nothing more happens to it (fault 20), nor is anything refused.
        foreach (var immune in new[] { false, true })
        {
            (hero, friend, foe) = (Hero(), Friend(), Foe(Armed()));
            table = Laid("Spring Trap", hero, friend, foe, more: Foe(id: "second", speed: 1));
            Bear(hero, new TimedEffect("trap:Sentry", "Sentry Trap", new BattleEffect.Trap(TrapKind.Sentry, 10, 25)), new TimedEffect("trap:Tripwire", "Tripwire", new BattleEffect.Trap(TrapKind.Tripwire, 1)),
                new TimedEffect("trap:WeightedNet", "Weighted Net", new BattleEffect.Trap(TrapKind.WeightedNet)));
            if (immune)
                Bear(foe, For(9, new BattleEffect.DebuffImmune()));
            Hurt(foe, 1);
            happened = table.Do(battle => battle.Attack(hero), 0, 0.999, NoArtifact);
            Assert.Equal(new Fell("foe", "hero"), Assert.Single(happened.OfType<Fell>()));
            Assert.Single(Losses(happened, "foe"));
            Assert.Equal((immune ? 1 : 0, WaitingLosses.None, 0), (foe.Effects.Count, foe.Waiting, hero.Effects.Count));
            Assert.DoesNotContain(happened, one => one is EffectRefused or LossRefused or LossAwaits);
        }
    }

    [Fact]
    public void TwoOfAKindGoOffOneAfterTheOther()
    {
        var (hero, foe) = (Hero(["Tripwire", "Tripwire", "Tripwire"], new() { Artifact1 = Artifact("snare-twine"), Artifact2 = Artifact("snare-twine") }), Foe(new() { PrimaryHand = Dagger }));
        var table = new Table(hero, foe);
        table.Use("Tripwire");
        table.Use("Tripwire");
        Assert.Equal(["trap:Tripwire", "trap:Tripwire:2"], hero.Effects.Select(timed => timed.Key));
        table.Do(battle => battle.EndTurn());
        foreach (var left in new[] { 1, 0 })
        {
            Assert.Single(table.Strike(hero).OfType<TrapSprung>());
            Assert.Equal(left, table.Battle.TrapsOf(BattleSide.Party));
        }
        // Both cost the foe two points of its next turn (GM5-193), too many for a blow in it, and that is all there was.
        Assert.Equal(new WaitingLosses(Traps: 4), foe.Waiting);
        table.UntilTurnOf(foe);
        Assert.Equal((1.0, Refusal.TooFewActionPoints), (table.Battle.ActionPoints, table.Battle.WhyNotAttack(hero)));
        table.UntilTurnOf(foe);
        Assert.Empty(table.Strike(hero).OfType<TrapSprung>());
    }

    [Fact]
    public void WhatCuresEverythingGivesBackTheActionPointsThatWait()
    {
        // GM5-22: in the old game they were lost all the same.
        var waiting = new WaitingLosses(1, 2, 1);
        foreach (var (potion, lifts) in new[] { ("Antidote", false), ("Clarity Draught", false), ("Panacea", true), ("Purging Elixir", true) })
            foreach (var poisoned in new[] { false, true })
            {
                var hero = Hero([potion]);
                var table = new Table(hero, Foe());
                hero.Waiting = waiting;
                if (poisoned)
                    Bear(hero, For(9, new BattleEffect.Poison(5)));
                var happened = table.Use(potion, hero, poisoned ? [0] : []);
                Assert.Equal(lifts ? [new LossesLifted("hero", waiting, CauseOf(potion))] : [], happened.OfType<LossesLifted>());
                Assert.Equal((lifts ? WaitingLosses.None : waiting, poisoned ? 1 : 0), (hero.Waiting, happened.OfType<EffectCured>().Count()));
                // Nothing to cure: only where there was nothing at all.
                Assert.Equal(lifts || poisoned ? 0 : 1, happened.OfType<NothingToCure>().Count());
            }
        var (idle, other) = (Hero(["Panacea"]), Foe());
        var told = new Table(idle, other).Use("Panacea", idle);
        Assert.Equal((1, 0), (told.OfType<NothingToCure>().Count(), told.OfType<LossesLifted>().Count()));
    }

    [Fact]
    public void EachHandsBlowSpringsATrap()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe(new() { PrimaryHand = Dagger, OffHand = Dagger }));
        var table = Laid("Tripwire", hero, friend, foe);
        Bear(friend, new TimedEffect("trap:Spring", "Spring Trap", new BattleEffect.Trap(TrapKind.Spring, 10, 20)));
        Bear(hero, new TimedEffect("trap:Spring", "Spring Trap", new BattleEffect.Trap(TrapKind.Spring, 10, 20)));
        var happened = table.Do(battle => battle.Attack(hero), 0, 0.999, 0, 0.999);
        Assert.Equal([("hero", TrapKind.Spring), ("hero", TrapKind.Tripwire), ("friend", TrapKind.Spring)], happened.OfType<TrapSprung>().Select(sprung => (sprung.Fighter, sprung.Trap)));
    }

    [Fact]
    public void ASideHasAsManyTrapsAsWhoeverLaysOneMay()
    {
        var hero = Hero(["Tripwire", "Tripwire", "Sentry Trap", "Smoke Trap"], new() { Artifact1 = Artifact("snare-twine") });
        var (friend, foe) = (Friend(["Spring Trap", "Antidote"]), Foe());
        var table = new Table(hero, friend, foe);
        var battle = table.Battle;
        Assert.Equal((2, 1), (battle.TrapLimitOf(hero), battle.TrapLimitOf(friend)));
        table.Use("Tripwire");
        table.Use("Sentry Trap", friend);
        Assert.Equal((2, 0), (battle.TrapsOf(BattleSide.Party), battle.TrapsOf(BattleSide.Enemies)));
        Assert.Equal(Refusal.TooManyTraps, battle.WhyNotUse(Id("Smoke Trap")));
        // They wait, whatever turns pass.
        for (var turn = 0; turn < 20; turn++)
            table.UntilTurnOf(hero);
        Assert.Equal(2, battle.TrapsOf(BattleSide.Party));
        table.Do(it => it.EndTurn());
        // The friend may lay but one: with two there it can't, and what isn't a trap doesn't ask.
        Assert.Equal((friend, Refusal.TooManyTraps, null), (battle.Current, battle.WhyNotUse(Id("Spring Trap")), battle.WhyNotUse(Id("Antidote"), friend)));
        table.UntilTurnOf(hero);
        // What the fallen had around them counts no more.
        Hurt(friend, 0);
        Assert.Equal((1, null), (battle.TrapsOf(BattleSide.Party), battle.WhyNotUse(Id("Smoke Trap"))));
        // A second of a kind around the same one waits beside the first, which it replaced in the old game (GM5-23).
        table.Use("Tripwire");
        Assert.Equal((2, 1), (battle.TrapsOf(BattleSide.Party), hero.Sheet.Gear!.Items.Count(item => item.StartsWith("consumable-"))));

        // A race that is good with traps, as a mod may have one.
        var trappers = SheetCases.ShippedRaces.Select(entry => entry.Id != "human" ? entry
            : entry with { Race = entry.Race with { Passive = entry.Race.Passive with { Effects = [.. entry.Race.Passive.Effects, new TrapLimitFlat { Amount = 2 }] } } });
        var modded = new Battle(new(ItemRulesTests.Rules, SheetContext.Plain.WithRaces(trappers)), [Hero(race: "human"), Hero(race: "orc", id: "other")]);
        Assert.Equal((3, 1), (modded.TrapLimitOf(modded.Fighters[0]), modded.TrapLimitOf(modded.Fighters[1])));
    }

    [Fact]
    public void AnEnemyMayUseWhatItCarries()
    {
        // The same rules for whoever has the turn: its own side is the other one.
        var (hero, foe) = (Hero(), Foe(pack: ["Toxic Vial", "Potion of Health"]));
        var table = new Table(hero, foe);
        table.Do(battle => battle.EndTurn());
        Assert.Equal((Refusal.NoTarget, null, Refusal.NoTarget, null), (table.Battle.WhyNotUse(Id("Toxic Vial"), foe), table.Battle.WhyNotUse(Id("Toxic Vial"), hero),
            table.Battle.WhyNotUse(Id("Potion of Health"), hero), table.Battle.WhyNotUse(Id("Potion of Health"), foe)));
        table.Use("Toxic Vial", hero);
        Assert.Equal("foe", Assert.Single(hero.Effects).By);
        // And its potion heals it a fifth.
        Hurt(foe, 1);
        table.Use("Potion of Health", foe);
        Assert.Equal(1 + Math.Floor((50 + foe.MaxHp!.Value * 0.15) / 5), foe.Sheet.Hp);
    }
}
