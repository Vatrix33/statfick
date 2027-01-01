namespace Statventure.Game.Data.Battles;

/// <summary>
/// What a battle's state is worth to the one who chooses (GM5 step A10, GM5-12; the old forecasts, combat.js 4859–5130 and
/// 5157–5224 and 5709–5741). It knows all that stands on the field and nothing else: no draw to come, nobody else's pack. What
/// an action does is never described here, only looked at after it was tried on a copy (<see cref="Battle.WaysOf"/>); so an
/// effect nobody thought of is worth what it changes, and one that can't take hold, or is there already, nothing (faults 22
/// to 24). One judgement serves one choice: the battle isn't changed meanwhile.
/// </summary>
sealed class Judgement
{
    /// <summary>How many of a fighter's own turns are looked ahead: as long as the longest potion and its toll last.</summary>
    const int TurnsAhead = 5;

    // What a point is worth, in the old measure: damage done at once 4, HP won or lost in turns to come 2, a fall 34.
    public const double Now = 4, Fall = 34;
    const double Later = 2, BarrierShare = 0.35, ManaShare = 0.65;

    /// <summary>A fighter's part in a blow for blow of the turns to come, a turn as long as it is now: what makes it quicker brings it more of them.</summary>
    /// <param name="Dealt">The HP an attack of its takes from its enemies on average.</param>
    /// <param name="Cost">The Action Points of an attack.</param>
    /// <param name="Haste">How many of its turns come in the time of one as it is now.</param>
    /// <param name="Taken">The HP it loses in that time.</param>
    readonly record struct Pace(double Dealt, int Cost, double Haste, double Taken);

    /// <summary>What the turns to come hold for a fighter: the HP it takes from its enemies until it falls or they do, the HP it has left then.</summary>
    readonly record struct Prospect(double Dealt, double Hp);

    readonly Dictionary<(string, string), double> _blows = [];
    readonly Dictionary<string, List<(IReadOnlyList<BattleEffect> Effects, Pace Pace)>> _paces = [];
    readonly Dictionary<string, Prospect> _prospects = [];
    readonly Dictionary<string, double> _help = [];
    readonly Dictionary<string, (double Points, double Share)> _turns = [];

    readonly Battle _battle;
    readonly Fighter _actor;

    public Judgement(Battle asked, Fighter fighter)
    {
        _battle = asked.Still();
        _actor = _battle.Find(fighter.Id)!;
    }

    /// <summary>The battle as it is now, only to be looked at.</summary>
    public Battle Battle => _battle;

    public Fighter Actor => _actor;

    public static double Ratio(double value, double maximum) => Math.Clamp(value / Math.Max(1, maximum), 0, 1);

    public static double Health(Fighter fighter) => Ratio(fighter.Sheet.Hp, fighter.MaxHp ?? 0);

    /// <summary>What a point of HP given back is worth: the more, the worse the wounds.</summary>
    static double Healing(double health) => 1.6 + (1 - health) * 2.6;

    /// <summary>
    /// The damage an attack does on average, no matter how much the target has left: by its strikes alone
    /// (<see cref="Battle.OutlookOf(Fighter, Fighter)"/>), the off hand's only if the target still stands.
    /// </summary>
    static double Blow(Battle battle, Fighter attacker, Fighter target)
    {
        var strikes = battle.OutlookOf(attacker, target);
        static double Mean(StrikeOutlook strike) => strike.HitPercent / 100 * (strike.Damage + strike.CriticalPercent / 100 * (strike.CriticalDamage - strike.Damage));
        if (strikes.Count == 1)
            return Mean(strikes[0]);
        var (first, second, left) = (strikes[0], Mean(strikes[1]), target.Sheet.Hp + target.BarrierTotal);
        double Both(double damage) => damage + (damage < left ? second : 0);
        var (hit, critical) = (first.HitPercent / 100, first.CriticalPercent / 100);
        return (1 - hit) * second + hit * ((1 - critical) * Both(first.Damage) + critical * Both(first.CriticalDamage));
    }

    double Blow(Fighter attacker, Fighter target)
    {
        if (!_blows.TryGetValue((attacker.Id, target.Id), out var blow))
            _blows[(attacker.Id, target.Id)] = blow = Blow(_battle, attacker, target);
        return blow;
    }

    static double Attacks(double points, int cost) => Math.Floor(points / Math.Max(1, cost));

