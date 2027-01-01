# mut.py do|undo|list: the rules of the join, of GM7-103 b and of a barrier's end, each broken behind a switch (Mut.N)
import sys,shutil,os
from ed import W,B,T
K='/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join/unbroken/'
S='/tmp/claude-0/s/554588943032/scratchpad/'
D=T+'MutDriver.cs'
M=[]; P=[]
def r(f,a,b,why):
    why=[why] if isinstance(why,str) else why
    for i,w in enumerate(why,1):
        M.append((f,a,b,w)); b=b.replace(f'@{i}' if len(why)>1 else '@',f'(Mut.N == {len(M)})')
    P.append((f,a,b))
C='Battle.Casting.cs'; G='Battle.SpellGuards.cs'; R='Battle.Reactions.cs'; PP='Battle.SpellParts.cs'; H='Battle.SpellHits.cs'; Q='Battle.SpellCharges.cs'; L='Battle.Blows.cs'; X='Battle.SpellTargets.cs'
# the join
r(C,'            var whole = new WholeSpell();\n','            var whole = @ && _mutWhole is not null ? _mutWhole : _mutWhole = new WholeSpell();\n','the second cast is the same spell to a guard')
r(C,'var (meant, drawn) = (target, RodFor(caster, cast, parts, target));','var (meant, drawn) = (target, @ ? rod : RodFor(caster, cast, parts, target));','the second cast keeps the rod of the first')
r(C,'            TellDrawn(drawn, caster, meant, cause);\n            Tell(new SpellRepeated','            if (!@) TellDrawn(drawn, caster, meant, cause);\n            Tell(new SpellRepeated','the second draw is not told')
r(C,'bool Arrives(Casting cast) => cast.Missed.All(whole.KeptOff.ContainsKey);','bool Arrives(Casting cast) => @ ? cast.Missed.Count == 0 : cast.Missed.All(whole.KeptOff.ContainsKey);','gain: a guard counts as a miss')
r(C,'        both.Missed.UnionWith(first.Whole!.KeptOff.Keys);\n','        if (!@) both.Missed.UnionWith(first.Whole!.KeptOff.Keys);\n','gain reaches whom the guard kept it from')
r(C,'        both.Stopped.UnionWith(first.Stopped.Concat(also.Stopped));\n','        if (!@) both.Stopped.UnionWith(first.Stopped.Concat(also.Stopped));\n','gain reaches who turned the hit aside')
r(Q,'        _casting = null;\n        foreach (var timed in ChargesOn(attacker, weapon))','        _casting = @ ? spell : null;\n        foreach (var timed in ChargesOn(attacker, weapon))','a charge belongs to the spell that strikes')
r(G,'if (Math.Floor(amount) <= 0 || hit.By.Side == target.Side || hit.Charged)','if (Math.Floor(amount) <= 0 || hit.By.Side == target.Side || hit.Charged && !@)','a charge asks the guard of a hit')
r(G,'|| part.To == SpellPart.Target && picked is not null))','|| part.To == SpellPart.Target && (picked is not null || @)))','a rod draws what is for an ally')
r(G,'rod is not ({ } bearer, _) ? (target, second) : (PickedFoe(caster, target) is null ? target : bearer, second?.Side == caster.Side ? second : null);','rod is not ({ } bearer, _) ? (target, second) : (PickedFoe(caster, target) is null && !@ ? target : bearer, second?.Side == caster.Side ? second : null);','the rod takes the place of whoever was picked')
r(G,'Lose(to, OfNoHit(to, amount, elements), elements, cause, by, shared: true);','Lose(to, @ ? amount : OfNoHit(to, amount, elements), elements, cause, by, shared: true);','a moved share meets nothing')
r(G,'Places = [.. its.Select(part => PlaceOf(cast, part))],','Places = @ ? null : [.. its.Select(part => PlaceOf(cast, part))],','what comes back has places of its own')
r(H,'!timed.Incurable && timed.With is null &&','!timed.Incurable && (timed.With is null || @) &&','company is a buff of its own')
r(H,'Take(its, TieOf(caster.Id, timed.Key));','Take(its, @ ? its.With : TieOf(caster.Id, timed.Key));','the stolen company keeps the old tie')
r('Battle.ClassTriggers.cs','                    if (helpful.Effect is BattleEffect.TimedBarrier)\n','                    if (helpful.Effect is BattleEffect.TimedBarrier && !@)\n','a skill\'s dispel leaves the company')
r(PP,'cast.TurnedBack is null &&','(cast.TurnedBack is null || @) &&','what comes back reacts')
# GM7-103 b
r(G,'        stopped = true;\n        return 0;','        stopped = !@;\n        return 0;','a stopped hit brings all but its damage (a)')
r(L,'''        if (stopped)
        {
            // Nothing comes by it then''','''        if (stopped && !@)
        {
            // Nothing comes by it then''','a blow: all but the damage')
