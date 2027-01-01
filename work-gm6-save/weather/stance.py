E='/tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine/'
def sub(p,a,b):
    p=E+p
    s=open(p,encoding='utf-8').read()
    assert s.count(a)==1,(p,a,s.count(a))
    open(p,'w',encoding='utf-8').write(s.replace(a,b))
G='Game/Statventure.Game/Screens/Battle/'
T='Tests/Statventure.Game.Tests/'
sub('Game/Statventure.Game.Data/Battles/BattleEvent.cs','''public sealed record StanceTaken(string Fighter, Stance Stance, double ActionPoints) : BattleEvent;
''','''public sealed record StanceTaken(string Fighter, Stance Stance, double ActionPoints) : BattleEvent
{
    /// <summary>Whether it had this stance already: the log tells it all the same, but nobody is seen or heard doing it (GM5-201).</summary>
    public bool Again { get; init; }
}
''')
sub('Game/Statventure.Game.Data/Battles/Battle.Actions.cs','''        Tell(new StanceTaken(fighter.Id, stance, ActionPoints));
''','''        Tell(new StanceTaken(fighter.Id, stance, ActionPoints) { Again = fighter.Stance == stance });
''')
sub(G+'BattleBeats.cs','''                case RoseAgain rose when rises''','''                // Whoever has the stance already stands as they stand: it is nobody's action, only the log tells it (GM5-201).
                case StanceTaken { Again: true }:
                    Begin(new(BeatKind.Loose)).Parts[^1].Events.Add(e);
                    continue;
                case RoseAgain rose when rises''')
sub(G+'BattleSounds.cs','''            StanceTaken { Stance: Stance.Guard } => [new(SoundNames.GuardTaken)],''','''            StanceTaken { Stance: Stance.Guard, Again: false } => [new(SoundNames.GuardTaken)],''')
sub(G+'StageEffects.cs','''                case StanceTaken { Stance: Stance.Guard } taken:''','''                case StanceTaken { Stance: Stance.Guard, Again: false } taken:''')
# ---- the tests ----
sub(T+'Battles/BattleItemsTests.cs','''        // It holds in the foe's turn and is over as the hero's own starts.
''','''        // (None of them was the stance they had already.)
        // It holds in the foe's turn and is over as the hero's own starts.
''')
sub(T+'Battles/BattleItemsTests.cs','''    [Fact]
    public void AStanceHoldsUntilItsOwnNextTurn()
''','''    /// <summary>A stance somebody has already is paid like any other and said to be one they had (GM5-201); the other one, or the same in their next turn, isn't.</summary>
    [Theory]
    [InlineData(Stance.Guard, Stance.Evade)]
    [InlineData(Stance.Evade, Stance.Guard)]
    public void AStanceTakenAgainInTheSameTurnIsPaidAndSaidToBeTheSame(Stance stance, Stance other)
    {
        var (hero, foe) = (Hero(), Foe(new() { PrimaryHand = Sword }));
        var table = new Table(hero, foe);
        StanceTaken Takes(Stance takes) => Assert.IsType<StanceTaken>(table.Do(battle => takes == Stance.Guard ? battle.Guard() : battle.Evade())[0]);
        void NextTurn()
        {
            table.Do(battle => battle.EndTurn());
            table.Do(battle => battle.EndTurn());
            Assert.Equal(("hero", Stance.None), (table.Battle.Current!.Id, hero.Stance));
        }
        var points = table.Battle.ActionPoints;
        Assert.Equal(new StanceTaken("hero", stance, points - 2), Takes(stance));
        Assert.Equal(new StanceTaken("hero", stance, points - 4) { Again = true }, Takes(stance));
        Assert.Equal(new BattleEffect.Stanced(stance), Assert.Single(hero.Effects).Effect);
        NextTurn();
        Assert.False(Takes(stance).Again);
        // Back from the other one, it is taken anew.
        NextTurn();
        Assert.False(Takes(other).Again);
        Assert.False(Takes(stance).Again);
    }

    [Fact]
    public void AStanceHoldsUntilItsOwnNextTurn()
''')
sub(T+'Screens/BattleSoundsTests.cs','''        Assert.Equal("meditate 0", Sounds(Does(BeatKind.Meditate, new Meditated("player", 1))));
        Assert.Equal("potion-drunk 32"''','''        // (One they had already is heard of nobody: GM5-201.)
        foreach (var stance in new[] { Stance.Guard, Stance.Evade })
            Assert.Equal((stance, ""), (stance, string.Concat(Beats(new StanceTaken("player", stance, 1) { Again = true }).Select(beat => Sounds(beat)))));
        Assert.Equal("meditate 0", Sounds(Does(BeatKind.Meditate, new Meditated("player", 1))));
        Assert.Equal("potion-drunk 32"''')
sub(T+'Screens/BattleSoundsTests.cs','''    static BattleBeat Uses(string item, string? on = "foe") =>''','''    // The beats of what the rules reported.
    static List<BattleBeat> Beats(params BattleEvent[] events) => BattleBeat.Of(BattleStageNumbersTests.Fight(), events);

    static BattleBeat Uses(string item, string? on = "foe") =>''')
sub(T+'Screens/BattleStageNumbersTests.cs','    static Battle Fight()\n','    internal static Battle Fight()\n')
sub(T+'Screens/BattleStageNumbersTests.cs','''        // Raised in the breath they fell in: seen to get up''','''        // A stance somebody has already is nobody's action and takes no time (GM5-201); the blow before it is over, and it says so if a turn is.
        BattleEvent[] again = [new AttackBegan("player", "enemy-1", 3), new StanceTaken("player", Stance.Evade, 0) { Again = true }, new TurnEnded("player"), new StanceTaken("enemy-1", Stance.Guard, 3) { Again = true }, new AttackBegan("enemy-1", "player", 0)];
        Assert.Equal(["Attack player>enemy-1: AttackBegan", "Loose >: StanceTaken", "Loose >: StanceTaken", "Attack enemy-1>player: AttackBegan"], Told(battle, again));
        Assert.Equal([(false, 0.0), (true, 0)], BattleBeat.Of(battle, again)[1..3].Select(beat => (beat.TurnOver, new BeatTimes().Of(beat, 200, []))));
        // Raised in the breath they fell in: seen to get up''')
