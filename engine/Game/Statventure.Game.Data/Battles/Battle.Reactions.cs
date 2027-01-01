using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

/// <summary>What a spell brings beside its hit or its healing (GM7 fills it from the spell's record and its caster).</summary>
/// <param name="Statuses">The statuses it may put on whoever it hits or helps, in the order the spell names them.</param>
sealed record SpellTouch(params IReadOnlyList<StatusChance> Statuses)
{
    /// <summary>The factor on what the reactions do that it sets off: their damage, healing and effects (a spell with twice the Resonance, the Catalyst's).</summary>
    public double ReactionStrength { get; init; } = 1;

    /// <summary>What the spell's hit does more to this one, in percent ("50 % more to Frozen ones"): it adds to the reactions' (GM7-P8).</summary>
    public double DamagePercent { get; init; }

    /// <summary>The element the spell's hit has against this one, where that isn't the same for everybody (the one it resists least); none: the hit's.</summary>
    public string? Element { get; init; }

    /// <summary>What the statuses' shares are of, where it isn't the hit or the healing they come with: one before it (Holy Bolt's blessing).</summary>
    public double? ShareOf { get; init; }

    /// <summary>What the blow did that the hit was added to: the shares are of both (GM7-64).</summary>
    public double Beside { get; init; }

    /// <summary>
    /// Not what a spell left waiting nor what a guard sends back: an answer to a blow, a toll and a spell turned back set off no reaction, and nothing that waits for a hit answers them (GM7-P9). What somebody
    /// wears or has laid against spells does what it does against an answer as well, for that is a hit; a toll is none (<see cref="Hit.Toll"/>).
    /// </summary>
    public bool Reacts { get; init; } = true;

    /// <summary>Told of each hit whether a guard has turned it aside (GM7-103); none: nobody asks.</summary>
    public Action<Fighter, bool>? Landed { get; init; }
}

/// <summary>A reaction or a status a spell would bring if it hits, and its chance in percent.</summary>
public sealed record TouchOutlook(string Id, double Chance);

/// <summary>
/// What a spell would do to a target it hits, as both are now (GM5-P5): its damage with the reactions in it, before barriers and
/// what saves a life; the reactions it would set off; the statuses it would leave, 0 % for one the target can't have.
/// </summary>
public sealed record SpellOutlook(double Damage, IReadOnlyList<TouchOutlook> Reactions, IReadOnlyList<TouchOutlook> Statuses);

// The elements' reactions (GM5 step A6; Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md; Docs/Game/Combat.md, "How it works",
// step A6), and the way a spell takes to whoever it hits or helps: GM7's casting pays for it and rolls whether it hits, then comes
// here. Only a cast spell reacts: a status's damage, a share that spreads and what worn things cast don't.
public sealed partial class Battle
{
    /// <summary>A reaction that a hit meets, with the statuses it reacts with as they were before the hit.</summary>
    sealed record Meeting(string Id, BattleReaction Reaction, IReadOnlyList<TimedEffect> Statuses)
    {
        public Cause Cause => new(CauseKind.Reaction, Id, Reaction.Name);

        /// <summary>What the hit does more, in percent; nothing by one that comes after it.</summary>
        public double DamagePercent
        {
            get
            {
                var times = Reaction.Feeds is not null ? 0 : Reaction.DamagePer switch
                {
                    BattleReaction.Status => Statuses.Count,
                    BattleReaction.Stack => Statuses.Sum(timed => ((BattleEffect.Status)timed.Effect).Stacks),
                    _ => 1,
                };
                return Math.Min(Reaction.MostDamagePercent ?? double.PositiveInfinity, Reaction.DamagePercent * times);
            }
        }
    }

    /// <summary>
    /// A spell strikes each of its targets, one after another, with all it brings (<see cref="StrikeOne"/>). What each bears is looked
    /// at before the first is struck, so a fire a gust has just spread isn't met by the same gust. Gives the HP each lost.
    /// </summary>
    internal IReadOnlyList<double> StrikeWith(Hit hit, IReadOnlyList<Fighter> targets, SpellTouch touch) => StrikeEach(hit, targets, _ => touch);