r(L,'            Answer(attacker, target, hit.Kind, 0, stopped);\n','            if (!@) Answer(attacker, target, hit.Kind, 0, stopped);\n','a blow that is stopped is not answered')
r(Q,'        if (!stopped)\n            AtMoment(striker, SpellPart.Trigger.Hits','        if (!stopped || @)\n            AtMoment(striker, SpellPart.Trigger.Hits','the striker\'s "hits" comes by a stopped hit')
r(R,'        foreach (var meeting in stopped ? [] : atOnce)','        foreach (var meeting in stopped && !@ ? [] : atOnce)','a stopped hit\'s reaction follows')
r(R,'            _events.RemoveRange(told, atOnce.Count);','            _events.RemoveRange(told, @ ? 0 : atOnce.Count);','a stopped hit\'s reaction is told')
r(R,'        foreach (var status in stopped ? [] : Sure(touch.Statuses, met))','        foreach (var status in stopped && !@ ? [] : Sure(touch.Statuses, met))','the statuses of a stopped hit come')
r(R,'                if (!stopped && reaction.StruckGet is { } too)','                if ((!stopped || @) && reaction.StruckGet is { } too)','a stopped share Shocks')
r(R,'            touch.Landed?.Invoke(target, stopped);','            if (!@) touch.Landed?.Invoke(target, stopped);','the spell is not told of its stopped hit')
r(G,'                Stopped.Remove(one);','                _ = @ || Stopped.Remove(one);','a later hit of the spell brings nothing either')
r(G,'|| cast.Missed.Contains(onto) || cast.Stopped.Contains(onto))','|| cast.Missed.Contains(onto) || !@ && cast.Stopped.Contains(onto))','a link onto one who turned the hit aside')
r(H,'            if (!stopped && caster.Alive && attack.WeaponPercent > 0)','            if ((!stopped || @) && caster.Alive && attack.WeaponPercent > 0)','what a spell adds to a stopped blow')
r(H,'{ Charge = LetGo(caster) }, struck, out stopped)]);','{ Charge = LetGo(caster) }, struck, out stopped)]);\n            if (@ && cast.DealtTo.ContainsKey(struck)) stopped = false;','what a spell adds may be stopped itself')
r(H,'            cast.Landed(struck, stopped);','            if (!@) cast.Landed(struck, stopped);','the spell is not told of its stopped blow')
# a barrier's end
r(G,'                if (timed.Effect is BattleEffect.Trigger { Part.At: SpellPart.Trigger.Ends } waits)\n','                if (!@ && timed.Effect is BattleEffect.Trigger { Part.At: SpellPart.Trigger.Ends } waits)\n','nothing bursts')
r(G,'                    Swap(fighter, timed, null);\n                    last.Add','                    if (!@) Swap(fighter, timed, null);\n                    last.Add','what waited is told as ended')
r(G,'if (bearer.Alive && (waits.Harms','if ((bearer.Alive || @) && (waits.Harms','the fallen burst')
r(G,'{ Strikes = !waits.Harms, Toll = waits.Harms }), SpellPart.Trigger.Ends','{ Strikes = !waits.Harms && !@, Toll = waits.Harms }), SpellPart.Trigger.Ends','a burst is no strike')
r('Battle.Health.cs','        if (saved is not { Rises: true })\n            PlayLast(last);','        if (saved is not { Rises: true } || @)\n            PlayLast(last);','who rises again bursts')
r('Battle.Health.cs','            PlayLast(last);\n','            if (!@ || lost > 0) PlayLast(last);\n','only a hit that takes HP breaks it')
r('Battle.Health.cs','                EndCompany(fighter, timed.Key, last);','                EndCompany(fighter, timed.Key, @ ? [] : last);','a broken one doesn\'t burst')
r('Battle.Turns.cs','        PlayLast(last);\n    }','        if (!@) PlayLast(last);\n    }','a faded one doesn\'t burst')
r('Battle.Turns.cs','timed.Ends <= fighter.Turns, last))','timed.Ends <= fighter.Turns, @ ? null : last))','it bursts before all else that ends then')
r(H,'        PlayLast(last);\n','        if (!@) PlayLast(last);\n','a dispelled one doesn\'t burst')
r('Battle.ClassTriggers.cs','                PlayLast(last);\n','                if (!@) PlayLast(last);\n','the same by a skill')
r(Q,'ReferenceEquals(cast.Parts[at], part) ? before : before + Left(','ReferenceEquals(cast.Parts[at], part) || @ ? before : before + Left(','two that wait in a barrier share a place')
r(Q,'cast.Parts.Take(at).Sum(other => Left(other).Count());','cast.Parts.Take(at).Sum(other => Left(other).Count(left => !@ || ReferenceEquals(left, other)));','what waits after a barrier has the place of what waits in it')
r(Q,'(part is SpellPart.Trigger { At: SpellPart.Trigger.Ends } ? null : _with?.Turns);','(part is SpellPart.Trigger { At: SpellPart.Trigger.Ends } && !@1 || @2 ? null : _with?.Turns);',['what waits for the end is over by time before it','what waits in a barrier has no turns'])
# several in one place: @1, @2 …
r(C,'if (parts.Any(IsGain) && (Arrives(first) || carried && Arrives(also)))','if (parts.Any(IsGain) && (Arrives(first) && !@1 || !@2 && carried && Arrives(also)))',['gain: not by the first alone','gain: not by the second alone'])
r(C,'(_casting, _with, _sharing) = (cast.Whole is null ? null : cast, null, false);','(_casting, _with, _sharing) = (cast.Whole is null ? (@1 ? _casting : null) : cast, @2 ? _with : null, @3 && _sharing);',['what plays at a moment belongs to the running spell','what plays goes with the barrier being laid','what plays in a share is no damage that is shared'])
r(H,'            if (stolen is not null && Bears(caster, stolen))\n','            if (stolen is not null && (Bears(caster, stolen) && !@1 || @2))\n',['company is not stolen with the barrier','company is stolen though the barrier was not'])
r(H,'            EndCompany(one, timed.Key, last);\n','            if (!@1) EndCompany(one, timed.Key, last);\n            if (@2) { PlayLast(last); last.Clear(); }\n',['a dispelled barrier leaves its company','it bursts before the next buff is dispelled'])
r('Battle.ClassTriggers.cs','                        EndCompany(fighter, helpful.Key, last);\n','                        EndCompany(fighter, helpful.Key, @1 ? [] : last);\n                    if (@2) { PlayLast(last); last.Clear(); }\n',['by a skill: no burst','by a skill: before the next buff'])
r(L,'            SpringTraps(attacker, target, hit.Kind == HitKind.Melee);\n            return true;\n        }\n        if (boost','            if (!@1) SpringTraps(attacker, target, hit.Kind == HitKind.Melee);\n            return !@2;\n        }\n        if (boost',['a blow that is stopped springs no trap','a blow that is stopped is a miss'])
r(R,'            Answer(hit.By, target, hit.Kind, dealt, stopped);','            if (!stopped || !@1) Answer(hit.By, target, hit.Kind, dealt, stopped && !@2);',['a spell hit that is stopped is not answered','the hits of the striker come by a stopped spell hit'])
r(X,'(part is SpellPart.Damage or SpellPart.WeaponAttack || !cast.Stopped.Contains(one))','(part is SpellPart.Damage && !@1 || part is SpellPart.WeaponAttack && !@2 || !cast.Stopped.Contains(one))',['no strike after a stopped one','no blow after a stopped hit'])
r(G,'(waits.Harms || owner is { Alive: true } ? owner : bearer) is { } caster)','(waits.Harms || (owner is { Alive: true } || @1) && !@2 ? owner : bearer) is { } caster)',['the burst of a fallen caster is theirs','the burst is always its bearer\'s'])
if __name__=='__main__':
    fs=sorted({f for f,_,_ in P})
    if sys.argv[1]=='list':
        for n,(f,_,_,w) in enumerate(M,1): print(n,f,w)
        sys.exit()
    if sys.argv[1]=='undo':
        for f in fs: shutil.copy(K+f,B+f)
        for f in (B+'Mut.cs',D):
            if os.path.exists(f): os.remove(f)
        print('undone'); sys.exit()
    text={f:open(B+f,encoding='utf-8').read() for f in fs}
    for f,a,b in P:
        assert text[f].count(a)==1,(f,text[f].count(a),a[:100])
        assert '@' not in b,b
        text[f]=text[f].replace(a,b)
    a='    void Comes(Casting cast, Func<SpellPart, bool>? only = null)'
    assert text[G].count(a)==1
    text[G]=text[G].replace(a,'    WholeSpell? _mutWhole;\n\n'+a) if False else text[G].replace('    // The cast whose hits land now:','    WholeSpell? _mutWhole;\n\n    // The cast whose hits land now:')
    assert '_mutWhole;' in text[G]
    os.makedirs(K,exist_ok=True)
    for f in fs: shutil.copy(B+f,K+f)
    for f in fs: open(B+f,'w',encoding='utf-8').write(text[f])
    open(B+'Mut.cs','w').write('namespace Statventure.Game.Data;\n\npublic static class Mut\n{\n    public static int N;\n}\n'); shutil.copy(S+'MutDriver.cs',D); print(len(M),'breaks laid')
