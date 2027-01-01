using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// Spells as actions (GM7 step A8; the old cast, combat.js 4263–4422; Docs/Game/Magic.md, "A cast, in order"): whether one can be cast, whom it strikes, what is
// paid for it, who is missed, then what it does. Whom its parts are for is in Battle.SpellTargets.cs, what they do in Battle.SpellParts.cs.
public sealed partial class Battle
{
    /// <summary>One cast while it goes on, for the one target it has (a second one, Lament's, has one of its own).</summary>
    sealed partial class Casting(Fighter caster, SpellNumbers numbers, IReadOnlyList<SpellPart> parts, Cause cause, Fighter? target, Battle before)
    {
        public Fighter Caster { get; } = caster;

        /// <summary>The spell as its caster casts it, and its power.</summary>
        public SpellNumbers Numbers { get; } = numbers;

        /// <summary>What it does now, in this order: its own parts, or a season's.</summary>
        public IReadOnlyList<SpellPart> Parts { get; } = parts;

        /// <summary>The spell, by its id.</summary>
        public Cause Cause { get; } = cause;

        /// <summary>Whom its caster picked, or who stepped in; none: nobody is picked for it.</summary>
        public Fighter? Target { get; } = target;

        /// <summary>The battle as it was before the spell, for the conditions of its parts; where none asks anything, the battle itself.</summary>
        public Battle Before { get; } = before;

        /// <summary>Whose miss was drawn, and those who were missed.</summary>
        public HashSet<Fighter> Asked { get; } = [];
        public HashSet<Fighter> Missed { get; } = [];

        /// <summary>Those a hit of the spell's struck.</summary>
        public HashSet<Fighter> Struck { get; } = [];

        /// <summary>The damage all its hits did so far.</summary>
        public double Dealt { get; set; }

        /// <summary>That, or the healing if one came after them: what a status is a share of that comes with neither (Holy Bolt's blessing).</summary>
        public double Done { get; set; }
    }

    /// <summary>
    /// Why the one whose turn it is can't cast <paramref name="spell"/>, by its id, on <paramref name="target"/>; none: it can. Nothing is drawn
    /// and nothing changes (GM7-P6). The first reason counts, in the order of the table's first step.
    /// </summary>
    /// <param name="second">A second target, for one whose weapon carries a spell on (Lament); none: no second.</param>
    public Refusal? WhyNotCast(string spell, Fighter? target = null, Fighter? second = null)
    {
        if (WhyNotAct(0, ActionRestriction.Spell) is { } why)
            return why;
        var caster = Current!;
        if (!caster.Traits.CastsDespiteRace && RaceEffects<SpellcastingDisabled>(caster).Any())
            return Refusal.RaceCannotCast;
        if (KnownTo(caster, spell) is not var (_, cast))
            return Refusal.NotItsSpell;
        if (cast.Casters is { Count: > 0 } casters && (caster.CalledAs is not { } file || !casters.Contains(file, StringComparer.Ordinal)))
            return Refusal.OthersSpell;
        var parts = PartsOf(cast, caster);
        if (!CanPick(caster, cast, target))
            return Refusal.NoTarget;
        if (second is not null && !CanPickSecond(caster, cast, parts, target, second))
            return Refusal.NoSecondTarget;
        // One that does nothing but raise somebody from a body needs one.
        if ((cast.UsesFallen ?? (parts.Count > 0 && parts.All(part => part is SpellPart.Summon { FromFallen: true }) ? 1 : 0)) > BodiesFor(caster).Count())
            return Refusal.NoFallenEnemy;
        foreach (var summon in parts.OfType<SpellPart.Summon>())
        {
            if (Rules.Creature(summon.Creature) is null)
                return Refusal.NoSuchCreature;
            if (IsCrowded(caster, spell, summon))
                return Refusal.TooManySummons;
        }
        if (!Rules.PlaysUnfinishedSpells && LaterSteps.Of(cast, parts).Count > 0)
            return Refusal.SpellUnfinished;
        var numbers = NumbersFor(caster, spell, second is not null)!;
        return WhyNotAct(numbers.ActionPoints, ActionRestriction.Spell)
            ?? (caster.Sheet.Mana < numbers.Mana ? Refusal.TooLittleMana : cast.HpPercent > 0 && caster.Sheet.Hp <= 1 ? Refusal.TooFewHp : null);
    }

