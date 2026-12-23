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
    /// <summary>The one who should drink is of a race that nothing heals, and it does nothing else for them (GM6-13, fault A 5).</summary>
    CantBeHealed,
    /// <summary>What it restores is full; of several who drink, nobody gains anything.</summary>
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
/// status line says, the HP and Mana that came back (of all who drank), and whether the potion was kept.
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
/// battle (GM6-13): every healing bonus counts, nobody is healed whom nothing heals, and each effect goes to whom its recipient
/// names (GM6-40): the whole party, the hero, or whoever it is handed to. Pure: sheets in, sheets out. That no battle goes on is the
/// caller's to know; there it is the battle's menu that hands them out.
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
        var drinkers = DrinkersOf(item.Consumable!, other, companions);
        foreach (var (one, effects) in drinkers)
        {
            var sheet = one?.Sheet ?? hero;
            var (heals, restores) = (effects.Any(effect => effect is Heal), effects.Any(effect => effect is RestoreMana));
            var cantBeHealed = ActorRules.RaceTotalsOf(sheet, sheets).HealingDisabled;
            if (heals && !cantBeHealed && sheet.Hp < ActorRules.MaxHp(sheet, sheets) || restores && sheet.Mana < ActorRules.MaxMana(sheet, sheets))
                return null;
            if (heals && cantBeHealed && drinkers.Count == 1)
                return (PotionRefusal.CantBeHealed, $"Potions can't heal {one?.Name ?? "you"}{(!restores ? "." : one is null ? ", and your Mana is full." : ", and their Mana is full.")}");
        }
        return (PotionRefusal.FullStrength, "Already at full strength.");
    }

    /// <summary>
    /// Who drinks and what of it is theirs, the hero (none) first: what is for all allies goes to the whole party, what is for the user
    /// to the hero, anything else to whoever it is handed to. Somebody it gives neither HP nor Mana doesn't drink.
    /// </summary>
    static List<(Drinker? One, List<Effect> Effects)> DrinkersOf(ItemConsumable potion, Drinker? handedTo, IReadOnlyList<Drinker> companions)
    {
        List<Effect> Of(Drinker? one) => [.. potion.Effects.Where(given => given.Effect is Heal or RestoreMana && given.Recipient switch
        {
            AppliedEffect.AllAllies => true,
            AppliedEffect.Self => one is null,
            _ => ReferenceEquals(one, handedTo),
        }).Select(given => given.Effect)];
        return [.. companions.Prepend<Drinker?>(null).Select(one => (one, Of(one))).Where(drinker => drinker.Item2.Count > 0)];
    }

    /// <summary>
    /// The hero drinks a potion or hands it to a companion, or everybody drinks. What it restores is more by
    /// <see cref="PotionBonuses.RestorePercent"/>, floored, HP then by what the drinker and the hero, who gives it, wear
    /// (<see cref="ItemRules.HealingFactor"/>), floored again, as in a battle. One copy goes, the first in the pack, and a favourite's
    /// star with the last; a draw is taken only when there is a chance to keep it.
    /// </summary>
    public PotionUse Drink(string id, string? companion, ActorSheet hero, IReadOnlyList<Drinker> companions, PotionBonuses bonuses, Func<double> random)
    {
        if (WhyNot(id, companion, hero, companions) is var (refusal, why))
            return new(hero, companions, why, refusal);
        var item = items.GetOrUnavailable(id);
        var other = companions.FirstOrDefault(one => one.Id == companion);
        var drinkers = DrinkersOf(item.Consumable!, other, companions);
        var (giver, hp, mana) = (hero, 0.0, 0.0);
        foreach (var (one, effects) in drinkers)
        {
            var (after, itsHp, itsMana) = Restored(one?.Sheet ?? giver, giver, oneself: one is null, effects, 1 + bonuses.RestorePercent / 100);
            (hp, mana) = (hp + itsHp, mana + itsMana);
            if (one is null)
                hero = after;
            else
                companions = [.. companions.Select(any => ReferenceEquals(any, one) ? any with { Sheet = after } : any)];
        }
        var kept = bonuses.KeepChance > 0 && random() * 100 < bonuses.KeepChance;
        if (!kept)
            hero = hero with { Gear = hero.GearOrEmpty.Without(id) };
        string[] gains = [.. new[] { hp > 0 ? $"+{hp} HP" : "", mana > 0 ? $"+{mana} Mana" : "" }.Where(gain => gain.Length > 0)];
        var who = drinkers.Count > 1 && drinkers.Count > companions.Count ? "Everyone drinks"
            : (drinkers.Count > 1 ? other : drinkers[0].One) is { } alone ? $"{alone.Name} drinks" : "You drink";
        return new(hero, companions, $"{who} {item.Name}: {(gains.Length > 0 ? string.Join(", ", gains) : "no change")}.{(kept ? " The potion is kept." : "")}")
        {
            Hp = hp, Mana = mana, Kept = kept,
        };
    }

    /// <summary>One drinker's sheet after what is theirs of a potion, and the HP and Mana that brought.</summary>
    (ActorSheet After, double Hp, double Mana) Restored(ActorSheet sheet, ActorSheet giver, bool oneself, List<Effect> effects, double more)
    {
        var (maxHp, maxMana) = (ActorRules.MaxHp(sheet, sheets), ActorRules.MaxMana(sheet, sheets));
        var factor = ActorRules.RaceTotalsOf(sheet, sheets).HealingDisabled ? 0 : items.HealingFactor(sheet, giver, oneself);
        var (hp, mana) = (0.0, 0.0);
        foreach (var effect in effects)
            switch (effect)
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
        return (sheet with { Hp = JsNumbers.ToInt(sheet.Hp + hp), Mana = JsNumbers.ToInt(sheet.Mana + mana) }, hp, mana);
    }
}
