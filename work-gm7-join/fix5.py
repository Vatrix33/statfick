# fix5.py: tests for what the breaks showed untested
from fixer import fix
T='/tmp/claude-0/s/554588943032/scratchpad/wt/magic/engine/Tests/Statventure.Game.Tests/'
fix(T+'Magic/BattleSpellGuardsTests.cs',[
('''        Assert.Equal(("", 0, "||"), Of(drinks, true, true));
''','''        Assert.Equal(("", 0, "||"), Of(drinks, true, true));
        // What it gives beside the share comes if only it hasn't missed them both.
        Assert.Equal(("", 1, "||"), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Heal { To = SpellPart.Self, DamagePercent = 50, Percent = 100 }), true, true));
'''),
('var spell = Casts(Spell.Enemy, Waits(At.TurnStart, Strikes(SpellPart.Target, 10)) with { To = SpellPart.Target }, Waits(At.TurnStart, Heals(SpellPart.Self, 5)));',
 'var spell = Casts(Spell.Enemy, Waits(At.TurnStart, Heals(SpellPart.Self, 5)), Waits(At.TurnStart, Strikes(SpellPart.Target, 10)) with { To = SpellPart.Target });'),
('Assert.Equal([("hero", true, 0), ("foe", false, 1)], lies);','Assert.Equal([("hero", true, 1), ("foe", false, 0)], lies);'),
('''        var table = Behind(Known(Prism), Bolt(), friend, hero, friend, foe);
        foreach (var _ in Enumerable.Range(0, 2))
''','''        var table = Behind(Known(Prism), Bolt(), friend, hero, friend, foe);
        Bear(friend, For(friend.Effects[0].Ends!.Value, new BattleEffect.Undying(10), "draught"));
        Hurt(friend, 5000);
        foreach (var _ in Enumerable.Range(0, 2))
'''),
('''        Assert.Equal([typeof(EffectEnded), typeof(EffectEnded), typeof(HpLost)], happened.Where(one => one is EffectEnded or HpLost).Select(one => one.GetType()));
''','''        Assert.Equal([typeof(EffectEnded), typeof(EffectEnded), typeof(EffectEnded), typeof(HpRestored), typeof(HpLost)], happened.Where(one => one is EffectEnded or HpRestored or HpLost).Select(one => one.GetType()));
'''),
('Effect = new Dispel { Amount = 2 } }] }],\n        };\n        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Ward] = Bursting,','Effect = new Dispel { Amount = 3 } }] }],\n        };\n        var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell> { [Ward] = Bursting,'),
('new SpellPart.Dispel { To = SpellPart.Target, Amount = 2 }, Slows(SpellPart.Target)','new SpellPart.Dispel { To = SpellPart.Target, Amount = 3 }, Slows(SpellPart.Target)'),
('''        // One before it and one after it in either order: the newest go first by a spell, the oldest by a skill.
''','''        // One before it and one after it, so that one goes later than the barrier, whichever go first: the newest by a spell, the oldest by a skill.
'''),
('Assert.Equal((skill ? "Test" : "Test, Test Spell", "foe 500 other 500"), (Borne(friend), Whose(happened)));','Assert.Equal((skill ? "" : "Test Spell", "foe 500 other 500"), (Borne(friend), Whose(happened)));'),
('Assert.Equal([typeof(EffectDispelled), typeof(EffectDispelled), typeof(HpLost), typeof(HpLost)], happened','Assert.Equal([typeof(EffectDispelled), typeof(EffectDispelled), typeof(EffectDispelled), typeof(HpLost), typeof(HpLost)], happened'),
])