    /// <summary>How dangerous a fighter is to another: a turn full of attacks, the more the quicker it is (<c>combatantThreat</c>). GM7: or of its best spell.</summary>
    double Threat(Fighter fighter, Fighter to) =>
        Blow(fighter, to) * Attacks(_battle.ActionPointsOf(fighter), _battle.LoadoutOf(fighter).Cost)
            * Math.Clamp(_battle.MeterSpeedOf(fighter) / Math.Max(1, _battle.MeterSpeedOf(to)), 0.65, 1.6) + Math.Max(1, fighter.Sheet.Level) * 0.15;

    // The Action Points of a fighter's next turn as it will really start, and a factor for what it may do: a turn it loses leaves
    // a fifth, the one after it.
    (double Points, double Share) NextTurn(Fighter fighter)
    {
        if (!_turns.TryGetValue(fighter.Id, out var next))
        {
            var ahead = _battle.Ahead();
            var copy = ahead.Find(fighter.Id)!;
            next = ahead.NextTurnOf(copy) is { } points ? (points, 1) : (_battle.ActionPointsOf(fighter), copy.Alive && !fighter.Traits.Inert ? 0.2 : 0);
            _turns[fighter.Id] = next;
        }
        return next;
    }

    /// <summary>
    /// The HP a fighter of a battle like this one is expected to lose before its next turn (<c>estimateIncomingPressure</c>): what
    /// each enemy's next turn does, by how likely it is to turn against this one and whether it comes before.
    /// </summary>
    /// <param name="whole">Not from now on, but between two of its turns as quick as it is now.</param>
    double Pressure(Battle battle, Fighter fighter, bool whole = false)
    {
        var armor = new Dictionary<string, double>();
        double ArmorOf(Fighter ally) => armor.TryGetValue(ally.Id, out var known) ? known : armor[ally.Id] = battle.ValuesOf(ally).Armor;
        double Wait(Fighter one) => Math.Max(0.1, (TurnMeter.Full - (whole ? 0 : Math.Min(TurnMeter.Pushed, one.Meter))) / Math.Max(1, battle.MeterSpeedOf(one)));
        var wait = whole ? TurnMeter.Full / Math.Max(1, _battle.MeterSpeedOf(_battle.Find(fighter.Id)!)) : Wait(fighter);
        var pressure = 0.0;
        foreach (var foe in battle.FoesOf(fighter))
        {
            if (battle.MeterSpeedOf(foe) <= 0 && foe.Meter < TurnMeter.Full)
                continue;
            var (points, acts) = NextTurn(foe);
            var open = battle.OpponentsOf(foe).ToList();
            if (acts == 0 || !open.Contains(fighter))
                continue;
            double Weight(Fighter ally) => (foe.Memory.Focus == ally.Id ? 3 : 1) * (0.55 + (1 - Health(ally)) * 1.5) * (1 + Math.Min(0.8, 100 / Math.Max(100, ArmorOf(ally))));
            var share = Weight(fighter) / Math.Max(1, open.Sum(Weight));
            var blow = ReferenceEquals(battle, _battle) ? Blow(foe, fighter) : Blow(battle, foe, fighter);
            pressure += blow * Attacks(points, battle.LoadoutOf(foe).Cost) * acts * share * Math.Clamp(wait / Wait(foe), 0.2, 1.25);
        }
        return pressure;
    }

    double? _pressure;

    /// <summary>The HP the one who chooses is expected to lose before its next turn.</summary>
    public double PressureNow => _pressure ??= Pressure(_battle, _actor);

    /// <summary>The same after it has done something, on the copy it was done on.</summary>
    public double PressureAfter(Battle after)
    {
        var still = after.Still();
        return Pressure(still, still.Find(_actor.Id)!);
    }

    /// <summary>Whom to strike first, whatever the blow does (<c>targetPriority</c>). GM7 adds who heals.</summary>
    /// <param name="killChance">How likely the target falls by it.</param>
    public double Priority(Fighter target, double killChance) =>
        Math.Min(14, Threat(target, _actor) / Math.Max(1, _actor.MaxHp ?? 0) * 12)
            + (1 - Health(target)) * 9 + killChance * 36
            + (_battle.IsExposed(target) ? 3 : 0) + _battle.AttentionOn(target)
            + (_actor.Memory.Focus == target.Id ? 3 : 0)
            + (_battle.Fighters.Any(ally => ally.Alive && ally.Side == _actor.Side && ally.Id != _actor.Id && ally.Memory.Focus == target.Id) ? 2 : 0)
            + Math.Min(3, target.Meter / 300) - (target.Stunned ? 3 : 0);