    /// <summary>The same for a spell that brings something else to each: that too is asked for all of them before the first is struck.</summary>
    internal IReadOnlyList<double> StrikeEach(Hit hit, IReadOnlyList<Fighter> targets, Func<Fighter, SpellTouch> touchOf)
    {
        var touches = targets.Select(touchOf).ToList();
        var borne = targets.Select(StatusesOn).ToList();
        return [.. targets.Select((target, i) => StrikeOne(OfElement(hit, touches[i]), target, borne[i], touches[i]))];
    }

    static HashSet<string> StatusesOn(Fighter fighter) => [.. fighter.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Status>().Select(status => status.Id)];

    static Hit OfElement(Hit hit, SpellTouch touch) => touch.Element is { } its ? hit with { Elements = [its] } : hit;

    /// <summary>
    /// A spell strikes one target: its hit, larger by the reactions it sets off and against the target as it still is; then what the
    /// reactions do; then the spell's statuses, one draw for each in their order. A caster who falls by their own spell does
    /// nothing more (GM5-7). A hit that a guard turns aside does none of it (GM7-103).
    /// </summary>
    double StrikeOne(Hit hit, Fighter target, IReadOnlySet<string> borne, SpellTouch touch)
    {
        if (!GoesOn(hit) || !target.Alive)
            return 0;
        var met = touch.Reacts ? Meetings(hit.Elements[0], target, borne) : [];
        // One that feeds a status of the spell's comes about with that.
        var atOnce = met.Where(meeting => meeting.Reaction.Feeds is null).ToList();
        var told = _events.Count;
        foreach (var meeting in atOnce)
            Tell(Reacts(hit, target, meeting, touch));
        // A spell without a hit sets off no trap, no answer.
        var full = Strengthened(hit, atOnce, touch);
        var unresisted = Unresisted(full, target, touch);
        var (dealt, stopped) = (0.0, false);
        if (hit.Power > 0)
        {
            dealt = Take(full, target, out stopped);
            touch.Landed?.Invoke(target, stopped);
        }
        if (stopped)
            // No reaction has come about by it.
            _events.RemoveRange(told, atOnce.Count);
        double ShareOf(StatusChance status) => touch.ShareOf ?? (status.Unpreventable && unresisted > 0 ? unresisted : dealt) + touch.Beside;
        foreach (var meeting in stopped ? [] : atOnce)
            Follow(hit, target, meeting, touch, dealt);
        foreach (var status in stopped ? [] : Sure(touch.Statuses, met))
        {
            if (!GoesOn(hit))
                break;
            if (!Comes(target, status))
                continue;
            var laid = Made(target, status, ShareOf(status), hit.By);
            if (met.Find(meeting => meeting.Reaction.Feeds == status.Status && meeting.Statuses.Any(timed => Bears(target, timed))) is { } fed && TakesHold(target, laid))
            {
                Tell(Reacts(hit, target, fed, touch));
                Lay(target, Made(target, status with { Stacks = int.CreateSaturating((long)status.Stacks + fed.Reaction.MoreStacks) }, ShareOf(status), hit.By), hit.Cause);
                Follow(hit, target, fed, touch, dealt);
            }
            else
                Lay(target, laid, hit.Cause);
        }
        // What a charge adds is a part of the blow, which is answered itself.
        if (hit.Power > 0 && touch.Reacts && !hit.Charged)
            Answer(hit.By, target, hit.Kind, dealt, stopped);
        return dealt;
    }

    // A toll only costs HP; nothing answers it, and nothing that waits for a hit stops it.
    double Take(Hit hit, Fighter target, out bool stopped)
    {
        stopped = false;
        return hit.Toll ? Lose(target, AmountOf(hit, target), hit.Elements, hit.Cause, hit.By) : Hurt(hit, target, out stopped);
    }

    // Whoever has fallen strikes nobody any more; a toll they left goes on (GM5-7).
    static bool GoesOn(Hit hit) => hit.By.Alive || hit.Toll;

