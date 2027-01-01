using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Data.Battles;

// What a fall earns and how a battle ends (GM5 step A9; the old recordCombatKill, awardDefeatedEnemyExperience, addEnemyLoot,
// AlchemyRules.enemyDrops, rollSparklingMasterworks, rollEnemyArtifact, checkOutcome and finish, combat.js 1347–1647 and
// 1933–1960, alchemy-engine.js 90–111; Docs/Game/Survey/combat-rules-a.md, 7). The draws come in the old order (GM5-P4).
// The classes' part (more EXP for a class, more silver, a Scavenger's find, loot twice, a likelier masterwork, a familiar's
// growth) is GM8's, the drops that are certain at a first kill and a lich's phylactery are GM13's, a quest's loot GM11's,
// Limitless' doubled chances and Exotics GM16's.
public sealed partial class Battle
{
    // Every piece carried by itself, an artifact from any enemy, a boss's second ingredient, in percent.
    const double GearChance = 40, ArtifactChance = 1, SecondIngredientChance = 35;

    // An enemy's ingredients: one try, two likelier ones from an Empowered or Sparkling enemy.
    const double IngredientChance = 25, EliteIngredientChance = 50;

    const double EmpoweredExperience = 1.2, SparklingExperience = 11;

    // A Sparkling enemy's tries for any masterwork there is, and those that are likelier than the others.
    static readonly double[] SparklingChances = [70, 5];
    static readonly string[] SparklingFavourites = ["masterwork-moneyshot", "artifact-treasure-seeker-artifact"];
    const double FavouriteWeight = 5;

    /// <summary>The chance in percent that the hero's Luck adds to each masterwork's.</summary>
    public const double MasterworkChancePerLuck = 0.05;

    static readonly string[] ArtifactRarities = ["uncommon", "rare", "epic", "legendary"];

    /// <summary>How the battle ended; none: it goes on. Once it has ended nothing more can be done in it.</summary>
    public BattleOutcome? Outcome { get; private set; }

    /// <summary>What the battle has brought so far, and once it is over what waits to be taken (<see cref="BattleSpoils"/>).</summary>
    public BattleSpoils Spoils { get; private set; } = BattleSpoils.None;

    // The one whose purse and pack are the party's, and whose level its masterworks are made for.
    Fighter Hero => _fighters.First(fighter => fighter.IsHero);

    /// <summary>
    /// One kill for each fall of somebody who came by themselves, to whoever caused it, however it came (GM5-7); a summon's
    /// goes to who called it. Whoever rises and falls again counts once. Gives who has it; none: nobody.
    /// </summary>
    Fighter? Credit(Fighter fallen, Fighter? by)
    {
        if (by is null || by.Side == fallen.Side || fallen.SummonedBy is not null || fallen.Tally.Once.Contains(FighterTally.Credited))
            return null;
        fallen.Tally = fallen.Tally.Mark(FighterTally.Credited);
        var killer = by.SummonedBy is { } caller ? Find(caller)! : by;
        killer.Tally = killer.Tally with { Kills = killer.Tally.Kills + 1 };
        Tell(new KillCredited(killer.Id, fallen.Id, killer.Tally.Kills));
        return killer;
    }

    // After every action: whoever has fallen pays, then the battle may be over.
    void Reckon()
    {
        if (Outcome is not null)
            return;
        // A copy only tries something: it pays nobody, and has no draws.
        if (!_copied)
            foreach (var enemy in _fighters.Where(fighter => fighter is { Alive: false, Side: BattleSide.Enemies, SummonedBy: null } && !fighter.Tally.Once.Contains(FighterTally.Paid)))
                Pay(enemy);
        if (Verdict() is { } outcome)
            End(outcome);
    }

    // Defeat comes first: a hero who falls with the last enemy has lost. An enemy's summons and things must be down too.
    BattleOutcome? Verdict() =>
        !_fighters.Any(fighter => fighter.Alive && fighter.IsHero && !fighter.Traits.Inert) ? BattleOutcome.Defeat
        : !_fighters.Any(fighter => fighter.Alive && fighter.Side == BattleSide.Enemies) ? BattleOutcome.Victory
        : null;

