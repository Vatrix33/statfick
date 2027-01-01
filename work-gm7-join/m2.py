import sys; sys.path.insert(0,'/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join')
from res import *
B='Game/Statventure.Game.Data/Battles/'
def edit(path,*pairs):
    t=open(R+path,encoding='utf-8').read()
    for a,b in pairs:
        assert t.count(a)==1,(path,t.count(a),a[:90])
        t=t.replace(a,b)
    open(R+path,'w',encoding='utf-8').write(t); print('edited',path,len(pairs))
if __name__=='__main__':
    p=B+'Battle.Casting.cs'
    t=open(R+p,encoding='utf-8').read()
    a=t.index('<<<<<<< ours\n        var again = SpendNext'); z=t.index('        // A missed one counts too.\n')
    new='''        var again = SpendNext(caster, cast);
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
'''
    t=t[:a]+new+t[z:]
    a=t.index('        void Once(SpellNumbers numbers, double paid, Battle before)\n'); z=t.index('    });\n\n    /// <summary>\n    /// What a spell costs a fighter who knows it now')
    new='''        void Once(SpellNumbers numbers, double paid, Battle before, (Fighter Bearer, TimedEffect Timed)? rod)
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
'''
    t=t[:a]+new+t[z:]
    open(R+p,'w',encoding='utf-8').write(t)
    solve(p,'''        // One that misses whom it was meant for does nothing at all, as in the old game (what it loses is B1's to change: GM7-4). One a guard keeps off them does nothing to them alone, and the fallen, whom
        // the first of two casts felled, no spell misses.
        if (!drawn && cast.Target is { Alive: true } target && target.Side != cast.Caster.Side && cast.Whole?.KeptOff.ContainsKey(target) != true && Misses(cast, target))
''')
    edit(p,('        var rod = RodFor(caster, cast, parts, cause, ref target, ref second);\n','''        var rod = RodFor(caster, cast, parts, target);
        TellDrawn(rod, caster, target, cause);
        (target, second) = TowardsRod(rod, caster, target, second);
'''),
    ('''            Paid = first.Paid, Second = second, Dealt''','''            Paid = first.Paid, Rod = first.Rod, Whole = first.Whole, Second = second, Dealt'''),
    ('''        both.Struck.UnionWith(first.Struck.Concat(also.Struck));
''','''        both.Struck.UnionWith(first.Struck.Concat(also.Struck));
        both.Missed.UnionWith(first.Whole!.KeptOff.Keys);
'''),
    ('''    // All a cast does for its target and everybody else it is for: who is missed first, then part by part. A caster who falls on the way does nothing more.
    void Happens(Casting cast, Func<SpellPart, bool>? only = null, bool drawn = false)
    {
''','''    /// <summary>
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
'''))
    p=B+'Battle.SpellGuards.cs'
    edit(p,('''    /// happens; then what it does (<see cref="Happens"/>); then what a rod regains by it.
    /// </summary>
    void Comes(Casting cast)
    {
        var outer = _casting;
        _casting = cast;
        foreach (var foe in FoesOf(cast.Caster).ToList())
        {
            List<SpellPart> its = [.. cast.Parts.Where(part => part.To is SpellPart.Target or SpellPart.AllEnemies or SpellPart.OtherEnemies && !WaitsForAStep(part) && RecipientsOf(cast, part).Contains(foe))];
''','''    /// happens; then what it does (<see cref="Happens"/>); then what a rod regains by it.
    /// </summary>
    /// <param name="only">Which of its parts come now; none: all.</param>
    void Comes(Casting cast, Func<SpellPart, bool>? only = null)
    {
        foreach (var foe in FoesOf(cast.Caster).ToList())
        {
            List<SpellPart> its = [.. cast.Parts.Where(part => only?.Invoke(part) != false && part.To is SpellPart.Target or SpellPart.AllEnemies or SpellPart.OtherEnemies && !WaitsForAStep(part) && RecipientsOf(cast, part).Contains(foe))];
'''),
    ('''        if (cast.Caster.Alive)
        {
            Happens(cast);
            if (cast.Rod is ({ Alive: true } rod, { Effect: BattleEffect.DrawSpells { ManaPercent: > 0 } draws } timed))
                RestoreMana(rod, SpellNumbers.Down(cast.DealtTo.GetValueOrDefault(rod) * draws.ManaPercent / 100), Of(timed));
        }
        _casting = outer;
    }
''','''        if (!cast.Caster.Alive)
            return;
        Happens(cast, only);
        if (cast.Rod is ({ Alive: true } rod, { Effect: BattleEffect.DrawSpells { ManaPercent: > 0 } draws } timed))
            RestoreMana(rod, SpellNumbers.Down(cast.DealtTo.GetValueOrDefault(rod) * draws.ManaPercent / 100), Of(timed));
    }
'''),
    ('''        // No coat sends on what has come back.
        var (outer, reflecting) = (_casting, _reflecting);
        (_casting, _reflecting) = (back, true);
        Happens(back);
        (_casting, _reflecting) = (outer, reflecting);
''','''        // No coat sends on what has come back.
        var reflecting = _reflecting;
        _reflecting = true;
        Happens(back);
        _reflecting = reflecting;
'''))