    // The reactions a spell of an element sets off on a target, by what it bore as the spell began and still bears.
    List<Meeting> Meetings(string element, Fighter target, IReadOnlySet<string> borne)
    {
        var met = new List<Meeting>();
        foreach (var (id, reaction) in Rules.Elements.Reactions)
            if (reaction.Element == element
                && target.Effects.Where(timed => timed.Effect is BattleEffect.Status status && borne.Contains(status.Id) && ReactsWith(reaction, status)).ToList() is { Count: > 0 } statuses)
                met.Add(new(id, reaction, statuses));
        return met;
    }

    static bool ReactsWith(BattleReaction reaction, BattleEffect.Status status) => reaction.Statuses.Count == 0 || reaction.Statuses.Contains(status.Id);

    static ElementsReacted Reacts(Hit hit, Fighter target, Meeting meeting, SpellTouch touch) =>
        new(hit.By.Id, target.Id, meeting.Cause, [.. meeting.Statuses.Select(timed => ((BattleEffect.Status)timed.Effect).Id)], meeting.DamagePercent * touch.ReactionStrength);

    // In the power, so all that raises or lowers a spell's damage counts for the reaction's part and the spell's own "more damage if" as for the rest. Without the hair a share like
    // 1.15 is off by: 20 and 15 % more are 23.
    static Hit Strengthened(Hit hit, IEnumerable<Meeting> met, SpellTouch touch) =>
        hit with { Power = SpellNumbers.Exact(hit.Power * Math.Max(0, 1 + (met.Sum(meeting => meeting.DamagePercent) * touch.ReactionStrength + touch.DamagePercent) / 100)) };

    // The spell's statuses, those a reaction makes certain at 100 %.
    static IEnumerable<StatusChance> Sure(IEnumerable<StatusChance> statuses, IReadOnlyList<Meeting> met) =>
        statuses.Select(status => met.Any(meeting => meeting.Reaction.Certain == status.Status) ? status with { Chance = 100 } : status);

    static bool Bears(Fighter fighter, TimedEffect timed) => fighter.Effects.Any(other => ReferenceEquals(other, timed));

    /// <summary>
    /// What a reaction does beside making the hit larger, in this order: the statuses' rest is dealt, they spread, they end; the target
    /// loses Action Points and gets what the reaction leaves; the others are struck; the caster heals. All of it is the doing of
    /// whoever set it off. No draws.
    /// </summary>
    void Follow(Hit hit, Fighter target, Meeting meeting, SpellTouch touch, double dealt)
    {
        var (reaction, cause, caster) = (meeting.Reaction, meeting.Cause, hit.By);
        double Of(double amount) => amount * touch.ReactionStrength;
        void Give(Fighter fighter, string status) => Lay(fighter, Made(fighter, status, 1, null, reaction.Turns, 1, 0, caster), cause);
        if (!GoesOn(hit))
            return;
        foreach (var timed in meeting.Statuses)
        {
            // Those a fallen one bore spread too: the hit has set it off.
            var (status, left) = ((BattleEffect.Status)timed.Effect, TurnsLeft(target, timed));
            if (reaction.DealsRest)
                // It heals nobody as a turn's bleeding does (GM5-41); a Bloodmoon Chalice drinks of all its bearer's spells do (GM5-18).
                Drink(caster, Lose(target, OfNoHit(target, Of(TollOf(target, timed) * left), status.Kind.Element), [status.Kind.Element], cause, caster));
            if (reaction.Spreads)
                foreach (var foe in OthersOf(caster, target).ToList())
                    Lay(foe, Made(foe, status.Id, status.Stacks, null, left, status.Strength, status.Amount, caster), cause);
            if (reaction.Ends && target.Alive && Bears(target, timed))
                Wash(target, timed, cause);
        }
        if (reaction.ActionPoints > 0 && target.Alive)
            TakeNext(target, reaction.ActionPoints, ActionPointLoss.Stagger, cause);
        foreach (var effect in reaction.Effects.SelectMany(effect => LastingIn(effect, target, new($"reaction:{meeting.Id}", cause) { Times = touch.ReactionStrength })))
            Afflict(target, Lasting(target, $"reaction:{meeting.Id}", reaction.Name, effect, reaction.Turns, caster), cause);
        // One the spell brings itself has the spell's turns, and comes with its other statuses.
        if (reaction.Certain is { } certain && touch.Statuses.All(status => status.Status != certain))
            Give(target, certain);
        if (reaction.StruckGet is { } struck)
            Give(target, struck);
        var share = dealt * Of(reaction.OthersPercent) / 100;
        if (share > 0)
            foreach (var foe in OthersOf(caster, target).Where(foe => foe.Effects.Any(timed => timed.Effect is BattleEffect.Status status && ReactsWith(reaction, status))).ToList())
            {
                if (!GoesOn(hit))
                    return;
                // The caster's bonuses are in the share, the other's own resistance counts (GM5-9).
                Take(new(share, hit.Elements, HitKind.Spell, caster, cause) { Settled = true, Toll = hit.Toll }, foe, out var stopped);
                if (!stopped && reaction.StruckGet is { } too)
                    Give(foe, too);
            }
        if (reaction.CasterHealPercent > 0)
            Heal(caster, Math.Floor(dealt * Of(reaction.CasterHealPercent) / 100), cause, caster);
    }