    // What an enemy's fall is worth: its loot is found, then EXP and silver go to the heroes at once.
    void Pay(Fighter enemy)
    {
        enemy.Tally = enemy.Tally.Mark(FighterTally.Paid);
        var (traits, level, hero) = (enemy.Traits, enemy.Sheet.Level, Hero);
        var heroes = _fighters.Where(fighter => fighter.IsHero).ToList();
        var experience = Math.Max(0, Math.Floor(Levelling.EnemyExperience(level) * (traits.Empowered ? EmpoweredExperience : 1) * (traits.Sparkling ? SparklingExperience : 1)
            * traits.Bounty.ExperienceFactor));
        // Bandit's Coins add up, whoever wears them; of the Treasure Seekers the best one counts.
        var coins = heroes.Sum(one => ArtifactEffects<MoneyPercent>(one).Sum(worn => worn.Effect.Amount));
        var seeker = heroes.SelectMany(ArtifactEffects<AllMoneyPercent>).Select(worn => worn.Effect.Amount).Append(0).Max();
        var silver = Math.Max(1, Math.Ceiling(level * 3 * (1 + coins / 100) * (1 + seeker / 100) * traits.Bounty.SilverFactor));

        FindGear(enemy);
        FindIngredients(enemy);
        FindDrops(enemy);
        FindMasterworks(enemy);

        // The hero learns even from the ground, companions only standing; nobody at the level cap.
        foreach (var one in heroes.Where(one => (one == hero || one.Alive) && !ActorRules.AtLevelCap(one.Sheet, Rules.Sheets)))
        {
            var learned = Math.Floor(experience * (1 + ArtifactEffects<ExpPercent>(one).Sum(quill => quill.Effect.Amount) / 100));
            one.Sheet = one.Sheet with { Experience = one.Sheet.Experience + learned };
            Spoils = Spoils with { Learned = new Dictionary<string, double>(Spoils.Learned) { [one.Id] = Spoils.Learned.GetValueOrDefault(one.Id) + learned } };
        }
        hero.Sheet = hero.Sheet with { Purse = ShopRules.Earn(hero.Sheet.Purse, silver) };
        Spoils = Spoils with { Experience = Spoils.Experience + experience, Silver = Spoils.Silver + silver };
        Tell(new Paid(enemy.Id, experience, silver));

        FindArtifact(enemy);
    }

    // What it carries and wears: a weapon, armour or artifact by chance, everything else and masterworks always.
    void FindGear(Fighter enemy)
    {
        foreach (var id in enemy.Sheet.GearOrEmpty.Items)
            if (Rules.Items.Get(id) is { Droppable: true, AutomaticDrop: true } item && !enemy.Traits.Bounty.Keeps.Contains(id)
                && (item.Category is not ("weapon" or "armor" or "artifact") || ItemRules.IsMasterworkEquipment(item) || ItemRules.IsExoticEquipment(item) || Roll(GearChance)))
                AddLoot(id, enemy);
    }

    void FindIngredients(Fighter enemy)
    {
        // Not what nobody knows: a battle may be opened without the mod that brought it (GM5-150).
        bool Known(string id) => Rules.Items.Get(id) is not null;
        var (sure, own) = (enemy.Traits.Bounty.SureIngredients.Where(Known).ToList(), enemy.Traits.Bounty.Ingredients.Where(ingredient => Known(ingredient.Item)).ToList());
        if (sure.Count > 0)
        {
            var first = Pick(sure);
            AddLoot(first, enemy);
            foreach (var other in sure.Where(id => id != first))
                if (Roll(SecondIngredientChance))
                    AddLoot(other, enemy);
            return;
        }
        if (own.Count == 0)
            return;
        var elite = enemy.Traits.Empowered || enemy.Traits.Sparkling;
        for (var one = 0; one < (elite ? 2 : 1); one++)
            if (Roll(elite ? EliteIngredientChance : IngredientChance))
                AddLoot(Weighted(own, ingredient => IngredientWeight(ingredient.Item) * (ingredient.Seldom ? 0.5 : 1)).Item, enemy);
    }

    double IngredientWeight(string id) => Rules.Items.Get(id)?.Rarity switch
    {
        "uncommon" => 5,
        "rare" => 2,
        "epic" => 1,
        "legendary" => 0.5,
        _ => 10,
    };

    // An Exotic is found only with Limitless on. Luck makes it and a masterwork likelier.
    void FindDrops(Fighter enemy)
    {
        foreach (var drop in enemy.Traits.Bounty.Drops)
        {
            var item = Rules.Items.Get(drop.Item);
            var (masterwork, exotic) = (ItemRules.IsMasterworkEquipment(item), ItemRules.IsExoticEquipment(item));
            if (item is not { Droppable: true } || exotic && !Rules.Sheets.Limitless || enemy.Traits.Bounty.Keeps.Contains(drop.Item)
                || !Roll(drop.Chance + (masterwork || exotic ? LuckForMasterworks() : 0)))
                continue;
            var least = Math.Max(1, drop.Minimum);
            var count = StockRules.Between(least, Math.Max(least, drop.Maximum), _random);
            for (var one = 0; one < count; one++)
                AddLoot(drop.Item, enemy);
        }
    }

