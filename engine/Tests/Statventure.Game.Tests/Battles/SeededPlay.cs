using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;

namespace Statventure.Game.Tests;

/// <summary>
/// The old game's recorded scenes played on otherwise (GM5 step A11): whoever's turn it is does something it can, chosen by a seed, or
/// what its mind holds best. Classes, summons, companions, thralls and worn things come with the scenes; everybody carries a few things to
/// drink, throw and lay beside, and casts a spell of the elements now and then, though GM7 brings the spells.
/// </summary>
static class SeededPlay
{
    /// <summary>The old modules whose scenes are played.</summary>
    static readonly string[] Modules = ["battle-turns", "battle-blows", "battle-classes", "battle-skills", "battle-items", "battle-rewards", "battle-ai-fights"];

    static readonly string[] Elements = ["fire", "ice", "lightning", "poison", "arcane", "holy", "shadow", "nature", "earth", "water", "wind"];

    static readonly Lazy<IReadOnlyList<Creature>> Beasts = new(() => [.. OldGameReference.Load("battle-skills").Cases[0].Output.EnumerateArray().Select(OldScenes.Creature)]);

    static readonly Lazy<IReadOnlyList<string>> Carried = new(() => [.. ItemRulesTests.Rules.Catalogue.Consumables.Where(one => one.Value.Effects.Count > 0).Select(one => one.Key).Order(StringComparer.Ordinal)]);

    /// <summary>Every <paramref name="nth"/> scene of each module, by its module and name.</summary>
    public static IEnumerable<(string Name, JsonElement Scene)> Scenes(int nth) =>
        from module in Modules
        from one in OldGameReference.Load(module).Cases.Where(one => one.Input.TryGetProperty("party", out _)).Index()
        where one.Index % nth == 0
        select ($"{module} {one.Item.Input.GetProperty("name").GetString()}", one.Item.Input);

    /// <summary>A seed that is the scene's own, whichever others are played.</summary>
    public static int SeedOf(string name) => name.Aggregate(17, (seed, letter) => unchecked(seed * 31 + letter)) & 0xFFFFFF;

    /// <summary>The rules of a scene, the elements' statuses and reactions with them.</summary>
    public static BattleRules RulesOf(JsonElement scene)
    {
        var rules = OldScenes.RulesWith(scene, Beasts.Value);
        return new(rules.Items, rules.Sheets)
        {
            Classes = rules.Classes, Creature = rules.Creature, Creatures = rules.Creatures, World = rules.World, Elements = BattleElementsRecordTests.Game, Weather = TestWeatherInBattle.Find,
        };
    }

    static readonly Lazy<IReadOnlyList<string>> Worn = new(() => [.. ItemRulesTests.Rules.Catalogue.Artifacts.Keys.Order(StringComparer.Ordinal)]);

    // One that answers damage (Greater Hellish Rebuke), and one that breaks Armor (Fletcher).
    static readonly string[] Weapons = [BattleScenes.Rebuke, "weapon-masterwork-fletcher-1-abexi-hfiro-abexi-s0"];

    /// <summary>
    /// The scene's battle, begun, its enemies of one name where it gives them none, everybody with four things to use in its pack; the party
    /// wears some artifacts more, and may hold a weapon that does something by itself.
    /// </summary>
    public static Battle Start(JsonElement scene, BattleRules rules, System.Random seed, Func<double> draws, BattleWeather? weather = null)
    {
        var (battle, _) = OldScenes.Start(scene, draws, rules, _ => "Bandit", weather);
        foreach (var fighter in battle.Fighters)
        {
            var gear = fighter.Sheet.GearOrEmpty;
            List<string> items = [.. gear.Items, .. Enumerable.Range(0, 4).Select(_ => Carried.Value[seed.Next(Carried.Value.Count)])];
            var worn = gear.Equipment;
            void Wear(EquipmentSlot slot, string item)
            {
                worn = worn.With(slot, item);
                items.Add(item);
            }
            if (fighter.IsHero)
                foreach (var slot in new[] { EquipmentSlot.Artifact1, EquipmentSlot.Artifact2 })
                    if (worn[slot] is null)
                        Wear(slot, Worn.Value[seed.Next(Worn.Value.Count)]);
            if (fighter.IsHero && seed.Next(6) == 0)
            {
                worn = worn.With(EquipmentSlot.OffHand, null);
                Wear(EquipmentSlot.PrimaryHand, Weapons[seed.Next(Weapons.Length)]);
            }
            fighter.Sheet = fighter.Sheet with { Gear = gear with { Items = items, Equipment = worn } };
        }
        return battle;
    }