    /// <summary>What an action is expected to change, all its ways together.</summary>
    /// <param name="Harm">What it takes from the enemies at once, in HP: Mana and barriers count less.</param>
    /// <param name="Falls">How many enemies fall by it, <paramref name="KillChance"/>'s left out.</param>
    /// <param name="KillChance">How likely its target falls.</param>
    /// <param name="Good">What it does the own side good, less what it costs it.</param>
    /// <param name="Ill">What lasts on the enemies by it, less what does them good.</param>
    /// <param name="Trap">A trap is laid.</param>
    public readonly record struct Outcome(double Harm, double Falls, double KillChance, double Good, double Ill, bool Trap, double Healed, double ManaRestored, Fighter? Healing)
    {
        /// <summary>Its worth, the harm to enemies at once and its target's fall left out.</summary>
        public double Rest => Falls * Fall + Good + Ill;
    }

    /// <summary>Tries an action every way it can go and weighs what it changes.</summary>
    public Outcome Try(Action<Battle> action, string? target)
    {
        var sum = new Outcome();
        Fighter? healed = null;
        foreach (var (chance, after) in _battle.WaysOf(action))
        {
            double harm = 0, falls = 0, good = 0, ill = 0, healing = 0, mana = 0;
            var trap = false;
            foreach (var (was, now) in _battle.Fighters.Zip(after.Fighters).Where(one => one.First.Alive))
            {
                var (hp, points) = (was.Sheet.Hp - now.Sheet.Hp, was.Sheet.Mana - now.Sheet.Mana);
                if (was.Side != _actor.Side)
                {
                    harm += hp + points * ManaShare + (was.BarrierTotal - now.BarrierTotal) * BarrierShare;
                    if (now.Alive)
                        ill -= Change(was, now);
                    else if (was.Id != target)
                        falls++;
                    continue;
                }
                var health = Health(was);
                // Its own side's Mana is worth nothing without a spell to cast, so nobody drinks for it alone (GM5-78). GM7 measures it for whoever knows one.
                good -= hp * Healing(health);
                healing += Math.Max(0, -hp);
                mana += Math.Max(0, -points);
                // The emergency comes on top of what the HP are worth, and so does a fall.
                if (hp < 0 && health < 0.3)
                    good += 18;
                if (hp < 0 && (healed is null || health < Health(healed)))
                    healed = was;
                if (!now.Alive)
                    good -= Fall;
                else
                    good += Change(was, now);
                foreach (var laid in now.Effects.Where(timed => !was.Effects.Contains(timed)).Select(timed => timed.Effect).OfType<BattleEffect.Trap>())
                {
                    good += 9 + Math.Min(18, Math.Max(laid.Cap, (_actor.MaxHp ?? 0) * laid.Amount / 100));
                    trap = true;
                }
            }
            sum = new(sum.Harm + harm * chance, sum.Falls + falls * chance, Math.Round(sum.KillChance + (after.Find(target ?? "") is { Alive: false } ? chance : 0), 9),
                sum.Good + good * chance, sum.Ill + ill * chance, sum.Trap || trap, sum.Healed + healing * chance, sum.ManaRestored + mana * chance, healed);
        }
        return sum;
    }

    /// <summary>
    /// What it is worth to a fighter that something lasts on it which didn't, or does no longer, and what its next turn starts
    /// without: by what its turns to come hold with it and without. HP lost or won at once are left out.
    /// </summary>
    double Change(Fighter was, Fighter now)
    {
        // Damage wears barriers down: an enemy's lost ones are counted with the harm.
        var own = was.Side == _actor.Side;
        IEnumerable<TimedEffect> Lasting(Fighter fighter) => fighter.Effects.Where(timed => timed.Effect is not BattleEffect.Trap && (own || timed.Effect is not BattleEffect.TimedBarrier));
        if (Lasting(was).SequenceEqual(Lasting(now)) && was.Waiting == now.Waiting && (!own || was.Barrier == now.Barrier))
            return 0;
        if (!_prospects.TryGetValue(was.Id, out var before))
            _prospects[was.Id] = before = ProspectOf(was, was);
        var after = ProspectOf(was, own ? now : Unscathed(was, now));
        return Later * (after.Dealt - before.Dealt + after.Hp - before.Hp) + Warded(was, now) + Mending(was, now);
    }