    double LuckForMasterworks() => AttributesOf(Hero).Luck * MasterworkChancePerLuck;

    void FindMasterworks(Fighter enemy)
    {
        if (!enemy.Traits.Sparkling)
            return;
        var items = Rules.Items;
        var luck = LuckForMasterworks();
        var tries = SparklingChances.Count(chance => Roll(chance + luck));
        List<string> all =
        [
            .. items.Forge.Tables.Masterworks.Where(one => !one.Value.Exotic).Select(one => items.Forge.MasterworkTemplateId(one.Key)!),
            .. items.Catalogue.Artifacts.Where(one => one.Value.Rarity == "masterwork").Select(one => one.Key),
        ];
        // Chosen first, made after.
        var chosen = Enumerable.Range(0, tries).Select(_ => Weighted(all, id => SparklingFavourites.Contains(id) ? FavouriteWeight : 1)).ToList();
        foreach (var id in chosen)
            AddLoot(id, enemy);
    }

    // Any enemy but a boss and a thing may leave an artifact, its rarity by the enemy's level as a shop's goods are.
    void FindArtifact(Fighter enemy)
    {
        if (enemy.Traits.Boss || enemy.Traits.Inert || !Roll(ArtifactChance))
            return;
        var byRarity = ArtifactRarities.Select(rarity => (Rarity: rarity,
            Ids: Rules.Items.Catalogue.Artifacts.Where(one => one.Value.Droppable && one.Value.Rarity == rarity).Select(one => one.Key).ToList())).Where(one => one.Ids.Count > 0).ToList();
        if (byRarity.Count > 0)
            AddLoot(Pick(Weighted(byRarity, one => StockRules.RarityWeight(one.Rarity, enemy.Sheet.Level)).Ids), enemy);
    }

    // A masterwork is made as it is found, for the hero's level. One that can't be made (a mod's) isn't there.
    void AddLoot(string id, Fighter enemy)
    {
        var (items, level) = (Rules.Items, Hero.Sheet.Level);
        if (items.Forge.MasterworkTemplateKey(id) is { } key)
        {
            if (items.Forged(() => items.Forge.GenerateMasterwork(key, level, _random)) is not { } piece)
                return;
            id = piece.Id;
        }
        else if (items.Get(id)?.ArtifactBaseId is { } artifact)
            id = MasterworkArtifacts.IdAt(artifact, level);
        Spoils = Spoils with { Loot = [.. Spoils.Loot, new(id, enemy.Id)] };
    }

    T Pick<T>(IReadOnlyList<T> choices) => choices[Index(choices.Count)];

    // One draw among choices of different weight.
    T Weighted<T>(IReadOnlyList<T> choices, Func<T, double> weightOf)
    {
        var roll = _random() * choices.Sum(weightOf);
        foreach (var choice in choices.SkipLast(1))
            if ((roll -= weightOf(choice)) < 0)
                return choice;
        return choices[^1];
    }

    // Nobody is healed and nothing is lost: what the battle put on everybody goes, HP and Mana stay as they are.
    void End(BattleOutcome outcome)
    {
        Outcome = outcome;
        (_current, ActionPoints) = (null, 0);
        if (outcome != BattleOutcome.Victory)
            Spoils = Spoils with { Loot = [] };
        else
        {
            var standing = _fighters.Where(fighter => fighter.Alive && fighter.Side == BattleSide.Party).ToList();
            if (standing is [var last])
                Tell(new WonAlone(last.Id));
            foreach (var unhurt in standing.Where(fighter => fighter.IsHero && fighter.DamageSum == 0))
                Tell(new WonUnhurt(unhurt.Id));
        }
        _banners.Clear();
        foreach (var fighter in _fighters)
        {
            var raised = fighter.Effects.Any(ChangesMaxHp);
            (fighter.Effects, fighter.Barrier, fighter.Waiting) = ([], 0, WaitingLosses.None);
            fighter.Tally = fighter.Tally with { Charges = FighterTally.None.Charges };
            // What a spell raised goes with the battle, whoever's maximum it was, and what a battle raised above the hero's own.
            if (raised && !(Statventure.Game.Data.Mutant.Is(69) && fighter.IsHero))
                HoldToMaxima(fighter);
            if (fighter.IsHero)
                fighter.Sheet = ActorRules.Settle(fighter.Sheet, Rules.Sheets);
        }
        Tell(new BattleEnded(outcome, Spoils.Experience, Spoils.Silver));
    }
}