    /// <summary>
    /// The one whose turn it is casts a spell it knows. One that can't be cast (<see cref="WhyNotCast"/>) throws, and nothing was drawn or paid.
    /// </summary>
    public IReadOnlyList<BattleEvent> Cast(string spell, Fighter? target = null, Fighter? second = null) => Happened(() =>
    {
        var why = WhyNotCast(spell, target, second);
        var numbers = why is null ? NumbersFor(Current!, spell, second is not null) : null;
        var caster = Pay(numbers?.ActionPoints ?? 0, why, $"the spell {spell}");
        var (cast, parts) = (numbers!.Spell, PartsOf(numbers.Spell, caster));
        var season = cast.Seasons is { Count: > 0 } ? SeasonOf(cast, caster) : null;
        var cause = new Cause(CauseKind.Spell, spell, season is null ? cast.Name : $"{cast.Name}: {season.Name}");
        if (cast.Target == Spell.Nobody)
            target = null;
        // Whom it is meant for may not be whom it strikes (never one of the caster's own side).
        target = target is null ? null : Redirected(caster, target, HitKind.Spell);
        second = second is null ? null : Redirected(caster, second, HitKind.Spell);
        var rod = RodFor(caster, cast, parts, target);
        TellDrawn(rod, caster, target, cause);
        (target, second) = TowardsRod(rod, caster, target, second);
        var before = parts.Any(Asks) ? new Battle(this) : this;
        // Told before its price, as a skill is.
        Tell(new SpellCast(caster.Id, target?.Id, cause, numbers.ActionPoints, ActionPoints));
        TakeMana(caster, numbers.Mana, cause, caster);
        var paid = BleedFor(caster, cast.HpPercent ?? 0, cause);
        Acted(caster, ActionRestriction.Spell);
        if (season is not null)
            Tell(new SeasonTurned(caster.Id, season.Name, cause));
        Began(caster);
        // What the caster's armour has gathered goes with a spell that strikes, hit or miss, as with an attack.
        if (parts.Any(part => part is SpellPart.Damage or SpellPart.WeaponAttack))
            LetGo(caster);
        if (parts.Any(part => part is SpellPart.Damage))
            Strikes(caster, HitKind.Spell);
        var again = SpendNext(caster, cast);
        Once(numbers, paid, before, rod);
        // Cast once more by what waited for it (Recursion): for nothing, with a share of its power, and as one cast with the first for all that counts casts. To what guards somebody or draws spells
        // it is a spell of its own.
        foreach (var (percent, by) in again)
        {
            var share = numbers with { Spell = cast with { Mana = 0 }, Power = SpellNumbers.Whole(numbers.Power * percent / 100) };
            var (meant, drawn) = (target, RodFor(caster, cast, parts, target));
            (target, second) = TowardsRod(drawn, caster, target, second);
            if (!caster.Alive || second is not { Alive: true } && !Finds(new(caster, share, parts, cause, target, this) { Rod = drawn }))
                continue;
            TellDrawn(drawn, caster, meant, cause);
            Tell(new SpellRepeated(caster.Id, target?.Id, cause, by));
            Once(share, 0, parts.Any(Asks) ? new Battle(this) : this, drawn);
        }
        // A missed one counts too.
        caster.Tally = caster.Tally.WithCast(spell, cast.Element);
        AtMoment(caster, SpellPart.Trigger.Casts, only: waits => waits.Element is null || waits.Element == cast.Element);
        _arrived.Clear();

        void Once(SpellNumbers numbers, double paid, Battle before, (Fighter Bearer, TimedEffect Timed)? rod)
        {
            var whole = new WholeSpell();
            var first = new Casting(caster, numbers, parts, cause, target, before) { Paid = paid, Rod = rod, Whole = whole };
            if (second is not { Alive: true })
                Comes(first);
            else
            {
                // Carried on to another, what comes by the damage, the fall or the surplus waits for both (GM7-82).
                Comes(first, part => !IsGain(part));
                var also = new Casting(caster, numbers, [.. parts.Where(IsCarried)], cause, second, before) { Paid = paid, Whole = whole };
                var carried = second.Alive && caster.Alive;
                if (carried)
                {
                    Tell(new SpellCarried(caster.Id, second.Id, cause, Of(CarrierOf(caster)!.Value.Item)));
                    Comes(also);
                }
                // One that missed them both does nothing at all. One that a guard kept off somebody hasn't missed them.
                if (parts.Any(IsGain) && (Arrives(first) || carried && Arrives(also)))
                    Gain(first, also, second);
            }
            IsOver(whole);

            bool Arrives(Casting cast) => cast.Missed.All(whole.KeptOff.ContainsKey);
        }
    });

    /// <summary>
    /// What a spell costs a fighter who knows it now and what it does: what the picker shows, what the refusals go by and what a cast pays and does; none: it
    /// doesn't know it.
    /// </summary>
    /// <param name="second">With a second target (Lament's price).</param>
    public SpellNumbers? NumbersFor(Fighter caster, string spell, bool second = false) => KnownTo(caster, spell) is var (known, cast)
        ? SpellNumbers.Of(cast, CasterOf(caster) with { CastsInARow = caster.Tally.InARow(spell), SecondTargetPercent = second ? CarrierOf(caster)?.Effect.Amount ?? 0 : 0 }, known)
        : null;