    // With the barriers it had.
    static Fighter Unscathed(Fighter was, Fighter now)
    {
        var fighter = now.Copy();
        fighter.Barrier = was.Barrier;
        fighter.Effects = [.. now.Effects.Where(timed => timed.Effect is not BattleEffect.TimedBarrier), .. was.Effects.Where(timed => timed.Effect is BattleEffect.TimedBarrier)];
        return fighter;
    }

    /// <summary>
    /// The turns to come of a fighter as it is in this battle, but with what lasts on <paramref name="now"/> and waits for it: each turn
    /// starts by the real rules, and between two of them its enemies take what they are expected to. It ends as the fighter falls,
    /// or its side has taken all its enemies' HP, wherever in a turn that is, so that every point counts.
    /// </summary>
    Prospect ProspectOf(Fighter fighter, Fighter now)
    {
        var ahead = _battle.Ahead();
        var copy = ahead.Find(fighter.Id)!;
        (copy.Effects, copy.Waiting, copy.Barrier) = (now.Effects, now.Waiting, now.Barrier);
        double hp = copy.Sheet.Hp, dealt = 0, left = _battle.FoesOf(fighter).Sum(foe => foe.Sheet.Hp + foe.BarrierTotal);
        var help = HelpOf(fighter);
        if (_battle.Current?.Id == fighter.Id)
        {
            dealt = Math.Min(left, Dealt(PaceOf(copy), _battle.ActionPoints));
            left -= dealt;
        }
        for (var turn = 1; turn <= TurnsAhead && left > 0; turn++)
        {
            var taken = Math.Max(0, PaceOf(copy).Taken - ahead.SoakedBy(copy, PaceOf(copy).Taken));
            // How much of the time to its next turn it stands.
            var stands = taken > hp ? hp / taken : 1;
            var start = Math.Max(0, hp - taken);
            if (stands < 1 && ahead.SavedBy(copy) is { } saved)
                (start, stands) = (saved, 1);
            copy.Sheet = copy.Sheet with { Hp = Math.Max(1, (int)Math.Ceiling(start)) };
            var before = copy.Sheet.Hp;
            var points = ahead.NextTurnOf(copy);
            var own = Dealt(PaceOf(copy), points ?? 0) * PaceOf(copy).Haste;
            // And how much of it its enemies do.
            var lasts = own + help > left ? left / (own + help) : 1;
            dealt += Math.Min(stands, lasts) * own;
            if (lasts < stands)
                return new(dealt, stands < 1 ? hp - lasts * taken : Math.Max(0, start + copy.Sheet.Hp - before + (1 - lasts) * taken));
            hp = Math.Max(0, start + copy.Sheet.Hp - before);
            left -= own + help;
            if (stands < 1 || hp <= 0)
                return new(dealt, 0);
        }
        return new(dealt, hp);
    }

    // The HP the others of its side take from their enemies in the time of one of its turns.
    double HelpOf(Fighter fighter)
    {
        if (_help.TryGetValue(fighter.Id, out var help))
            return help;
        help = _battle.Fighters.Where(ally => ally.Alive && ally.Side == fighter.Side && ally.Id != fighter.Id)
            .Sum(ally => _battle.OpponentsOf(ally).Select(foe => Blow(ally, foe)).DefaultIfEmpty(0).Average() * Attacks(_battle.ActionPointsOf(ally), _battle.LoadoutOf(ally).Cost) * Quicker(ally, fighter));
        return _help[fighter.Id] = help;
    }

    // How many turns one has in the time of another's.
    double Quicker(Fighter one, Fighter other) => Math.Max(0, _battle.MeterSpeedOf(one)) / Math.Max(1, _battle.MeterSpeedOf(other));

    static double Dealt(Pace pace, double points) => pace.Dealt * Attacks(points, pace.Cost);

    /// <summary>A fighter's pace with what lasts on it now: kept for each set of effects that can matter to a blow, for it takes a look at every enemy.</summary>
    Pace PaceOf(Fighter fighter)
    {
        var effects = fighter.Effects.Select(timed => timed.Effect).Where(MattersToBlows).ToList();
        if (!_paces.TryGetValue(fighter.Id, out var known))
            _paces[fighter.Id] = known = [];
        if (known.FirstOrDefault(one => one.Effects.SequenceEqual(effects)) is { Effects: not null } kept)
            return kept.Pace;
        var copy = _battle.Still();
        var one = copy.Find(fighter.Id)!;
        one.Effects = fighter.Effects;
        var pace = new Pace(copy.OpponentsOf(one).Select(foe => Blow(copy, one, foe)).DefaultIfEmpty(0).Average(), copy.LoadoutOf(one).Cost,
            Math.Max(0, copy.MeterSpeedOf(one)) / Math.Max(1, _battle.MeterSpeedOf(_battle.Find(fighter.Id)!)), Pressure(copy, one, whole: true));
        known.Add((effects, pace));
        return pace;
    }

