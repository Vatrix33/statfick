from ed import *
G=T+'Magic/BattleSpellGuardsTests.cs'
m='    // ---------- Kept ----------\n'
edit(G,(m,open('/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join/endtests.cs').read().rstrip('\n')+'\n\n'+m),
('const string Reversal = "arcane-reversal-basic-support", ','const string Reversal = "arcane-reversal-basic-support", Prism = "prism-aegis-basic-support", '),
('''    /// <summary>What happens as a barrier ends comes later: until then the barrier is given with all the rest it brings. What waits for a step asks no luck.</summary>
''','''    /// <summary>What a barrier brings that waits for a step is passed over, and asks no luck: the barrier is given with all the rest.</summary>
'''),
('SpellPart[] inside = [new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = [Strikes(SpellPart.AllEnemies)] }, Lasts(SpellPart.Bearer, new DrainHealingPercent','SpellPart[] inside = [Lasts(SpellPart.Bearer, new DrainHealingPercent'))
edit(T+'Magic/SpellKindsTests.cs',
('("A11", new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = inside })','(null, barrier with { While = [new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = inside }] })'),
('''        // A barrier is given, but what happens as it ends waits, and the spell with it.
        Assert.Equal("A11", Steps(spell, barrier with { While = [new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = inside }] }));
''','''        // What happens as a barrier ends is played; as a status does, the status waits with it.
        var atTheEnd = new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = inside };
        Assert.Equal(("", "A13"), (Steps(spell, barrier with { While = [atTheEnd] }), Steps(spell, status with { While = [atTheEnd] })));
'''))
edit(T+'Magic/GameSpellsCastTests.cs',
('new SpellPart.Trigger { To = SpellPart.AllAllies, At = SpellPart.Trigger.Ends, Then = [Strikes(SpellPart.AllEnemies)] },','Puts(SpellPart.Target, "soaked") with { While = [new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = [Strikes(SpellPart.AllEnemies)] }] },'))
edit(T+'Magic/BattleSpellSummonsTests.cs',
('''        Assert.Equal("A11", Of(Waits(At.Ends, Heals(SpellPart.Self))));
''',''),
('UsesEachTurn = 1 }, Heals(SpellPart.AllAllies)','UsesEachTurn = 1 }, Waits(At.Ends, Heals(SpellPart.Self)), Heals(SpellPart.AllAllies)'))
