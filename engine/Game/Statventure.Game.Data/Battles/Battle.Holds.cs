using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// Those a spell holds and those it shelters (GM7 step A13; Docs/Game/Magic.md, "Effects"): a stun, water, stone, ice, fear and sleep; a boss who resists; what holds as long as
// one of these, a status or a barrier lasts, and what happens as it ends; whom no damage reaches and whose debuffs wait.
public sealed partial class Battle
{
    sealed partial class Casting
    {
        /// <summary>The bosses who resisted the last part of it that says how likely one does (<see cref="SpellCondition.Resisted"/>).</summary>
        public HashSet<Fighter> Resisted { get; } = [];

        /// <summary>Those whom its last hold that says so found unable to be held again yet (<see cref="SpellCondition.Resting"/>).</summary>
        public HashSet<Fighter> Resting { get; } = [];

        /// <summary>Everybody such a part was for: they are asked for themselves, as those a hit has struck are.</summary>
        public HashSet<Fighter> Faced { get; } = [];

        /// <summary>Those whom its last hold couldn't hold at all.</summary>
        public HashSet<Fighter> Unheld { get; } = [];

        /// <summary>Whether what such a part did to somebody holds for this one: for themselves if they were among those, else for any of them.</summary>
        public bool Befell(HashSet<Fighter> those, Fighter who) => Struck.Contains(who) || Faced.Contains(who) ? those.Contains(who) : those.Count > 0;

        /// <summary>What another cast of the same spell did in this is done by this one too (Lament's two).</summary>
        public void JoinHolds(Casting other)
        {
            Resisted.UnionWith(other.Resisted);
            Resting.UnionWith(other.Resting);
            Faced.UnionWith(other.Faced);
        }
    }

    // ---------- Holds ----------

    // Somebody can't act, or can't strike. First whether they can be held so again yet, then whether a boss resists, then whether anything keeps it off.
    void Hold(Casting cast, SpellPart.Hold hold, Fighter one, Source source)
    {
        cast.Unheld.Remove(one);
        if (hold.RestTurns is not null)
        {
            cast.Faced.Add(one);
            cast.Resting.Remove(one);
            if (one.Effects.Any(timed => timed.Effect is BattleEffect.Rest rest && rest.From == hold.As))
            {
                cast.Resisted.Remove(one);
                cast.Resting.Add(one);
                Tell(new HoldWaits(one.Id, hold.As, cast.Cause));
                return;
            }
        }
        if (Resists(cast, hold.BossResistsPercent, one))
            return;
        // One that only stuns is a stun like any other, and has a stun's name.
        var stuns = hold.As == SpellPart.Hold.Stunned;
        BattleEffect effect = hold.As == SpellPart.Hold.Cowering ? new BattleEffect.Cowering()
            : new BattleEffect.Stun { As = stuns ? null : hold.As, Given = !stuns && one.Side == cast.Caster.Side, EndsWhenHit = hold.EndsWhenHit is true };
        var timed = Lasting(one, $"{source.Key}:{(stuns ? "stun" : "hold")}", stuns ? "Stunned" : cast.Cause.Name, effect, hold.Turns ?? 1, cast.Caster);
        Afflict(one, timed, source);
        if (!IsLaid(one, timed))
        {
            if (Refuses(one, timed))
                cast.Unheld.Add(one);
            return;
        }
        // From now on, so the turn it loses is the first of them (GM7-75).
        if (hold.RestTurns is { } turns)
            Put(one, Lasting(one, $"{source.Key}:rest", $"{cast.Cause.Name} (immune)", new BattleEffect.Rest(hold.As), turns, cast.Caster));
        Accompany(cast, hold.While, timed.Key, hold.Turns, one);
    }

    // Two stuns are one, the longer; what holds in a way of its own is another thing, and only the same spell's takes its place.
    static bool HoldsAlike(TimedEffect one, TimedEffect other) => one.Effect is BattleEffect.Stun { As: var way } && other.Effect is BattleEffect.Stun { As: var its } && (way is null ? its is null : one.Key == other.Key);

