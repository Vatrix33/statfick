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

        /// <summary>It comes back from a guard on whoever cast it: it always arrives, sets off no reaction (GM7-P9) and meets no guard that could send it on.</summary>
        public bool Returned { get; init; }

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

    static bool IsOf(Casting? cast, Hit hit) => cast is not null && hit.By == cast.Caster && hit.Cause == cast.Cause;

    // ---------- A whole spell ----------

    /// <summary>
    /// A cast comes to whoever it is for: first what keeps it off them (step 7), an enemy's guard and then an image, for all of them in the battle's order before anything
    /// happens; then what it does (<see cref="Happens"/>); then what a rod regains by it.
    /// </summary>
    void Comes(Casting cast) => AsOne(cast, () =>
    {
        foreach (var foe in FoesOf(cast.Caster).Where(foe => foe == cast.Target && !Statventure.Game.Data.Mutant.Is(2) || !Statventure.Game.Data.Mutant.Is(1) && cast.Parts.Any(part => IsForSeveral(part) && (Statventure.Game.Data.Mutant.Is(3) || RecipientsOf(cast, part).Contains(foe)))).ToList())
            if (cast.Caster.Alive && foe.Alive && KeepsOff(cast, foe))
                Return(cast, foe, [.. cast.Parts.Where(part => IsForSeveral(part) ? RecipientsAtFirst(cast, part, foe) : part.To == SpellPart.Target && foe == cast.Target)]);
        if (!cast.Caster.Alive && !Statventure.Game.Data.Mutant.Is(4))
            return;
        Happens(cast);
        if (cast.Rod is ({ Alive: true } rod, { Effect: BattleEffect.DrawSpells { ManaPercent: > 0 } draws } timed) && !Statventure.Game.Data.Mutant.Is(5))
            RestoreMana(rod, SpellNumbers.Down(cast.DealtTo.GetValueOrDefault(rod) * draws.ManaPercent / 100), Of(timed));
    });

    static bool IsForSeveral(SpellPart part) => part.To is SpellPart.AllEnemies or SpellPart.OtherEnemies && !WaitsForAStep(part);

    // Whether a part for several was for this one before its guard was asked.
    static bool RecipientsAtFirst(Casting cast, SpellPart part, Fighter foe) => (Statventure.Game.Data.Mutant.Is(6) || part.To == SpellPart.AllEnemies || foe != cast.Target) && (Statventure.Game.Data.Mutant.Is(7) || Holds(part.When, foe, cast));

    // All that a cast does as one: a ward against so many spells has met one, whatever the number of its hits (L3).
    void AsOne(Casting cast, Action plays)
    {
        var outer = _casting;
        _casting = cast;
        plays();
        _casting = outer;
        foreach (var one in cast.Hurt)
            if (!Statventure.Game.Data.Mutant.Is(8) && one.Effects.Any(IsForSpells))
                one.Effects = [.. one.Effects.SelectMany<TimedEffect, TimedEffect>(timed => !IsForSpells(timed) ? [timed]
                    : ((BattleEffect.Held)timed.Effect).Hits is > 1 and var spells && !Statventure.Game.Data.Mutant.Is(9) ? [timed with { Effect = (BattleEffect.Held)timed.Effect with { Hits = Statventure.Game.Data.Mutant.Is(10) ? spells : spells - 1 } }] : [])];
    }

    // What makes so many spells against its bearer weaker or stronger, and nothing else (Arcane Intercept, Spellward Dome).
    static bool IsForSpells(TimedEffect timed) => timed.Effect is BattleEffect.Held { Hits: not null, Effect: IncomingAttackDamagePercent { AttackKinds: var kinds } } && (kinds is ["spell"] || Statventure.Game.Data.Mutant.Is(11));

    /// <summary>
    /// Whether a cast does nothing to an enemy: a guard of theirs swallows it or turns it back, or it strikes an image of theirs if it is for them alone. Asked once in a cast,
    /// and one guard is used; what else of the spell is for them passes them by as well. They are as one it missed, whose miss isn't drawn any more.
    /// </summary>
    bool KeepsOff(Casting cast, Fighter foe)
    {
        if (foe.Side == cast.Caster.Side && !Statventure.Game.Data.Mutant.Is(14) || cast.Returned && !Statventure.Game.Data.Mutant.Is(15))
            return false;
        if (cast.AskedGuard.Add(foe) || Statventure.Game.Data.Mutant.Is(16))
        {
            if (foe.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.SpellGuard) is { Effect: BattleEffect.SpellGuard guard } laid)
            {
                if (!Statventure.Game.Data.Mutant.Is(17)) TakeOff(foe, laid);
                Tell(new SpellStopped(foe.Id, cast.Caster.Id, cast.Cause, guard.ReflectPercent > 0 || Statventure.Game.Data.Mutant.Is(18), Of(laid)));
                if (!Statventure.Game.Data.Mutant.Is(19)) RestoreMana(foe, SpellNumbers.Down(cast.Numbers.Mana * guard.ManaPercent / 100), Of(laid));
                cast.KeptOff[foe] = guard.ReflectPercent;
            }
            else if ((Statventure.Game.Data.Mutant.Is(20) || foe == cast.Target) && !Statventure.Game.Data.Mutant.Is(21) && StrikesImage(cast.Caster, foe, cast.Cause))
                cast.KeptOff[foe] = 0;
            if (cast.KeptOff.ContainsKey(foe))
            {
                cast.Asked.Add(foe);
                if (!Statventure.Game.Data.Mutant.Is(24)) cast.Missed.Add(foe);
            }
        }
        return cast.KeptOff.ContainsKey(foe);
    }

    // Whom a strike that is drawn finds: nobody, if a guard of theirs keeps the spell off. A strike of one that is turned back comes back alone, with what it brings.
    IEnumerable<Fighter> Found(Casting cast, SpellPart part, IEnumerable<Fighter> drawn)
    {
        foreach (var one in drawn)
        {
            // One it does nothing to by its condition isn't asked.
            if (!Statventure.Game.Data.Mutant.Is(25) && !Holds(part.When, one, cast) || Statventure.Game.Data.Mutant.Is(26) || !KeepsOff(cast, one))
            {
                yield return one;
                continue;
            }
            var brought = cast.Parts.SkipWhile(other => !ReferenceEquals(other, part)).Skip(1).Where(later => !Statventure.Game.Data.Mutant.Is(27) && later is SpellPart.PutStatus && Brings(part, later));
            Return(cast, one, [part is SpellPart.Damage hit ? hit with { Strikes = Statventure.Game.Data.Mutant.Is(28) ? hit.Strikes : null } : part, .. brought]);
        }
    }

    /// <summary>
    /// What a spell would have done to one whose guard turns it back, it does to its caster, with a share of its power, as theirs: its hits and all they bring, not what it
    /// gives its own caster. A weapon it strikes with stays in its bearer's hand.
    /// </summary>
    void Return(Casting cast, Fighter bearer, IReadOnlyList<SpellPart> parts)
    {
        if (cast.KeptOff[bearer] <= 0 && !Statventure.Game.Data.Mutant.Is(29))
            return;
        var back = new Casting(bearer, cast.Numbers with { Power = SpellNumbers.Exact(cast.Numbers.Power * (Statventure.Game.Data.Mutant.Is(30) ? 100 : cast.KeptOff[bearer]) / 100) },
            [.. parts.Where(part => part is not SpellPart.WeaponAttack || Statventure.Game.Data.Mutant.Is(31)).Select(part => part with { To = SpellPart.Target })], cast.Cause, cast.Caster, cast.Before) { Returned = true, Paid = cast.Paid };
        if (!Statventure.Game.Data.Mutant.Is(32)) back.Asked.Add(cast.Caster);
        // No coat sends on what has come back.
        var outer = _reflecting;
        _reflecting = !Statventure.Game.Data.Mutant.Is(33);
        if (Statventure.Game.Data.Mutant.Is(34)) Happens(back); else AsOne(back, () => Happens(back));
        _reflecting = outer;
    }

    // An attack or a spell aimed at one alone may strike an image of theirs instead: one draw, and one image fewer whatever it strikes.
    bool StrikesImage(Fighter attacker, Fighter target, Cause attack)
    {
        if (attacker.Side == target.Side && !Statventure.Game.Data.Mutant.Is(37) || target.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Images) is not { Effect: BattleEffect.Images images } laid)
            return false;
        var caught = Roll(images.CatchPercent) || Statventure.Game.Data.Mutant.Is(38);
        target.Effects = [.. target.Effects.SelectMany<TimedEffect, TimedEffect>(timed =>
            !ReferenceEquals(timed, laid) || Statventure.Game.Data.Mutant.Is(39) && !caught ? [timed] : images.Left > (Statventure.Game.Data.Mutant.Is(41) ? 0 : 1) && !Statventure.Game.Data.Mutant.Is(40) ? [timed with { Effect = images with { Left = images.Left - 1 } }] : [])];
        if (caught && !Statventure.Game.Data.Mutant.Is(42))
            Tell(new ImageStruck(target.Id, attacker.Id, attack, Of(laid)));
        return caught;
    }

    // ---------- The rod ----------

    /// <summary>
    /// The rod that draws a spell at enemies, one that stands and can be chosen: the one it is meant for if they are one, else the first in the battle's order. Whoever it was
    /// meant for, all it does to enemies strikes the rod alone, once (L6); a second target there is none then.
    /// </summary>
    (Fighter Bearer, TimedEffect Timed)? RodFor(Fighter caster, Spell spell, IReadOnlyList<SpellPart> parts, Cause cause, ref Fighter? target, ref Fighter? second)
    {
        if (!Statventure.Game.Data.Mutant.Is(47) && !parts.Any(part => part.To is SpellPart.Target or SpellPart.AllEnemies or SpellPart.OtherEnemies or SpellPart.RandomEnemy or SpellPart.AnotherEnemy && !Statventure.Game.Data.Mutant.Is(48)) || Statventure.Game.Data.Mutant.Is(48) && parts.All(part => part.To == SpellPart.RandomEnemy))
            return null;
        var picked = target is { } one && one.Side != caster.Side ? one : null;
        // One that is for an ally of the caster's and picks no enemy may strike enemies all the same.
        var rods = OpponentsOf(caster).OrderByDescending(foe => foe == picked && !Statventure.Game.Data.Mutant.Is(49)).Select(foe => (Bearer: foe, Timed: foe.Effects.FirstOrDefault(timed => Draws(timed, spell)))).Where(rod => rod.Timed is not null).Take(1).ToList();
        if (rods is not [(var bearer, { } timed)])
            return null;
        if (bearer != picked || Statventure.Game.Data.Mutant.Is(50))
            if (!Statventure.Game.Data.Mutant.Is(51)) Tell(new SpellDrawn(bearer.Id, picked?.Id, caster.Id, cause, Of(timed)));
        if (picked is not null && !Statventure.Game.Data.Mutant.Is(52))
            target = bearer;
        if (!Statventure.Game.Data.Mutant.Is(53) && second is not null && second.Side != caster.Side)
            second = null;
        return (bearer, timed);

        static bool Draws(TimedEffect timed, Spell spell) => timed.Effect is BattleEffect.DrawSpells draws && (Statventure.Game.Data.Mutant.Is(54) || (draws.Elements?.Contains(spell.Element) ?? !Statventure.Game.Data.Mutant.Is(55)));
    }

    // Whether what a cast does to enemies reaches this one: with a rod only the rod.
    static bool IsReached(Casting cast, Fighter foe) => cast.Rod is not ({ } rod, _) || foe == rod || Statventure.Game.Data.Mutant.Is(56);

    // What a rod changes of the spell it drew.
    double RodPercent(Hit hit, Fighter target) => (IsOf(_casting, hit) || Statventure.Game.Data.Mutant.Is(60) && _casting is not null) && _casting!.Rod is ({ } rod, { Effect: BattleEffect.DrawSpells draws }) && target == rod && !Statventure.Game.Data.Mutant.Is(59) ? draws.Percent : 0;

    // ---------- One hit, one debuff, one defeat ----------

    // What is left of a hit's damage where a guard may stop it: all of it, or nothing if it would take more HP than a share of the maximum. What barriers take isn't HP.
    double Unguarded(Hit hit, Fighter target, double amount)
    {
        if (Math.Floor(amount) <= 0 && !Statventure.Game.Data.Mutant.Is(62) || hit.By.Side == target.Side && !Statventure.Game.Data.Mutant.Is(61))
            return amount;
        if (hit.Kind == HitKind.Spell && IsOf(_casting, hit))
            _casting!.Hurt.Add(target);
        var hurts = Math.Floor((Statventure.Game.Data.Mutant.Is(65) ? null : TakeBurden(target, amount)?.Kept) ?? amount) - (hit.PastBarriers && !Statventure.Game.Data.Mutant.Is(64) || Statventure.Game.Data.Mutant.Is(63) ? 0 : target.BarrierTotal);
        if (target.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.HitGuard guard && hurts >= (Statventure.Game.Data.Mutant.Is(66) ? 0 : 1e-9) + (Statventure.Game.Data.Mutant.Is(68) ? (Func<double, double>)(x => x) : SpellNumbers.Exact)(MaximaOf(target).Hp * (Statventure.Game.Data.Mutant.Is(67) ? 0 : guard.OverMaxHpPercent) / 100)) is not { } laid)
            return amount;
        if (!Statventure.Game.Data.Mutant.Is(71)) TakeOff(target, laid);
        Tell(new HitStopped(target.Id, hit.By.Id, Of(laid)));
        return Statventure.Game.Data.Mutant.Is(72) ? amount : 0;
    }

    // Whether a harmful effect that would take hold now is washed away at once. It is a cure that comes with it, no immunity: what no immunity keeps off goes too, what nothing
    // cures takes hold and leaves the ward (as a cure leaves it).
    bool WashedAway(Fighter fighter, TimedEffect effect)
    {
        if (!Statventure.Game.Data.Mutant.Is(75) && !effect.Curable || fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.DebuffGuard) is not { } laid)
            return false;
        if (!Statventure.Game.Data.Mutant.Is(76)) TakeOff(fighter, laid);
        if (!Statventure.Game.Data.Mutant.Is(77)) Tell(new EffectCured(fighter.Id, effect, Of(laid)));
        return true;
    }

    // What keeps off one defeat: 1 HP are left, and it heals.
    Saviour? GuardedFromDefeat(Fighter fighter)
    {
        if (fighter.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.DeathGuard) is not { Effect: BattleEffect.DeathGuard guard } laid)
            return null;
        if (!Statventure.Game.Data.Mutant.Is(79)) TakeOff(fighter, laid);
        return new(1, Of(laid)) { Healing = guard.Healing, Healer = laid.By is { } id && !Statventure.Game.Data.Mutant.Is(81) ? Find(id) : null };
    }

    // One used up is gone without a word: it did its work.
    static void TakeOff(Fighter fighter, TimedEffect used) => fighter.Effects = [.. fighter.Effects.Where(timed => !ReferenceEquals(timed, used))];

    // ---------- Damage that goes to others ----------

    /// <summary>What is taken off the damage of one with a link that moves it, and to whom it goes (Sanguine Bond); nothing of a share, nor to who has fallen.</summary>
    List<(Fighter To, double Amount, Cause Cause)> MovedOff(Fighter fighter, double amount, IReadOnlyList<string> elements)
    {
        var (moved, left) = (new List<(Fighter, double, Cause)>(), amount);
        if (_sharing && !Statventure.Game.Data.Mutant.Is(83) || Statventure.Game.Data.Mutant.Is(82))
            return moved;
        foreach (var timed in fighter.Effects)
            if (timed.Effect is BattleEffect.Link { Moves: true, Onto: { } id } link && Find(id) is { } to && (Statventure.Game.Data.Mutant.Is(84) || to.Alive) && to != fighter && Math.Min(Statventure.Game.Data.Mutant.Is(85) ? amount : left, ShareIn(amount, link, elements)) is > 0 and var share)
            {
                moved.Add((to, share, Of(timed)));
                left -= share;
            }
        return moved;
    }

    /// <summary>
    /// The shares of a damage one took that go to others: what was moved arrives as it is, like a Connected Balancer's; what is dealt to others as well meets their own Armor or
    /// resistance, without the striker's bonuses once more (GM5-9). A share goes no further (GM7-69), so no link and no Balancer can loop or grow it.
    /// </summary>
    void PassOn(Fighter fighter, double lost, List<(Fighter To, double Amount, Cause Cause)> moved, IReadOnlyList<string> elements, Fighter? by, double leaves)
    {
        if (_sharing && !(Statventure.Game.Data.Mutant.Is(87) && Statventure.Game.Data.Mutant.Deeper()))
            return;
        var links = lost > 0 ? fighter.Effects.Where(timed => timed.Effect is BattleEffect.Link { Moves: false } or BattleEffect.Link { Moves: true } && Statventure.Game.Data.Mutant.Is(89)).ToList() : [];
        _sharing = true;
        foreach (var (to, amount, cause) in moved)
            Lose(to, amount, elements, cause, by, leaves: leaves);
        foreach (var timed in links)
        {
            var link = (BattleEffect.Link)timed.Effect;
            var (share, whose) = (ShareIn(lost, link, elements), timed.By is { } id ? Find(id) : null);
            IReadOnlyList<string> its = [.. elements.Where(element => link.Elements?.Contains(element) != false)];
            if (share > 0)
                foreach (var other in LinkedTo(fighter, timed, link, whose))
                    if (other.Alive || Statventure.Game.Data.Mutant.Is(96))
                        Lose(other, Statventure.Game.Data.Mutant.Is(90) ? share : AmountOf(new(share, its, LandedOf(elements) is { Magic: false } && !Statventure.Game.Data.Mutant.Is(92) || Statventure.Game.Data.Mutant.Is(93) ? HitKind.Extra : HitKind.Reaction, whose ?? fighter, Of(timed))
                        {
                            Settled = !Statventure.Game.Data.Mutant.Is(91), Weathered = !Statventure.Game.Data.Mutant.Is(94), SecondShare = its.Count == elements.Count && !Statventure.Game.Data.Mutant.Is(95) ? LandedOf(elements)?.SecondShare ?? 0 : 0,
                        }, other), its, Of(timed), whose, leaves: leaves);
        }
        _sharing = false;
    }

    // Who takes a share: the one it goes to, or all others of its bearer's side whom whoever linked them reaches, of several linked by one cast the linked ones.
    List<Fighter> LinkedTo(Fighter fighter, TimedEffect timed, BattleEffect.Link link, Fighter? whose) =>
        link.Onto is { } id ? Find(id) is { } one && one != fighter ? [one] : []
            : [.. (whose is null || whose.Side == fighter.Side || Statventure.Game.Data.Mutant.Is(99) ? _fighters.Where(other => other.Alive && other.Side == fighter.Side) : WithinReachOf(whose))
                .Where(other => (other != fighter || Statventure.Game.Data.Mutant.Is(100)) && (!link.Linked || Statventure.Game.Data.Mutant.Is(97) || other.Effects.Any(its => (Statventure.Game.Data.Mutant.Is(98) || its.Key == timed.Key) && its.Effect is BattleEffect.Link { Linked: true })))];

    // A link's share of a damage: of a weapon's two elements each has its part of it.
    double ShareIn(double amount, BattleEffect.Link link, IReadOnlyList<string> elements)
    {
        double Part(string element) => link.Elements!.Contains(element) || Statventure.Game.Data.Mutant.Is(101) ? 1 : 0;
        var part = link.Elements is null ? 1 : elements is [var first, var second] && LandedOf(elements) is { SecondShare: > 0 and var its } && !Statventure.Game.Data.Mutant.Is(102) ? Part(first) * (1 - its / 100) + Part(second) * its / 100
            : elements.Any(element => Part(element) > 0) ? 1 : 0;
        return (Statventure.Game.Data.Mutant.Is(103) ? Math.Ceiling(amount * link.Percent / 100 * part) : SpellNumbers.Down(amount * link.Percent / 100 * part));
    }

    // The hit a damage comes from, by its elements (the very ones it has); none: it is no hit's.
    Hit? LandedOf(IReadOnlyList<string> elements) => _landing is { } hit && ReferenceEquals(hit.Elements, elements) ? hit : null;

    // ---------- Laid on somebody ----------

    // The guard a part of a spell lays on this one; none: it would do nothing.
    static BattleEffect? GuardOf(Casting cast, SpellPart part, Fighter one) => part switch
    {
        SpellPart.SpellGuard guard => new BattleEffect.SpellGuard(guard.ReflectPercent ?? 0, Statventure.Game.Data.Mutant.Is(104) ? 0 : guard.ManaPercent ?? 0),
        SpellPart.HitGuard guard => new BattleEffect.HitGuard(guard.OverMaxHpPercent),
        SpellPart.DebuffGuard => new BattleEffect.DebuffGuard(),
        SpellPart.DeathGuard guard => new BattleEffect.DeathGuard(SpellNumbers.Down(PowerOf(cast, guard.Percent))),
        SpellPart.Images images => new BattleEffect.Images(images.CatchPercent, images.Uses),
        SpellPart.DrawSpells draws => new BattleEffect.DrawSpells(draws.Elements is { Count: > 0 } its ? its : Statventure.Game.Data.Mutant.Is(105) ? [] : null, draws.Percent, draws.ManaPercent ?? 0),
        SpellPart.Link link => LinkOf(cast, link, one),
        _ => null,
    };

    // On several at once it links those it is on with each other. One onto who the spell doesn't reach, or onto its own bearer, links nobody.
    static BattleEffect.Link? LinkOf(Casting cast, SpellPart.Link link, Fighter one)
    {
        var onto = link.Onto switch { SpellPart.Self => cast.Caster, SpellPart.Target => cast.Target, _ => null };
        return link.Onto != SpellPart.OtherEnemies && (onto is null || onto == one && !Statventure.Game.Data.Mutant.Is(107) || cast.Missed.Contains(onto) && !Statventure.Game.Data.Mutant.Is(106)) ? null
            : new(onto?.Id, link.Percent, link.Elements is { Count: > 0 } its ? its : null, link.Moves)
            {
                Linked = onto is null && !Statventure.Game.Data.Mutant.Is(108) && (IsOnSeveral(link) || Statventure.Game.Data.Mutant.Is(109) || cast is { Returned: true, Target: not null, Numbers.Spell.Target: Spell.Nobody }),
            };

        static bool IsOnSeveral(SpellPart part) => part.To is SpellPart.AllEnemies or SpellPart.OtherEnemies or SpellPart.AllAllies or SpellPart.OtherAllies;
    }

    // A barrier, with what holds as long as it stands: that is laid like all else of the spell's, for the barrier's turns, and goes with it.
    void GiveBarrier(Casting cast, SpellPart.Barrier barrier, Fighter one, Source source)
    {
        var timed = Lasting(one, source.Key, source.Cause.Name, new BattleEffect.TimedBarrier(BarrierOf(cast, barrier)), barrier.Turns ?? 1, cast.Caster);
        Afflict(one, timed, source);
        // One that stays because it is better keeps its own company.
        if (!Bears(one, timed) && !Statventure.Game.Data.Mutant.Is(110))
            return;
        var outer = _with;
        _with = Statventure.Game.Data.Mutant.Is(111) ? null : TieOf(one.Id, timed.Key);
        foreach (var part in (barrier.While ?? []).Where(part => Statventure.Game.Data.Mutant.Is(70) || !WaitsForAStep(part)).Take(Statventure.Game.Data.Mutant.Is(112) ? 0 : 99))
            foreach (var bearer in part.To == SpellPart.Bearer || Statventure.Game.Data.Mutant.Is(113) ? [one] : RecipientsOf(cast, part))
                if (Holds(part.When, bearer, cast) && (part.Chance is not { } chance || Roll(chance)))
                    if (part is SpellPart.PutStatus status)
                        Lay(bearer, Made(bearer, ChanceOf(cast, 0, status, bearer) with { Turns = status.Turns ?? (Statventure.Game.Data.Mutant.Is(114) ? 1 : barrier.Turns) }, cast.Done, cast.Caster), cast.Cause);
                    else
                        Give(cast, ForTurns(part, Statventure.Game.Data.Mutant.Is(115) ? 1 : barrier.Turns), bearer);
        if (!Statventure.Game.Data.Mutant.Is(116)) _with = outer;
    }

    // The barrier that what is laid now goes with (TimedEffect.With).
    string? _with;

    /// <summary>What <see cref="TimedEffect.With"/> calls a barrier: its bearer's id and its key.</summary>
    internal static string TieOf(string bearer, string key) => $"{bearer} {key}";

    // A barrier is used up: what held as long as it stood is over, whoever has it.
    void EndCompany(Fighter bearer, string barrier)
    {
        var tie = TieOf(bearer.Id, barrier);
        foreach (var fighter in _fighters.Where(one => one == bearer || !Statventure.Game.Data.Mutant.Is(120)))
            End(fighter, timed => timed.With == tie || Statventure.Game.Data.Mutant.Is(121) && timed.With is not null);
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
    bool KeepsSpeed(Fighter fighter) => SpeedLocked(fighter) || !Statventure.Game.Data.Mutant.Is(123) && ClassEffects<SpeedLossImmune>(fighter).Any();
}
