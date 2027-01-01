using System.Globalization;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Sounds;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What is heard of a battle (GM5 step D5): each moment's sound and when, what strikes deciding how a hit sounds, nothing
/// twice, nothing for a refusal, and how much is left of what comes at once. Its patches are the
/// user's choice.
/// </summary>
[Collection("Game log")]
public class BattleSoundsTests
{
    static readonly Cause Something = new(CauseKind.Item, "x", "X");
    static readonly Weapon Hands = new("Unarmed", "melee", 1, null);
    static readonly WeaponMoves Swing = new(WeaponHold.OneHanded, "swing"), Shoot = new(WeaponHold.Bow, "bow");

    // ---------- Which sound, and when ----------

    static BattleBeat Attack(WeaponMoves moves, params BattleEvent[][] blows)
    {
        var beat = new BattleBeat(BeatKind.Attack, "player", "foe") { Opening = new AttackBegan("player", "foe", 3), Moves = moves };
        beat.Parts.Clear();
        foreach (var events in blows)
        {
            var part = new BeatPart(events[0]);
            part.Events.AddRange(events[1..]);
            beat.Parts.Add(part);
        }
        return beat;
    }

    static BattleBeat Does(BeatKind kind, BattleEvent opening)
    {
        var beat = new BattleBeat(kind, "player") { Opening = opening };
        beat.Parts[0].Events.Add(opening);
        return beat;
    }

    // The beats of what the rules reported.
    static List<BattleBeat> Beats(params BattleEvent[] events) => BattleBeat.Of(BattleStageNumbersTests.Fight(), events);

    static BattleBeat Uses(string item, string? on = "foe") =>
        Does(item == Health && on is null ? BeatKind.Drink : BeatKind.Item, new ItemUsed("player", on, new(CauseKind.Item, item, item), 4)) with { Thrown = item is Viper or Blinding };

    static StrikeLanded Hits(bool critical = false, bool guarded = false) => new("player", "foe", Hands, false, critical) { Guarded = guarded };
    static StrikeMissed Misses => new("player", "foe", Hands, false);

    /// <summary>A beat's sounds, the frame each begins at and how loud if it isn't as loud as its patch.</summary>
    static string Sounds(BattleBeat beat, bool skipped = false)
    {
        var times = new BeatTimes();
        List<Cue> cues = [];
        times.Of(beat, 200, cues);
        return string.Join(", ", cues.SelectMany(cue => BattleSounds.Of(beat, cue, skipped, times, id => id == "player", ItemRulesTests.Rules.Get).Select(sound => (cue.At, sound)))
            .Select(heard => string.Create(CultureInfo.InvariantCulture, $"{heard.sound.Name} {Math.Round((heard.At + heard.sound.After) * 60, 1)}{(heard.sound.Volume == 1 ? "" : $" x{heard.sound.Volume}")}")));
    }

