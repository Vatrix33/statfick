using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Magic;

// Effect strength (SP14; ES 33): a tenth more a rank of what a spell's effect takes, gives or changes. What it raises is read off the 549 approved
// drafts: a spell offers it when it has such a number. Never a share of the spell's power, which Power raises, nor anything counted (stacks, uses, Action Points),
// nor what a spell does at once with a hit or a healing (more damage if, a share of it regained).
//
// Only what is good for the caster's side grows (GM7-50): what helps on its own side, what harms on an enemy. What a spell takes from its own caster or their
// allies (Stone Bastion's Evasion, Immolate's fire, the price of the spell after a Supercharge) stays as its record says, and so does what it would give an enemy.
// That goes by what a part does and for whom it is, number by number, never by a spell's name.
readonly partial struct SpellRanks
{
    /// <param name="own">Whom it is for is on the caster's side.</param>
    static SpellPart Stronger(SpellPart part, SpellPart? holder, bool own, double percent, IReadOnlyDictionary<string, BattleStatus> statuses)
    {
        // A number that harms whom the part is for, or helps them; what adds nothing does neither.
        double More(double number, bool harms) => harms == own ? number : SpellRanks.More(number, percent);
        double Helping(double number) => More(number, harms: number < 0);
        double Harming(double number) => More(number, harms: number > 0);
        // A share of all there is: never more than all.
        double UpTo100(double number) => Math.Min(100, Helping(number));
        SpellMore Added(SpellMore more, bool harms) => more with { Percent = More(more.Percent, harms), Most = more.Most is { } most ? More(most, harms) : null };
        return part switch
        {
            SpellPart.Lasting e => e with { Effect = Stronger(e.Effect, own, percent), More = e.More is { } more ? [.. more.Select(one => Added(one, Harms(e.Effect, one.Percent)))] : null },
            // The battle takes the status's own numbers and what the spell hands in for each turn times this (StatusChance.Strength).
            SpellPart.PutStatus e => HelpsIts(e, statuses, own) == own ? e with { Strength = SpellRanks.More(e.Strength ?? 1, percent) } : e,
            SpellPart.NextSpell e => e with
            {
                PowerPercent = e.PowerPercent is { } power ? Helping(power) : null, ManaPercent = e.ManaPercent is { } mana ? Math.Max(-100, Harming(mana)) : null,
                RepeatPercent = e.RepeatPercent is { } repeat ? Helping(repeat) : null,
            },
            SpellPart.SpellGuard { ReflectPercent: { } back } e => e with { ReflectPercent = Helping(back) },
            SpellPart.DrawSpells e => e with { Percent = Math.Max(-100, Harming(e.Percent)), ManaPercent = e.ManaPercent is { } mana ? Helping(mana) : null },
            // Who takes the share is what counts: an enemy, or the caster in an ally's place. A caster that takes it beside them only loses.
            SpellPart.Link e when e.Onto != SpellPart.Self || own && e.Moves => e with { Percent = Math.Min(e.Moves ? 100 : double.PositiveInfinity, SpellRanks.More(e.Percent, percent)) },
            SpellPart.ManaBurn e => e with { Percent = Harming(e.Percent) },
            SpellPart.TurnMeter e => e with { Percent = Math.Clamp(Helping(e.Percent), -100, 100) },
            SpellPart.SpendStatus { MorePercent: { } added } e => e with { MorePercent = Harming(added) },
            SpellPart.Barrier { DamagePercent: { } share } e => e with { DamagePercent = Helping(share) },
            SpellPart.Mana { MaxManaPercent: { } share } e => e with { MaxManaPercent = UpTo100(share) },
            SpellPart.Charge { More: { } more } e => e with { More = [.. more.Select(one => Added(one, harms: one.Percent < 0))] },
            // Healing that comes again and again, unlike one at once.
            SpellPart.Heal { MaxHpPercent: { } share } e when holder is SpellPart.Trigger => e with { MaxHpPercent = UpTo100(share) },
            // Damage over time that is a share of [X]; all of [X] each turn is the power's alone, as the text's {power} says.
            SpellPart.Damage { Percent: { } share and not 100 } e when holder is SpellPart.Trigger { At: SpellPart.Trigger.TurnStart } => e with { Percent = Harming(share) },
            // What comes back at whoever struck.
            SpellPart.Damage { DamagePercent: { } share } e when holder is SpellPart.Trigger { At: SpellPart.Trigger.Struck } => e with { DamagePercent = Harming(share) },
            _ => part,
        };
    }

    // Whether a status does good to whoever gets it. The element's that a hit had harms, as it was struck; one nobody knows is taken for what it should be.
    static bool HelpsIts(SpellPart.PutStatus part, IReadOnlyDictionary<string, BattleStatus> statuses, bool own) =>
        part.Status is { } status && (statuses.TryGetValue(status, out var kind) ? kind.Helps : own);

    // An effect somebody has for a while, each of its amounts so much larger if that is good for the caster's side.
    static Effect Stronger(Effect effect, bool own, double percent)
    {
        double More(double number, bool harms) => harms == own ? number : SpellRanks.More(number, percent);
        return Counted.Contains(effect.GetType()) ? effect : Amounts(effect, amount => More(amount, Harms(effect, amount)), other => More(other, Battle.Harms(Amounts(effect, _ => 0, _ => other))));
    }

    // Whether so much of an effect's amount harms whoever has it.
    static bool Harms(Effect effect, double amount) => Battle.Harms(Amounts(effect, _ => amount, _ => 0));

    // Those whose amount is a sum of Action Points or a number for the others' choices, and a hold's chance, which is a part of its own.
    static IReadOnlySet<Type> Counted { get; } = new HashSet<Type> { typeof(TurnStartAp), typeof(TargetPriorityFlat), typeof(StunChance) };

    /// <summary>
    /// A lasting effect with each number that says how much changed by a function, a chance or a share of all there is never above 100: its <paramref name="amount"/>, which
    /// is also what a part's <see cref="SpellMore"/> adds points to, and any <paramref name="other"/> it has beside. What only is so, or is counted (hits, stacks, a limit), stays.
    /// </summary>
    internal static Effect Amounts(Effect effect, Func<double, double> amount, Func<double, double> other)
    {
        static double UpTo100(double number) => Math.Min(100, number);
        return effect switch
        {
            StatPercent e => e with { Amount = amount(e.Amount) },
            AllStatsPercent e => e with { Amount = amount(e.Amount) },
            StatPermanentPercent e => e with { Amount = amount(e.Amount) },
            AllStatsPercentPerBloodSupply e => e with { Amount = amount(e.Amount) },
            DefensePercent e => e with { Amount = amount(e.Amount) },
            DefensePermanentPercent e => e with { Amount = amount(e.Amount) },
            MaxHpPercent e => e with { Amount = amount(e.Amount) },
            WeaponHitPercent e => e with { Amount = amount(e.Amount) },
            IncomingWeaponHitPercent e => e with { Amount = amount(e.Amount) },
            CritChancePercent e => e with { Amount = amount(e.Amount) },
            CritDamagePercent e => e with { Amount = amount(e.Amount) },
            ArmorPiercePercent e => e with { Amount = UpTo100(amount(e.Amount)) },
            SpellPowerPercent e => e with { Amount = amount(e.Amount) },
            SpellCostPercent e => e with { Amount = UpTo100(amount(e.Amount)) },
            OutgoingAttackDamagePercent e => e with { Amount = amount(e.Amount) },
            DamageDealtPercent e => e with { Amount = amount(e.Amount) },
            EliteDamagePercent e => e with { Amount = amount(e.Amount) },
            LowHpFury e => e with { Amount = amount(e.Amount), Evasion = e.Evasion is { } evasion ? other(evasion) : null },
            IncomingAttackDamagePercent e => e with { Amount = amount(e.Amount) },
            IncomingWeaponDamagePercent e => e with { Amount = amount(e.Amount) },
            IncomingSpellDamagePercent e => e with { Amount = amount(e.Amount) },
            IncomingElementDamagePercent e => e with { Amount = amount(e.Amount) },
            IncomingRaceDamagePercent e => e with { Amount = amount(e.Amount) },
            ElementResistancePercent e => e with { Amount = amount(e.Amount) },
            HealingReceivedPercent e => e with { Amount = amount(e.Amount) },
            HealingGivenPercent e => e with { Amount = amount(e.Amount) },
            DrainHealingPercent e => e with { Amount = amount(e.Amount) },
            HealingManaPercent e => e with { Amount = amount(e.Amount) },
            DamageLifestealPercent e => e with { Amount = amount(e.Amount) },
            WeaponLifestealPercent e => e with { Amount = amount(e.Amount) },
            TurnStartRestorePercent e => e with { Hp = UpTo100(other(e.Hp)), Mana = UpTo100(other(e.Mana)) },
            TurnStartMaxHpLossPercent e => e with { Amount = UpTo100(amount(e.Amount)) },
            TurnStartAp e => e with { Amount = amount(e.Amount) },
            PoisonDot e => e with { Amount = amount(e.Amount), PercentMaxHp = UpTo100(other(e.PercentMaxHp)) },
            ClassPoison e => e with { Amount = amount(e.Amount), PercentMaxHp = UpTo100(other(e.PercentMaxHp)) },
            BarrierPercent e => e with { Amount = amount(e.Amount) },
            RiseAgainPercent e => e with { Amount = UpTo100(amount(e.Amount)) },
            Undying e => e with { HealPercent = UpTo100(other(e.HealPercent)) },
            IncomingSpellMissChance e => e with { Amount = UpTo100(amount(e.Amount)) },
            IncomingAttackMissChance e => e with { Amount = UpTo100(amount(e.Amount)) },
            StunChance e => e with { Amount = UpTo100(amount(e.Amount)) },
            TauntChance e => e with { Amount = UpTo100(amount(e.Amount)) },
            InterceptAllyAttackChance e => e with { Amount = UpTo100(amount(e.Amount)) },
            TargetPriorityFlat e => e with { Amount = amount(e.Amount) },
            _ => effect,
        };
    }
}