sub(T+'Screens/StageEffectsTests.Acts.cs','''        Assert.Equal(["player: guard"], SeenOf(b, new StanceTaken("player", Stance.Guard, 1)));
''','''        Assert.Equal(["player: guard"], SeenOf(b, new StanceTaken("player", Stance.Guard, 1)));
        // Nobody is seen to take what they have already (GM5-201).
        foreach (var stance in new[] { Stance.Guard, Stance.Evade })
            Assert.Equal((stance, ""), (stance, string.Join(" ", SeenOf(b, new StanceTaken("player", stance, 1) { Again = true }))));
''')
S='Screens/StageFiguresTests.cs'
sub(T+S,'''    /// what holds up somebody else. Whoever has the stance already stands in it, after their own blow once they are home.
''','''    /// what holds up somebody else.
''')
sub(T+S,'''            if (stood == stance && !events().Contains(OwnTurn))
                states = [holds];
''','')
sub(T+S,'''        // The frames for which the beat waits, and those from its beginning''','''        // (Whoever takes the stance they have already is the next test's.)
        static bool HasIt(string before, string order) => Before[before] is var (stood, events, _) && stood != Stance.None && stood == Told(order).Stance && !events().Contains(OwnTurn);
        // The frames for which the beat waits, and those from its beginning''')
sub(T+S,'''            var (told, stance, states, holds) = Told(order);
            if (told is StanceTaken taken)''','''            var (told, stance, states, _) = Told(order);
            if (told is StanceTaken taken)''')
sub(T+S,'''.Select(one => one.Key).Except(struck))
''','''.Select(one => one.Key).Except(struck).Where(one => !HasIt(one, order)))
''')
sub(T+S,'''            foreach (var before in struck)
''','''            foreach (var before in struck.Where(one => !HasIt(one, order)))
''')
sub(T+S,'''        Assert.Equal(0, After("blow", "evade", "enemy-2").Waits);
        Assert.Equal(0, After("blow", "guard", "enemy-2").Waits);
    }
''','''        Assert.Equal(0, After("blow", "evade", "enemy-2").Waits);
        Assert.Equal(0, After("blow", "guard", "enemy-2").Waits);
    }

    /// <summary>
    /// Whoever takes the stance they have already, the same button again in the same turn, isn't seen or heard doing it (GM5-201): no sound, no outline, no dust, no shield, and
    /// they stand as they stood, after their own blow once they are home. The points are paid all the same, and the log says so at once. In their next turn they take it anew.
    /// </summary>
    [Theory]
    [InlineData("evade", "evade-hold", SoundNames.EvadeTaken, "You use Evade until your next turn.")]
    [InlineData("guard", "guard-hold", SoundNames.GuardTaken, "You use Guard until your next turn.")]
    public void WhoeverHasTheStanceAlreadyIsNotSeenOrHeardTakingIt(string action, string holds, string sound, string line)
    {
        using var b = Fought(0, 1);
        foreach (var fighter in b.S.Battle.Fighters)
            Hp(b, fighter.Id, 5000);
        void OwnTurnComes()
        {
            b.S.Until("player");
            Rest(b);
            b.H.Wait(1);
        }
        int Lines() => b.S.Text("#battle-log-history").Split(line).Length - 1;
        // Whether it is heard, and seen on them, until it is long over.
        (bool Heard, bool Seen) Happens(Action act)
        {
            b.H.Sounds.Clear();
            act();
            var seen = false;
            for (var i = 0; i < 120; i++, b.H.Frame())
                seen |= b.Figures.Effects.On("player").Contains(action);
            Assert.True(b.Stage.Idle);
            Only(b, "player", holds);
            return (b.H.Sounds.Contains(sound), seen);
        }
        OwnTurnComes();
        Assert.Equal((true, true), Happens(() => b.S.Press(b.S.Action(action))));
        var (body, points, lines) = (BodyAt(b, "player"), b.S.Battle.ActionPoints, Lines());
        Assert.Equal((false, false), Happens(() =>
        {
            b.S.Press(b.S.Action(action));
            Assert.Equal((points - 2, lines + 1, holds), (b.S.Battle.ActionPoints, Lines(), Playing(b, "player")));
        }));
        Near(body, BodyAt(b, "player"));
        var stance = b.S.Battle.Find("player")!.Stance;
        Assert.Equal((false, false), Happens(() => Report(b, [.. OwnBlow, new StanceTaken("player", stance, 0) { Again = true }])));
        b.S.Press(b.S.Action("end"));
        OwnTurnComes();
        Assert.Equal((true, true), Happens(() => b.S.Press(b.S.Action(action))));
    }
''')
sub(T+'Screens/BattleStoryTests.cs','''        Says("Enemy 1 uses Evade until their next turn.", "Bandit Captain uses Evade until their next turn.", new StanceTaken(Foe, Stance.Evade, 3)),
''','''        Says("Enemy 1 uses Evade until their next turn.", "Bandit Captain uses Evade until their next turn.", new StanceTaken(Foe, Stance.Evade, 3)),
        Says("You uses Evade until their next turn.", "You use Evade until your next turn.", new StanceTaken(You, Stance.Evade, 1) { Again = true }),
''')
