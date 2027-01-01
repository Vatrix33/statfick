import sys; sys.path.insert(0,'/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join')
from res import *
from m2 import edit
B='Game/Statventure.Game.Data/Battles/'
edit(B+'Battle.Blows.cs',('''        if (!landed)
            Missed(attacker, target, loadout.Primary);
''','''        // Nobody answers one that struck an image.
        if (!landed && !image)
            Missed(attacker, target, loadout.Primary);
'''))
edit(B+'Battle.Skills.cs',('''        // One that strikes an image is made all the same, and nobody answers it.
''','''        // As with an attack, one that strikes an image is made all the same, and nobody answers it.
'''))
edit(B+'Battle.ClassTriggers.cs',('''                    Tell(new EffectDispelled(fighter.Id, helpful, cause));
''','''                    Tell(new EffectDispelled(fighter.Id, helpful, cause));
                    if (helpful.Effect is BattleEffect.TimedBarrier)
                        EndCompany(fighter, helpful.Key);
'''))
t=open(R+B+'Battle.SpellHits.cs',encoding='utf-8').read()
a=t.index('        foreach (var timed in good)\n        {\n            var left'); z=t.index('    // An attack with the weapon in the first hand on each it is for')
t=t[:a]+'''        foreach (var timed in good)
        {
            var stolen = Take(timed, null);
            if (timed.Effect is not BattleEffect.TimedBarrier)
                continue;
            // What holds as long as a barrier stands goes with it: to the thief, if they bear it now, or it is over.
            if (stolen is not null && Bears(caster, stolen))
                foreach (var its in one.Effects.Where(its => its.With == TieOf(one.Id, timed.Key)).ToList())
                    Take(its, TieOf(caster.Id, timed.Key));
            EndCompany(one, timed.Key);
        }

        // Gives what the caster would have of it; none: nobody has it any more.
        TimedEffect? Take(TimedEffect timed, string? with)
        {
            var stolen = dispel.Steals ? timed with { Ends = timed.Ends is null ? null : EndsAfter(caster, timed.Effect, TurnsLeft(one, timed)), By = caster.Id, With = with } : null;
            one.Effects = [.. one.Effects.Where(other => !ReferenceEquals(other, timed))];
            Tell(new EffectDispelled(one.Id, timed, cast.Cause) { StolenBy = stolen is null ? null : caster.Id });
            if (stolen is not null)
                Afflict(caster, stolen, new Source(timed.Key, cast.Cause) { NeverWorse = true });
            if (ChangesMaxHp(timed))
                LoseSurplus(one, Of(timed));
            return stolen;
        }
    }

'''+t[z:]
open(R+B+'Battle.SpellHits.cs','w',encoding='utf-8').write(t)
edit(B+'Battle.SpellHits.cs',('''    // (Blessed, or what a thawed one is spared), what a fighter does or is (a stance, a guard, a trap it laid, a duel, a foretelling), nor a taunt, which helps the others.
    static bool IsBuff(TimedEffect timed) => !timed.Effect.Harmful && !timed.Incurable && timed.Effect is not''','''    // (Blessed, or what a thawed one is spared), what a fighter does or is (a stance, a guard, a trap it laid, a duel, a foretelling), nor a taunt, which helps the others. What holds as long as a barrier stands is
    // no buff of its own: it goes where the barrier goes.
    static bool IsBuff(TimedEffect timed) => !timed.Effect.Harmful && !timed.Incurable && timed.With is null && timed.Effect is not'''))
