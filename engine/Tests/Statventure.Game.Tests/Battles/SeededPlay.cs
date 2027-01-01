using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Tests;

/// <summary>
/// The old game's recorded scenes played on otherwise (GM5 step A11): whoever's turn it is does something it can, chosen by a seed, or
/// what its mind holds best. Classes, summons, companions, thralls and worn things come with the scenes; everybody carries a few things to
/// drink, throw and lay beside, and strikes and helps as a spell of the elements would now and then; with <see cref="Spells"/> it casts some as well.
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

    /// <summary>Spells to cast, by their ids: each with parts of several kinds, and among them everything a part that has a rule does (GM7 step A8).</summary>
    public static IReadOnlyDictionary<string, Spell> Spells { get; } = new Dictionary<string, Spell>
    {
        ["bolt"] = Spelled("fire", Spell.Enemy, CastScenes.Strikes(SpellPart.Target, 60, 2) with { More = [CastScenes.More(10, per: SpellMore.CastsInARow)], Chance = 90 },
            CastScenes.Puts(SpellPart.Target, "burning") with { Chance = 50, SharePercent = 15 }, CastScenes.Lasts(SpellPart.Self, new SpellPowerPercent { Amount = 10, Element = "fire" }, 1)) with { RepeatManaPercent = 20 },
        ["storm"] = Spelled("ice", Spell.Nobody, CastScenes.Strikes(SpellPart.AllEnemies, 50) with { More = [CastScenes.More(5, per: SpellMore.ElementCasts)] },
            CastScenes.Puts(SpellPart.AllEnemies, "chilled", 2) with { Chance = 60, Stacks = 2 }, CastScenes.Slows(SpellPart.AllEnemies)),
        ["hail"] = Spelled("water", Spell.Nobody, CastScenes.Strikes(SpellPart.RandomEnemy, 30, 3), CastScenes.Puts(SpellPart.RandomEnemy, "soaked"), CastScenes.Puts(SpellPart.Self, "blessed") with { SharePercent = 10 }),
        ["price"] = Spelled("shadow", Spell.Enemy, CastScenes.Strikes(SpellPart.Target, 150) with { Penetration = 20, More = [CastScenes.More(50, new() { HpBelowPercent = 50 }), CastScenes.More(1, per: SpellMore.HpMissing)] },
            CastScenes.Strikes(SpellPart.AnotherEnemy, 50), CastScenes.Heals(SpellPart.Self, 50) with { When = new() { Defeated = true } }) with { HpPercent = 5 },
        ["mend"] = Spelled("holy", Spell.Ally, CastScenes.Heals(SpellPart.Ally) with { MaxHpPercent = 2 }, new SpellPart.Cure { To = SpellPart.Ally, Amount = 1 }, CastScenes.Puts(SpellPart.Ally, "blessed") with { Percent = 10 },
            CastScenes.Heals(SpellPart.MostWoundedOtherAlly, 30)),
        ["ward"] = Spelled("earth", Spell.Nobody, new SpellPart.Barrier { To = SpellPart.AllAllies, Percent = 30, Turns = 2 }, new SpellPart.EndStatuses { To = SpellPart.MostAfflictedAlly, Statuses = ["burning", "bleeding"] },
            CastScenes.Lasts(SpellPart.OtherAllies, new DefensePercent { Target = "armor", Amount = 10 }, 3)),
        // Step A9: drains, what is taken and ended, a share of the damage, a surplus and a price, Mana, and an attack with the weapon.
        ["leech"] = Spelled("blood", Spell.Enemy, CastScenes.Strikes(SpellPart.Target, 60) with { Element = SpellPart.Damage.LeastResisted, More = [CastScenes.More(20, new() { NoBuff = true })] },
            CastScenes.Puts(SpellPart.Target, "bleeding") with { Status = null, OfElement = true, SharePercent = 20, Chance = 60 }, new SpellPart.Drain { Percent = 40, ManaPercent = 10 }, new SpellPart.ManaBurn { To = SpellPart.Target, Percent = 20, Steals = true },
            new SpellPart.Dispel { To = SpellPart.Target, Amount = 1, Steals = true }, CastScenes.Lasts(SpellPart.Target, new HealingDisabled()) with { Chance = 30 }),
        ["rend"] = Spelled("wind", Spell.Nobody, CastScenes.Strikes(SpellPart.AllEnemies, 40) with { Ignores = [SpellPart.Resistance, SpellPart.Barriers] }, new SpellPart.ChangeStatus { To = SpellPart.AllEnemies, Status = "burning", MoreTurns = 2, Strength = 1.5 },
            new SpellPart.ChangeStatus { To = SpellPart.AllEnemies, Status = "chilled", Renews = true }, new SpellPart.SpendStatus { To = SpellPart.AllEnemies, Status = "burning", MorePercent = 50, Chance = 40 },
            new SpellPart.Heal { To = SpellPart.MostWoundedAlly, DamagePercent = 30, Shared = true }, new SpellPart.Barrier { To = SpellPart.Self, DamagePercent = 20, Turns = 2 }),
        ["charge"] = Spelled("fire", Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 50 }, new SpellPart.WeaponAttack { To = SpellPart.AllEnemies, WeaponPercent = 25 }, CastScenes.Strikes(SpellPart.Target, 20),
            new SpellPart.Damage { To = SpellPart.AnotherEnemy, DamagePercent = 50 }),
        ["tide"] = Spelled("water", Spell.Ally, new SpellPart.Heal { To = SpellPart.Ally, Percent = 100, PaidPercent = 100 }, new SpellPart.Barrier { To = SpellPart.Ally, SurplusPercent = 100, Turns = 3 }, CastScenes.Heals(SpellPart.Ally, 50),
            new SpellPart.Heal { To = SpellPart.MostWoundedOtherAlly, SurplusPercent = 100 }, new SpellPart.Mana { To = SpellPart.Ally, Percent = 10, MaxManaPercent = 5 }, new SpellPart.Mana { To = SpellPart.Self, CostPercent = 50 },
            new SpellPart.GiveMana { To = SpellPart.Ally, Percent = 10, GainPercent = 120 }, CastScenes.Lasts(SpellPart.AllAllies, new HealingManaPercent { Amount = 10 }, 3)) with { HpPercent = 5 },
        ["hunger"] = Spelled("blood", Spell.Nobody, CastScenes.Lasts(SpellPart.Self, new DamageLifestealPercent { Amount = 10 }, 3), CastScenes.Lasts(SpellPart.AllAllies, new WeaponLifestealPercent { Amount = 15 }, 3),
            CastScenes.Lasts(SpellPart.Self, new TurnStartMaxHpLossPercent { Amount = 3 }, 3)),
        // Step A24: Action Points and the turn meter, damage of an element, to one alone and of the next blow, misses, the maximum HP, and who can't flee, cast or be chosen.
        ["quake"] = Spelled("earth", Spell.Nobody, CastScenes.Strikes(SpellPart.AllEnemies, 40), new SpellPart.ActionPoints { To = SpellPart.AllEnemies, Amount = -1, Chance = 60 }, new SpellPart.TurnMeter { To = SpellPart.AllEnemies, Percent = -20 },
            new SpellPart.TurnMeter { To = SpellPart.AllAllies, Percent = 15 }, new SpellPart.ActionPoints { To = SpellPart.Self, Amount = 2, When = new() { Defeated = true } }),
        ["cage"] = Spelled("lightning", Spell.Enemy, CastScenes.Lasts(SpellPart.Target, new FleeDisabled()), CastScenes.Lasts(SpellPart.Target, new SpellcastingDisabled(), 1) with { Chance = 50 },
            CastScenes.Lasts(SpellPart.Target, new DamageDealtPercent { Amount = -15, AgainstCaster = true }), CastScenes.Lasts(SpellPart.AllEnemies, new DamageDealtPercent { Amount = -30, Hits = 2 }), CastScenes.Strikes(SpellPart.Target, 40)),
        ["veil"] = Spelled("wind", Spell.Nobody, CastScenes.Lasts(SpellPart.AllAllies, new IncomingAttackMissChance { Amount = 20, AttackKinds = ["ranged", "spell"] }), CastScenes.Lasts(SpellPart.OtherAllies, new IncomingWeaponHitPercent { Amount = -30 }, 3),
            CastScenes.Lasts(SpellPart.AllAllies, new IncomingElementDamagePercent { Amount = -40, Elements = ["fire", "wind", "water"] }, 3), CastScenes.Lasts(SpellPart.Self, new Untargetable(), 1)),
        ["grove"] = Spelled("nature", Spell.Ally, CastScenes.Lasts(SpellPart.Ally, new MaxHpPercent { Amount = 20 }), CastScenes.Heals(SpellPart.Ally, 200), CastScenes.Lasts(SpellPart.AllEnemies, new MaxHpPercent { Amount = -10 }, 1),
            CastScenes.Lasts(SpellPart.Ally, new TurnStartRestorePercent { Hp = 5, UnlessDamagedByElement = "fire", LookbackTurns = 1 }, 3)),
        // Step A10: charges on the weapon, what the next spell gets, and what waits for a turn, a blow, a miss, a status or a spell.
        ["edge"] = Spelled("fire", Spell.Ally, new SpellPart.Charge { To = SpellPart.Ally, Percent = 50, Turns = 2, Then = [CastScenes.Puts(SpellPart.Other, "burning", 2) with { Chance = 40, SharePercent = 15 }] },
            new SpellPart.Charge { To = SpellPart.Self, Percent = 40, Attacks = 2, ArmorPiercePercent = 35, More = [CastScenes.More(50, new() { Status = "burning" })], Then = [new SpellPart.Drain { Percent = 50 }, CastScenes.Slows(SpellPart.Other) with { Chance = 10 }] }),
        ["cloak"] = Spelled("lightning", Spell.Nobody, new SpellPart.Trigger { To = SpellPart.AllAllies, At = SpellPart.Trigger.Struck, AttackKinds = ["melee"], Turns = 2, Then = [CastScenes.Strikes(SpellPart.Other, 60), CastScenes.Puts(SpellPart.Other, "shocked", 2) with { Chance = 50 }] },
            new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Missed, Turns = 2, Then = [CastScenes.Strikes(SpellPart.Other)] },
            new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.SidePutsStatus, Status = "shocked", Turns = 3, Then = [new SpellPart.Mana { To = SpellPart.Self, MaxManaPercent = 3 }] }),
        ["ball"] = Spelled("lightning", Spell.Enemy, new SpellPart.Trigger { To = SpellPart.Self, Turns = 3, Then = [CastScenes.Strikes(SpellPart.RandomEnemy, 50), CastScenes.Puts(SpellPart.RandomEnemy, "shocked", 2) with { Chance = 20 }] },
            new SpellPart.Trigger { To = SpellPart.Target, Turns = 2, Then = [CastScenes.Strikes(SpellPart.Bearer, 40), CastScenes.Puts(SpellPart.Bearer, "exposed", 2)] }),
        ["focus"] = Spelled("fire", Spell.Enemy, CastScenes.Strikes(SpellPart.Target, 30), new SpellPart.NextSpell { To = SpellPart.Self, Turns = 2, PowerPercent = 25, ManaPercent = -30, Elements = ["lightning", "ice"] },
            new SpellPart.NextSpell { To = SpellPart.Self, Turns = 1, RepeatPercent = 60 }),
        ["vow"] = Spelled("holy", Spell.Ally, new SpellPart.Trigger { To = SpellPart.Ally, At = SpellPart.Trigger.Hurt, Uses = 1, Turns = 3, Then = [CastScenes.Heals(SpellPart.Bearer)] },
            new SpellPart.Trigger { To = SpellPart.Ally, At = SpellPart.Trigger.Hits, UsesEachTurn = 1, Turns = 3, Then = [new SpellPart.Heal { To = SpellPart.Bearer, DamagePercent = 10 }] },
            new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Casts, Element = "fire", Turns = 3, Then = [CastScenes.Strikes(SpellPart.RandomEnemy, 20)] }),
        // Step A14: those who are called, what they do at a moment and hold for others while they stand, and the effects that came with them.
        ["pack"] = Spelled("nature", Spell.Nobody, new SpellPart.Summon { Creature = "juvenile-wolf-beast-level-2", Count = 2, MostActive = 2, MaxHpOfPower = 200, HitsOfPower = 25, While = [
            new SpellPart.Trigger { To = SpellPart.Summoned, At = SpellPart.Trigger.Hits, Then = [CastScenes.Puts(SpellPart.Other, "bleeding", 2) with { Chance = 60 }] }, CastScenes.Lasts(SpellPart.AllAllies, new StatPercent { Target = "speed", Amount = 10 }) with { Turns = null },
            new SpellPart.Trigger { To = SpellPart.Summoned, At = SpellPart.Trigger.Falls, Then = [CastScenes.Strikes(SpellPart.AllEnemies, 50)] }] }),
        ["elemental"] = Spelled("fire", Spell.Nobody, new SpellPart.Summon { Creature = "young-treant-level-10", MostActive = 1, MaxHpOfPower = 200, HitsOfPower = 25, While = [
            new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Casts, Element = "fire", Then = [CastScenes.Strikes(SpellPart.RandomEnemy, 30)] },
            new SpellPart.Trigger { To = SpellPart.Summoned, At = SpellPart.Trigger.TurnStart, Then = [new SpellPart.Mana { To = SpellPart.Self, BearerMaxHpPercent = 3 }] },
            CastScenes.Lasts(SpellPart.Summoned, new InterceptAllyAttackChance { Amount = 40 }) with { Turns = null }, CastScenes.Lasts(SpellPart.AllEnemies, new DefensePercent { Target = "armor", Amount = -10 }) with { Turns = null }] }),
        ["fury"] = Spelled("blood", Spell.Nobody, CastScenes.Lasts(SpellPart.AllAllies, new LowHpFury { Amount = 30, ThresholdPercent = 50, Evasion = 10 }, 3), CastScenes.Lasts(SpellPart.AllAllies, new HealingGivenPercent { Amount = 20 }, 3),
            CastScenes.Lasts(SpellPart.AllEnemies, new StatusFullAt { Status = "chilled", Stacks = 2 }, 3), CastScenes.Lasts(SpellPart.Self, new InterceptAllyAttackChance { Amount = 50 })),
        // Step A11: one spell swallowed, turned back or weaker, one hit, one debuff and one defeat kept off, images, the rod, damage that goes to others, and what holds as long as a barrier stands.
        ["stop"] = Spelled("basic", Spell.Ally, new SpellPart.SpellGuard { To = SpellPart.Ally, Turns = 3, ReflectPercent = 60 }, new SpellPart.SpellGuard { To = SpellPart.OtherAllies, Turns = 2, ManaPercent = 50 },
            new SpellPart.DebuffGuard { To = SpellPart.AllAllies, Turns = 2 }),
        ["shelter"] = Spelled("holy", Spell.Ally, new SpellPart.HitGuard { To = SpellPart.Ally, Turns = 3, OverMaxHpPercent = 5 }, new SpellPart.DeathGuard { To = SpellPart.AllAllies, Turns = 3, Percent = 50 },
            CastScenes.Lasts(SpellPart.AllAllies, new IncomingAttackDamagePercent { Amount = -40, AttackKinds = ["spell"], Hits = 2 }, 3)),
        ["mirror"] = Spelled("ice", Spell.Nobody, new SpellPart.Images { To = SpellPart.Self, Turns = 3, Uses = 3 }, new SpellPart.DrawSpells { To = SpellPart.MostWoundedAlly, Turns = 2, Elements = ["lightning", "fire", "wind"], Percent = -50, ManaPercent = 20 }),
        ["bond"] = Spelled("blood", Spell.Enemy, CastScenes.Strikes(SpellPart.AllEnemies, 30), new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.Target, Turns = 2, Percent = 30 },
            new SpellPart.Link { To = SpellPart.OtherAllies, Onto = SpellPart.Self, Turns = 2, Percent = 25, Moves = true }, new SpellPart.Link { To = SpellPart.AllEnemies, Onto = SpellPart.OtherEnemies, Turns = 2, Percent = 40, Elements = ["lightning", "fire"] }),
        ["brand"] = Spelled("fire", Spell.Enemy, CastScenes.Strikes(SpellPart.Target, 40), new SpellPart.Link { To = SpellPart.Target, Onto = SpellPart.OtherEnemies, Turns = 2, Percent = 30 }),
        ["aegis"] = Spelled("earth", Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 40, Turns = 3, While = [CastScenes.Lasts(SpellPart.Bearer, new StatusImmune { Statuses = ["burning", "chilled", "shocked"] }) with { Turns = null },
            CastScenes.Lasts(SpellPart.AllAllies, new DefensePercent { Target = "armor", Amount = 10 }) with { Turns = null },
            new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = [CastScenes.Strikes(SpellPart.AllEnemies, 20)] }] }, CastScenes.Lasts(SpellPart.AllAllies, new SpeedLossImmune())),
    };

    static Spell Spelled(string element, string target, params SpellPart[] parts) => CastScenes.Casts(target, parts) with { Name = $"Test {element}", Element = element, ActionPoints = 2, Mana = 4, Power = new() { Base = 30 } };

    /// <summary>The rules of a scene, the elements' statuses and reactions with them.</summary>
    /// <param name="spells">With <see cref="Spells"/>.</param>
    public static BattleRules RulesOf(JsonElement scene, bool spells = false)
    {
        var rules = OldScenes.RulesWith(scene, Beasts.Value);
        return new(rules.Items, rules.Sheets)
        {
            Classes = rules.Classes, Creature = rules.Creature, Creatures = rules.Creatures, World = rules.World, Elements = BattleElementsRecordTests.Game, Weathers = TestWeatherInBattle.Game,
            Spells = spells ? new(Spells) : SpellCatalogue.None,
        };
    }

    static readonly Lazy<IReadOnlyList<string>> Worn = new(() => [.. ItemRulesTests.Rules.Catalogue.Artifacts.Keys.Order(StringComparer.Ordinal)]);

    // One that answers damage (Greater Hellish Rebuke), and one that breaks Armor (Fletcher).
    static readonly string[] Weapons = [BattleScenes.Rebuke, "weapon-masterwork-fletcher-1-abexi-hfiro-abexi-s0"];

    /// <summary>
    /// The scene's battle, begun, its enemies of one name where it gives them none, everybody with four things to use in its pack; the party
    /// wears some artifacts more, and may hold a weapon that does something by itself. All of them know every spell the rules have.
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
            fighter.Sheet = fighter.Sheet with { Gear = gear with { Items = items, Equipment = worn }, Spells = [.. rules.Spells.Spells.Keys.Select(id => new KnownSpell { Id = id })] };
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
        foreach (var spell in actor.Sheet.SpellsOrEmpty.Select(known => known.Id))
            foreach (var target in standing)
                Add(1, battle.WhyNotCast(spell, target), $"cast {spell}", on => on.Cast(spell, on.Find(target.Id)!));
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
