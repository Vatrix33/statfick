# adapted.py: A11's breaks whose place the join has changed, as they are now. {label: (old, new)}; None: one of the join's own takes its place, or its line is gone
C='Game/Statventure.Game.Data/Battles/Battle.Casting.cs'
NOW={
'a caster who fell by it goes on':('        if (!cast.Caster.Alive)\n            return;\n        Happens(cast, only);','        if (!cast.Caster.Alive && !@)\n            return;\n        Happens(cast, only);'),
"after what came back no hit is the spell's":(C,'(_casting, _with, _sharing) = (spell, with, sharing);','(_casting, _with, _sharing) = (@ && cast.TurnedBack is not null ? null : spell, with, sharing);'),
"a cast that is over has its caster's later hits":(C,'cast.TurnedBack is not null ? null : spell, with, sharing);','cast.TurnedBack is not null ? null : @ && cast.Whole is not null ? cast : spell, with, sharing);'),
'a coat is silent for the rest of the spell':('        _reflecting = reflecting;\n    }\n\n    // An attack or a spell aimed','        _reflecting = reflecting || @;\n    }\n\n    // An attack or a spell aimed'),
'a coat sends on what comes back':('        _reflecting = true;\n        Happens(back);','        _reflecting = !@;\n        Happens(back);'),
'what comes back is no spell for a ward':(C,'? _casting : null) : cast, ','? _casting : null) : @ && cast.TurnedBack is not null ? null : cast, '),
'what comes back sets off reactions':None,
'a skill at one strikes past the images':('var image = !sweep && IsCaught(user','var image = !sweep && !@ && IsCaught(user'),
'a sweep strikes images':('var image = !sweep && ','var image = (!sweep || @) && '),
'a spell that is for no enemy is drawn':('        if (!parts.Any(part => part.To is SpellPart.AllEnemies or','        if (!@ && !parts.Any(part => part.To is SpellPart.AllEnemies or'),
"a drawn strike's spell isn't drawn":('or SpellPart.RandomEnemy or SpellPart.AnotherEnemy || part.To == SpellPart.Target','or SpellPart.RandomEnemy or SpellPart.AnotherEnemy && (!@ || parts.Any(its => its.To is not (SpellPart.RandomEnemy or SpellPart.AnotherEnemy))) || part.To == SpellPart.Target'),
'a rod says it of its own':('is var picked && bearer != picked)','is var picked && (bearer != picked || @))'),
'the target stays':('? target : bearer, second?.Side','|| @ ? target : bearer, second?.Side'),
'a second target stays':('second?.Side == caster.Side ? second : null)','@ || second?.Side == caster.Side ? second : null)'),
'a rod draws every element':('&& draws.Elements?.Contains(spell.Element) != false)','&& (@ || draws.Elements?.Contains(spell.Element) != false))'),
'a drawn strike finds others':('Drawn([.. WithinReachOf(caster).Where(foe => IsReached(cast, foe))])','Drawn([.. WithinReachOf(caster).Where(foe => @ || IsReached(cast, foe))])'),
"a friend's hit meets the guard":('|| hit.By.Side == target.Side || hit.Charged','|| hit.By.Side == target.Side && !@ || hit.Charged'),
"Lament's second half is a spell of its own":('{ Paid = paid, Whole = whole };\n                var carried','{ Paid = paid, Whole = @ ? new() : whole };\n                var carried'),
'a stopped hit hurts':('        return 0;\n    }\n\n    // What a hit would take','        return @ ? amount : 0;\n    }\n\n    // What a hit would take'),
'a link onto one it missed':('|| onto == one || cast.Missed.Contains(onto)','|| onto == one || cast.Missed.Contains(onto) && !@'),
"a barrier ends its bearer's alone":('foreach (var fighter in _fighters)\n        {\n            foreach (var timed in fighter.Effects.Where(timed => timed.With == tie)','foreach (var fighter in _fighters.Where(one => one == bearer || !@))\n        {\n            foreach (var timed in fighter.Effects.Where(timed => timed.With == tie)'),
"a dispel takes a barrier's company":None,
'of two images the longer stay':('BattleEffect.Images images => images.Left,','BattleEffect.Images images => @ ? (int?)null : images.Left,'),
"a barrier's end is no step's":None,
"what a bond moves doesn't say so":('elements, cause, by, shared: true);','elements, cause, by, shared: !@);'),
"what a brand passes on doesn't say so":('its, Of(timed), whose, shared: true);','its, Of(timed), whose, shared: !@);'),
"a barrier's company stands by itself":('_with = (TieOf(one.Id, timed.Key), barrier.Turns);','_with = @ ? null : (TieOf(one.Id, timed.Key), barrier.Turns);'),
"images aren't counted":('BattleEffect.Images { Left: var left } => $"','BattleEffect.Images { Left: var left } when !@ => $"'),
}
def of(m):
    for l,file,a,n in m:
        if l in NOW:
            if NOW[l] is None: continue
            *f,a,n=NOW[l]; file=f[0] if f else file
        yield l,file,a,n