    [Fact]
    public void EveryMomentHasItsSound()
    {
        // The dash carries the blow with its second step (18), the fist lands 17 later; back .2 s on, the landing 19 after that.
        Assert.Equal("step 18, hit-fist 35, step 66 x0.8", Sounds(Attack(Swing, [Hits(), new HpLost("foe", 5, 0, null, Something, "player")])));
        Assert.Equal("step 18, hit-fist 35, critical-hit 35, step 66 x0.8", Sounds(Attack(Swing, [Hits(critical: true)])));
        // The knock of whoever guards lies over the blow, as the critical one's weight does, over both too.
        Assert.Equal("step 18, hit-fist 35, blow-guarded 35, step 66 x0.8", Sounds(Attack(Swing, [Hits(guarded: true)])));
        Assert.Equal("bow-release 36, hit-fist 49.2, critical-hit 49.2, blow-guarded 49.2", Sounds(Attack(Shoot, [Hits(critical: true, guarded: true)])));
        Assert.Equal("step 18, miss 35, step 66 x0.8", Sounds(Attack(Swing, [Misses])));
        // Whoever falls of its own blow, to a trap or spikes, doesn't come back; whoever fells its foe does.
        Assert.Equal("step 18, hit-fist 35, trap-sprung 42.2, fall 61", Sounds(Attack(Swing, [Hits(), new TrapSprung("foe", "player", TrapKind.Spring, Something), new Fell("player", "foe")])));
        Assert.Equal("step 18, hit-fist 35, fall 61, hit-fist 64", Sounds(Attack(Swing, [Hits(), new Fell("player", "foe")], [Hits()])));
        Assert.Equal("step 18, hit-fist 35, fall 61, step 66 x0.8", Sounds(Attack(Swing, [Hits(), new Fell("foe", "player")])));
        // Two blows: one dash, one way back.
        Assert.Equal("step 18, hit-fist 35, miss 64, step 95 x0.8", Sounds(Attack(Swing, [Hits()], [Misses])));
        Assert.Equal("bow-release 36, hit-fist 49.2", Sounds(Attack(Shoot, [Hits()])));
        Assert.Equal("bow-release 36, miss 49.2", Sounds(Attack(Shoot, [Misses])));
        // What comes of a blow: the reaction with it, the trap after it, the body on the ground when the clip says so.
        Assert.Equal("step 18, hit-fist 35, reaction-melt 35, trap-sprung 42.2, fall 61, step 66 x0.8", Sounds(Attack(Swing,
            [Hits(), new ElementsReacted("player", "foe", new(CauseKind.Reaction, "melt", "Melt"), [], 50), new TrapSprung("foe", "player", TrapKind.Spring, Something), new Fell("foe", "player")])));
        Assert.Equal("guard 9", Sounds(Does(BeatKind.Stance, new StanceTaken("player", Stance.Guard, 3))));
        Assert.Equal("evade 0", Sounds(Does(BeatKind.Stance, new StanceTaken("player", Stance.Evade, 3))));
        // (One they had already is heard of nobody: GM5-201.)
        foreach (var stance in new[] { Stance.Guard, Stance.Evade })
            Assert.Equal((stance, ""), (stance, string.Concat(Beats(new StanceTaken("player", stance, 1) { Again = true }).Select(beat => Sounds(beat)))));
        Assert.Equal("meditate 0", Sounds(Does(BeatKind.Meditate, new Meditated("player", 1))));
        Assert.Equal("potion-drunk 32", Sounds(Uses(Health, on: null)));
        Assert.Equal("potion-drunk 23", Sounds(Uses(Health, on: "ally")));
        // A flask is heard as it breaks, 13.2 after it left the hand.
        Assert.Equal("flask-broken 36.2", Sounds(Uses(Viper)));
        Assert.Equal("flask-broken 36.2", Sounds(Uses(Blinding)));
        Assert.Equal("trap-laid 23", Sounds(Uses(Trap)));
        Assert.Equal("flight 0", Sounds(Does(BeatKind.Flight, new EscapeTried("player", 40, true, 4))));
        Assert.Equal("step 8", Sounds(Does(BeatKind.Stumble, new EscapeTried("player", 40, false, 4))));
        Assert.Equal("hero-turn 0", Sounds(Does(BeatKind.Turn, new TurnBegan("player", 5))));
        Assert.Equal("battle-begun 0", Sounds(Does(BeatKind.Loose, new BattleBegan())));
        Assert.Equal("victory 18", Sounds(Does(BeatKind.Finish, new BattleEnded(BattleOutcome.Victory, 0, 0))));
        Assert.Equal("defeat 18", Sounds(Does(BeatKind.Finish, new BattleEnded(BattleOutcome.Defeat, 0, 0))));
    }

    [Fact]
    public void ATrapSoundsOfWhatItIsMadeOf()
    {
        var expected = new Dictionary<TrapKind, string>
        {
            [TrapKind.Spring] = "trap-sprung", [TrapKind.Sentry] = "trap-sprung", [TrapKind.Tripwire] = "trap-sprung-cord", [TrapKind.WeightedNet] = "trap-sprung-cord",
            [TrapKind.SpellRune] = "trap-sprung-rune", [TrapKind.FrostGlyph] = "trap-sprung-rune", [TrapKind.GravityWell] = "trap-sprung-rune", [TrapKind.Smoke] = "trap-sprung-smoke",
            // One that comes later.
            [(TrapKind)99] = "trap-sprung",
        };
        Assert.Equal(Enum.GetValues<TrapKind>().Append((TrapKind)99).Order(), expected.Keys.Order());
        foreach (var (kind, sound) in expected)
            Assert.Equal((kind, $"step 18, hit-fist 35, {sound} 42.2, step 66 x0.8"), (kind, Sounds(Attack(Swing, [Hits(), new TrapSprung("foe", "player", kind, Something)]))));
    }