    /// <summary>
    /// A spell helps one of its caster's side, the caster too: first it ends what its element ends on allies, then it heals, then its
    /// statuses come, one draw for each in their order. <paramref name="healing"/>: 0 for a spell that doesn't heal; a status's share
    /// is of this, whatever was missing (or of <see cref="SpellTouch.ShareOf"/>). Gives what came of the healing.
    /// </summary>
    internal Healing HelpWith(string element, double healing, Fighter caster, Fighter ally, SpellTouch touch, Cause cause)
    {
        if (!ally.Alive)
            return default;
        foreach (var reaction in Rules.Elements.Reactions.Values.Where(reaction => reaction.EndsOnAllies && reaction.Element == element))
            foreach (var timed in ally.Effects.Where(timed => !timed.Incurable && timed.Effect is BattleEffect.Status status && ReactsWith(reaction, status)).ToList())
                Wash(ally, timed, cause);
        var healed = HealAs(caster, ally, healing, cause);
        foreach (var status in touch.Statuses)
            if (Comes(ally, status))
                Lay(ally, Made(ally, status, touch.ShareOf ?? healing, caster), cause);
        return healed;
    }

    /// <summary>What a spell would do to a target it hits, by the same functions as the hit: nothing is drawn and nothing changes.</summary>
    internal SpellOutlook OutlookOf(Hit hit, Fighter target, SpellTouch touch)
    {
        hit = OfElement(hit, touch) with { Foreseen = true };
        var met = Meetings(hit.Elements[0], target, StatusesOn(target));
        var full = Strengthened(hit, met, touch);
        var (damage, unresisted) = (Landing(full, target), Unresisted(full, target, touch));
        double ChanceOf(StatusChance status) =>
            Rules.Elements.Statuses.ContainsKey(status.Status) && TakesHold(target, Made(target, status, touch.ShareOf ?? (status.Unpreventable && unresisted > 0 ? unresisted : damage), hit.By)) ? CombatRules.Chance(status.Chance) : 0;
        var statuses = Sure(touch.Statuses, met).Select(status => new TouchOutlook(status.Status, ChanceOf(status))).ToList();
        // What a reaction brings that the spell doesn't name.
        foreach (var brought in met.SelectMany(meeting => new[] { meeting.Reaction.Certain, meeting.Reaction.StruckGet }).OfType<string>())
            if (touch.Statuses.All(status => status.Status != brought) || met.Any(meeting => meeting.Reaction.StruckGet == brought))
                statuses = [.. statuses.Where(status => status.Id != brought), new(brought, ChanceOf(new(brought, 100, 1)))];
        return new(damage, [.. met.Select(meeting => new TouchOutlook(meeting.Id,
            meeting.Reaction.Feeds is { } fed ? statuses.Where(status => status.Id == fed).Select(status => status.Chance).DefaultIfEmpty(0).Max() : 100))], statuses);
    }

    // What a hit does to a target, less what a rune turns back: the number shown before it. A split light's on average.
    double Landing(Hit hit, Fighter target)
    {
        if (ShelterOf(target) is not null)
            return 0;
        var amount = SplitsLight(hit) ? ExpectedLight(hit, target) : AmountOf(hit, target);
        return amount - PreventedBy(RuneAgainst(hit, target, amount), amount);
    }
}
