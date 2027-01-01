using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// Guards and wards (GM7 step A11; Docs/Game/Magic.md, "A cast, in order", 2 and 7, and "Effects"): one spell swallowed or turned back, or made weaker as a whole, one debuff
// washed away, one great hit that does nothing, one defeat kept off, images struck in somebody's stead, the rod that draws spells, damage that goes to others too, a barrier's
// company and Speed that nothing lowers. What waits lies on its bearer as an effect (BattleEffect.Guards.cs). A blow, a spell or a damage that a guard sends on meets no guard of
// the kind again, so no two of them call each other.
public sealed partial class Battle
{
    sealed partial class Casting
    {
        /// <summary>The rod that draws all it does to enemies, with the effect that says so; none: it strikes whom it is for.</summary>
        public (Fighter Bearer, TimedEffect Timed)? Rod { get; init; }

        /// <summary>
        /// The cast this one was before a guard turned it back on whoever cast it; none: it goes its way. What comes back always arrives, sets off no reaction (GM7-P9) and meets no guard that could send it on.
        /// </summary>
        public Casting? TurnedBack { get; init; }

        /// <summary>With <see cref="TurnedBack"/>: the place that each of its parts has in that cast among those that wait (<see cref="PlaceOf"/>).</summary>
        public IReadOnlyList<int>? Places { get; init; }

        /// <summary>What it has in common with the rest of the same spell; none: nobody casts it at anybody, and no guard is asked.</summary>
        public WholeSpell? Whole { get; init; }

        /// <summary>Those from whom a guard has turned its last hit on them aside (GM7-103): what comes with that hit, each part after it until the next, does nothing to them.</summary>
        public HashSet<Fighter> Stopped { get; } = [];

        /// <summary>A hit has struck somebody, or a guard of theirs has turned it aside.</summary>
        public void Landed(Fighter one, bool stopped)
        {
            if (stopped)
                Stopped.Add(one);
            else
                Stopped.Remove(one);
        }
    }

    /// <summary>One spell as guards see it: what it does to its target and to a second one (Lament's), and all that comes back of it.</summary>
    sealed class WholeSpell
    {
        /// <summary>Those whose guards were asked, and those it does nothing to by that, each with the share of its power that comes back, in percent.</summary>
        public HashSet<Fighter> AskedGuard { get; } = [];
        public Dictionary<Fighter, double> KeptOff { get; } = [];

        /// <summary>Those a hit of it did damage to, or to their barriers.</summary>
        public HashSet<Fighter> Hurt { get; } = [];
    }

    // The cast whose hits land now: what counts for a whole spell counts for all of them.
    Casting? _casting;

    // The hit that lands now: what a share of its damage meets, and which part of it is of which of its elements.
    Hit? _landing;

    // Whether a hit is the cast's: one of its own, or what a reaction it sets off carries of one to others (Electrocute).
    static bool IsOf(Casting? cast, Hit hit) => cast is not null && hit.By == cast.Caster && (hit.Cause == cast.Cause || hit.Cause.Kind == CauseKind.Reaction);

    // ---------- A whole spell ----------

    /// <summary>
    /// A cast comes to whoever it is for: first what keeps it off them (step 7), an enemy's guard and then an image, for all of them in the battle's order before anything
    /// happens; then what it does (<see cref="Happens"/>); then what a rod regains by it.
    /// </summary>
    /// <param name="only">Which of its parts come now; none: all.</param>
    void Comes(Casting cast, Func<SpellPart, bool>? only = null)
    {
        foreach (var foe in FoesOf(cast.Caster).ToList())
        {
            List<SpellPart> its = [.. cast.Parts.Where(part => only?.Invoke(part) != false && part.To is SpellPart.Target or SpellPart.AllEnemies or SpellPart.OtherEnemies && !WaitsForAStep(part) && RecipientsOf(cast, part).Contains(foe))];
            if (cast.Caster.Alive && (foe == cast.Target || its.Count > 0) && KeepsOff(cast, foe, its))
                Return(cast, foe, its);
        }
        if (!cast.Caster.Alive)
            return;
        Happens(cast, only);
        if (cast.Rod is ({ Alive: true } rod, { Effect: BattleEffect.DrawSpells { ManaPercent: > 0 } draws } timed))
            RestoreMana(rod, SpellNumbers.Down(cast.DealtTo.GetValueOrDefault(rod) * draws.ManaPercent / 100), Of(timed));
    }

