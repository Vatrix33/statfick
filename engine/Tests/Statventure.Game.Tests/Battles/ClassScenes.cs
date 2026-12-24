using System.Runtime.CompilerServices;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// Fighters with classes made up for one rule, and battles of them, for the tests by hand (GM5 step A8). Everybody is of level 40 and
/// has 50 of each attribute, but for Speed and Vitality, and no Armor, so a blow does the power it has.
/// </summary>
static class ClassScenes
{
    public const string Sword = "weapon-forged-longsword-30-abdam-hfoak-hfque-s0", Dagger = "weapon-forged-dagger-30-abdam-hfoak-hfque-s0", Rapier = "weapon-forged-rapier-30-abdam-hfoak-hfque-s0",
        Greatsword = "weapon-forged-greatsword-30-abdam-hfoak-hfque-s0", Bow = "weapon-forged-longbow-30-rtrei-bboak-elelv-s0", Staff = "weapon-forged-quarterstaff-30-hmbir-hfoak-x-s0";
    public const string Plate = "armor-forged-full-plate-30-hmdws-hmraw-hmraw-s0", Leather = "armor-forged-leather-armor-30-hmbor-abraw-abraw-s0", Buckler = "armor-forged-buckler-30-hfbor-hmste-hmraw-s0";

    static readonly ConditionalWeakTable<ActorSheet, ClassKit> Kits = [];

    /// <summary>The shipped game's rules, with each fighter's own classes.</summary>
    public static BattleRules Rules { get; } = RulesWith();

    /// <summary>The same in some world, with some creatures to call.</summary>
    public static BattleRules RulesWith(Func<string, bool>? world = null, params Creature[] creatures) => new(OldScenes.Rules.Items, OldScenes.Rules.Sheets)
    {
        Classes = sheet => Kits.TryGetValue(sheet, out var kit) ? kit : ClassKit.None, World = world ?? (_ => false),
        Creatures = () => creatures, Creature = id => creatures.FirstOrDefault(creature => creature.Id == id),
        Elements = BattleElementsRecordTests.Game,
    };

    public static Fighter One(string id, BattleSide side, int speed, ClassKit? kit = null, ActorEquipment? worn = null, string? race = null, int level = 40, string? summonedBy = null, FighterTraits? traits = null, Purse? purse = null)
    {
        worn ??= new();
        var sheet = ActorRules.Settle(new ActorSheet
        {
            Race = race, Level = level, Hp = int.MaxValue, Mana = int.MaxValue, Purse = purse ?? new(),
            Attributes = AttributeSet.From(key => key switch { AttributeKeys.Speed => speed, AttributeKeys.Vitality => 600, _ => 50 }),
            Gear = new() { Equipment = worn, Items = [.. EquipmentSlots.All.Select(slot => worn[slot]).OfType<string>().Distinct()] },
        }, Rules.Sheets);
        if (kit is not null)
            Kits.AddOrUpdate(sheet, kit);
        // Nobody leaves loot, whose draws are BattleRewardsTests'.
        return new(id, id, side, sheet) { Traits = (traits ?? new()) with { BaseArmor = 0, Boss = true, Bounty = new() { Keeps = sheet.Gear!.Items } }, SummonedBy = summonedBy };
    }

    public static Fighter Hero(ClassKit? kit = null, ActorEquipment? worn = null, string? race = null, int speed = 60, Purse? purse = null) =>
        One("hero", BattleSide.Party, speed, kit, worn ?? new() { PrimaryHand = Sword }, race, purse: purse);

    public static Fighter Friend(ClassKit? kit = null, string id = "friend", string? summonedBy = null, string? race = null, ActorEquipment? worn = null, int speed = 30) =>
        One(id, BattleSide.Party, speed, kit, worn, race, summonedBy: summonedBy);

    public static Fighter Foe(ClassKit? kit = null, string id = "foe", string? race = null, ActorEquipment? worn = null, int level = 40, int speed = 40, string? summonedBy = null) =>
        One(id, BattleSide.Enemies, speed, kit, worn, race, level, summonedBy);

    /// <summary>The fighter with these in its pack too, before its battle takes it in.</summary>
    public static Fighter Carrying(Fighter fighter, params string[] items)
    {
        var kit = Rules.Classes(fighter.Sheet);
        fighter.Sheet = fighter.Sheet with { Gear = fighter.Sheet.GearOrEmpty with { Items = [.. fighter.Sheet.GearOrEmpty.Items, .. items] } };
        Kits.AddOrUpdate(fighter.Sheet, kit);
        return fighter;
    }

    /// <summary>A battle that has begun, without a draw.</summary>
    public static ClassTable Begun(params Fighter[] fighters)
    {
        var table = new ClassTable(fighters);
        table.Begin();
        return table;
    }

    /// <summary>The draws of a blow that hits and isn't critical, and of one that misses.</summary>
    public static double[] Lands => [0, 0.999];
    public static double[] Misses => [0.9999];

    // ---------- Classes ----------

