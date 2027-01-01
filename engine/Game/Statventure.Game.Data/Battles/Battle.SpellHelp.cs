using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// What a spell gives (GM7 step A9; Docs/Game/Magic.md, "A cast, in order", 9): healing, barriers and Mana by the spell's power, by a maximum, by the damage
// it did, by what its caster paid and by what a healing before had left over, what a cure counts as done, and the Mana that healing brings back.
public sealed partial class Battle
{
    /// <summary>What came of a healing.</summary>
    /// <param name="Gain">The HP that came back to the one it was for.</param>
    /// <param name="CameBack">Those, and what a Connected Balancer's allies got of it.</param>
    /// <param name="Surplus">The HP it had too much, past the maximum.</param>
    /// <param name="Unused">The part of the healing's own size, before anything made it larger or smaller, that was too much: what another can be healed by without counting that twice.</param>
    internal readonly record struct Healing(double Gain, double CameBack, double Surplus, double Unused);

    sealed partial class Casting
    {
        /// <summary>To whom it was carried on, while what comes by both is given (<see cref="Gain"/>).</summary>
        public Fighter? Second { get; init; }

        /// <summary>The HP its caster paid.</summary>
        public double Paid { get; init; }

        /// <summary>What the last healing had left over, of all it healed.</summary>
        public double Surplus { get; set; }
        public double Unused { get; set; }

        /// <summary>The statuses its element has ended on its caster's side, by id, that no cure has counted yet.</summary>
        public List<(Fighter One, string Status)> PutOut { get; } = [];

        /// <summary>Whom it has rid of something harmful, or has tried to: a cure that finds nothing on them has nothing more to tell.</summary>
        public HashSet<Fighter> Relieved { get; } = [];
    }

    // The spell helps one of its caster's side. What its element puts out by that is remembered.
    void Help(Casting cast, Fighter one, double healing, SpellTouch touch, out Healing done)
    {
        var before = one.Effects;
        // What comes later isn't the cast: its element ends nothing more.
        done = HelpWith(cast.At is null ? cast.Numbers.Spell.Element : "", healing, cast.Caster, one, touch, cast.Cause);
        var gone = before.Where(timed => timed.Effect.Harmful && !Bears(one, timed)).Select(timed => timed.Effect).OfType<BattleEffect.Status>().ToList();
        cast.PutOut.AddRange(gone.Select(status => (one, status.Id)));
        if (gone.Count > 0)
            cast.Relieved.Add(one);
    }

    void Help(Casting cast, Fighter one, SpellTouch touch) => Help(cast, one, 0, touch, out _);

    // A healing, for all it is for. What it goes by is as it was when it began: its own surplus is the next one's. What is shared out passes by a Battle Standard, as a Connected Balancer's does (GM7-85).
    void Heal(Casting cast, SpellPart.Heal heal, int at)
    {
        var (unused, recipients) = (cast.Unused, RecipientsOf(cast, heal).Where(one => heal.Shared is not true || !one.Traits.Inert).ToList());
        (cast.Surplus, cast.Unused) = (0, 0);
        foreach (var one in recipients)
        {
            if (!cast.GoesOn || heal.Chance is { } chance && !Roll(chance))
                continue;
            var (healing, touch) = (HealingOf(cast, heal, one, unused, heal.Shared is true ? recipients.Count : 1), TouchOf(cast, at, one));
            // A share of nothing is no healing: nothing happens to them.
            if (healing == 0 && heal is { Percent: null, MaxHpPercent: null, Amount: null } && touch.Statuses.Count == 0)
                continue;
            cast.Done = healing;
            Help(cast, one, healing, touch, out var done);
            (cast.Surplus, cast.Unused) = (cast.Surplus + done.Surplus, cast.Unused + done.Unused);
        }
    }

    // All of it one sum, rounded down once (GM7-52), of a shared one for each. Less than none heals nobody and is a share of nothing, as everywhere.
    double HealingOf(Casting cast, SpellPart.Heal heal, Fighter one, double unused, int among) =>
        SpellNumbers.Down((GrownBy(cast, PowerOf(cast, heal.Percent)) + (heal.Amount ?? 0) + MaximaOf(one).Hp * (heal.MaxHpPercent ?? 0) / 100 + ShareOf(cast, heal.DamagePercent, heal.PaidPercent) + unused * (heal.SurplusPercent ?? 0) / 100)
            * (1 + MoreFor(heal.More, one, cast) / 100) / among);

