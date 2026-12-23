namespace Statventure.Game.Data.Effects;

/// <summary>
/// What an applied effect does in a few words (GM6 step A2): the old <c>describeEffect</c> (old-game/scripts/apothecary.js
/// 64–99), "+10% Strength", "immune to stuns and AP loss", which the old game shared between potions, poisons and an
/// Assimilator's meals. An artifact's line is another function's (<see cref="EffectLabels"/>). As there, healing and restoring
/// name only their share of the maximum, and a kind without words is its type string (the traps').
/// </summary>
public static class EffectWords
{
    /// <summary>The effects' words with commas between (the old <c>describeEffects</c>).</summary>
    public static string Of(IEnumerable<Effect> effects) => string.Join(", ", effects.Select(Of));

    /// <summary>One effect's words.</summary>
    public static string Of(Effect effect) => effect switch
    {
        StatPercent e => $"{Signed(e.Amount)}% {(AttributeKeys.All.Contains(e.Target) ? EffectLabels.Capital(e.Target) : e.Target)}",
        AllStatsPercent e => $"{Signed(e.Amount)}% to every attribute",
        DefensePercent e => $"{Signed(e.Amount)}% {(e.Target == DefenseKeys.Evasion ? "Evasion" : "Armor")}",
        SpellPowerPercent e => $"{Signed(e.Amount)}% spell power",
        SpellCostPercent e => $"spells cost {N(e.Amount)}% less Mana",
        IncomingWeaponDamagePercent e => $"{Signed(e.Amount)}% weapon damage taken",
        IncomingSpellDamagePercent e => $"{Signed(e.Amount)}% spell damage taken",
        IncomingSpellMissChance e => $"spells aimed at you miss {N(e.Amount)}% of the time",
        HealingReceivedPercent e => $"{Signed(e.Amount)}% healing received",
        ElementResistancePercent e => $"{Signed(e.Amount)}% {(e.Elements.Count > 0 ? string.Join(" and ", e.Elements.Select(EffectLabels.Capital)) : "every element's")} resistance",
        CritChancePercent e => $"{Signed(e.Amount)}% critical hit chance",
        CritDamagePercent e => $"{Signed(e.Amount)}% critical damage",
        ArmorPiercePercent e => $"weapon attacks ignore {N(e.Amount)}% of Armor",
        OutgoingAttackDamagePercent e => $"{Signed(e.Amount)}% weapon damage dealt",
        EliteDamagePercent e => $"{Signed(e.Amount)}% damage to bosses, Empowered and Sparkling enemies",
        WeaponHitPercent e => $"{Signed(e.Amount)}% hit chance",
        TurnStartRestorePercent e => e.Hp != 0 ? $"heals {N(e.Hp)}% of max HP each turn" : $"restores {N(e.Mana)}% of max Mana each turn",
        BarrierPercent e => $"a barrier of {N(e.Amount)}% of max HP",
        TurnStartAp e => $"+{N(e.Amount)} AP each turn",
        DebuffImmune => "immune to negative effects",
        ControlImmune => "immune to stuns and AP loss",
        RiseAgainPercent e => $"rises again once with {N(e.Amount)}% of max HP after falling",
        Undying => "can't fall below 1 HP",
        Cure e => e.Amount >= 99 ? "removes every negative effect" : $"removes {N(e.Amount)} negative effect{(e.Amount == 1 ? "" : "s")}",
        Heal e => $"heals {N(e.MaxPercent)}% of max HP",
        RestoreMana e => $"restores {N(e.MaxPercent)}% of max Mana",
        PoisonDot e => $"{N(e.Amount)} plus {N(e.PercentMaxHp)}% of max HP Nature damage each turn",
        StunChance e => $"{N(e.Amount)}% chance to stun",
        RootAp e => $"−{N(e.Amount)} AP next turn",
        _ => effect.Type,
    };

    static string Signed(double value) => (value > 0 ? "+" : "−") + N(Math.Abs(value));

    static string N(double value) => JsValues.ToJsString(value);
}
