using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Items;

/// <summary>Why nothing was drunk outside a battle.</summary>
public enum PotionRefusal
{
    /// <summary>Nothing one could drink: a weapon, an ingredient, the camping supplies.</summary>
    NotAPotion,
    /// <summary>It does nothing outside a battle (GM6-12: the cures too).</summary>
    OnlyInBattle,
    NotInPack,
    /// <summary>No companion of that id travels with the hero.</summary>
    NobodyThere,
    /// <summary>Whoever should drink is of a race that nothing heals, and it does nothing else for them (GM6-13, fault A 5).</summary>
    CantBeHealed,
    /// <summary>What it restores is full.</summary>
    FullStrength,
}

/// <summary>A companion who can be handed a potion: their id, name and sheet (GM11 makes them).</summary>
public sealed record Drinker(string Id, string Name, ActorSheet Sheet);

/// <summary>
/// What the party's classes do for a potion (the Quartermaster's, GM8), each in percent: how much more HP and Mana it restores
/// (Shared Supplies), and the chance that it isn't used up.
/// </summary>
public sealed record PotionBonuses(double RestorePercent = 0, double KeepChance = 0)
{
    public static PotionBonuses None { get; } = new();
}

/// <summary>
/// A potion drunk outside a battle, or not: the hero and the companions after it (the very same when it was refused), what the
/// status line says, the HP and Mana that came back, and whether the potion was kept.
/// </summary>
public sealed record PotionUse(ActorSheet Hero, IReadOnlyList<Drinker> Companions, string Message, PotionRefusal? Refusal = null)
{
    public double Hp { get; init; }
    public double Mana { get; init; }
    public bool Kept { get; init; }
}

/// <summary>
/// Potions outside a battle, out of the hero's pack, drunk by the hero or handed to a companion (GM6 step A6; Docs/Game/Towns.md,
/// "How it works"; the old <c>usePotionOutsideBattle</c>, <c>old-game/scripts/app.js</c> 4174–4219). They do there what they do in a
/// battle (GM6-13): every healing bonus counts, and nobody is healed whom nothing heals. Pure: sheets in, sheets out. That no
/// battle goes on is the caller's to know; there it is the battle's menu that hands them out.
/// </summary>
/// <param name="items">The item rules.</param>
/// <param name="sheets">What the sheets are read with, no battle's.</param>
public sealed class PotionRules(ItemRules items, SheetContext sheets)
{
    /// <summary>Whether the pack shows a Use button for it: a potion that is drunk outside a battle and restores HP or Mana.</summary>
    public static bool DrunkOutside(GameItem item) =>
        item.Consumable is { Use: ItemConsumable.Potion, OutsideBattle: true } potion && potion.Effects.Any(given => given.Effect is Heal or RestoreMana);

    /// <summary>Why the hero can't give this potion to a companion, or drink it (<paramref name="companion"/> none), now; or none.</summary>
    public (PotionRefusal Refusal, string Message)? WhyNot(string id, string? companion, ActorSheet hero, IReadOnlyList<Drinker> companions)
    {
        var item = items.GetOrUnavailable(id);
        if (!DrunkOutside(item))
            return item.Consumable is null or { Use: ItemConsumable.Camp } ? (PotionRefusal.NotAPotion, "That is nothing to drink.") : (PotionRefusal.OnlyInBattle, "Only in battle.");
        if (hero.GearOrEmpty.Count(id) == 0)
            return (PotionRefusal.NotInPack, "Not in your pack.");
        var other = companions.FirstOrDefault(one => one.Id == companion);
        if (companion is not null && other is null)
            return (PotionRefusal.NobodyThere, "No such companion.");
        var sheet = other?.Sheet ?? hero;
        var effects = item.Consumable!.Effects.Select(given => given.Effect).ToList();
        var (heals, restores) = (effects.Any(effect => effect is Heal), effects.Any(effect => effect is RestoreMana));
        var cantBeHealed = ActorRules.RaceTotalsOf(sheet, sheets).HealingDisabled;
        if (heals && !cantBeHealed && sheet.Hp < ActorRules.MaxHp(sheet, sheets) || restores && sheet.Mana < ActorRules.MaxMana(sheet, sheets))
            return null;
        return heals && cantBeHealed
            ? (PotionRefusal.CantBeHealed, $"Potions can't heal {other?.Name ?? "you"}{(!restores ? "." : other is null ? ", and your Mana is full." : ", and their Mana is full.")}")
            : (PotionRefusal.FullStrength, "Already at full strength.");
    }

    /// <summary>
    /// The hero drinks a potion or hands it to a companion. What it restores is more by <see cref="PotionBonuses.RestorePercent"/>,
    /// floored, HP then by what the drinker and the hero, who gives it, wear (<see cref="ItemRules.HealingFactor"/>), floored again,
    /// as in a battle. One copy goes, the first in the pack, and a favourite's star with the last; a draw is taken only when there
    /// is a chance to keep it.
    /// </summary>
    public PotionUse Drink(string id, string? companion, ActorSheet hero, IReadOnlyList<Drinker> companions, PotionBonuses bonuses, Func<double> random)
    {
        if (WhyNot(id, companion, hero, companions) is var (refusal, why))
            return new(hero, companions, why, refusal);
        var item = items.GetOrUnavailable(id);
        var other = companions.FirstOrDefault(one => one.Id == companion);
        var sheet = other?.Sheet ?? hero;
        var (maxHp, maxMana, more) = (ActorRules.MaxHp(sheet, sheets), ActorRules.MaxMana(sheet, sheets), 1 + bonuses.RestorePercent / 100);
        var factor = ActorRules.RaceTotalsOf(sheet, sheets).HealingDisabled ? 0 : items.HealingFactor(sheet, hero, oneself: other is null);
        var (hp, mana) = (0.0, 0.0);
        foreach (var given in item.Consumable!.Effects)
            switch (given.Effect)
            {
                case Heal heal:
                    hp += Math.Floor(CombatRules.Restored(heal.Amount * more, maxHp, heal.MaxPercent * more) * factor);
                    break;
                case RestoreMana restore:
                    mana += CombatRules.Restored(restore.Amount * more, maxMana, restore.MaxPercent * more);
                    break;
            }
        hp = Math.Clamp(hp, 0, Math.Max(0, maxHp - sheet.Hp));
        mana = Math.Clamp(mana, 0, Math.Max(0, maxMana - sheet.Mana));
        var after = sheet with { Hp = JsNumbers.ToInt(sheet.Hp + hp), Mana = JsNumbers.ToInt(sheet.Mana + mana) };
        if (other is null)
            hero = after;
        else
            companions = [.. companions.Select(one => ReferenceEquals(one, other) ? one with { Sheet = after } : one)];
        var kept = bonuses.KeepChance > 0 && random() * 100 < bonuses.KeepChance;
        if (!kept)
            hero = hero with { Gear = hero.GearOrEmpty.Without(id) };
        string[] gains = [.. new[] { hp > 0 ? $"+{hp} HP" : "", mana > 0 ? $"+{mana} Mana" : "" }.Where(gain => gain.Length > 0)];
        return new(hero, companions, $"{(other is null ? "You drink" : $"{other.Name} drinks")} {item.Name}: {(gains.Length > 0 ? string.Join(", ", gains) : "no change")}.{(kept ? " The potion is kept." : "")}")
        {
            Hp = hp, Mana = mana, Kept = kept,
        };
    }
}
