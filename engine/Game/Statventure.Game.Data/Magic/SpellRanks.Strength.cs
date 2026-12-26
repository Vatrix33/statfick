using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Magic;

// Effect strength (SP14; ES 33): a tenth more a rank of what a spell's effect takes, gives or changes. What it raises is read off the 549 approved
// drafts: a spell offers it when it has such a number. Never a share of the spell's power, which Power raises, nor anything counted (stacks, uses, Action Points),
// nor what a spell does at once with a hit or a healing (more damage if, a share of it regained).
readonly partial struct SpellRanks
{
    static SpellPart Stronger(SpellPart part, SpellPart? holder, double percent)
    {
        double More(double number) => SpellRanks.More(number, percent);
        // A share of all there is: never more than all.
        double UpTo100(double number) => Math.Min(100, More(number));
        IReadOnlyList<SpellMore>? Added(IReadOnlyList<SpellMore>? more) =>
            more is null ? null : [.. more.Select(one => one with { Percent = More(one.Percent), Most = one.Most is { } most ? More(most) : null })];
        return part switch
        {
            SpellPart.Lasting e => e with { Effect = Stronger(e.Effect, percent), More = Added(e.More) },
            // The battle takes the status's own numbers and what the spell hands in for each turn times this (StatusChance.Strength).
            SpellPart.PutStatus e => e with { Strength = More(e.Strength ?? 1) },
            SpellPart.NextSpell e => e with
            {
                PowerPercent = e.PowerPercent is { } power ? More(power) : null, ManaPercent = e.ManaPercent is { } mana ? Math.Max(-100, More(mana)) : null,
                RepeatPercent = e.RepeatPercent is { } repeat ? More(repeat) : null,
            },
            SpellPart.SpellGuard { ReflectPercent: { } back } e => e with { ReflectPercent = More(back) },
            SpellPart.DrawSpells e => e with { Percent = Math.Max(-100, More(e.Percent)), ManaPercent = e.ManaPercent is { } mana ? More(mana) : null },
            SpellPart.Link e => e with { Percent = e.Moves ? UpTo100(e.Percent) : More(e.Percent) },
            SpellPart.ManaBurn e => e with { Percent = More(e.Percent) },
            SpellPart.TurnMeter e => e with { Percent = Math.Clamp(More(e.Percent), -100, 100) },
            SpellPart.SpendStatus { MorePercent: { } added } e => e with { MorePercent = More(added) },
            SpellPart.Barrier { DamagePercent: { } share } e => e with { DamagePercent = More(share) },
            SpellPart.Mana { MaxManaPercent: { } share } e => e with { MaxManaPercent = UpTo100(share) },
            SpellPart.Charge e => e with { More = Added(e.More) },
            // Healing that comes again and again, unlike one at once.
            SpellPart.Heal { MaxHpPercent: { } share } e when holder is SpellPart.Trigger => e with { MaxHpPercent = UpTo100(share) },
            // Damage over time that is a share of [X]; all of [X] each turn is the power's alone, as the text's {power} says.
            SpellPart.Damage { Percent: { } share and not 100 } e when holder is SpellPart.Trigger { At: SpellPart.Trigger.TurnStart } => e with { Percent = More(share) },
            // What comes back at whoever struck.
            SpellPart.Damage { DamagePercent: { } share } e when holder is SpellPart.Trigger { At: SpellPart.Trigger.Struck } => e with { DamagePercent = More(share) },
            _ => part,
        };
    }

    // An effect somebody has for a while, each of its numbers so much larger; a chance at most 100. What only is so, or is counted, stays.
    static Effect Stronger(Effect effect, double percent)
    {
        double More(double number) => SpellRanks.More(number, percent);
        double UpTo100(double number) => Math.Min(100, More(number));
        return effect switch
        {
            StatPercent e => e with { Amount = More(e.Amount) },
            AllStatsPercent e => e with { Amount = More(e.Amount) },
            StatPermanentPercent e => e with { Amount = More(e.Amount) },
            AllStatsPercentPerBloodSupply e => e with { Amount = More(e.Amount) },
            DefensePercent e => e with { Amount = More(e.Amount) },
            DefensePermanentPercent e => e with { Amount = More(e.Amount) },
            MaxHpPercent e => e with { Amount = More(e.Amount) },
            WeaponHitPercent e => e with { Amount = More(e.Amount) },
            IncomingWeaponHitPercent e => e with { Amount = More(e.Amount) },
            CritChancePercent e => e with { Amount = More(e.Amount) },
            CritDamagePercent e => e with { Amount = More(e.Amount) },
            ArmorPiercePercent e => e with { Amount = UpTo100(e.Amount) },
            SpellPowerPercent e => e with { Amount = More(e.Amount) },
            SpellCostPercent e => e with { Amount = UpTo100(e.Amount) },
            OutgoingAttackDamagePercent e => e with { Amount = More(e.Amount) },
            DamageDealtPercent e => e with { Amount = More(e.Amount) },
            EliteDamagePercent e => e with { Amount = More(e.Amount) },
            LowHpFury e => e with { Amount = More(e.Amount), Evasion = e.Evasion is { } evasion ? More(evasion) : null },
            IncomingAttackDamagePercent e => e with { Amount = More(e.Amount) },
            IncomingWeaponDamagePercent e => e with { Amount = More(e.Amount) },
            IncomingSpellDamagePercent e => e with { Amount = More(e.Amount) },
            IncomingElementDamagePercent e => e with { Amount = More(e.Amount) },
            IncomingRaceDamagePercent e => e with { Amount = More(e.Amount) },
            ElementResistancePercent e => e with { Amount = More(e.Amount) },
            HealingReceivedPercent e => e with { Amount = More(e.Amount) },
            HealingGivenPercent e => e with { Amount = More(e.Amount) },
            DrainHealingPercent e => e with { Amount = More(e.Amount) },
            HealingManaPercent e => e with { Amount = More(e.Amount) },
            DamageLifestealPercent e => e with { Amount = More(e.Amount) },
            WeaponLifestealPercent e => e with { Amount = More(e.Amount) },
            TurnStartRestorePercent e => e with { Hp = UpTo100(e.Hp), Mana = UpTo100(e.Mana) },
            TurnStartMaxHpLossPercent e => e with { Amount = UpTo100(e.Amount) },
            PoisonDot e => e with { Amount = More(e.Amount), PercentMaxHp = UpTo100(e.PercentMaxHp) },
            ClassPoison e => e with { Amount = More(e.Amount), PercentMaxHp = UpTo100(e.PercentMaxHp) },
            BarrierPercent e => e with { Amount = More(e.Amount) },
            RiseAgainPercent e => e with { Amount = UpTo100(e.Amount) },
            Undying e => e with { HealPercent = UpTo100(e.HealPercent) },
            IncomingSpellMissChance e => e with { Amount = UpTo100(e.Amount) },
            IncomingAttackMissChance e => e with { Amount = UpTo100(e.Amount) },
            TauntChance e => e with { Amount = UpTo100(e.Amount) },
            InterceptAllyAttackChance e => e with { Amount = UpTo100(e.Amount) },
            _ => effect,
        };
    }
}