    [Fact]
    public void WhatHasNoSoundIsSilent()
    {
        Assert.Equal("", Sounds(Does(BeatKind.Turn, new TurnBegan("foe", 5))));
        // The flight was heard already.
        Assert.Equal("", Sounds(Does(BeatKind.Finish, new BattleEnded(BattleOutcome.Escaped, 0, 0))));
        Assert.Equal("", Sounds(Does(BeatKind.Skill, new SkillUsed("player", null, Something, 3))));
        Assert.Equal("", Sounds(Uses(Camp)));
        Assert.Equal("", Sounds(Uses("consumable-of-a-mod-that-is-gone")));
        foreach (var e in new BattleEvent[]
        {
            new HpLost("foe", 5, 0, null, Something, null), new HpRestored("foe", 5, Something, null), new ManaRestored("foe", 5, Something), new ManaLost("foe", 5, Something, null),
            new BarrierRaised("foe", 5, Something), new Summoned("wolf", "foe", Something), new WentHome("wolf"), new RoseAgain("foe", 5, Something), new TurnLost("foe"),
        })
            Assert.Equal((e, ""), (e, Sounds(Does(BeatKind.Loose, e))));
    }

    [Fact]
    public void WhatIsSkippedSoundsOfWhatCameOfItAlone()
    {
        Assert.Equal("hit-fist 35, critical-hit 35, fall 61, miss 64", Sounds(Attack(Swing, [Hits(critical: true), new Fell("foe", "player")], [Misses]), skipped: true));
        Assert.Equal("hit-fist 49.2", Sounds(Attack(Shoot, [Hits()]), skipped: true));
        Assert.Equal("hit-fist 35, blow-guarded 35, trap-sprung-cord 42.2", Sounds(Attack(Swing, [Hits(guarded: true), new TrapSprung("foe", "player", TrapKind.Tripwire, Something)]), skipped: true));
        Assert.Equal("", Sounds(Does(BeatKind.Stumble, new EscapeTried("player", 40, false, 4)), skipped: true));
        Assert.Equal("evade 0", Sounds(Does(BeatKind.Stance, new StanceTaken("player", Stance.Evade, 3)), skipped: true));
        Assert.Equal("flight 0", Sounds(Does(BeatKind.Flight, new EscapeTried("player", 40, true, 4)), skipped: true));
        Assert.Equal("meditate 0", Sounds(Does(BeatKind.Meditate, new Meditated("player", 1)), skipped: true));
    }

    internal static Weapon Forged(ForgeSpec spec)
    {
        var item = ItemRulesTests.Rules.Get(ItemRulesTests.Rules.Forge.Encode(spec))!;
        return new Weapon(item.Name, item.Type, item.Handed ?? 1, item);
    }

    internal static Weapon Forged(string type) => Forged(ItemRulesTests.Rules.Forge.Generate(new ForgeWeaponOptions { Type = type, Level = 30, Source = "loot" }, () => 0.5));