    /// <summary>Something that can be done now, to do to this battle or another that stands the same; with what it is called.</summary>
    /// <param name="weathers">Whether somebody changes the weather now and then, as GM7's Control Weather will.</param>
    public static (string Name, Func<Battle, IReadOnlyList<BattleEvent>> Do) Choose(Battle battle, System.Random seed, bool weathers = false)
    {
        if (battle.Waiting is not null)
            return seed.Next(3) > 0 ? ("answer", on => on.Answer(true)) : ("decline", on => on.Answer(false));
        var actor = battle.Current!;
        if (weathers && seed.Next(100) < 8)
        {
            var (kind, turns) = (TestWeatherInBattle.Kinds.Keys.ElementAt(seed.Next(TestWeatherInBattle.Kinds.Count)), 1 + seed.Next(4));
            return ("weather", on => on.Happened(() => on.SetWeather(on.Current!, TestWeatherInBattle.Of(kind), turns, ElementScenes.Spell)));
        }
        if (seed.Next(100) < 12)
            return ("end", on => on.EndTurn());
        if (Mind.Leads(actor) && seed.Next(100) < 8)
            return ("mind", Mind.Act);
        var can = new List<(int Weight, string Name, Func<Battle, IReadOnlyList<BattleEvent>> Do)>();
        void Add(int weight, Refusal? why, string name, Func<Battle, IReadOnlyList<BattleEvent>> action)
        {
            if (why is null)
                can.Add((weight, name, action));
        }
        Add(2, battle.WhyNotGuard, "guard", on => on.Guard());
        Add(2, battle.WhyNotEvade, "evade", on => on.Evade());
        Add(1, battle.WhyNotMeditate, "meditate", on => on.Meditate());
        if (seed.Next(25) == 0)
            Add(8, battle.WhyNotRun, "run", on => on.Run());
        var standing = battle.Fighters.Where(fighter => fighter.Alive).ToList();
        foreach (var target in standing)
            Add(4, battle.WhyNotAttack(target), "attack", on => on.Attack(on.Find(target.Id)!));
        foreach (var item in actor.Sheet.GearOrEmpty.Items.Distinct())
            foreach (var target in standing)
                Add(2, battle.WhyNotUse(item, target), $"use {item}", on => on.Use(item, on.Find(target.Id)!));
        foreach (var skill in actor.Classes.Kit.Skills)
        {
            Add(1, battle.WhyNotStopSkill(skill.Id), $"stop {skill.Id}", on => on.StopSkill(skill.Id));
            var foretold = Battle.Foretellable[seed.Next(Battle.Foretellable.Count)];
            foreach (var target in standing)
                Add(3, battle.WhyNotUseSkill(skill.Id, target, foretold), $"skill {skill.Id}", on => on.UseSkill(skill.Id, on.Find(target.Id)!, foretold));
        }
        if (battle.OpponentsOf(actor).ToList() is { Count: > 0 } foes)
        {
            var (foe, element, statuses) = (foes[seed.Next(foes.Count)].Id, Elements[seed.Next(Elements.Length)], Statuses(helps: false, seed));
            var friend = standing.Where(fighter => fighter.Side == actor.Side).ElementAt(seed.Next(standing.Count(fighter => fighter.Side == actor.Side))).Id;
            var helps = Statuses(helps: true, seed);
            can.Add((8, "spell", on => on.Happened(() => on.StrikeWith(ElementScenes.HitOf(on.Current!, element, 40), [on.Find(foe)!], statuses))));
            can.Add((3, "help", on => on.Happened(() => on.HelpWith(element, 30, on.Current!, on.Find(friend)!, helps, ElementScenes.Spell))));
        }
        var at = seed.Next(can.Sum(one => one.Weight));
        foreach (var (weight, name, action) in can)
            if ((at -= weight) < 0)
                return (name, action);
        return ("end", on => on.EndTurn());
    }

    static SpellTouch Statuses(bool helps, System.Random seed) =>
        new([.. BattleElementsRecordTests.Game.Statuses.Where(status => status.Value.Helps == helps).OrderBy(status => status.Key, StringComparer.Ordinal).Where(_ => seed.Next(4) == 0)
            .Select(status => new StatusChance(status.Key, 80, 1 + seed.Next(4)) { Stacks = 1 + seed.Next(2), Amount = seed.Next(8), Strength = 1 + seed.Next(3) / 4.0 })]);
}