    // Whether what its own side gave a fighter takes the turn that is starting, and the way it is held, if that is one of its own.
    static (bool Sheltered, string? How) HeldNow(Fighter fighter)
    {
        var holds = fighter.Effects.Where(timed => timed.Effect is BattleEffect.Stun && timed.Ends > fighter.Turns).Select(timed => (BattleEffect.Stun)timed.Effect).ToList();
        return (holds.Exists(hold => hold.Given), holds.Find(hold => hold.As is not null)?.As);
    }

    /// <summary>A boss resists, by a draw of its own after the spell's; nobody else does.</summary>
    bool Resists(Casting cast, double? percent, Fighter one)
    {
        if (percent is not { } chance)
            return false;
        cast.Faced.Add(one);
        cast.Resisted.Remove(one);
        if (!one.Traits.Boss || !Roll(chance))
            return false;
        cast.Resisted.Add(one);
        Tell(new SpellResisted(one.Id, cast.Cause));
        return true;
    }

    // The first hit that lands on one who sleeps wakes them. It has done its damage, with what they took more of it while they slept.
    void Wake(Fighter fighter)
    {
        foreach (var timed in fighter.Alive ? fighter.Effects.Where(timed => timed.Effect is BattleEffect.Stun { EndsWhenHit: true }).ToList() : [])
            Break(fighter, timed);
    }

    // Something lasting is over before its time, by a blow.
    void Break(Fighter fighter, TimedEffect broken)
    {
        Tell(new EffectBroken(fighter.Id, broken));
        End(fighter, timed => ReferenceEquals(timed, broken));
    }

    // Fear keeps a fighter from attacking and casting, and from nothing else.
    static IEnumerable<Cause> FearsOf(Fighter fighter, string action) =>
        action is ActionRestriction.Attack or ActionRestriction.Spell ? fighter.Effects.Where(timed => timed.Effect is BattleEffect.Cowering).Select(Of) : [];

    // A hold's spell takes the status away that it held somebody by ("every one that is Shocked is stunned instead"): one it couldn't hold keeps it, as one who can't be frozen keeps the Chill.
    static bool TakesTheStatusOfAHold(Casting cast, SpellPart.EndStatuses ends) =>
        ends.When?.Status is { } from && ends.Statuses.Contains(from) && cast.Parts.TakeWhile(part => !ReferenceEquals(part, ends)).LastOrDefault() is SpellPart.Hold hold && hold.To == ends.To && hold.When == ends.When;

    // ---------- Statuses that come by themselves ----------

    // One a boss may resist, one with company, and one that asks what a part before it came to: none of them comes with a hit, for only after it all that is known.
    static bool ComesAlone(SpellPart part) => part is SpellPart.PutStatus { BossResistsPercent: not null } or SpellPart.PutStatus { While.Count: > 0 } or SpellPart.PutStatus { When: { Resisted: true } or { Resting: true } };

    void LayAlone(Casting cast, SpellPart.PutStatus status, int at)
    {
        foreach (var one in RecipientsOf(cast, status))
        {
            if (!cast.GoesOn)
                return;
            // The first thing a spell does to somebody is the spell's touch: it sets off reactions, and helps as any other does.
            if (!Enumerable.Range(0, at).Any(before => cast.Parts[before].To == status.To && Touches(cast.Parts[before]) && Holds(cast.Parts[before].When, one, cast)))
                if (one.Side == cast.Caster.Side)
                    Help(cast, one, TouchOf(cast, at, one));
                else
                    StrikeEach(HitOf(cast, 0), [one], foe => TouchOf(cast, at, foe));
            var laid = ChanceOf(cast, at, status, one);
            if (cast.GoesOn && Comes(one, laid) && !Resists(cast, status.BossResistsPercent, one))
                LayWithCompany(cast, status, laid, one);
        }

        static bool Touches(SpellPart part) => part is SpellPart.Damage or SpellPart.Heal or SpellPart.PutStatus && !WaitsForAStep(part);
    }