    [Fact]
    public void WhatStrikesDecidesHowAHitSounds()
    {
        var rules = ItemRulesTests.Rules;
        var expected = new Dictionary<string, string[]>
        {
            ["hit-blade"] = ["axe", "dagger", "greataxe", "greatsword", "longsword", "zweihander"],
            ["hit-blunt"] = ["club", "flail", "greatclub", "greathammer", "mace", "quarterstaff", "staff", "wand"],
            ["hit-point"] = ["ballistabow", "compoundbow", "crossbow", "lance", "longbow", "rapier", "shortbow", "spear", "warbow"],
        };
        // Every weapon type the game has.
        Assert.Equal(rules.Forge.Tables.Weapons.Keys.Order(StringComparer.Ordinal), expected.Values.SelectMany(types => types).Order(StringComparer.Ordinal));
        foreach (var (sound, types) in expected)
            foreach (var type in types)
                Assert.Equal((type, sound), (type, BattleSounds.HitOf(Forged(type))));
        Assert.Equal("hit-fist", BattleSounds.HitOf(Hands));
        var born = new Dictionary<string, string> { ["beast-claws"] = "hit-blade", ["stardragon-claws"] = "hit-blade", ["sunhorn-antlers"] = "hit-point", ["vulcanic-ram-horns"] = "hit-blunt" };
        foreach (var (kind, sound) in born)
            Assert.Equal((kind, sound), (kind, BattleSounds.HitOf(new(kind, "melee", 2, rules.NaturalWeapon(kind, 30)))));
        // A wand in its making, a sword in the hand.
        Assert.Equal("hit-blade", BattleSounds.HitOf(Forged(rules.Forge.GenerateMasterwork("plasma-blade", 30, () => 0.5)!)));
        // A mod's new weapon.
        Weapon Unknown(string of) => Forged(of) is var w && w.Item!.Forge is ForgeWeaponItem f ? w with { Item = w.Item with { Forge = f with { Forged = f.Forged! with { Spec = f.Forged.Spec with { Type = "glaive" } } } } } : null!;
        Assert.Equal(("hit-blade", "hit-point"), (BattleSounds.HitOf(Unknown("mace")), BattleSounds.HitOf(Unknown("longbow"))));
    }

    // ---------- On the stage ----------

    sealed class Heard : IDisposable
    {
        readonly Dictionary<string, int> _times = [];
        int _frame;

        public Heard(bool played = true, Fighter[]? foes = null, params string[] silent)
        {
            S = new BattleScenes(played: played);
            S.Open(S.Hero(strength: 60));
            BattleSounds.Attach(S.H.Document, S.Screen.Stage, id => S.Rules.Items.Get(id), (name, volume) => All.Add((name, _frame, Math.Round(volume, 3))), () => S.Screen.Showing, silent);
            S.Fight(foes ?? [Enemy(1, "Bandit", vitality: 200)]);
            _frame = 1;
        }

        public BattleScenes S { get; }
        public BattleStage Stage => S.Screen.Stage;

        /// <summary>What sounded since the last asking: the name, the frame counted from there, how loud.</summary>
        public List<(string Name, int Frame, double Volume)> All { get; } = [];

