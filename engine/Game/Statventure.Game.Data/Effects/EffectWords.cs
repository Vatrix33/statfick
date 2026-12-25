namespace Statventure.Game.Data.Effects;

/// <summary>
/// What an applied effect does in a few words (GM6 step A2): the old <c>describeEffect</c> (old-game/scripts/apothecary.js
/// 64–99), "+10% Strength", "immune to stuns and AP loss", which the old game shared between potions, poisons and an
/// Assimilator's meals. An artifact's line is another function's (<see cref="EffectLabels"/>). Healing and restoring name
/// all they give (GM6-42; the old words only the share of the maximum), what changes Accuracy says so (GM6-64; the old "hit
/// chance"), and a kind without words is its type string (the traps'). What only some weapons or spells have is said of those
/// (GM5-154, for the weathers: no consumable has such a one).
/// </summary>
public static class EffectWords
{
    /// <summary>The effects' words with commas between (the old <c>describeEffects</c>).</summary>
    public static string Of(IEnumerable<Effect> effects) => string.Join(", ", effects.Select(Of));

    /// <summary>One effect's words.</summary>
    public static string Of(Effect effect) => effect switch
    {
        StatPercent e => $"{Signed(e.Amount)}% {Attribute(e.Target)}",
        StatPermanentPercent e => $"{Signed(e.Amount)}% {Attribute(e.Target)}",
        AllStatsPercent e => $"{Signed(e.Amount)}% to every attribute",
        DefensePercent e => $"{Signed(e.Amount)}% {Defense(e.Target)}",
        DefensePermanentPercent e => $"{Signed(e.Amount)}% {Defense(e.Target)}",
        SpellPowerPercent e => $"{Signed(e.Amount)}% {(e.Element is "" or "all" ? "spell power" : $"power for {EffectLabels.Capital(e.Element)} spells")}",
        SpellCostPercent e => $"{(e.Element is "" or "all" ? "spells" : EffectLabels.Capital(e.Element) + " spells")} cost {N(Math.Abs(e.Amount))}% {(e.Amount < 0 ? "more" : "less")} Mana",
        IncomingWeaponDamagePercent e => $"{Signed(e.Amount)}% weapon damage taken",
        IncomingSpellDamagePercent e => $"{Signed(e.Amount)}% {(e.Element is "" or "all" ? "" : EffectLabels.Capital(e.Element) + " ")}spell damage taken",
        IncomingSpellMissChance e => $"spells aimed at you miss {N(e.Amount)}% of the time",
        HealingReceivedPercent e => $"{Signed(e.Amount)}% healing received",
        ElementResistancePercent e => $"{Signed(e.Amount)}% {(e.Elements.Count > 0 ? string.Join(" and ", e.Elements.Select(EffectLabels.Capital)) : "every element's")} resistance",
        CritChancePercent e => $"{Signed(e.Amount)}% critical hit chance",
        CritDamagePercent e => $"{Signed(e.Amount)}% critical damage",
        ArmorPiercePercent e => $"weapon attacks ignore {N(e.Amount)}% of Armor",
        OutgoingAttackDamagePercent e => $"{Signed(e.Amount)}% {Attacks(e.AttackKinds)} damage dealt",
        EliteDamagePercent e => $"{Signed(e.Amount)}% damage to bosses, Empowered and Sparkling enemies",
        WeaponHitPercent e => $"{Signed(e.Amount)}% Accuracy{(e.WeaponType.Length == 0 ? "" : Items.ArtifactFold.NormalizeWeaponType(e.WeaponType) == "ranged" ? " with ranged weapons" : " with melee weapons")}",
        TurnStartRestorePercent e => e.Hp != 0 ? $"heals {N(e.Hp)}% of max HP each turn" : $"restores {N(e.Mana)}% of max Mana each turn",
        BarrierPercent e => $"a barrier of {N(e.Amount)}% of max HP",
        TurnStartAp e => $"+{N(e.Amount)} AP each turn",
        DebuffImmune => "immune to negative effects",
        ControlImmune => "immune to stuns and AP loss",
        RiseAgainPercent e => $"rises again once with {N(e.Amount)}% of max HP after falling",
        Undying => "can't fall below 1 HP",
        Cure e => e.Amount >= 99 ? "removes every negative effect" : $"removes {N(e.Amount)} negative effect{(e.Amount == 1 ? "" : "s")}",
        Heal e => "heals " + Restored(e.Amount, e.MaxPercent, "HP"),
        RestoreMana e => "restores " + Restored(e.Amount, e.MaxPercent, "Mana"),
        PoisonDot e => $"{N(e.Amount)} plus {N(e.PercentMaxHp)}% of max HP Nature damage each turn",
        StunChance e => $"{N(e.Amount)}% chance to stun",
        RootAp e => $"−{N(e.Amount)} AP next turn",
        _ => effect.Type,
    };

    static string Restored(double amount, double percent, string what) =>
        amount == 0 ? $"{N(percent)}% of max {what}" : percent == 0 ? $"{N(amount)} {what}" : $"{N(amount)} {what} + {N(percent)}% of max {what}";

    static string Attacks(IReadOnlyList<string> kinds) => kinds.Count == 1 ? kinds[0] : "weapon";

    static string Attribute(string target) => AttributeKeys.All.Contains(target) ? EffectLabels.Capital(target) : target;

    static string Defense(string target) => target == DefenseKeys.Evasion ? "Evasion" : "Armor";

    static string Signed(double value) => (value > 0 ? "+" : "−") + N(Math.Abs(value));

    static string N(double value) => JsValues.ToJsString(value);
}
