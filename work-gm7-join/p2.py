from ed import *
edit(B+'Battle.SpellGuards.cs',
('''    // A barrier is used up: what held as long as it stood is over, whoever has it.
    void EndCompany(Fighter bearer, string barrier)
    {
        var tie = TieOf(bearer.Id, barrier);
        foreach (var fighter in _fighters)
            End(fighter, timed => timed.With == tie);
    }
''','''    /// <summary>What waited on <paramref name="Bearer"/> for the end of a barrier that is over now.</summary>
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
'''))
edit(B+'Battle.Health.cs',
('''        var absorbed = pastGuards ? 0 : Absorb(fighter, amount);
''','''        var last = new List<Last>();
        var absorbed = pastGuards ? 0 : Absorb(fighter, amount, last);
'''),
('''        if (lost + diverted > 0 && fighter.Alive && saved is not { Rises: true })
        {
''','''        // Who fell does nothing any more, though they rise again.
        if (saved is not { Rises: true })
            PlayLast(last);
        if (lost + diverted > 0 && fighter.Alive && saved is not { Rises: true })
        {
'''),
('''    double Absorb(Fighter fighter, double amount)
''','''    // What of an amount the barriers soak up. What waited for the end of one that is used up by it is noted.
    double Absorb(Fighter fighter, double amount, List<Last> last)
'''),
('''                EndCompany(fighter, timed.Key);
''','''                EndCompany(fighter, timed.Key, last);
'''))
edit(B+'Mind/Battle.Tries.cs',
('fighter.BarrierTotal > 0 ? Absorb(fighter, amount) : 0;','fighter.BarrierTotal > 0 ? Absorb(fighter, amount, []) : 0;'))
edit(B+'Battle.Turns.cs',
('''        foreach (var timed in End(fighter, timed => timed.Ends <= fighter.Turns))
        {
''','''        var last = new List<Last>();
        foreach (var timed in End(fighter, timed => timed.Ends <= fighter.Turns, last))
        {
'''),
('''By = timed.By, Unpreventable = true });
        }
''','''By = timed.By, Unpreventable = true });
        }
        PlayLast(last);
'''),
('''    List<TimedEffect> End(Fighter fighter, Func<TimedEffect, bool> over)
    {
''','''    // What waited for the end of a barrier among them is noted for whoever asks for it; else it plays at once.
    List<TimedEffect> End(Fighter fighter, Func<TimedEffect, bool> over, List<Last>? last = null)
    {
'''),
('''        foreach (var barrier in ended.Where(timed => timed.Effect is BattleEffect.TimedBarrier))
            EndCompany(fighter, barrier.Key);
''','''        var ends = last ?? [];
        foreach (var barrier in ended.Where(timed => timed.Effect is BattleEffect.TimedBarrier))
            EndCompany(fighter, barrier.Key, ends);
        if (last is null)
            PlayLast(ends);
'''))
edit(B+'Battle.ClassTriggers.cs',
('''                foreach (var helpful in fighter.Effects.Where(IsBuff).Take(JsNumbers.ToInt(dispel.Amount)).ToList())
''','''                var last = new List<Last>();
                foreach (var helpful in fighter.Effects.Where(IsBuff).Take(JsNumbers.ToInt(dispel.Amount)).ToList())
'''),
('''                        EndCompany(fighter, helpful.Key);
                    if (ChangesMaxHp(helpful))
                        LoseSurplus(fighter, Of(helpful));
                }
''','''                        EndCompany(fighter, helpful.Key, last);
                    if (ChangesMaxHp(helpful))
                        LoseSurplus(fighter, Of(helpful));
                }
                PlayLast(last);
'''))
edit(B+'Battle.SpellHits.cs',
('''        foreach (var timed in good)
        {
            var stolen = Take(timed, null);
''','''        var last = new List<Last>();
        foreach (var timed in good)
        {
            var stolen = Take(timed, null);
'''),
('''            // What holds as long as a barrier stands goes with it: to the thief, if they bear it now, or it is over.
''','''            // What holds as long as a barrier stands, and what waits for its end, goes with it: to the thief, if they bear it now, or it is over.
'''),
('''            EndCompany(one, timed.Key);
        }
''','''            EndCompany(one, timed.Key, last);
        }
        PlayLast(last);
'''))
edit(W+'Game/Statventure.Game.Data/Magic/LaterSteps.cs',
('''        // As a barrier ends: until A11's second half. As a status or a hold does: the part around it waits for A13.
        SpellPart.Trigger { At: SpellPart.Trigger.Ends } => "A11",
        // What one who was called''','''        // What one who was called'''),
('''        SpellPart.PutStatus { While.Count: > 0 } or''','''        // What a status brings for as long as it lasts, or as it ends.
        SpellPart.PutStatus { While.Count: > 0 } or'''))
