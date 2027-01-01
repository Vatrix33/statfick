from ed import *
edit(B+'Battle.SpellGuards.cs',
('''        /// <summary>What it has in common with the rest of the same spell; none: nobody casts it at anybody, and no guard is asked.</summary>
        public WholeSpell? Whole { get; init; }
''','''        /// <summary>What it has in common with the rest of the same spell; none: nobody casts it at anybody, and no guard is asked.</summary>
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
'''),
('''    // What is left of a hit's damage where a guard may stop it: all of it, or nothing if it would take more HP than a share of the maximum. What a charge adds is a part of the blow before it, which was
    // asked about alone.
    double Unguarded(Hit hit, Fighter target, double amount)
    {
''','''    // What is left of a hit's damage where a guard may stop it: all of it, or nothing if it would take more HP than a share of the maximum. Then nothing else of the hit takes hold either (GM7-103): who
    // strikes asks whether it was stopped, and goes on as if it had missed. What a charge adds is a part of the blow before it, which was asked about alone.
    double Unguarded(Hit hit, Fighter target, double amount, out bool stopped)
    {
        stopped = false;
'''),
('''        Tell(new HitStopped(target.Id, hit.By.Id, Of(laid)));
        return 0;
''','''        Tell(new HitStopped(target.Id, hit.By.Id, Of(laid)));
        stopped = true;
        return 0;
'''),
('|| onto == one || cast.Missed.Contains(onto)) ? null','|| onto == one || cast.Missed.Contains(onto) || cast.Stopped.Contains(onto)) ? null'))
edit(B+'Battle.Damage.cs',
('''    /// then the fall if it was the last, then the traps a spell sets off. Nothing happens to the fallen (fault 20). Gives the HP
    /// lost.
    /// </summary>
    double Hurt(Hit hit, Fighter target)
    {
''','''    /// then the fall if it was the last, then the traps a spell sets off. Nothing happens to the fallen (fault 20). Gives the HP
    /// lost.
    /// </summary>
    double Hurt(Hit hit, Fighter target) => Hurt(hit, target, out _);

    /// <summary>The same, and whether a guard has turned the hit aside (<see cref="Unguarded"/>).</summary>
    double Hurt(Hit hit, Fighter target, out bool stopped)
    {
        stopped = false;
'''),
('Soak(target, Unguarded(hit, target, amount - TurnBack(hit, target, amount)), hit.Elements','Soak(target, Unguarded(hit, target, amount - TurnBack(hit, target, amount), out stopped), hit.Elements'))
edit(B+'Battle.Reactions.cs',
('''    public bool Reacts { get; init; } = true;
}
''','''    public bool Reacts { get; init; } = true;

    /// <summary>Told of each hit whether a guard has turned it aside (GM7-103); none: nobody asks.</summary>
    public Action<Fighter, bool>? Landed { get; init; }
}
'''),
('''    /// reactions do; then the spell's statuses, one draw for each in their order. A caster who falls by their own spell does
    /// nothing more (GM5-7).
''','''    /// reactions do; then the spell's statuses, one draw for each in their order. A caster who falls by their own spell does
    /// nothing more (GM5-7). A hit that a guard turns aside does none of it (GM7-103).
'''),
('''        var atOnce = met.Where(meeting => meeting.Reaction.Feeds is null).ToList();
        foreach (var meeting in atOnce)
''','''        var atOnce = met.Where(meeting => meeting.Reaction.Feeds is null).ToList();
        var told = _events.Count;
        foreach (var meeting in atOnce)
'''),
('''        var dealt = hit.Power <= 0 ? 0 : Take(full, target);
''','''        var (dealt, stopped) = (0.0, false);
        if (hit.Power > 0)
        {
            dealt = Take(full, target, out stopped);
            touch.Landed?.Invoke(target, stopped);
        }
        if (stopped)
            // No reaction has come about by it.
            _events.RemoveRange(told, atOnce.Count);
'''),
('''        foreach (var meeting in atOnce)
            Follow(hit, target, meeting, touch, dealt);
        foreach (var status in Sure(touch.Statuses, met))
''','''        foreach (var meeting in stopped ? [] : atOnce)
            Follow(hit, target, meeting, touch, dealt);
        foreach (var status in stopped ? [] : Sure(touch.Statuses, met))
'''),
('''            Answer(hit.By, target, hit.Kind, dealt);
        return dealt;
    }

    // A toll only costs HP; nothing answers it.
    double Take(Hit hit, Fighter target) => hit.Toll ? Lose(target, AmountOf(hit, target), hit.Elements, hit.Cause, hit.By) : Hurt(hit, target);
''','''            Answer(hit.By, target, hit.Kind, dealt, stopped);
        return dealt;
    }

    // A toll only costs HP; nothing answers it, and nothing that waits for a hit stops it.
    double Take(Hit hit, Fighter target, out bool stopped)
    {
        stopped = false;
        return hit.Toll ? Lose(target, AmountOf(hit, target), hit.Elements, hit.Cause, hit.By) : Hurt(hit, target, out stopped);
    }
'''),
('''                Take(new(share, hit.Elements, HitKind.Spell, caster, cause) { Settled = true, Toll = hit.Toll }, foe);
                if (reaction.StruckGet is { } too)
''','''                Take(new(share, hit.Elements, HitKind.Spell, caster, cause) { Settled = true, Toll = hit.Toll }, foe, out var stopped);
                if (!stopped && reaction.StruckGet is { } too)
'''))
edit(B+'Battle.SpellCharges.cs',
('''    // A blow or a spell has struck an enemy: what waits on the striker for that, then what the one struck answers.
    void Answer(Fighter striker, Fighter struck, HitKind kind, double dealt)
    {
        if (striker.Side == struck.Side)
            return;
        AtMoment(striker, SpellPart.Trigger.Hits, struck, kind, dealt);
''','''    // A blow or a spell has struck an enemy: what waits on the striker for that, then what the one struck answers. By one that a guard has turned aside nothing comes for the striker (GM7-103).
    void Answer(Fighter striker, Fighter struck, HitKind kind, double dealt, bool stopped = false)
    {
        if (striker.Side == struck.Side)
            return;
        if (!stopped)
            AtMoment(striker, SpellPart.Trigger.Hits, struck, kind, dealt);
'''))
edit(B+'Battle.SpellParts.cs',
('''        return new([.. statuses]) { ShareOf = cast.Parts[at] is SpellPart.PutStatus ? cast.Done : null, Reacts =''','''        return new([.. statuses]) { ShareOf = cast.Parts[at] is SpellPart.PutStatus ? cast.Done : null, Landed = cast.Landed, Reacts ='''))
edit(B+'Battle.SpellTargets.cs',
('''        return [.. All().Where(one => Holds(part.When, one, cast))];

''','''        // What comes with a hit that a guard has turned aside doesn't take hold; another hit strikes (GM7-103).
        return [.. All().Where(one => Holds(part.When, one, cast) && (part is SpellPart.Damage or SpellPart.WeaponAttack || !cast.Stopped.Contains(one)))];

'''))
edit(B+'Battle.Casting.cs',
('''        both.Missed.UnionWith(first.Whole!.KeptOff.Keys);
''','''        both.Missed.UnionWith(first.Whole!.KeptOff.Keys);
        both.Stopped.UnionWith(first.Stopped.Concat(also.Stopped));
'''))
edit(B+'Battle.SpellHits.cs',
('''            if (!Strike(caster, struck, weapon, false, factor, LetGo(caster)))
            {
                Missed(caster, struck, weapon);
                continue;
            }
            cast.Struck.Add(struck);
            if (caster.Alive && attack.WeaponPercent > 0)
                Count(cast, [struck], [Hurt(new(NumbersOf(caster, weapon).Power * factor * attack.WeaponPercent / 100, [cast.Numbers.Spell.Element], HitKind.Extra, caster, cast.Cause) { Charge = LetGo(caster) }, struck)]);
''','''            if (!Strike(caster, struck, weapon, false, factor, LetGo(caster), out var stopped))
            {
                Missed(caster, struck, weapon);
                continue;
            }
            cast.Struck.Add(struck);
            if (!stopped && caster.Alive && attack.WeaponPercent > 0)
                Count(cast, [struck], [Hurt(new(NumbersOf(caster, weapon).Power * factor * attack.WeaponPercent / 100, [cast.Numbers.Spell.Element], HitKind.Extra, caster, cast.Cause) { Charge = LetGo(caster) }, struck, out stopped)]);
            cast.Landed(struck, stopped);
'''))
edit(B+'Battle.Blows.cs',
('landed = !image && Strike(attacker, target, loadout.Primary, false, factor, charge);','landed = !image && Strike(attacker, target, loadout.Primary, false, factor, charge, out _);'),
('landed |= Strike(attacker, target, second, true, OffHandShare * factor, charge);','landed |= Strike(attacker, target, second, true, OffHandShare * factor, charge, out _);'),
('''    // Gives whether it landed.
    bool Strike(Fighter attacker, Fighter target, Weapon weapon, bool offHand, double factor, double charge, double hitPercent = 0)
    {
''','''    // Gives whether it landed, and whether a guard has turned it aside then (GM7-103).
    bool Strike(Fighter attacker, Fighter target, Weapon weapon, bool offHand, double factor, double charge, out bool stopped, double hitPercent = 0)
    {
        stopped = false;
'''),
('''        var dealt = Hurt(hit, target);
        if (boost is not null && IsBoosted''','''        var dealt = Hurt(hit, target, out stopped);
        if (stopped)
        {
            // Nothing comes by it then, as by one that misses: nothing of what the weapon, its bearer's gear and classes do with a hit, and no charge is used. Whoever was struck at answers.
            Answer(attacker, target, hit.Kind, 0, stopped);
            SpringTraps(attacker, target, hit.Kind == HitKind.Melee);
            return true;
        }
        if (boost is not null && IsBoosted'''))