    // Those that change no number of a blow; what they do shows as the turns start, or isn't a blow's.
    static bool MattersToBlows(BattleEffect effect) => effect is not (BattleEffect.Regeneration or BattleEffect.Poison or BattleEffect.Burn or BattleEffect.DelayedLoss
        or BattleEffect.Stun or BattleEffect.Steadfast or BattleEffect.DebuffImmune or BattleEffect.TurnActionPoints or BattleEffect.TimedBarrier or BattleEffect.HealingPercent
        or BattleEffect.Undying or BattleEffect.RiseAgain or BattleEffect.Season or BattleEffect.StatusWard or BattleEffect.Trap or BattleEffect.SpellsMissPercent
        or BattleEffect.SpellPowerPercent or BattleEffect.SpellCostPercent or BattleEffect.SpellDamagePercent or BattleEffect.Trigger or BattleEffect.NextSpell
        or BattleEffect.SpellGuard or BattleEffect.HitGuard or BattleEffect.DebuffGuard or BattleEffect.DeathGuard or BattleEffect.Images or BattleEffect.DrawSpells or BattleEffect.Link);

    // Healing that is worth more or less, or none at all: what the coming turns don't show, for nobody knows who will heal. The old
    // measure: for each percent and turn a half for the wounded, a tenth for the others.
    double Mending(Fighter was, Fighter now)
    {
        double Of(Fighter fighter) => fighter.Effects.Sum(timed => timed.Effect.Of<BattleEffect.HealingPercent>().Sum(healing => healing.Amount) * Left(fighter, timed));
        return (Of(now) - Of(was)) * (Health(was) < 0.6 ? 0.5 : 0.1);
    }

    static double Left(Fighter fighter, TimedEffect timed) => Math.Clamp((timed.Ends ?? int.MaxValue) - fighter.Turns, 0, TurnsAhead);

    /// <summary>
    /// What a new immunity is worth: what the enemies' own blows would leave on its bearer without it, as far as they turn against
    /// this one, for as long as it lasts.
    /// </summary>
    double Warded(Fighter was, Fighter now)
    {
        var ward = now.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.Steadfast or BattleEffect.DebuffImmune && !was.Effects.Contains(timed));
        if (ward is null)
            return 0;
        var warded = _battle.Copy();
        warded.Find(was.Id)!.Effects = [.. was.Effects, ward];
        double Leaves(Battle on, Fighter foe)
        {
            var turn = on.InTurnOf(foe, _battle.LoadoutOf(foe).Cost);
            // One who can't strike at it now, in a duel with somebody else or forbidden to, leaves nothing on it.
            return turn.WhyNotAttack(turn.Find(was.Id)!) is not null ? 0 : turn.WaysOf(trying => trying.Attack(trying.Find(was.Id)!))
                .Sum(way => way.After.Find(was.Id) is { Alive: true } struck ? way.Chance * Later * Lost(was, struck) : 0);
        }
        var allies = _battle.Fighters.Count(ally => ally.Alive && ally.Side == was.Side);
        return _battle.FoesOf(was).Where(foe => !foe.Traits.Inert).Sum(foe => Leaves(_battle, foe) - Leaves(warded, foe)) / allies * Left(now, ward);
    }

    // The HP and the damage that what a blow left on a fighter costs it in the turns to come.
    double Lost(Fighter was, Fighter struck)
    {
        var left = struck.Effects.Where(timed => !was.Effects.Contains(timed)).ToList();
        if (left.Count == 0 && struck.Waiting == was.Waiting)
            return 0;
        if (!_prospects.TryGetValue(was.Id, out var before))
            _prospects[was.Id] = before = ProspectOf(was, was);
        var bearing = was.Copy();
        (bearing.Effects, bearing.Waiting) = ([.. was.Effects, .. left], struck.Waiting);
        var after = ProspectOf(was, bearing);
        return before.Dealt - after.Dealt + before.Hp - after.Hp;
    }
}