    // A share of the damage the spell did so far, and one of the HP its caster paid.
    static double ShareOf(Casting cast, double? ofDamage, double? ofPaid) => (cast.Dealt * (ofDamage ?? 0) + cast.Paid * (ofPaid ?? 0)) / 100;

    // What a barrier takes, 1 at the least if it goes by the spell's power; 0: it is a share of nothing, and there is none.
    static double BarrierOf(Casting cast, SpellPart.Barrier barrier) =>
        Math.Max(barrier.Percent is null ? 0 : 1, SpellNumbers.Down(PowerOf(cast, barrier.Percent) + ShareOf(cast, barrier.DamagePercent, barrier.PaidPercent) + cast.Surplus * (barrier.SurplusPercent ?? 0) / 100));

    static double ManaOf(Casting cast, SpellPart.Mana mana, Fighter one) =>
        SpellNumbers.Down(PowerOf(cast, mana.Percent) + (MaximaOf(one).Mana * (mana.MaxManaPercent ?? 0) + cast.Numbers.Mana * (mana.CostPercent ?? 0)
            + (cast.At is { } moment ? MaximaOf(moment.Bearer).Hp * (mana.BearerMaxHpPercent ?? 0) : 0)) / 100);

    // Whether a part that gives something has nothing to give to anybody.
    static bool GivesNothing(Casting cast, SpellPart part) => part switch
    {
        SpellPart.Barrier barrier => BarrierOf(cast, barrier) == 0,
        SpellPart.Mana { Percent: null, MaxManaPercent: null } mana => ManaOf(cast, mana, cast.Caster) == 0,
        _ => false,
    };

    // The caster's own Mana, as much of it as there is and the other has room for (GM7-84); the other gains more or less than was given.
    void HandOn(Casting cast, SpellPart.GiveMana gift, Fighter one)
    {
        var room = Math.Ceiling(SpellNumbers.Exact(Math.Max(0, MaximaOf(one).Mana - one.Sheet.Mana) * 100 / gift.GainPercent));
        var given = TakeMana(cast.Caster, Math.Min(room, SpellNumbers.Down(PowerOf(cast, gift.Percent))), cast.Cause, null);
        RestoreMana(one, SpellNumbers.Down(given * gift.GainPercent / 100), cast.Cause);
    }

    // Harmful effects taken off. One the spell's element has put out that this would take before any other is the one it takes (Tide Ward, GM7-66). What comes later says nothing of finding none.
    void CureOf(Casting cast, SpellPart.Cure cure, Fighter one)
    {
        var first = cure.First ?? [];
        Func<TimedEffect, bool>? only = cure.Lowers is { } attribute ? timed => Lowers(timed.Effect, attribute) : null;
        var done = cast.PutOut.RemoveAll(ended => ended.One == one && first.Contains(ended.Status));
        CureUpTo(one, cure.Amount is { } amount ? amount - done : Cure.Everything, cast.Cause, first.Count > 0 ? timed => timed.Effect is BattleEffect.Status status && first.Contains(status.Id) : null, only, cure.Newest is true,
            relieved: cast.At is not null || !cast.Relieved.Add(one));
    }

    /// <summary>
    /// A healing by a spell, a skill or an item: it heals (<see cref="Healed"/>), and whoever gives it regains Mana for all the HP that came back, if something
    /// on them says so (Wellspring; GM7-67). What was too much gives none, nor does what a class's passive heals by itself.
    /// </summary>
    Healing HealAs(Fighter healer, Fighter fighter, double amount, Cause cause)
    {
        var done = Healed(fighter, amount, cause, healer);
        if (done.Gain > 0)
            AtMoment(healer, SpellPart.Trigger.Heals, fighter, amount: amount);
        if (done.CameBack > 0 && (cause.Kind != CauseKind.Class || healer.Classes.Kit.Skill(cause.Id) is not null))
            foreach (var (effect, its, _) in ClassEffects<HealingManaPercent>(healer).ToList())
                RestoreMana(healer, SpellNumbers.Down(done.CameBack * effect.Amount / 100), its);
        return done;
    }
}