    /// <summary>One passive with these effects, for its bearer.</summary>
    public static ClassKit Kit(params Effect[] effects) => new() { Passives = [new() { Id = "test:passive", Name = "Passive", Effects = [.. effects.Select(effect => new StandingEffect { Effect = effect })] }] };

    /// <summary>One passive with an effect that reaches others.</summary>
    public static ClassKit Aura(string recipient, Effect effect, params string[] races) =>
        new() { Passives = [new() { Id = "test:aura", Name = "Aura", Effects = [new() { Effect = effect, Recipient = recipient, Races = races }] }] };

    /// <summary>One passive that does something at a moment.</summary>
    public static ClassKit When(string moment, params AppliedEffect[] effects) =>
        new() { Passives = [new() { Id = "test:passive", Name = "Passive", Triggers = [new() { When = moment, Effects = effects }] }] };

    /// <summary>These skills.</summary>
    public static ClassKit Skills(params ClassSkill[] skills) => new() { Skills = skills };

    /// <summary>A skill that does these things as it is used, on an enemy if one of them is for one.</summary>
    public static ClassSkill Does(params AppliedEffect[] effects) => new()
    {
        Id = "test:skill", Name = "Skill", ClassId = "test", Triggers = [new() { Effects = effects }],
        Target = effects.Any(applied => applied.Recipient == AppliedEffect.Target) ? ClassSkill.Enemy : effects.Any(applied => applied.Recipient == AppliedEffect.FriendlyTarget) ? ClassSkill.Ally : "",
    };

    /// <summary>A skill that runs for some attacks or turns, and while it does this stands.</summary>
    public static ClassSkill Runs(int attacks, int turns, params Effect[] effects) =>
        new() { Id = "test:skill", Name = "Skill", ClassId = "test", Attacks = attacks, Turns = turns, Effects = [.. effects.Select(effect => new StandingEffect { Effect = effect })] };

    public static AppliedEffect To(string recipient, Effect effect, int? turns = null) => new() { Effect = effect, Recipient = recipient, DurationTurns = turns };
    public static AppliedEffect Self(Effect effect, int? turns = null) => To(AppliedEffect.Self, effect, turns);
    public static AppliedEffect Target(Effect effect, int? turns = null) => To(AppliedEffect.Target, effect, turns);

    // ---------- Asking ----------

    public static double Power(Battle battle, Fighter fighter) => battle.NumbersOf(fighter, battle.LoadoutOf(fighter).Primary).Power;
    public static List<HpLost> Losses(IEnumerable<BattleEvent> happened, string id) => [.. happened.OfType<HpLost>().Where(lost => lost.Fighter == id)];

    public static void Hurt(Fighter fighter, double hp) => fighter.Sheet = fighter.Sheet with { Hp = (int)hp };
    public static TimedEffect For(int ends, BattleEffect effect, string key = "test") => new(key, "Test", effect) { Ends = ends };
}

/// <summary>A battle whose draws are given with what is done: whatever takes more or fewer of them fails.</summary>
sealed class ClassTable
{
    readonly Queue<double> _draws = new();

    public ClassTable(params Fighter[] fighters) : this(ClassScenes.Rules, fighters) { }

    public ClassTable(BattleRules rules, params Fighter[] fighters) : this(rules, null, fighters) { }

    public ClassTable(BattleRules rules, BattleWeather? weather, params Fighter[] fighters)
    {
        Battle = new(rules, fighters, () => _draws.Dequeue(), weather);
        foreach (var fighter in fighters)
            fighter.NaturalArmor = 0;
    }

    public Battle Battle { get; }

    /// <summary>Begins the battle; gives what happened.</summary>
    public IReadOnlyList<BattleEvent> Begin(params double[] draws) => Do(battle => battle.Start(), draws);

    public IReadOnlyList<BattleEvent> Do(Func<Battle, IReadOnlyList<BattleEvent>> action, params double[] draws)
    {
        foreach (var draw in draws)
            _draws.Enqueue(draw);
        var happened = action(Battle);
        Assert.Empty(_draws);
        return happened;
    }

    public IReadOnlyList<BattleEvent> Use(Fighter? target = null, params double[] draws) => Do(battle => battle.UseSkill("test:skill", target), draws);

    /// <summary>What an attack does to its target: it hits and isn't critical, unless other draws are given.</summary>
    public double Blow(Fighter target, params double[] draws) =>
        ClassScenes.Losses(Do(battle => battle.Attack(target), draws.Length > 0 ? draws : ClassScenes.Lands), target.Id).Sum(lost => lost.Amount);

    /// <summary>Ends turns until it is this fighter's (again).</summary>
    public List<BattleEvent> UntilTurnOf(Fighter fighter, params double[] draws)
    {
        var happened = new List<BattleEvent>();
        Do(battle =>
        {
            for (var turn = 0; turn < 100; turn++)
            {
                happened.AddRange(battle.EndTurn());
                if (battle.Current == fighter)
                    return happened;
            }
            throw new InvalidOperationException($"{fighter.Id} never has a turn");
        }, draws);
        return happened;
    }
}