    void LayWithCompany(Casting cast, SpellPart.PutStatus status, StatusChance laid, Fighter one)
    {
        if (!Rules.Elements.Statuses.ContainsKey(laid.Status))
            return;
        var timed = Made(one, laid, cast.Done, cast.Caster);
        // In a field it lasts as long as that lies.
        if (_with is (_, null) && laid.Turns is null && Rules.Elements.Statuses[laid.Status].FixedTurns is null)
            timed = timed with { Ends = null };
        if (Lay(one, timed, cast.Cause) && StatusOn(one, laid.Status) is { } borne)
            Accompany(cast, status.While, borne.Key, status.Turns, one);
    }

    // One that others turn into at their last stack takes their place, whoever lays it (Frozen Tomb): no Chill stays beside a Frozen.
    void TakePlaceOfStacks(Fighter fighter, string status) =>
        End(fighter, timed => timed.Effect is BattleEffect.Status { Kind.Becomes: { } next } && next == status);

    // ---------- Company ----------

    /// <summary>What can hold others beside it, which go with it: a barrier, a hold, a status, another shape.</summary>
    internal static bool HasCompany(TimedEffect timed) => timed.Effect is BattleEffect.TimedBarrier or BattleEffect.Stun or BattleEffect.Cowering or BattleEffect.Status or BattleEffect.SavedStatus;

    /// <summary>The parts that hold as long as a part lasts, or wait for its end.</summary>
    static IReadOnlyList<SpellPart> CompanyOf(SpellPart part) => part switch
    {
        SpellPart.Barrier its => its.While,
        SpellPart.Hold its => its.While,
        SpellPart.PutStatus its => its.While,
        SpellPart.SpellField its => its.While,
        _ => null,
    } ?? [];

    // Whether an effect is the one that was just put on somebody: one that stays because it is better keeps its own company.
    static bool IsLaid(Fighter fighter, TimedEffect timed) => fighter.Effects.Any(other => ReferenceEquals(other.Effect, timed.Effect));

    // What holds as long as something lasts that was just put on somebody: laid like all else of the spell's, for its turns, and gone with it.
    void Accompany(Casting cast, IReadOnlyList<SpellPart>? company, string key, int? turns, Fighter one)
    {
        var outer = _with;
        _with = (TieOf(one.Id, key), turns);
        foreach (var part in (company ?? []).Where(part => !WaitsForAStep(part)))
            foreach (var bearer in part.To == SpellPart.Bearer ? [one] : RecipientsOf(cast, part))
                if (Holds(part.When, bearer, cast) && (part.Chance is not { } chance || Roll(chance)))
                    LayBeside(cast, part, turns, bearer);
        _with = outer;
    }

    void LayBeside(Casting cast, SpellPart part, int? turns, Fighter bearer)
    {
        if (part is not SpellPart.PutStatus status)
            Give(cast, ForTurns(part, turns), bearer);
        else if (!Resists(cast, status.BossResistsPercent, bearer))
            LayWithCompany(cast, status, ChanceOf(cast, 0, status, bearer) with { Turns = status.Turns ?? turns }, bearer);
    }

    // ---------- Shelter ----------

    // What keeps every damage off a fighter; none: nothing does.
    Cause? ShelterOf(Fighter fighter)
    {
        foreach (var (_, cause, _) in ClassEffects<DamageImmune>(fighter))
            return cause;
        return null;
    }

    // Damage that reaches nobody: no barrier is used up by it and nothing answers it.
    bool IsSheltered(Fighter fighter)
    {
        if (ShelterOf(fighter) is not { } shelter)
            return false;
        Tell(new DamageKeptOff(fighter.Id, shelter));
        return true;
    }

    // The turn that starts isn't counted for what harms one whose debuffs wait.
    void WaitDebuffs(Fighter fighter)
    {
        if (ClassEffects<DebuffsWait>(fighter).Any())
            fighter.Effects = [.. fighter.Effects.Select(timed => !timed.Effect.Harmful ? timed
                : timed with { Ends = timed.Ends + 1, Begins = timed.Begins >= fighter.Turns ? timed.Begins + 1 : timed.Begins })];
    }

    // What a drain gives its bearer, with what makes drains heal more or less (a Blood Moon). Only what a spell drains is one: life-steal is a share of somebody's damage.
    double Drained(Fighter fighter, double amount) => amount * Math.Max(0, 1 + ClassTotal<DrainHealingPercent>(fighter, drains => drains.Amount) / 100);
}