edit(B+'Battle.Skills.cs',
('FocusOf(user) * Math.Max(0, 1 + percent / 100), LetGo(user), strike.HitPercent);','FocusOf(user) * Math.Max(0, 1 + percent / 100), LetGo(user), out _, strike.HitPercent);'))
edit(B+'BattleEvent.cs',
('''/// <summary>A guard on <paramref name="Fighter"/> stops all the damage of one hit.</summary>''','''/// <summary>A guard on <paramref name="Fighter"/> turns one hit aside: it does no damage, and nothing else of it takes hold.</summary>'''))
edit(B+'BattleEffect.Guards.cs',
('''would take more than this share of its bearer's maximum HP does no damage and uses this up (Aegis of Faith).''','''would take more than this share of its bearer's maximum HP does nothing and uses this up (Aegis of Faith).'''))
edit(W+'Game/Statventure.Game.Data/Magic/SpellPart.Moments.cs',
('''[Help("The next hit that would deal its bearer a lot of damage deals none.")]''','''[Help("The next hit that would deal its bearer a lot of damage does nothing to it: no damage, and nothing that comes with the hit.")]'''))
edit(W+'Game/Statventure.Game/Screens/Battle/BattleStory.cs',
('aside: it does no damage."','aside: nothing of it takes hold."'))
edit(T+'Screens/BattleStoryTests.cs',
('"Aegis of Faith turns the hit on you aside: it does no damage."','"Aegis of Faith turns the hit on you aside: nothing of it takes hold."'))