        public void Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _frame++;
                S.H.Frame();
            }
        }

        public void Rest()
        {
            for (var i = 0; i < 2000 && !Stage.Idle; i++)
                Frames(1);
            // What a last one's fall and landing take, and until nothing is softer for what was before.
            Frames(60);
            All.Clear();
            S.H.Sounds.Clear();
            _frame = 0;
        }

        /// <summary>As if the rules had said so.</summary>
        public void Report(params BattleEvent[] events) => Stage.Report(S.Battle, events);

        public string Names => string.Join(", ", All.Select(sound => sound.Name));

        public void Dispose() => S.Dispose();
    }

    [Fact]
    public void AFightIsHeardAsItIsSeenAndNothingTwice()
    {
        using var h = new Heard();
        var s = h.S;
        // The hero begins: the beginning stands for the turn.
        h.Frames(60);
        Assert.Equal("battle-begun", h.Names);
        s.Until("player");
        h.Rest();
        var before = s.Events.Count;
        s.Press(s.Action("attack"));
        h.Frames(120);
        var hit = s.Events.Skip(before).OfType<StrikeLanded>().Single();
        Assert.Equal(["step", "hit-blade", .. hit.Critical ? ["critical-hit"] : Array.Empty<string>(), "step"], h.All.Select(sound => sound.Name));
        // The press of the button before them, and each reaches the player's ears through the game's own sounds.
        Assert.Equal(["ui-press", .. h.All.Select(sound => sound.Name).Where(SoundNames.All.Contains)], s.H.Sounds);
        // The enemy's turn passes unannounced, the hero's next one is announced.
        h.Rest();
        s.Press(s.Action("end"));
        for (var i = 0; i < 2000 && s.Battle.Current?.Id != "player"; i++)
            h.Frames(1);
        h.Frames(20);
        Assert.Equal(1, h.All.Count(sound => sound.Name == "hero-turn"));
        Assert.Equal("hero-turn", h.All[^1].Name);
        Assert.Equal(s.Events.Skip(before).Count(e => e is StrikeLanded { Fighter: "enemy-1" }), h.All.Count(sound => sound.Name == "hit-fist"));
    }

    [Fact]
    public void ABlowOnWhoeverGuardsKnocks()
    {
        using var h = new Heard();
        h.S.Until("player");
        h.Rest();
        var before = h.S.Events.Count;
        h.S.Battle.Fighters.Single(fighter => fighter.Id == "enemy-1").Effects = [new("stance", "Guard", new BattleEffect.Stanced(Stance.Guard)) { Ends = 9 }];
        h.S.Press(h.S.Action("attack"));
        h.Frames(120);
        Assert.True(h.S.Events.Skip(before).OfType<StrikeLanded>().Single().Guarded);
        Assert.Equal(["step", "hit-blade", "blow-guarded", "step"], h.All.Select(sound => sound.Name).Where(name => name != "critical-hit"));
        Assert.Equal(h.All.Single(sound => sound.Name == "hit-blade").Frame, h.All.Single(sound => sound.Name == "blow-guarded").Frame);
    }

    [Fact]
    public void WhereTheBeginningIsSilentTheFirstTurnIsAnnounced()
    {
        using var h = new Heard(silent: ["battle-begun"]);
        h.Rest();
        h.Report(new BattleBegan(), new TurnBegan("player", 5));
        h.Frames(30);
        Assert.Equal("hero-turn", h.Names);
    }

    [Fact]
    public void WhatNobodyWantsToHearIsSilent()
    {
        using var h = new Heard(silent: ["step", "hero-turn"]);
        h.S.Until("player");
        h.Rest();
        h.S.Press(h.S.Action("attack"));
        h.Frames(120);
        Assert.Equal("hit-blade", h.Names);
    }

    [Fact]
    public void ARefusalIsNotOnTheStage()
    {
        using var h = new Heard();
        h.S.Until("player");
        h.Rest();
        // Attacks until there are no Action Points for another.
        for (var i = 0; i < 4; i++)
        {
            h.S.Action("attack").Click();
            h.Rest();
        }
        var before = h.S.Events.Count;
        h.S.Action("attack").Click();
        h.Frames(120);
        Assert.Equal(before, h.S.Events.Count);
        Assert.Empty(h.All);
        Assert.All(h.S.H.Sounds, sound => Assert.StartsWith("ui-", sound));
    }

    [Fact]
    public void WhatComesAtOnceIsHeardOnceAndLouder()
    {
        using var h = new Heard();
        h.S.Until("player");
        h.Rest();
        BattleEvent miss = new StrikeMissed("enemy-1", "player", Hands, false), hit = new TrapSprung("player", "enemy-1", TrapKind.Spring, Something);
        void At(int count, double volume)
        {
            // What was laid by somebody together, all in one moment of a beat of nobody's.
            h.Report([.. Enumerable.Repeat(hit, count)]);
            h.Frames(60);
            Assert.Equal(("trap-sprung", volume), (h.Names, h.All.Single().Volume));
            h.Rest();
        }
        At(1, 1);
        At(2, 1.2);
        At(3, 1.4);
        At(9, 1.4);
        // Different ones: two as loud as ever, more a little softer each, the four that say most.
        BattleEvent Reacts(string id) => new ElementsReacted("player", "enemy-1", new(CauseKind.Reaction, id, id), [], 50);
        h.Report(new TurnBegan("enemy-1", 5), Reacts("melt"), Reacts("steam"));
        h.Frames(30);
        Assert.Equal([("reaction-melt", 1), ("reaction-steam", 1)], h.All.Select(sound => (sound.Name, sound.Volume)));
        h.Rest();
        h.Report(new TurnBegan("player", 5), Reacts("melt"), Reacts("steam"), Reacts("purify"));
        h.Frames(30);
        Assert.Equal([("reaction-melt", .707), ("reaction-steam", .707), ("reaction-purify", .707), ("hero-turn", .707)], h.All.Select(sound => (sound.Name, sound.Volume)));
        h.Rest();
        h.Report(new TurnBegan("player", 5), Reacts("melt"), Reacts("steam"), Reacts("purify"), Reacts("devour"));
        h.Frames(30);
        Assert.Equal("reaction-melt, reaction-steam, reaction-purify, reaction-devour", h.Names);
        // The beginning stands for the first turn, and for nothing else.
        h.Rest();
        h.Report(new BattleBegan(), new TurnBegan("player", 5), Reacts("melt"));
        h.Frames(30);
        Assert.Equal("battle-begun, reaction-melt", h.Names);
        h.Rest();
        h.Report(new TurnBegan("player", 5));
        h.Frames(30);
        Assert.Equal("hero-turn", h.Names);
        // However much the first turn's start brings before it (a stone that gives Mana: its number takes a moment).
        h.Rest();
        h.Report(new BattleBegan(), new ManaRestored("player", 4, Something), new TurnBegan("player", 5));
        h.Frames(60);
        Assert.Equal("battle-begun", h.Names);
        // Where an enemy begins, the hero's own first turn is announced.
        h.Rest();
        h.Report(new BattleBegan(), new TurnBegan("enemy-1", 5));
        h.Frames(60);
        h.Report(new TurnBegan("player", 5));
        h.Frames(60);
        Assert.Equal("battle-begun, hero-turn", h.Names);
    }

    [Fact]
    public void OfTooMuchAtOnceAKnockGoesBeforeItsBlowAndATrapAfterIt()
    {
        using var h = new Heard();
        h.S.Until("player");
        h.Rest();
        BattleEvent Reacts(string id) => new ElementsReacted("player", "enemy-1", new(CauseKind.Reaction, id, id), [], 50);
        BattleEvent Sprung(TrapKind kind) => new TrapSprung("enemy-1", "player", kind, Something);
        BattleEvent attack = new AttackBegan("player", "enemy-1", 3), blow = new StrikeLanded("player", "enemy-1", Hands, false, Critical: true) { Guarded = true };
        // Sped up it all falls into one moment.
        h.Stage.Pace.Fast = true;
        h.Report(attack, blow, Reacts("melt"), Reacts("steam"));
        h.Frames(60);
        Assert.Equal("critical-hit, reaction-melt, reaction-steam, hit-fist", h.Names);
        h.Rest();
        h.Report(attack, blow, Sprung(TrapKind.Tripwire), Sprung(TrapKind.Smoke), Sprung(TrapKind.FrostGlyph));
        h.Frames(60);
        Assert.Equal("critical-hit, trap-sprung-cord, trap-sprung-smoke, trap-sprung-rune", h.Names);
    }

    [Fact]
    public void TheSameSoundSoonAfterItselfIsSofterOrLeftOut()
    {
        using var h = new Heard();
        h.S.Until("player");
        h.Rest();
        // A turn takes .12 s of the show.
        BattleEvent turn = new TurnBegan("enemy-1", 5), sprung = new ElementsReacted("player", "enemy-1", new(CauseKind.Reaction, "melt", "Melt"), [], 50);
        h.Report(turn, sprung, turn, turn, sprung);
        h.Frames(60);
        // .24 s after the first: .5 and .12 of the .28 s back to 1.
        Assert.Equal(2, h.All.Count);
        Assert.Equal(1, h.All[0].Volume);
        Assert.InRange(h.All[1].Volume, .68, .75);
        h.Rest();
        h.Report(turn, sprung, turn, turn, turn, turn, sprung);
        h.Frames(60);
        Assert.Equal([1, 1], h.All.Select(sound => sound.Volume));
        h.Rest();
        // One lands back as the next one's step comes, .08 s later: heard once.
        BattleEvent[] Misses(string who, string whom) => [new AttackBegan(who, whom, 3), new StrikeMissed(who, whom, Hands, false)];
        h.Report([.. Misses("player", "enemy-1"), .. Misses("enemy-1", "player")]);
        h.Frames(180);
        Assert.Equal("step, miss, step, miss, step", h.Names);
        Assert.Equal(BattleSounds.Landing, h.All[2].Volume);
    }

    [Fact]
    public void AtSpeedUpAFightIsAFewSoundsNotARattle()
    {
        using var h = new Heard(foes: [.. Enumerable.Range(1, 5).Select(n => Enemy(n, "Bandit", vitality: 200, speed: 30))]);
        h.S.Until("player");
        h.Rest();
        h.Stage.Pace.Fast = true;
        for (var i = 0; i < 6 && h.S.Battle.Outcome is null; i++)
        {
            if (h.S.Battle.Current?.IsHero == true)
                h.S.Action("end").Click();
            h.Frames(20);
        }
        Assert.True(h.S.Events.OfType<StrikeLanded>().Count() > 10);
        Assert.NotEmpty(h.All);
        // A moment every .12 s at most, at most four sounds in it, none twice, and nothing of the ways between.
        var moments = h.All.GroupBy(sound => sound.Frame).ToList();
        Assert.All(moments.Zip(moments.Skip(1)), two => Assert.InRange(two.Second.Key - two.First.Key, 7, 1000));
        Assert.All(moments, moment => Assert.True(moment.Count() <= BattleSounds.AtOnce && moment.DistinctBy(sound => sound.Name).Count() == moment.Count()));
        Assert.DoesNotContain(h.All, sound => sound.Name is "step" or "bow-release");
        Assert.Contains(h.All, sound => sound.Name == "hit-fist");
    }

    [Fact]
    public void WithoutAnimationsWhatCameOfItIsHeard()
    {
        using var h = new Heard(played: false);
        h.S.Until("player");
        h.Rest();
        var before = h.S.Events.Count;
        h.S.Press(h.S.Action("attack"));
        h.Frames(60);
        var hit = h.S.Events.Skip(before).OfType<StrikeLanded>().Single();
        Assert.Equal(hit.Critical ? "critical-hit, hit-blade" : "hit-blade", h.Names);
        // The end of it, all in one moment: the fall as soon as the victory.
        h.Rest();
        h.Report(new Fell("enemy-1", "player"), new BattleEnded(BattleOutcome.Victory, 0, 0));
        h.Frames(60);
        Assert.Equal("victory, fall", h.Names);
        Assert.Equal(h.All[0].Frame, h.All[1].Frame);
    }

    [Fact]
    public void TheHiddenPageIsSilentAlsoOfWhatWasOnItsWay()
    {
        using var h = new Heard();
        h.S.Until("player");
        h.Rest();
        h.Report(new Fell("enemy-1", "player"));
        h.Frames(10);
        Assert.Empty(h.All);
        h.S.Press("#combat-sheet-button");
        h.Frames(300);
        Assert.Empty(h.All);
        // Slowly, everything comes half as late again.
        h.S.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        h.Stage.Pace.Slow = true;
        h.Rest();
        h.Report(new Fell("enemy-1", "player"));
        h.Frames(60);
        Assert.InRange(h.All.Single().Frame, 39, 42);
    }

    [Fact]
    public void ABattlePlaysItsPatches()
    {
        using var h = new GameUiHarness(1440, 960, sound: true);
        var log = GameTesting.CaptureLog(() =>
        {
            foreach (var name in SoundNames.Battle.Except(SoundNames.BattleSilent))
                h.Ui.SoundNow(name, .8);
        });
        Assert.Equal(SoundNames.Battle.Except(SoundNames.BattleSilent), h.Sounds);
        Assert.DoesNotContain(log, line => line.Contains("[Ui] sound"));
        // And a battle asks for them.
        h.Sounds.Clear();
        using var s = new BattleScenes(h, played: true);
        s.Open(s.Hero(strength: 60));
        s.Fight([Enemy(1, "Bandit", vitality: 200)]);
        s.Until("player");
        h.Wait(1);
        Assert.Contains(h.Sounds, sound => SoundNames.Battle.Contains(sound));
    }
}