    // A spell is over: a ward against so many of them has met one, whatever the number of its hits (L3).
    static void IsOver(WholeSpell whole)
    {
        foreach (var one in whole.Hurt)
            if (one.Effects.Any(IsForSpells))
                one.Effects = [.. one.Effects.SelectMany<TimedEffect, TimedEffect>(timed => !IsForSpells(timed) ? [timed]
                    : ((BattleEffect.Held)timed.Effect).Hits is > 1 and var spells ? [timed with { Effect = (BattleEffect.Held)timed.Effect with { Hits = spells - 1 } }] : [])];
    }

    // What makes so many spells against its bearer weaker or stronger, and nothing else (Arcane Intercept, Spellward Dome).
    static bool IsForSpells(TimedEffect timed) => timed.Effect is BattleEffect.Held { Hits: not null, Effect: IncomingAttackDamagePercent { AttackKinds: ["spell"] } };

    /// <summary>
    /// Whether a cast does nothing to an enemy: a guard of theirs swallows it or turns it back, or it strikes an image of theirs if it is for them alone. Asked once in a spell,
    /// and one guard is used; what else of the spell is for them passes them by as well. They are as one it missed. (What comes back is played without asking: <see cref="Return"/>.)
    /// </summary>
    /// <param name="its">What it would do to them now: one of which nothing can come back isn't told as turned back.</param>
    bool KeepsOff(Casting cast, Fighter foe, IReadOnlyList<SpellPart> its)
    {
        if (cast.Whole is not { } whole)
            return false;
        if (whole.AskedGuard.Add(foe))
        {
            if (foe.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.SpellGuard) is { Effect: BattleEffect.SpellGuard guard } laid)
            {
                TakeOff(foe, laid);
                Tell(new SpellStopped(foe.Id, cast.Caster.Id, cast.Cause, guard.ReflectPercent > 0 && its.Any(CanComeBack), Of(laid)));
                RestoreMana(foe, SpellNumbers.Down(cast.Numbers.Mana * guard.ManaPercent / 100), Of(laid));
                whole.KeptOff[foe] = guard.ReflectPercent;
            }
            else if (foe == cast.Target && StrikesImage(cast.Caster, foe, cast.Cause))
                whole.KeptOff[foe] = 0;
        }
        if (!whole.KeptOff.ContainsKey(foe))
            return false;
        cast.Missed.Add(foe);
        return true;
    }

    // A weapon a spell strikes with stays in its bearer's hand.
    static bool CanComeBack(SpellPart part) => part is not SpellPart.WeaponAttack;

    // Whom a strike that is drawn finds: nobody, if a guard of theirs keeps the spell off. A strike of one that is turned back comes back alone, with what it brings.
    IEnumerable<Fighter> Found(Casting cast, SpellPart part, IEnumerable<Fighter> drawn)
    {
        var at = cast.Parts.TakeWhile(other => !ReferenceEquals(other, part)).Count();
        foreach (var one in drawn)
            // One it does nothing to by its condition isn't asked.
            if (Holds(part.When, one, cast) && WithItsStatuses(cast, at, one) is var its && KeepsOff(cast, one, its))
                Return(cast, one, its.Select(each => each is SpellPart.Damage hit ? hit with { Strikes = null } : each));
            else
                yield return one;
    }

    // A part for several as it plays: whoever it is for only since something has happened (one has fallen: "if it dies, every other enemy is Withered") is asked now, as a drawn
    // strike asks whom it finds. All others were asked before the spell did anything (Comes), and what was for them then has come back.
    void AskLate(Casting cast, int at)
    {
        var part = cast.Parts[at];
        if (part.To is not (SpellPart.AllEnemies or SpellPart.OtherEnemies) || cast.Whole is not { } whole)
            return;
        foreach (var foe in WithinReachOf(cast.Caster).Where(foe => IsReached(cast, foe) && (foe != cast.Target || part.To == SpellPart.AllEnemies) && Holds(part.When, foe, cast)
            && (part.When?.Defeated == true || !whole.AskedGuard.Contains(foe)) && (part is not SpellPart.PutStatus || BringerOf(cast, at, foe) == at)).ToList())
            if (cast.Caster.Alive && WithItsStatuses(cast, at, foe) is var its && KeepsOff(cast, foe, its))
                Return(cast, foe, its);
    }

    // A part, with the statuses that come with it for this one.
    static List<SpellPart> WithItsStatuses(Casting cast, int at, Fighter one) => [cast.Parts[at], .. BroughtBy(cast, at, one).Where(later => later != at).Select(later => cast.Parts[later])];

    /// <summary>
    /// What a spell would have done to one whose guard turns it back, it does to its caster, with a share of its power, as theirs: its hits and all they bring, not what it
    /// gives its own caster. What its parts ask, and what they do more, is as it was for the bearer of that guard (<see cref="MoreFor"/>). A weapon it strikes with stays in its bearer's hand.
    /// </summary>
    /// <param name="parts">What it would have done to them now.</param>
    void Return(Casting cast, Fighter bearer, IEnumerable<SpellPart> parts)
    {
        var percent = cast.Whole!.KeptOff[bearer];
        if (percent <= 0)
            return;
        var its = parts.Where(CanComeBack).ToList();
        var back = new Casting(bearer, cast.Numbers with { Power = SpellNumbers.Exact(cast.Numbers.Power * percent / 100) },
            [.. its.Select(part => part with { To = SpellPart.Target, When = null })], cast.Cause, cast.Caster, cast.Before)
        {
            TurnedBack = cast, Whole = cast.Whole, Paid = cast.Paid, Dealt = SpellNumbers.Exact(cast.Dealt * percent / 100), Places = [.. its.Select(part => PlaceOf(cast, part))],
        };
        back.Asked.Add(cast.Caster);
        // No coat sends on what has come back.
        var reflecting = _reflecting;
        _reflecting = true;
        Happens(back);
        _reflecting = reflecting;
    }

    // An attack or a spell aimed at one alone may strike an image of theirs instead: one draw, and one image fewer whatever it strikes.
    bool StrikesImage(Fighter attacker, Fighter target, Cause attack)
    {
        if (target.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Images) is not { Effect: BattleEffect.Images images } laid)
            return false;
        var caught = Roll(images.CatchPercent);
        target.Effects = [.. target.Effects.SelectMany<TimedEffect, TimedEffect>(timed =>
            !ReferenceEquals(timed, laid) ? [timed] : images.Left > 1 ? [timed with { Effect = images with { Left = images.Left - 1 } }] : [])];
        if (caught)
            Tell(new ImageStruck(target.Id, attacker.Id, attack, Of(laid)));
        return caught;
    }

    // The same of an attack with a weapon, which is made all the same, as one that misses is.
    bool IsCaught(Fighter attacker, Fighter target, Weapon weapon, Cause attack)
    {
        if (!StrikesImage(attacker, target, attack))
            return false;
        LetGo(attacker);
        StrikeMade(attacker, weapon, offHand: false);
        return true;
    }

    // ---------- The rod ----------

    /// <summary>
    /// The rod that draws a spell at enemies, one that stands and can be chosen: the one it is meant for if they are one, else the first in the battle's order. Whoever it was
    /// meant for, all it does to enemies strikes the rod alone, once (L6). None: there is none, or the spell does nothing to enemies.
    /// </summary>
    (Fighter Bearer, TimedEffect Timed)? RodFor(Fighter caster, Spell spell, IReadOnlyList<SpellPart> parts, Fighter? target)
    {
        // One that is for an ally of the caster's and picks no enemy may strike enemies all the same. At the fallen, whom the first of two casts felled, nothing is aimed any more.
        var picked = PickedFoe(caster, target);
        if (!parts.Any(part => part.To is SpellPart.AllEnemies or SpellPart.OtherEnemies or SpellPart.RandomEnemy or SpellPart.AnotherEnemy || part.To == SpellPart.Target && picked is not null))
            return null;
        foreach (var foe in OpponentsOf(caster).OrderByDescending(foe => foe == picked))
            if (foe.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.DrawSpells draws && draws.Elements?.Contains(spell.Element) != false) is { } timed)
                return (foe, timed);
        return null;
    }

    static Fighter? PickedFoe(Fighter caster, Fighter? target) => target is { Alive: true } && target.Side != caster.Side ? target : null;

    // Whom a cast is for with a rod: the rod in the place of an enemy, and then there is no second target among them.
    static (Fighter? Target, Fighter? Second) TowardsRod((Fighter Bearer, TimedEffect)? rod, Fighter caster, Fighter? target, Fighter? second) =>
        rod is not ({ } bearer, _) ? (target, second) : (PickedFoe(caster, target) is null ? target : bearer, second?.Side == caster.Side ? second : null);

    // One that was meant for the rod itself isn't drawn.
    void TellDrawn((Fighter, TimedEffect)? rod, Fighter caster, Fighter? target, Cause cause)
    {
        if (rod is ({ } bearer, { } timed) && PickedFoe(caster, target) is var picked && bearer != picked)
            Tell(new SpellDrawn(bearer.Id, picked?.Id, caster.Id, cause, Of(timed)));
    }

    // Whether what a cast does to enemies reaches this one: with a rod only the rod.
    static bool IsReached(Casting cast, Fighter foe) => cast.Rod is not ({ } rod, _) || foe == rod;

    // The others of a target's side whom what a reaction does beside it reaches: none whom a guard keeps the spell from, and beside a rod nobody (L6).
    IEnumerable<Fighter> OthersOf(Fighter caster, Fighter target) =>
        FoesOf(caster).Where(foe => foe != target && (_casting is not { } cast || cast.Caster != caster || cast.Whole?.KeptOff.ContainsKey(foe) != true && IsReached(cast, foe)));

    // What a rod changes of the spell it drew.
    double RodPercent(Hit hit, Fighter target) => IsOf(_casting, hit) && _casting!.Rod is ({ } rod, { Effect: BattleEffect.DrawSpells draws }) && target == rod ? draws.Percent : 0;

    // ---------- One hit, one debuff, one defeat ----------

    // What is left of a hit's damage where a guard may stop it: all of it, or nothing if it would take more HP than a share of the maximum. Then nothing else of the hit takes hold either (GM7-103): who
    // strikes asks whether it was stopped, and goes on as if it had missed. What a charge adds is a part of the blow before it, which was asked about alone.
    double Unguarded(Hit hit, Fighter target, double amount, out bool stopped)
    {
        stopped = false;
        if (Math.Floor(amount) <= 0 || hit.By.Side == target.Side || hit.Charged)
            return amount;
        if (hit.Kind == HitKind.Spell && IsOf(_casting, hit))
            _casting!.Whole?.Hurt.Add(target);
        if (!target.Bears<BattleEffect.HitGuard>())
            return amount;
        var hurts = OwnLoss(hit, target, amount);
        if (target.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.HitGuard guard && hurts > SpellNumbers.Exact(MaximaOf(target).Hp * guard.OverMaxHpPercent / 100)) is not { } laid)
            return amount;
        TakeOff(target, laid);
        Tell(new HitStopped(target.Id, hit.By.Id, Of(laid)));
        stopped = true;
        return 0;
    }

    // What a hit would take of somebody's own HP, in Soak's order and with nothing used up: not what a Connected Balancer's allies take, what a Warding Cord softens, what barriers hold
    // or what a link moves to somebody else.
    double OwnLoss(Hit hit, Fighter target, double amount)
    {
        amount = TakeBurden(target, amount)?.Kept ?? Math.Floor(amount);
        amount = (SoftenedBy(target, amount, hostile: true)?.Left ?? amount) - (hit.PastBarriers ? 0 : target.BarrierTotal);
        return amount - MovedOff(target, amount, hit.Elements).Sum(share => share.Amount);
    }

    // Whether a harmful effect that would take hold now is washed away at once. It is a cure that comes with it, no immunity: what no immunity keeps off goes too, what nothing
    // cures takes hold and leaves the ward (as a cure leaves it).
    bool WashedAway(Fighter fighter, TimedEffect effect)
    {
        if (!effect.Curable || fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.DebuffGuard) is not { } laid)
            return false;
        TakeOff(fighter, laid);
        Tell(new EffectCured(fighter.Id, effect, Of(laid)));
        return true;
    }

    // What keeps off one defeat: 1 HP are left, and it heals.
    Saviour? GuardedFromDefeat(Fighter fighter)
    {
        if (fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.DeathGuard) is not { Effect: BattleEffect.DeathGuard guard } laid)
            return null;
        TakeOff(fighter, laid);
        return new(1, Of(laid)) { Healing = guard.Healing, Healer = laid.By is { } id ? Find(id) : null };
    }

    // One used up is gone without a word: it did its work.
    static void TakeOff(Fighter fighter, TimedEffect used) => fighter.Effects = [.. fighter.Effects.Where(timed => !ReferenceEquals(timed, used))];

    // ---------- Damage that goes to others ----------

    /// <summary>What is taken off the damage of one with a link that moves it, and to whom it goes (Sanguine Bond); nothing of a share, nor to who has fallen.</summary>
    List<(Fighter To, double Amount, Cause Cause)> MovedOff(Fighter fighter, double amount, IReadOnlyList<string> elements)
    {
        var (moved, left) = (new List<(Fighter, double, Cause)>(), amount);
        if (_sharing)
            return moved;
        foreach (var timed in fighter.Effects)
            if (timed.Effect is BattleEffect.Link { Moves: true, Onto: { } id } link && Find(id) is { Alive: true } to && to != fighter && Math.Min(left, ShareIn(amount, link, elements)) is > 0 and var share)
            {
                moved.Add((to, share, Of(timed)));
                left -= share;
            }
        return moved;
    }

    /// <summary>
    /// The shares of a damage one took that go to others: what was moved arrives as it is, like a Connected Balancer's, but for what the other takes less of everything; what is dealt to others as well
    /// meets their own Armor or resistance, without the striker's bonuses once more (GM5-9). Anybody may fall by a share (GM7-76). It goes no further (GM7-69), so no link and no Balancer can loop or grow it.
    /// </summary>
    void PassOn(Fighter fighter, double lost, List<(Fighter To, double Amount, Cause Cause)> moved, IReadOnlyList<string> elements, Fighter? by)
    {
        if (_sharing)
            return;
        var links = lost > 0 ? fighter.Effects.Where(timed => timed.Effect is BattleEffect.Link { Moves: false }).ToList() : [];
        _sharing = true;
        foreach (var (to, amount, cause) in moved)
            Lose(to, OfNoHit(to, amount, elements), elements, cause, by, shared: true);
        foreach (var timed in links)
        {
            var link = (BattleEffect.Link)timed.Effect;
            var (share, whose) = (ShareIn(lost, link, elements), timed.By is { } id ? Find(id) : null);
            IReadOnlyList<string> its = [.. elements.Where(element => link.Elements?.Contains(element) != false)];
            if (share > 0)
                foreach (var other in LinkedTo(fighter, timed, link, whose))
                    Lose(other, AmountOf(new(share, its, LandedOf(elements) is { Magic: false } ? HitKind.Extra : HitKind.Reaction, whose ?? fighter, Of(timed))
                    {
                        Settled = true, SecondShare = its.Count == elements.Count ? LandedOf(elements)?.SecondShare ?? 0 : 0,
                    }, other), its, Of(timed), whose, shared: true);
        }
        _sharing = false;
    }

    // Who takes a share: the one it goes to, or all others of its bearer's side whom whoever linked them reaches, of several linked by one cast the linked ones.
    List<Fighter> LinkedTo(Fighter fighter, TimedEffect timed, BattleEffect.Link link, Fighter? whose) =>
        link.Onto is { } id ? Find(id) is { } one && one != fighter ? [one] : []
            : [.. (whose is null || whose.Side == fighter.Side ? _fighters.Where(other => other.Alive && other.Side == fighter.Side) : WithinReachOf(whose))
                .Where(other => other != fighter && (!link.Linked || other.Effects.Any(its => its.Key == timed.Key && its.Effect is BattleEffect.Link { Linked: true })))];

    // A link's share of a damage: of a weapon's two elements each has its part of it.
    double ShareIn(double amount, BattleEffect.Link link, IReadOnlyList<string> elements)
    {
        double Part(string element) => link.Elements!.Contains(element) ? 1 : 0;
        var part = link.Elements is null ? 1 : elements is [var first, var second] && LandedOf(elements) is { SecondShare: > 0 and var its } ? Part(first) * (1 - its / 100) + Part(second) * its / 100
            : elements.Any(element => Part(element) > 0) ? 1 : 0;
        return SpellNumbers.Down(amount * link.Percent / 100 * part);
    }

    // The hit a damage comes from, by its elements (the very ones it has); none: it is no hit's.
    Hit? LandedOf(IReadOnlyList<string> elements) => _landing is { } hit && ReferenceEquals(hit.Elements, elements) ? hit : null;

    // ---------- Laid on somebody ----------

    // The guard a part of a spell lays on this one; none: it would do nothing.
    static BattleEffect? GuardOf(Casting cast, SpellPart part, Fighter one) => part switch
    {
        SpellPart.SpellGuard guard => new BattleEffect.SpellGuard(guard.ReflectPercent ?? 0, guard.ManaPercent ?? 0),
        SpellPart.HitGuard guard => new BattleEffect.HitGuard(guard.OverMaxHpPercent),
        SpellPart.DebuffGuard => new BattleEffect.DebuffGuard(),
        SpellPart.DeathGuard guard => new BattleEffect.DeathGuard(SpellNumbers.Down(PowerOf(cast, guard.Percent))),
        SpellPart.Images images => new BattleEffect.Images(images.CatchPercent, images.Uses),
        SpellPart.DrawSpells draws => new BattleEffect.DrawSpells(draws.Elements is { Count: > 0 } its ? its : null, draws.Percent, draws.ManaPercent ?? 0),
        SpellPart.Link link => LinkOf(cast, link, one),
        _ => null,
    };

    // On several at once it links those it is on with each other. One onto who the spell doesn't reach, or onto its own bearer, links nobody.
    static BattleEffect.Link? LinkOf(Casting cast, SpellPart.Link link, Fighter one)
    {
        var onto = link.Onto switch { SpellPart.Self => cast.Caster, SpellPart.Target => cast.Target, _ => null };
        return link.Onto != SpellPart.OtherEnemies && (onto is null || onto == one || cast.Missed.Contains(onto) || cast.Stopped.Contains(onto)) ? null
            : new(onto?.Id, link.Percent, link.Elements is { Count: > 0 } its ? its : null, link.Moves)
            {
                Linked = onto is null && (IsOnSeveral(link) || cast is { TurnedBack: not null, Numbers.Spell.Target: Spell.Nobody }),
            };

        static bool IsOnSeveral(SpellPart part) => part.To is SpellPart.AllEnemies or SpellPart.OtherEnemies or SpellPart.AllAllies or SpellPart.OtherAllies;
    }

    // A barrier, with what holds as long as it stands: that is laid like all else of the spell's, for the barrier's turns, and goes with it.
    void GiveBarrier(Casting cast, SpellPart.Barrier barrier, Fighter one, Source source)
    {
        var timed = Lasting(one, source.Key, source.Cause.Name, new BattleEffect.TimedBarrier(BarrierOf(cast, barrier)), barrier.Turns ?? 1, cast.Caster);
        Afflict(one, timed, source);
        // One that stays because it is better keeps its own company.
        if (!Bears(one, timed))
            return;
        var outer = _with;
        _with = (TieOf(one.Id, timed.Key), barrier.Turns);
        foreach (var part in (barrier.While ?? []).Where(part => !WaitsForAStep(part)))
            foreach (var bearer in part.To == SpellPart.Bearer ? [one] : RecipientsOf(cast, part))
                if (Holds(part.When, bearer, cast) && (part.Chance is not { } chance || Roll(chance)))
                    if (part is SpellPart.PutStatus status)
                        Lay(bearer, Made(bearer, ChanceOf(cast, 0, status, bearer) with { Turns = status.Turns ?? barrier.Turns }, cast.Done, cast.Caster), cast.Cause);
                    else
                        Give(cast, ForTurns(part, barrier.Turns), bearer);
        _with = outer;
    }

    // The barrier that what is laid now goes with (TimedEffect.With), and its turns.
    (string Tie, int? Turns)? _with;

    /// <summary>What <see cref="TimedEffect.With"/> calls a barrier: its bearer's id and its key.</summary>
    internal static string TieOf(string bearer, string key) => $"{bearer} {key}";

    /// <summary>What waited on <paramref name="Bearer"/> for the end of a barrier that is over now.</summary>
    readonly record struct Last(Fighter Bearer, TimedEffect Timed, BattleEffect.Trigger Waits);

    // A barrier is over: what held as long as it stood is too, whoever has it. What waited for its end is noted, and plays once all that is part of that end is done (PlayLast).
    void EndCompany(Fighter bearer, string barrier, List<Last> last)
    {
        var tie = TieOf(bearer.Id, barrier);
        foreach (var fighter in _fighters)
        {
            foreach (var timed in fighter.Effects.Where(timed => timed.With == tie).ToList())
                if (timed.Effect is BattleEffect.Trigger { Part.At: SpellPart.Trigger.Ends } waits)
                {
                    Swap(fighter, timed, null);
                    last.Add(new(fighter, timed, waits));
                }
            End(fighter, timed => timed.With == tie, last);
        }
    }

    // What waited for the end of a barrier (Prism Aegis's burst) is a strike of the spell's own, only later: it may miss, sets off reactions and is answered as the cast's own (GM7-23, GM7-104). It is its
    // caster's, or its bearer's own once that one has fallen, and the fallen do nothing (GM5-7), as with a turn's start: whoever falls by the hit that broke their barrier leaves nothing behind.
    void PlayLast(List<Last> ends)
    {
        foreach (var (bearer, timed, waits) in ends)
        {
            var owner = OwnerOf(timed);
            if (bearer.Alive && (waits.Harms || owner is { Alive: true } ? owner : bearer) is { } caster)
                PlayAt(Played(timed, waits.Cast, waits.Part.Then, caster, waits.Harms ? bearer : null, new(bearer, null, null, owner, waits.Cast.Place) { Strikes = !waits.Harms, Toll = waits.Harms }), SpellPart.Trigger.Ends, 0);
        }
    }

    // A part inside another that says no turns of its own has that one's.
    static SpellPart ForTurns(SpellPart part, int? turns) => part.ForTurns is not null ? part : part switch
    {
        SpellPart.Lasting e => e with { Turns = turns },
        SpellPart.Barrier e => e with { Turns = turns },
        SpellPart.SpellGuard e => e with { Turns = turns },
        SpellPart.HitGuard e => e with { Turns = turns },
        SpellPart.DebuffGuard e => e with { Turns = turns },
        SpellPart.DeathGuard e => e with { Turns = turns },
        SpellPart.Images e => e with { Turns = turns },
        SpellPart.DrawSpells e => e with { Turns = turns },
        SpellPart.Link e => e with { Turns = turns },
        _ => part,
    };

    // ---------- Speed ----------

    // Whether nothing lowers the Speed of a fighter (GM7-24): what would still counts for all else it does. What is worn for that (SpeedLocked) also holds the turn meter.
    bool KeepsSpeed(Fighter fighter) => SpeedLocked(fighter) || ClassEffects<SpeedLossImmune>(fighter).Any();
}