    // One whose mod is gone is passed over (GM7-P14).
    (KnownSpell Known, Spell Spell)? KnownTo(Fighter fighter, string spell)
    {
        foreach (var known in Rules.Spells.KnownBy(fighter.Sheet))
            if (known.Known.Id == spell)
                return known;
        return null;
    }

    static IReadOnlyList<SpellPart> PartsOf(Spell spell, Fighter caster) => spell.Seasons is { Count: > 0 } ? SeasonOf(spell, caster).Parts : spell.Parts;

    // Only a boss who turns the seasons has one (GM13's); for everybody else it is the first, as in the old game.
    static SpellSeason SeasonOf(Spell spell, Fighter caster) => spell.Seasons![0];

    static bool Asks(SpellPart part) => part.When is not null || SpellRules.MoreOf(part).Count > 0;

    // The weapon that carries a spell on to a second target, the first hand's first.
    (Items.GameItem Item, ExtraTargetSpell Effect)? CarrierOf(Fighter fighter)
    {
        foreach (var carrier in WeaponEffects<ExtraTargetSpell>(fighter))
            return carrier;
        return null;
    }

    // What a spell that was carried on brings by what it did to both, each part once.
    void Gain(Casting first, Casting also, Fighter second)
    {
        var both = new Casting(first.Caster, first.Numbers, first.Parts, first.Cause, first.Target, first.Before)
        {
            Paid = first.Paid, Rod = first.Rod, Whole = first.Whole, Second = second, Dealt = first.Dealt + also.Dealt, Done = first.Done + also.Done, Surplus = first.Surplus + also.Surplus, Unused = first.Unused + also.Unused,
        };
        both.Struck.UnionWith(first.Struck.Concat(also.Struck));
        both.JoinHolds(first);
        both.JoinHolds(also);
        both.Missed.UnionWith(first.Whole!.KeptOff.Keys);
        both.Stopped.UnionWith(first.Stopped.Concat(also.Stopped));
        Happens(both, IsGain, drawn: true);
    }

    /// <summary>
    /// All a cast does for its target and everybody else it is for: who is missed first, then part by part. A caster who falls on the way does nothing more. What plays at a moment of its own (<see cref="Casting.At"/>)
    /// has nothing to do with the spell, the barrier or the share it plays in: no guard keeps it off, it goes with no barrier, and what it costs others is shared like any damage.
    /// </summary>
    void Happens(Casting cast, Func<SpellPart, bool>? only = null, bool drawn = false)
    {
        var (spell, with, sharing) = (_casting, _with, _sharing);
        (_casting, _with, _sharing) = (cast.Whole is null ? null : cast, null, false);
        PlayAll(cast, only, drawn);
        (_casting, _with, _sharing) = (spell, with, sharing);
    }

    void PlayAll(Casting cast, Func<SpellPart, bool>? only, bool drawn)
    {
        // One that misses whom it was meant for does nothing at all, as in the old game (what it loses is B1's to change: GM7-4). One a guard keeps off them does nothing to them alone, and the fallen, whom
        // the first of two casts felled, no spell misses.
        if (!drawn && cast.Target is { Alive: true } target && target.Side != cast.Caster.Side && cast.Whole?.KeptOff.ContainsKey(target) != true && Misses(cast, target))
            return;
        // Everybody it is sure to strike beside them, before anything happens. One that is all for others than its hits asks nobody.
        var struck = cast.Parts.Where(part => part is SpellPart.Damage { To: SpellPart.AllEnemies or SpellPart.OtherEnemies } && !WaitsForAStep(part)).SelectMany(part => RecipientsOf(cast, part)).ToHashSet();
        foreach (var foe in _fighters.Where(struck.Contains).ToList())
            if (cast.GoesOn)
                Misses(cast, foe);
        for (var at = 0; at < cast.Parts.Count && cast.GoesOn; at++)
            if (only?.Invoke(cast.Parts[at]) != false)
                Play(cast, at);
    }

    // Whether the spell misses somebody its damage would strike: one draw for each in a cast.
    bool Misses(Casting cast, Fighter foe)
    {
        if (cast.Asked.Add(foe) && MissedNow(cast, foe))
            cast.Missed.Add(foe);
        return cast.Missed.Contains(foe);
    }

    // By what lasts on the one it is for and the weather, and by its race (a Harpy's). An answer and a toll always arrive.
    bool MissedNow(Casting cast, Fighter foe)
    {
        if (cast.At is { Strikes: false } || !Roll(Total<BattleEffect.SpellsMissPercent>(foe, misses => misses.Amount) + RaceEffects<IncomingSpellMissChance>(foe).Sum(misses => misses.Amount) + MissChance(foe, HitKind.Spell)))
            return false;
        Tell(new SpellMissed(cast.Caster.Id, foe.Id, cast.Cause));
        AtMoment(foe, SpellPart.Trigger.Missed, cast.Caster, HitKind.Spell);
        return true;
    }
}
