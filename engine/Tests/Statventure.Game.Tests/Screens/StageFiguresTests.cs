using System.Globalization;
using System.Numerics;
using Statventure.Animation;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Sounds;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>The figures on the battle's stage (GM5 step C4): where they stand, what the beats make them do, how whoever fell goes.</summary>
[Collection("GPU")]
public class StageFiguresTests(GpuFixture gpu)
{
    static readonly Cause Something = new(CauseKind.Item, "x", "X");
    static readonly Weapon Blade = new("Sword", "melee", 1, null);
    const string Spear = "weapon-forged-spear-30-hflum-rtiro-rtpin-s2";

    StagedBattle Fought(int companions, int enemies, bool played = true, LiveViewData? data = null)
    {
        var b = new StagedBattle(gpu.Device, played: played, data: data);
        b.Fight(companions, enemies);
        Rest(b);
        // (The page's last sizes: everybody goes to their place.)
        b.H.Wait(.5);
        return b;
    }

    static void Rest(StagedBattle b)
    {
        for (var i = 0; i < 2000 && !b.Stage.Idle; i++)
            b.H.Frame();
        Assert.True(b.Stage.Idle);
    }

    static void Report(StagedBattle b, params BattleEvent[] events)
    {
        b.Stage.Report(b.S.Battle, events);
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
    }

    static (float Width, float Height) Size(StagedBattle b) => (b.S.Q("#battle-stage").ClientWidth, b.S.Q("#battle-stage").ClientHeight);

    // Where a figure is seen to stand, px of the stage.
    static Vector2 At(StagedBattle b, string id) => At(b, b.Figures.Of(id)!.Actor.Node!.Parent!.Parent!);

    static Vector2 At(StagedBattle b, Statventure.Scene.SceneNode node) => BattleView.SeenAt(node.World.Translation, Size(b).Width, Size(b).Height);

    // Where its body itself is, behind that after a leap.
    static Vector2 BodyAt(StagedBattle b, string id) => At(b, b.Figures.Of(id)!.Actor.Node!);

    // How far a leap back is seen to take somebody, px of the stage: an ally to the left, an enemy to the right.
    static Vector2 Leap(StagedBattle b, string id)
    {
        var node = b.Figures.Of(id)!.Actor.Node!;
        return new((b.Stage.Actors[id].Ally ? -1 : 1) * (float)BattleFigure.Leap * MathF.Cbrt(node.World.GetDeterminant()) * Size(b).Height / BattleView.Height, 0);
    }

    static Vector2 Place(StagedBattle b, string id) => b.Stage.Actors[id].Place!.Value.Ground;

    static void Near(Vector2 expected, Vector2 actual, float within = .05f) => Assert.True(Vector2.Distance(expected, actual) <= within, $"expected {expected}, is {actual}");

    // Which way it looks along the stage: 1 to the right, -1 to the left; and to the viewer.
    static Vector3 Looks(StagedBattle b, string id) => Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitZ, b.Figures.Of(id)!.Actor.Node!.Parent!.World));

    // How far it looks past whoever it is told to look at from where it stands, degrees on the ground.
    static double Past(StagedBattle b, string id, string foe)
    {
        var (width, height) = Size(b);
        var way = BattleView.GroundAt(Place(b, foe), width, height) - BattleView.GroundAt(At(b, id), width, height);
        return Math.Acos(Math.Clamp(Vector3.Dot(Looks(b, id), Vector3.Normalize(way)), -1, 1)) * 180 / Math.PI;
    }

    static void Hp(StagedBattle b, string id, int hp) => b.S.Battle.Find(id)!.Sheet = b.S.Battle.Find(id)!.Sheet with { Hp = hp };

    // Its stance as the battle has it.
    static void Stands(StagedBattle b, string id, Stance stance) =>
        b.S.Battle.Find(id)!.Effects = stance == Stance.None ? [] : [new("stance", stance.ToString(), new BattleEffect.Stanced(stance)) { Ends = 99 }];

    // It takes a stance and holds it.
    static void Takes(StagedBattle b, string id, Stance stance)
    {
        Stands(b, id, stance);
        Report(b, new StanceTaken(id, stance, 2));
        Rest(b);
        b.H.Wait(1);
    }

    static string Playing(StagedBattle b, string id, string layer = "base") => b.Figures.Of(id)!.Moves.Animator.Machine!.StateOf(layer)!;

    [Fact]
    public void EveryFighterStandsWhereItsPlateHasItsFeetAsLargeAsItsBody()
    {
        using var b = Fought(4, 4);
        Assert.Equal(b.S.Battle.Fighters.Select(f => f.Id).Order(), b.Stage.Actors.Keys.Order());
        var (_, height) = Size(b);
        foreach (var (id, actor) in b.Stage.Actors)
        {
            var figure = b.Figures.Of(id)!;
            Near(Place(b, id), At(b, id));
            // A body the average man's size is as large as its place says, everybody else's by its own body; a mannequin, which has a head, as high as a man of its size (1.84 m).
            var drawn = MathF.Cbrt(figure.Actor.Node!.World.GetDeterminant());
            var size = actor.Ally ? figure.Size : 1.84f / Portraits.HeightOf(figure.Built.Actor.Model.Data.RestPoints(Matrix4x4.Identity));
            Assert.Equal(actor.Place!.Value.Scale * 285 / height, drawn * (actor.Ally ? size : 1 / size), 3);
            // Seen from the side (GM5-86).
            Assert.Equal(actor.Ally ? 1 : -1, Looks(b, id).X, 4);
        }
        // Osha is a goliath, Pip a hobbit, Torvald a dwarf; the places were made for that.
        Assert.Equal((1f, 1.24f, .51f, .68f), (MathF.Round(b.Figures.SizeOf("player"), 2), MathF.Round(b.Figures.SizeOf("ally-3"), 2), MathF.Round(b.Figures.SizeOf("ally-4"), 2), MathF.Round(b.Figures.SizeOf("ally-2"), 2)));
        var places = BattlePlaces.Of(BattleSide.Party, [.. b.S.Battle.Fighters.Where(f => f.Side == BattleSide.Party).Select(f => b.Figures.SizeOf(f.Id))], Size(b).Width, height);
        Assert.Equal(places, b.S.Battle.Fighters.Where(f => f.Side == BattleSide.Party).Select(f => b.Stage.Actors[f.Id].Place!.Value));
        // The band's as large as a man and a woman, an adult wolf as a half-beast, a goblin as a hobbit.
        Assert.Equal((1f, .95f, 1f, .51f), (MathF.Round(b.Figures.SizeOf("enemy-1"), 2), MathF.Round(b.Figures.SizeOf("enemy-2"), 2), MathF.Round(b.Figures.SizeOf("enemy-3"), 2), MathF.Round(b.Figures.SizeOf("enemy-4"), 2)));
        // The page's own shadows and rings give way, and nobody breathes in step.
        Assert.True(b.S.Q("#battle-stage").HasClass("has-figures"));
        Assert.Equal(b.Stage.Actors.Count, b.Stage.Actors.Keys.Select(id => b.Figures.Of(id)!.Moves.Animator.Time).Distinct().Count());
    }

    [Fact]
    public void HeroesHaveTheirLooksAndEverybodyElseIsAMannequin()
    {
        using var b = Fought(2, 4);
        using var data = new LiveViewData(shipped: true);
        var looks = LookData.Read(data.Data);
        string Body(string id) => b.Figures.Of(id)!.Built.Plan.Body;
        // The hero has their own look, a companion one of their race's.
        Assert.EndsWith("/human-male-average", Body("player"));
        Assert.StartsWith("models/humanoid/bodies/elf-", Body("ally-1"));
        Assert.StartsWith("models/humanoid/bodies/dwarf-", Body("ally-2"));
        // GM5-94: until GM9 brings theirs, nobody takes a wolf for a person: no face, no hair, no clothes, one tone.
        foreach (var id in new[] { "enemy-1", "enemy-2", "enemy-3", "enemy-4" })
        {
            var built = b.Figures.Of(id)!.Built;
            Assert.StartsWith("models/anime/mannequins/human-", built.Plan.Body);
            Assert.True(b.Figures.Of(id)!.IsMannequin && built.Plan.Parts.Count == 0 && built.Actor.Garments.Count == 0);
            Assert.Equal(["mannequin"], built.Actor.Palette!.Slots.Keys);
        }
        Assert.False(b.Figures.Of("player")!.IsMannequin || b.Figures.Of("ally-1")!.IsMannequin);
        // The band has its weapons and shields, in their own colours.
        Assert.Equal(["socket.hand.R", "socket.shield.L"], b.Figures.Of("enemy-1")!.Built.Plan.Items.Select(item => item.Socket));
        Assert.Equal(b.Figures.Of("enemy-1")!.Built.Plan.Items.Count, b.Figures.Of("enemy-1")!.Actor.Items.Count);
        Assert.All(b.Figures.Of("enemy-1")!.Actor.Items, item => Assert.Empty(item.Palette!.Slots));
        // Neighbours differ, all six are among many, each always the same.
        string Mannequin(int number, BattleSide side = BattleSide.Enemies) => StageLooks.Of(new Fighter($"enemy-{number}", "", side, b.S.Battle.Find("enemy-1")!.Sheet), null, looks)!.Value.Mannequin!;
        Assert.All(Enumerable.Range(1, 30), number => Assert.NotEqual(Mannequin(number), Mannequin(number + 1)));
        Assert.Equal(["human-female-average", "human-female-slender", "human-female-strong", "human-male-average", "human-male-slender", "human-male-strong"],
            Enumerable.Range(1, 30).Select(number => Path.GetFileName(Mannequin(number))).Distinct().Order(StringComparer.Ordinal));
        Assert.Equal(Mannequin(5), Mannequin(5));
        // A creature the hero called is none either; a companion is somebody.
        Assert.NotNull(StageLooks.Of(new Fighter("summon-1", "Grey Wolf", BattleSide.Party, b.S.Battle.Find("enemy-3")!.Sheet) { SummonedBy = "player" }, null, looks)!.Value.Mannequin);
        Assert.Null(StageLooks.Of(b.S.Battle.Find("ally-1")!, null, looks)!.Value.Mannequin);
    }

    [Fact]
    public void WhoeverIsBuiltAndDressedAlikeSharesASkeletonAndNobodyElse()
    {
        using var b = Fought(3, 24);
        var figures = b.Stage.Actors.Keys.Select(id => b.Figures.Of(id)!.Built).ToList();
        var alike = figures.GroupBy(figure => string.Join(' ', figure.Plan.GarmentModels.Prepend(figure.Plan.Body))).ToList();
        Assert.True(alike.Count > 3 && alike.Count < figures.Count);
        Assert.All(alike, group => Assert.Single(group.Select(figure => figure.Skeleton).Distinct()));
        Assert.Equal(alike.Count, figures.Select(figure => figure.Skeleton).Distinct().Count());
        // Each is the body's, with what is worn on it.
        Assert.All(figures, figure => Assert.True(figure.Skeleton.Model == figure.Actor.Model.Data && figure.Skeleton.Worn.SequenceEqual(figure.Actor.Garments.Select(garment => garment.Model.Data))));
    }

    [Fact]
    public void TheWindowMadeSmallerTakesTheFiguresWithThePlates()
    {
        using var b = Fought(2, 3);
        b.H.Document.SetViewport(820, 600);
        b.H.Frame();
        b.H.Wait(.2);
        // On its way there, as the plates' transition is.
        Assert.True(Vector2.Distance(Place(b, "enemy-1"), At(b, "enemy-1")) > 1);
        b.H.Wait(.3);
        foreach (var id in b.Stage.Actors.Keys)
            Near(Place(b, id), At(b, id));
    }

    [Fact]
    public void ABlowFromNearIsStruckAtItsFoeAndTheFighterComesBack()
    {
        using var b = Fought(0, 3);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(2);
        Hp(b, "enemy-1", 5000);
        var home = At(b, "player");
        Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", Blade, false, true), new HpLost("enemy-1", 5, 0, null, Something, "player"));
        b.H.Wait(17 / 60.0);
        Assert.Equal("advance", Playing(b, "player"));
        // The dash is over at its second step; the blow lands 17 frames later.
        b.H.Wait(2 / 60.0);
        var (from, to) = (b.Stage.Actors["player"].Place!.Value, b.Stage.Actors["enemy-1"].Place!.Value);
        var struck = from.Ground + new Vector2(to.Ground.X - from.Ground.X - 1.35f * 60 * from.Scale, (to.Ground.Y - from.Ground.Y) * .85f);
        Near(struck, At(b, "player"));
        Assert.Equal("swing", Playing(b, "player", "action"));
        b.H.Wait(14 / 60.0);
        Assert.Equal("idle", Playing(b, "enemy-1"));
        b.H.Wait(4 / 60.0);
        Assert.Equal("critical-hurt", Playing(b, "enemy-1"));
        // At its foe, though that one stands further back.
        Assert.InRange(Past(b, "player", "enemy-1"), 0, .5);
        // The stage stands for a moment at a critical blow (GM5-106), .12 s; then the fighter goes home.
        b.H.Wait(.1);
        Near(struck, At(b, "player"));
        b.H.Wait(.22);
        Assert.True(At(b, "player").X < struck.X - 1);
        b.H.Wait(.4);
        Near(home, At(b, "player"));
        Rest(b);
        b.H.Wait(1);
        Assert.Equal(1, Looks(b, "player").X, 4);
        // Each hand strikes with its own.
        Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", Blade, false, false), new StrikeLanded("player", "enemy-1", Blade, true, false));
        b.H.Wait(30 / 60.0);
        Assert.Equal("swing", Playing(b, "player", "action"));
        b.H.Wait(25 / 60.0);
        Assert.Equal("swing-off-hand", Playing(b, "player", "action"));
        Rest(b);
        b.H.Wait(1);
        // An ordinary one hurts less; a miss is dodged: a step back and up, there after .15 s, back after .38.
        Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", Blade, false, false), new HpLost("enemy-1", 5, 0, null, Something, "player"));
        b.H.Wait(37 / 60.0);
        Assert.Equal("hurt", Playing(b, "enemy-1"));
        Rest(b);
        b.H.Wait(1);
        Report(b, new AttackBegan("player", "enemy-1", 3), new StrikeMissed("player", "enemy-1", Blade, false));
        var most = 0f;
        for (var i = 0; i < 35 + 26; i++)
        {
            b.H.Frame();
            most = Math.Max(most, At(b, "enemy-1").X - to.Ground.X);
        }
        Assert.InRange(most, 16, 18.01f);
        Near(to.Ground, At(b, "enemy-1"));
    }

    [Theory]
    [InlineData("punch", .75f)]
    [InlineData("stab", 1f)]
    [InlineData("swing", 1.35f)]
    [InlineData("swing-two-handed", 1.35f)]
    [InlineData("thrust-two-handed", 2.1f)]
    public void AFighterStrikesFromWhereItsWeaponReaches(string attack, float metres) => Assert.Equal(metres, BattleStage.ReachOf(attack));

    // One blow of an attack from near with that clip.
    static BattleBeat Blow(string attack, params BattleEvent[] then)
    {
        var beat = new BattleBeat(BeatKind.Attack, "player", "enemy-2") { Moves = new(attack switch { "punch" => WeaponHold.Unarmed, "stab" or "swing" => WeaponHold.OneHanded, _ => WeaponHold.TwoHanded }, attack) };
        beat.Parts[0].Struck(new StrikeLanded("player", "enemy-2", Blade, false, false));
        beat.Parts[0].Events.AddRange(then);
        return beat;
    }

    // Where the player's body is as its blow lands.
    static Vector2 Lands(StagedBattle b)
    {
        var landed = false;
        void Hears(BattleBeat beat, Cue cue, bool skipped) => landed |= beat.Kind == BeatKind.Attack && cue.Kind == CueKind.Shows;
        b.Stage.Show.Cued += Hears;
        for (var i = 0; i < 200 && !landed; i++)
            b.H.Frame();
        b.Stage.Show.Cued -= Hears;
        Assert.True(landed);
        return BodyAt(b, "player");
    }

    /// <summary>
    /// Whoever leapt back and strikes from near in the same turn comes as near to its foe as anybody, whatever it strikes with, and goes
    /// back to where its leap took it; what is seen of its body is seen there all the way.
    /// </summary>
    [Theory]
    [InlineData("punch")]
    [InlineData("stab")]
    [InlineData("swing")]
    [InlineData("swing-two-handed")]
    [InlineData("thrust-two-handed")]
    public void WhoeverLeaptBackStrikesFromWhereAnybodyDoes(string attack)
    {
        using var data = NewerClips.Data();
        using var b = Fought(0, 2, data: data);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        var (home, foe) = (Place(b, "player"), Place(b, "enemy-2"));
        b.Stage.Show.Add([Blow(attack)]);
        var strikes = Lands(b);
        Assert.Equal(BattleStage.ReachOf(attack) * BattleView.Metre * b.Stage.Actors["player"].Place!.Value.Scale, foe.X - strikes.X, .1f);
        Rest(b);
        b.H.Wait(1);
        Near(home, BodyAt(b, "player"));

        Takes(b, "player", Stance.Evade);
        var back = home + Leap(b, "player");
        Assert.True(back.X < home.X - 40);
        Near(back, BodyAt(b, "player"));
        b.Stage.Show.Add([Blow(attack, new HpLost("player", 52, 0, null, Something, "enemy-2"))]);
        Near(strikes, Lands(b), .1f);
        FloatsOver(b, "player", "52", strikes);
        // (Where a number is seen that is skipped now: where it goes.)
        Near(back, b.Figures.FeetOf("player", settled: true)!.Value);
        // Home without a step too far or a jump, and its body is where everything else takes it to be.
        var before = strikes;
        for (var i = 0; i < 90; i++)
        {
            b.H.Frame();
            var at = BodyAt(b, "player");
            Assert.InRange(at.X, back.X - .1f, before.X + .1f);
            Assert.InRange(before.X - at.X, -.1f, 70);
            Near(at, b.Figures.FeetOf("player", settled: false)!.Value);
            Near(at, BattleView.SeenAt(b.Figures.Of("player")!.Body, Size(b).Width, Size(b).Height));
            before = at;
        }
        Near(back, BodyAt(b, "player"));
        Assert.Equal(("evade-hold", BattleFigure.Leap), (Playing(b, "player"), b.Figures.Of("player")!.Moves.Back));
        // Skipped on the way, it is there at once, and leaves from there if it strikes again in the same breath.
        b.Stage.Show.Add([Blow(attack)]);
        Lands(b);
        b.Stage.Show.Skip();
        b.Stage.Show.Add([Blow(attack)]);
        b.H.Frame();
        Near(back, BodyAt(b, "player"), 3);
        b.Stage.Show.Skip();
        b.H.Frame();
        Near(back, BodyAt(b, "player"));
        Near(back, b.Figures.FeetOf("player", settled: true)!.Value);
        // Its turn begins: it comes forward to its place.
        Stands(b, "player", Stance.None);
        Report(b, new TurnBegan("player", 5));
        Rest(b);
        b.H.Wait(1);
        Near(home, BodyAt(b, "player"));
    }

    /// <summary>Who strikes as soon as its turn begins is still on the way forward from its leap: it comes as near all the same.</summary>
    [Fact]
    public void WhoeverStrikesOnTheWayForwardFromALeapReachesItsFoeToo()
    {
        using var b = Fought(0, 2);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        var home = Place(b, "player");
        b.Stage.Show.Add([Blow("punch")]);
        var strikes = Lands(b);
        Rest(b);
        b.H.Wait(1);
        Takes(b, "player", Stance.Evade);
        Stands(b, "player", Stance.None);
        Report(b, new TurnBegan("player", 5));
        b.Stage.Show.Add([Blow("punch")]);
        for (var i = 0; i < 60 && b.Stage.Show.Beat is not { Kind: BeatKind.Attack }; i++)
            b.H.Frame();
        Assert.InRange(b.Figures.Of("player")!.Moves.Back, .2, .8);
        // (It comes forward by 3 cm a frame, and a frame later than its way knows.)
        Near(strikes, Lands(b), 3);
        Rest(b);
        b.H.Wait(1);
        Near(home, BodyAt(b, "player"));
        Assert.Equal("idle", Playing(b, "player"));
    }

    /// <summary>Whoever leapt back and shoots from there turns on the spot it stands on.</summary>
    [Fact]
    public void WhoeverLeaptBackTurnsWhereItStands()
    {
        using var b = Fought(0, 3);
        b.S.Until("player");
        Rest(b);
        Takes(b, "player", Stance.Evade);
        var back = Place(b, "player") + Leap(b, "player");
        b.Stage.Show.Add([new BattleBeat(BeatKind.Attack, "player", "enemy-1") { Moves = new(WeaponHold.Bow, "bow") }]);
        var turned = 1f;
        for (var i = 0; i < 90; i++, turned = Math.Min(turned, Looks(b, "player").X))
        {
            b.H.Frame();
            Near(back, BodyAt(b, "player"));
        }
        Assert.InRange(turned, .7f, .98f);
    }

    /// <summary>A body that leapt back is reckoned where it is, also one that is drawn smaller than a man, whose leap is as much shorter.</summary>
    [Fact]
    public void WhereABodyLeaptToIsKnownWhateverItsSize()
    {
        using var b = Fought(3, 4);
        b.S.Until("player");
        Rest(b);
        foreach (var id in b.Stage.Actors.Keys)
        {
            Takes(b, id, Stance.Evade);
            var at = BodyAt(b, id);
            Near(Place(b, id) + Leap(b, id), at);
            Near(at, b.Figures.FeetOf(id, settled: false)!.Value);
            Near(at, b.Figures.FeetOf(id, settled: true)!.Value);
            Near(at, BattleView.SeenAt(b.Figures.Of(id)!.Body, Size(b).Width, Size(b).Height));
        }
        // A goblin, half as large as a man, leaps half as far.
        Assert.InRange(Leap(b, "enemy-4").X / Leap(b, "enemy-1").X, .4f, .7f);
    }

    [Fact]
    public void ABowIsShotFromItsPlace()
    {
        using var b = Fought(0, 3);
        var shot = new BattleBeat(BeatKind.Attack, "player", "enemy-1") { Moves = new(WeaponHold.Bow, "bow") };
        var (between, goes, seen) = b.Stage.WayOf(shot);
        Assert.Equal((Place(b, "enemy-1") - Place(b, "player"), Vector2.Zero, between), (between, goes, seen));
        Assert.Equal(default, b.Stage.WayOf(shot with { Target = "player" }));
        Assert.Equal(default, b.Stage.WayOf(shot with { Target = "enemy-9" }));
        // It turns to its foe, who stands further back, not in a flash (720° a second), shoots, and stands as before once the shot was seen.
        b.S.Until("player");
        Rest(b);
        b.H.Wait(2);
        var (home, rests) = (At(b, "player"), Past(b, "player", "enemy-1"));
        Assert.InRange(rests, 13, 40);
        Assert.Equal(1, Looks(b, "player").X, 4);
        b.Stage.Show.Add([shot]);
        b.H.Frame();
        Assert.Equal(rests - 12, Past(b, "player", "enemy-1"), .1);
        b.H.Wait(.4);
        Assert.InRange(Past(b, "player", "enemy-1"), 0, .1);
        Near(home, At(b, "player"));
        Assert.Equal("bow", Playing(b, "player", "action"));
        Rest(b);
        b.H.Wait(.5);
        Assert.Equal(rests, Past(b, "player", "enemy-1"), .1);
        Near(home, At(b, "player"));
    }

    [Fact]
    public void WhoeverFellLiesThereAndFadesAwayWithWhoeverIsDueThen()
    {
        // GM5-55.
        using var b = Fought(1, 4);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(2);
        var everything = b.Figures.Scene!.View.Items.Count;
        foreach (var id in new[] { "enemy-1", "enemy-2", "ally-1" })
            Hp(b, id, 0);
        Report(b, new HpLost("enemy-1", 500, 0, null, Something, "player"), new Fell("enemy-1", "player"), new Fell("enemy-2", "player"), new Fell("ally-1", "enemy-1"));
        b.H.Frame();
        b.H.Frame();
        Assert.Equal("death", Playing(b, "enemy-1", "action"));
        b.H.Wait(.4);
        Hp(b, "enemy-3", 0);
        Report(b, new Fell("enemy-3", "player"));
        b.H.Wait(34 / 60.0 + .9 - .4 - .08);
        Rest(b);
        var (figures, rest) = (b.S.Q("#battle-figures"), b.S.Q("#battle-figures-rest"));
        Assert.True(rest.HasAttribute("hidden"));
        b.H.Wait(.1);
        // Both who fell together fade together: under the stage with them lies the stage without them.
        Assert.False(rest.HasAttribute("hidden"));
        b.H.Wait(.3);
        Assert.InRange(double.Parse(figures.GetStyle("opacity")!, CultureInfo.InvariantCulture), .25, .45);
        var without = Under(b);
        Assert.DoesNotContain(without, item => item.Group == b.Figures.Of("enemy-1")!.Actor || item.Group == b.Figures.Of("enemy-2")!.Actor);
        Assert.Contains(without, item => item.Group == b.Figures.Of("enemy-3")!.Actor);
        Assert.Contains(without, item => item.Group == b.Figures.Of("ally-1")!.Actor);
        Assert.Equal(b.Figures.Scene.View.Items.Count - b.Figures.Scene.View.Items.Count(item => item.Group == b.Figures.Of("enemy-1")!.Actor || item.Group == b.Figures.Of("enemy-2")!.Actor), without.Count);
        b.H.Wait(.35);
        // Gone; the third, due meanwhile, fades after them.
        Assert.Null(b.Figures.Of("enemy-1"));
        Assert.NotNull(b.Figures.Of("enemy-3"));
        Assert.True(double.Parse(figures.GetStyle("opacity")!, CultureInfo.InvariantCulture) > .7);
        Assert.False(rest.HasAttribute("hidden"));
        b.H.Wait(.7);
        Assert.Null(b.Figures.Of("enemy-3"));
        Assert.Equal((true, "1"), (rest.HasAttribute("hidden"), figures.GetStyle("opacity")));
        Assert.Empty(Under(b));
        Assert.True(b.Figures.Scene.View.Items.Count < everything);
        // A hero stays where they fell, until they are raised.
        b.H.Wait(3);
        Assert.True(b.Figures.Of("ally-1")!.Moves.Fallen);
        Assert.Equal("death", Playing(b, "ally-1", "action"));
        Hp(b, "ally-1", 100);
        Report(b, new RoseAgain("ally-1", 100, Something));
        b.H.Frame();
        b.H.Frame();
        Assert.False(b.Figures.Of("ally-1")!.Moves.Fallen);
        Assert.Contains(b.Figures.Scene.View.Items, item => item.Group == b.Figures.Of("ally-1")!.Actor);
        Near(Place(b, "ally-1"), At(b, "ally-1"));
    }

    static IReadOnlyList<DrawItem> Under(StagedBattle b) => b.Figures.Rest?.Items ?? [];

    [Fact]
    public void AnotherWhoFallsWhileTheyFadeIsNotInTheirWay()
    {
        using var b = Fought(0, 2);
        b.S.Until("player");
        Rest(b);
        Hp(b, "enemy-1", 0);
        Report(b, new Fell("enemy-1", "player"));
        b.H.Wait(34 / 60.0 + .9 + .3);
        Assert.False(b.S.Q("#battle-figures-rest").HasAttribute("hidden"));
        // The page closed in the middle: nobody is left half gone.
        b.S.Press("#combat-sheet-button");
        Assert.Null(b.Figures.Of("enemy-1"));
        b.H.Ui.Commands.Run(BattleScreen.OpenCommand);
        b.H.Frame();
        Assert.Equal((true, "1"), (b.S.Q("#battle-figures-rest").HasAttribute("hidden"), b.S.Q("#battle-figures").GetStyle("opacity")));
        // Raised in the middle of it: they stand there whole.
        Hp(b, "enemy-2", 0);
        Report(b, new Fell("enemy-2", "player"));
        b.H.Wait(34 / 60.0 + .9 + .3);
        Hp(b, "enemy-2", 10);
        Report(b, new RoseAgain("enemy-2", 10, Something));
        b.H.Frame();
        b.H.Frame();
        Assert.Equal((true, "1"), (b.S.Q("#battle-figures-rest").HasAttribute("hidden"), b.S.Q("#battle-figures").GetStyle("opacity")));
        b.H.Wait(1);
        Assert.False(b.Figures.Of("enemy-2")!.Moves.Fallen);
    }

    // Falls, and lies there.
    static void Fall(StagedBattle b, string id)
    {
        Hp(b, id, 0);
        Report(b, new Fell(id, "player"));
        Rest(b);
        b.H.Wait(1);
        Assert.Equal("death", Playing(b, id, "action"));
    }

    static void Raise(StagedBattle b, string id)
    {
        Hp(b, id, 100);
        Report(b, new RoseAgain(id, 100, Something), new TurnBegan("player", 5));
    }

    /// <summary>GM5-92: with its clip switched on, whoever is raised gets up from where they lie, and what comes next waits until they stand.</summary>
    [Fact]
    public void WhoeverIsRaisedGetsUp()
    {
        using var data = NewerClips.Data();
        using var b = Fought(1, 2, data: data);
        b.S.Until("player");
        Rest(b);
        b.Figures.Newer.Add(BattleFigure.GetsUp);
        Fall(b, "ally-1");
        var moves = b.Figures.Of("ally-1")!.Moves;
        Raise(b, "ally-1");
        b.H.Frame();
        var beat = b.Stage.Show.Beat;
        Assert.NotNull(beat);
        b.H.Frame();
        Assert.Same(moves, b.Figures.Of("ally-1")!.Moves);
        Assert.Equal((false, "rise"), (moves.Fallen, Playing(b, "ally-1", "action")));
        Near(Place(b, "ally-1"), At(b, "ally-1"));
        b.H.Wait(60 / 60.0);
        Assert.Same(beat, b.Stage.Show.Beat);
        Assert.True(moves.Busy);
        b.H.Wait(6 / 60.0);
        Assert.NotSame(beat, b.Stage.Show.Beat);
        Assert.False(moves.Busy);
        Rest(b);
        b.H.Wait(.5);
        Assert.Equal(("none", "idle"), (Playing(b, "ally-1", "action"), Playing(b, "ally-1")));
        // Skipped, they stand at once; and also whoever was still getting up.
        Fall(b, "ally-1");
        Raise(b, "ally-1");
        b.Stage.Show.Skip();
        b.H.Frame();
        Assert.Equal((false, "none"), (b.Figures.Of("ally-1")!.Moves.Fallen, Playing(b, "ally-1", "action")));
        // Told while they still fall, they lie there first.
        Hp(b, "ally-1", 0);
        Report(b, new Fell("ally-1", "player"));
        b.H.Wait(.7);
        Raise(b, "ally-1");
        b.H.Wait(2 / 60.0);
        Assert.Equal((false, "death"), (b.Figures.Of("ally-1")!.Moves.Fallen, Playing(b, "ally-1", "action")));
        b.H.Wait(.4);
        Assert.Equal("rise", Playing(b, "ally-1", "action"));
        Rest(b);
        Assert.False(b.Figures.Of("ally-1")!.Moves.Busy);
        // A foe that was fading away is whole again as it gets up.
        Hp(b, "enemy-2", 0);
        Report(b, new Fell("enemy-2", "player"));
        b.H.Wait(34 / 60.0 + .9 + .3);
        Assert.False(b.S.Q("#battle-figures-rest").HasAttribute("hidden"));
        Raise(b, "enemy-2");
        b.H.Wait(.2);
        Assert.Equal((true, "1", "rise"), (b.S.Q("#battle-figures-rest").HasAttribute("hidden"), b.S.Q("#battle-figures").GetStyle("opacity"), Playing(b, "enemy-2", "action")));
        Rest(b);
        b.H.Wait(1.5);
        Assert.False(b.Figures.Of("enemy-2")!.Moves.Fallen);
    }

    /// <summary>
    /// Raised in the same breath they fell in (a poison as the turn starts at which a Phoenix Plume raises them), they are seen to fall all
    /// the same, and what comes next waits for all of it; also when the machine is so slow that a frame is longer than the fall's beat.
    /// </summary>
    [Theory]
    [InlineData(1 / 60.0)]
    [InlineData(.4)]
    public void WhoeverFallsAndIsRaisedAtOnceFallsFirstAndGetsUp(double frame)
    {
        using var data = NewerClips.Data();
        using var b = Fought(1, 1, data: data);
        b.S.Until("player");
        Rest(b);
        void Falls()
        {
            Hp(b, "ally-1", 30);
            Report(b, new HpLost("ally-1", 50, 0, null, Something, null), new Fell("ally-1", null), new PlumeKindled("ally-1", "ally-1", Something), new RoseAgain("ally-1", 30, Something), new TurnBegan("player", 5));
        }
        // Without its clip they stand all the while.
        Falls();
        while (!b.Stage.Idle)
        {
            b.H.Frame();
            Assert.Equal((false, "none"), (b.Figures.Of("ally-1")!.Moves.Fallen, Playing(b, "ally-1", "action")));
        }
        b.H.Wait(1);
        b.Figures.Newer.Add(BattleFigure.GetsUp);
        Falls();
        var (moves, time) = (b.Figures.Of("ally-1")!.Moves, 0.0);
        Dictionary<string, double> began = [];
        while (b.Stage.Show.Beat is not { Kind: BeatKind.Turn } && time < 10)
        {
            ((IUiFrameClient)b.Stage).AdvanceFrame(frame);
            ((IUiFrameClient)b.Stage).DispatchFrameEvents(b.H.Document.EventLoop);
            time += frame;
            began.TryAdd(Playing(b, "ally-1", "action"), time);
            if (b.Stage.Idle)
                break;
        }
        Assert.Same(moves, b.Figures.Of("ally-1")!.Moves);
        Assert.Equal(["death", "rise"], began.Keys.Except(["none"]));
        Assert.Equal((false, false), (moves.Fallen, moves.Busy));
        // The fall, 1 s, and until they stand, 64 frames.
        Assert.InRange(began["rise"] - began["death"], 1 - frame, 1 + frame);
        Assert.InRange(time - began["death"], 1 + 64 / 60.0 - frame, 1 + 64 / 60.0 + 2 * frame + .16);
    }

    /// <summary>GM5-144: with its clip switched on, a spear in both hands thrusts.</summary>
    [Fact]
    public void ASpearInBothHandsThrusts()
    {
        using var data = NewerClips.Data();
        using var b = Fought(1, 1, data: data);
        b.S.Until("player");
        Rest(b);
        var ally = b.S.Battle.Find("ally-1")!;
        ally.Sheet = ally.Sheet with { Gear = new() { Items = [Spear], Equipment = new() { PrimaryHand = Spear } } };
        void Strikes(string clip)
        {
            Report(b, new AttackBegan("ally-1", "enemy-1", 2), new StrikeLanded("ally-1", "enemy-1", Blade, false, false));
            b.H.Wait(.5);
            Assert.Equal(clip, Playing(b, "ally-1", "action"));
            Rest(b);
            b.H.Wait(1);
        }
        Strikes("swing-two-handed");
        b.Figures.Newer.Add(WeaponMoves.BothHandsThrust);
        Strikes("thrust-two-handed");
    }

    /// <summary>The newer clips are played once they are switched on and in the library: until then whoever is raised stands at once.</summary>
    [Fact]
    public void ANewerClipIsPlayedOnceItIsSwitchedOnAndThere()
    {
        using var data = NewerClips.Data();
        using var b = Fought(1, 1, data: data);
        // What is only a sample stays off until the user has chosen it.
        Assert.Empty(b.Figures.Newer);
        Assert.Contains(BattleFigure.GetsUp, NewerClips.Library.Animations.Select(a => a.Name));
        b.S.Until("player");
        Rest(b);
        void StandsAtOnce()
        {
            Fall(b, "ally-1");
            Assert.Equal(0, b.Figures.RisesIn("ally-1"));
            Raise(b, "ally-1");
            b.H.Frame();
            b.H.Frame();
            Assert.Equal((false, "none"), (b.Figures.Of("ally-1")!.Moves.Fallen, Playing(b, "ally-1", "action")));
            Rest(b);
        }
        StandsAtOnce();
        b.Figures.Newer.UnionWith(["nobody has it", WeaponMoves.BothHandsThrust]);
        StandsAtOnce();
        Assert.False(b.Figures.Plays("nobody has it"));
        Assert.True(b.Figures.Plays(WeaponMoves.BothHandsThrust));
        b.Figures.Newer.Add(BattleFigure.GetsUp);
        Fall(b, "ally-1");
        Assert.Equal(64 / 60.0, b.Figures.RisesIn("ally-1"), 6);
        Assert.Equal(0, b.Figures.RisesIn("player"));
    }

    [Fact]
    public void EveryActionHasItsPose()
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(2);
        void Poses(string state, string layer, params BattleEvent[] events)
        {
            Report(b, events);
            b.H.Wait(.12);
            Assert.Equal(state, Playing(b, "player", layer));
            Rest(b);
            b.H.Wait(1.5);
        }
        Poses("meditate", "action", new Meditated("player", 4));
        Poses("item", "action", new ItemUsed("player", "enemy-1", new(CauseKind.Item, Viper, "Viper Flask"), 3));
        Poses("drink", "action", new ItemUsed("player", null, new(CauseKind.Item, Health, "Potion"), 3));
        Poses("stumble", "base", new EscapeTried("player", 50, false, 4));
        // Hurt by its own blow (a foe's thorns), it goes on with it.
        Report(b, new AttackBegan("player", "enemy-1", 2), new StrikeLanded("player", "enemy-1", Blade, false, false), new HpLost("enemy-1", 5, 0, null, Something, "player"), new HpLost("player", 5, 0, null, Something, "enemy-1"));
        b.H.Wait(39 / 60.0);
        Assert.Equal(("swing", "idle", "hurt"), (Playing(b, "player", "action"), Playing(b, "player"), Playing(b, "enemy-1")));
        Rest(b);
        b.H.Wait(1.5);
        Report(b, new StanceTaken("player", Stance.Guard, 3));
        b.H.Frame();
        b.H.Frame();
        Assert.Equal(Stance.Guard, b.Figures.Of("player")!.Moves.Stance);
        Rest(b);
        // The battle knows of no stance: once all was shown the figure has none either.
        Assert.Equal(Stance.None, b.Figures.Of("player")!.Moves.Stance);
        // Dazed until the battle says otherwise.
        Report(b, new EffectBegan("enemy-1", new("stun", "Stunned", new BattleEffect.Stun()) { Ends = 99 }), new TurnBegan("ally-1", 5));
        b.H.Frame();
        b.H.Frame();
        Assert.True(b.Figures.Of("enemy-1")!.Moves.Stunned && !b.Stage.Idle);
        Rest(b);
        Assert.False(b.Figures.Of("enemy-1")!.Moves.Stunned);
        Report(b, new BattleEnded(BattleOutcome.Victory, 0, 0));
        b.H.Wait(.1);
        Assert.Equal(("victory", "victory", "none"), (Playing(b, "player", "action"), Playing(b, "ally-1", "action"), Playing(b, "enemy-1", "action")));
    }

    // A sign began over the head of whoever stands with their feet there: less where the head is over them, and a number's own step aside.
    static void FloatsOver(StagedBattle b, string id, string text, Vector2 feet)
    {
        var sign = b.S.Q("#battle-fx").ElementChildren.Last(each => each.TextContent == text);
        float Px(string name) => float.Parse(sign.GetStyle(name)!.Replace("px", "", StringComparison.Ordinal), CultureInfo.InvariantCulture);
        var place = b.Stage.Actors[id].Place!.Value;
        var head = new Vector2((id == "enemy-1" ? 1 : -1) * (31.5f - 31.72f), 6 - 110.6f) * place.Scale;
        var off = new Vector2(Px("left"), Px("top")) + new Vector2(0, 6) - head - feet;
        Assert.True(MathF.Abs(off.X) <= 13.1f && MathF.Abs(off.Y) < .1f, $"{text} is {off} beside {id}'s head");
    }

    /// <summary>
    /// A number, a word and a reaction's name float over the body, wherever it is (GM5-173; the old stage had them over the place).
    /// Skipped, over where the body is then: nobody is on the way any more.
    /// </summary>
    [Fact]
    public void WhatFloatsIsOverTheBodyWhereverItIs()
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(3);
        void Over(string id, string text, Vector2 feet) => FloatsOver(b, id, text, feet);
        bool Shows(string text) => b.S.Q("#battle-fx").ElementChildren.Any(each => each.TextContent == text);
        void Wait(string text)
        {
            for (var i = 0; i < 400 && !Shows(text); i++)
                b.H.Frame();
            Assert.True(Shows(text), $"no {text}");
        }
        BattleEvent[] thorns = [new AttackBegan("player", "enemy-1", 2), new StrikeLanded("player", "enemy-1", Blade, false, false), new HpLost("enemy-1", 51, 0, null, Something, "player"), new HpLost("player", 52, 0, null, Something, "enemy-1")];
        var steam = new ElementsReacted("enemy-1", "player", new(CauseKind.Effect, "steam", "Steam"), ["burning"], 0);
        // Whoever struck and is hurt by it: beside its foe.
        Report(b, thorns);
        Wait("52");
        var player = At(b, "player");
        Assert.True(player.X - Place(b, "player").X > 200);
        Over("player", "52", player);
        Over("enemy-1", "51", Place(b, "enemy-1"));
        Rest(b);
        b.H.Wait(3);
        Near(Place(b, "player"), At(b, "player"));
        // Whoever leapt back: behind its place, also what its elements do there.
        Report(b, new StanceTaken("player", Stance.Evade, 3), new AttackBegan("enemy-1", "player", 2), new StrikeMissed("enemy-1", "player", Blade, false), steam);
        Wait("Miss");
        var back = new Vector2((float)(BattleFigure.Leap * BattleView.Metre / Math.Cos(BattleView.Elevation * Math.PI / 180)) * b.Stage.Actors["player"].Place!.Value.Scale / b.Figures.SizeOf("player"), 0);
        Assert.Equal(BattleFigure.Leap, b.Figures.Of("player")!.Moves.Back, 6);
        Over("player", "Miss", Place(b, "player") - back);
        Wait("Steam");
        Over("player", "Steam", Place(b, "player") - back);
        Rest(b);
        b.H.Wait(3);
        // Skipped on the way: it is at its place again.
        Report(b, [.. thorns, steam]);
        for (var i = 0; i < 400 && At(b, "player").X < player.X - 50; i++)
            b.H.Frame();
        Assert.False(Shows("52") || Shows("Steam"));
        b.Stage.Show.Skip();
        Over("player", "52", Place(b, "player"));
        Over("player", "Steam", Place(b, "player"));
        b.H.Frame();
        Near(Place(b, "player"), At(b, "player"));
        // In the very first frame of a battle, a long one: its figures haven't been anywhere yet.
        b.S.Session.LeaveBattle();
        b.H.Frame();
        b.S.Session.EnterBattle(new Battle(b.S.Rules, [b.S.You, Enemy(1, "Bandit")], () => .5));
        b.Stage.Report(b.S.Battle, [new HpLost("enemy-1", 53, 0, null, Something, null)]);
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        ((IUiFrameClient)b.Stage).AdvanceFrame(1);
        Assert.True(Shows("53"));
        Over("enemy-1", "53", Place(b, "enemy-1"));
    }

    // A blow at a foe, by whose answer whoever struck falls.
    static BattleEvent[] FallsAt(string id, string foe) => [new AttackBegan(id, foe, 2), new StrikeLanded(id, foe, Blade, false, false), new HpLost(id, 50, 0, null, Something, foe), new Fell(id, foe)];

    static Vector2 FallenAt(StagedBattle b, string id, string foe)
    {
        Hp(b, id, 0);
        Report(b, FallsAt(id, foe));
        for (var i = 0; i < 400 && !b.Figures.Of(id)!.Moves.Fallen; i++)
            b.H.Frame();
        return At(b, id);
    }

    /// <summary>
    /// Whoever falls beside its foe lies there (GM5-176), a little aside so that the next one can stand there, whatever becomes of its
    /// place or the page; raised, it stands up there and goes home before anything else happens.
    /// </summary>
    [Fact]
    public void WhoeverFallsBesideItsFoeLiesThereAndGoesHomeOnceRaised()
    {
        using var data = NewerClips.Data();
        using var b = Fought(2, 2, data: data);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        var (home, along) = (Place(b, "ally-1"), Looks(b, "ally-1"));
        var struck = FallenAt(b, "ally-1", "enemy-1");
        var looks = Looks(b, "ally-1");
        Assert.True(Vector3.Dot(along, looks) < .999f, $"at its foe it looks {looks}, at its place {along}");
        Assert.True(struck.X > home.X + 200);
        Rest(b);
        b.H.Wait(1);
        var lies = At(b, "ally-1");
        Assert.Equal(struck.X, lies.X, .5f);
        Assert.InRange(MathF.Abs(lies.Y - struck.Y) / (BattleView.Metre * b.Stage.Actors["ally-1"].Place!.Value.Scale), .15f, .25f);
        // As it stood: it doesn't turn to where it would go back to.
        Assert.True(Vector3.Dot(looks, Looks(b, "ally-1")) > .9999f, $"it looked {looks}, lies {Looks(b, "ally-1")}");
        // Its plate stays at its place, and can't be chosen.
        Assert.Equal(home, Place(b, "ally-1"));
        Assert.True(b.S.Actor("ally-1").HasClass("is-fallen") && b.S.Actor("ally-1").HasAttribute("disabled"));
        // Its place goes elsewhere, the page closes and opens again, the window becomes another.
        var figure = b.Figures.Of("ally-1")!;
        b.Figures.Stand("ally-1", b.Stage.Actors["ally-2"].Place!.Value, glides: true);
        for (var i = 0; i < 40; i++, b.H.Frame())
            Near(lies, At(b, "ally-1"));
        b.Figures.Stand("ally-1", b.Stage.Actors["ally-1"].Place!.Value, glides: false);
        b.Stage.Close();
        b.Stage.Open();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Near(lies, At(b, "ally-1"));
        var before = Size(b);
        b.H.Document.SetViewport(1200, 700);
        b.H.Wait(.5);
        Assert.NotEqual(before, Size(b));
        Near(lies / new Vector2(before.Width, before.Height) * new Vector2(Size(b).Width, Size(b).Height), At(b, "ally-1"));
        b.H.Document.SetViewport(1440, 950);
        b.H.Wait(.5);
        Near(lies, At(b, "ally-1"));
        // Raised: it stands there at once and is home when the next beat begins; with its clip it gets up there first.
        foreach (var gets in new[] { false, true })
        {
            if (gets)
            {
                b.Figures.Newer.Add(BattleFigure.GetsUp);
                FallenAt(b, "ally-1", "enemy-1");
                Rest(b);
                b.H.Wait(1);
                Near(lies, At(b, "ally-1"));
            }
            Assert.Equal((19 + (gets ? 64 : 0)) / 60.0, b.Figures.ReadyIn("ally-1"), 6);
            Raise(b, "ally-1");
            b.H.Frame();
            var beat = b.Stage.Show.Beat;
            Assert.NotNull(beat);
            b.H.Frame();
            Assert.False(figure.Moves.Fallen);
            // (Without the clip it is on its way at once.)
            Near(lies, At(b, "ally-1"), gets ? .05f : 5);
            FloatsOver(b, "ally-1", "Risen", lies);
            for (var i = 0; gets && i < 60; i++, b.H.Frame())
                Near(lies, At(b, "ally-1"));
            var steps = 0;
            for (var i = 0; i < 100 && b.Stage.Show.Beat == beat; i++, b.H.Frame())
                steps += Playing(b, "ally-1") == "return" ? 1 : 0;
            Assert.InRange(steps, 15, 20);
            Near(home, At(b, "ally-1"), 3);
            Assert.False(figure.Lies);
            Rest(b);
            b.H.Wait(1);
            Near(home, At(b, "ally-1"));
            Assert.Equal(0, b.Figures.ReadyIn("ally-1"));
            Assert.Equal(("idle", "none"), (Playing(b, "ally-1"), Playing(b, "ally-1", "action")));
            Assert.True(Vector3.Dot(along, Looks(b, "ally-1")) > .9999f, $"home it looks {Looks(b, "ally-1")}, before {along}");
        }
        // Skipped while it gets up, it is home and has nowhere to go.
        FallenAt(b, "ally-1", "enemy-1");
        Rest(b);
        Raise(b, "ally-1");
        b.H.Wait(.3);
        b.Stage.Show.Skip();
        b.H.Frame();
        for (var i = 0; i < 90; i++, b.H.Frame())
        {
            Near(home, At(b, "ally-1"));
            Assert.NotEqual("return", Playing(b, "ally-1"));
        }
    }

    [Fact]
    public void WhoeverFallsOnItsWayLiesWhereItIsAndNearItsPlaceThere()
    {
        using var b = Fought(1, 2);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        var home = Place(b, "ally-1");
        void Strikes()
        {
            Report(b, new AttackBegan("ally-1", "enemy-1", 2), new StrikeLanded("ally-1", "enemy-1", Blade, false, false));
            Rest(b);
        }
        void Falls()
        {
            Hp(b, "ally-1", 0);
            Report(b, new Fell("ally-1", null));
            b.H.Wait(2);
        }
        Strikes();
        var way = At(b, "ally-1").X - home.X;
        Assert.True(way > 200);
        Falls();
        Assert.InRange(At(b, "ally-1").X - home.X, way * .7f, way);
        // Skipped while it goes home, it is there.
        Raise(b, "ally-1");
        b.H.Wait(.1);
        b.Stage.Show.Skip();
        b.H.Frame();
        Near(home, At(b, "ally-1"));
        // The last step it takes yet.
        Strikes();
        for (var i = 0; i < 100 && Vector2.Distance(At(b, "ally-1"), home) > 30; i++)
            b.H.Frame();
        Assert.True(Vector2.Distance(At(b, "ally-1"), home) > 5);
        Falls();
        Near(home, At(b, "ally-1"));
        // Skipped in the middle of a fall, it lies where it was to lie; the battle left and entered again, at its place: nobody knows where it fell.
        Raise(b, "ally-1");
        Rest(b);
        b.H.Wait(1);
        FallenAt(b, "ally-1", "enemy-1");
        var spot = b.Figures.Of("ally-1")!.Spot(Size(b).Width, Size(b).Height);
        Assert.True(Vector2.Distance(spot, At(b, "ally-1")) > 10);
        b.Stage.Show.Skip();
        b.H.Frame();
        Near(spot, At(b, "ally-1"));
        var battle = b.S.Battle;
        b.S.Session.LeaveBattle();
        b.H.Frame();
        b.S.Session.EnterBattle(battle);
        b.H.Wait(1);
        Assert.True(b.Figures.Of("ally-1")!.Moves.Fallen);
        Near(home, At(b, "ally-1"));
    }

    /// <summary>Whoever leapt back before it struck and falls beside its foe or on its way home lies where it was to lie, and goes home from there.</summary>
    [Fact]
    public void WhoeverLeaptBackAndFallsBesideItsFoeLiesThereAsAnybody()
    {
        using var data = NewerClips.Data();
        using var b = Fought(1, 2, data: data);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        b.Figures.Newer.Add(BattleFigure.GetsUp);
        var (home, figure) = (Place(b, "ally-1"), b.Figures.Of("ally-1")!);
        Vector2 Spot() => figure.Spot(Size(b).Width, Size(b).Height);
        // Where anybody lies.
        FallenAt(b, "ally-1", "enemy-1");
        var struck = BodyAt(b, "ally-1");
        Rest(b);
        b.H.Wait(1);
        var lies = BodyAt(b, "ally-1");
        Near(Spot(), lies);
        Raise(b, "ally-1");
        Rest(b);
        b.H.Wait(1);

        Takes(b, "ally-1", Stance.Evade);
        var back = home + Leap(b, "ally-1");
        FallenAt(b, "ally-1", "enemy-1");
        Near(struck, BodyAt(b, "ally-1"), .1f);
        Rest(b);
        b.H.Wait(1);
        Near(lies, BodyAt(b, "ally-1"), .1f);
        // The page closed and opened again.
        b.Stage.Close();
        b.Stage.Open();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Near(lies, BodyAt(b, "ally-1"), .1f);
        // It gets up there and goes back to where it stood.
        Raise(b, "ally-1");
        b.H.Wait(1);
        Assert.Equal("rise", Playing(b, "ally-1", "action"));
        Near(lies, BodyAt(b, "ally-1"), .1f);
        Rest(b);
        b.H.Wait(1);
        Assert.Equal(Stance.Evade, figure.Moves.Stance);
        Near(back, BodyAt(b, "ally-1"));

        // On its way home already: where it is then, and no further.
        Report(b, new AttackBegan("ally-1", "enemy-1", 2), new StrikeLanded("ally-1", "enemy-1", Blade, false, false));
        Rest(b);
        var fell = BodyAt(b, "ally-1");
        Assert.InRange(fell.X, home.X + 100, struck.X - 5);
        Hp(b, "ally-1", 0);
        Report(b, new Fell("ally-1", null));
        for (var i = 0; i < 120; i++)
        {
            b.H.Frame();
            Assert.InRange(BodyAt(b, "ally-1").X, fell.X - 40, fell.X + 5);
        }
        Near(Spot(), BodyAt(b, "ally-1"));
    }

    /// <summary>An enemy, who doesn't stay (GM5-55), fades away where it fell; a summon too, though the others' places move together meanwhile.</summary>
    [Fact]
    public void WhoeverDoesNotStayFadesAwayWhereItFell()
    {
        using var b = Fought(1, 2);
        b.S.Until("player");
        Rest(b);
        b.S.Session.LeaveBattle();
        b.S.Fight([b.S.Companion("ally-1", "Mira", "elf"), new Fighter("summon-1", "Grey Wolf", BattleSide.Party, Enemy(9, "").Sheet) { SummonedBy = "player" }, Enemy(1, "Bandit"), Enemy(2, "Goblin")]);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        foreach (var (id, foe) in new[] { ("enemy-1", "player"), ("summon-1", "enemy-2") })
        {
            var home = Place(b, id);
            FallenAt(b, id, foe);
            b.H.Wait(.6);
            var lies = At(b, id);
            Assert.True(MathF.Abs(lies.X - home.X) > 150, $"{id} lies at {lies}, its place is {home}");
            var seen = 0;
            for (var i = 0; i < 300 && b.Figures.Of(id) is { } figure; i++, b.H.Frame())
            {
                seen += figure.Moves.Fallen ? 1 : 0;
                Near(lies, At(b, id));
            }
            Assert.True(seen > 20);
            Assert.Null(b.Figures.Of(id));
            Rest(b);
            b.H.Wait(1);
        }
        // Whoever lives is glad in the end; the fallen companion lies on where it fell.
        FallenAt(b, "ally-1", "enemy-2");
        Rest(b);
        b.H.Wait(1);
        var fallen = At(b, "ally-1");
        Report(b, new BattleEnded(BattleOutcome.Victory, 0, 0));
        b.H.Wait(.4);
        Assert.Equal(("victory", "death"), (Playing(b, "player", "action"), Playing(b, "ally-1", "action")));
        Assert.True(b.Figures.Of("ally-1")!.Moves.Fallen);
        b.H.Wait(2);
        Near(fallen, At(b, "ally-1"));
    }

    /// <summary>Several who fall beside the same foe lie beside each other, and the next one there stands in nobody.</summary>
    [Fact]
    public void ThreeWhoFallBesideTheSameFoeLieBesideEachOther()
    {
        using var b = Fought(4, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        string[] fallen = ["ally-1", "ally-2", "ally-3"];
        foreach (var id in fallen)
        {
            FallenAt(b, id, "enemy-1");
            Rest(b);
        }
        b.H.Wait(1.5);
        Report(b, new AttackBegan("player", "enemy-1", 2), new StrikeLanded("player", "enemy-1", Blade, false, false), new HpLost("enemy-1", 5, 0, null, Something, "player"));
        for (var i = 0; i < 400 && !b.S.Q("#battle-fx").ElementChildren.Any(each => each.TextContent == "5"); i++)
            b.H.Frame();
        // Depth on the ground, the metres of whoever is the larger of two.
        float Apart(string one, string other) => MathF.Abs(At(b, one).Y - At(b, other).Y) / MathF.Sin(BattleView.Elevation * MathF.PI / 180) / BattleView.Metre
            / MathF.Max(b.Stage.Actors[one].Place!.Value.Scale, b.Stage.Actors[other].Place!.Value.Scale);
        foreach (var (i, one) in fallen.Index())
        {
            Assert.True(Apart(one, "player") > .4f, $"{one} lies {Apart(one, "player")} m beside whoever strikes");
            foreach (var other in fallen.Skip(i + 1))
                Assert.True(Apart(one, other) > .6f || MathF.Abs(At(b, one).X - At(b, other).X) > 150, $"{one} lies {Apart(one, other)} m beside {other}");
        }
    }

    /// <summary>
    /// Where it lies follows from who has a place or lies there and who may come to that foe next: whoever still stands of its own side,
    /// not the fallen, nor the foe's side. (Either counted too, the second here would lie 52 px from there.)
    /// </summary>
    [Fact]
    public void WhoeverFallsBesideAFoeLeavesRoomForThoseWhoMayComeNext()
    {
        using var b = Fought(2, 4);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        var places = b.Stage.Actors.Values.Select(actor => actor.Place!.Value.Ground).ToList();
        BattlePlaces.Body Struck(string id)
        {
            var place = b.Stage.Actors[id].Place!.Value;
            return new(BattleStage.StandsAt(place.Ground, place.Scale, Place(b, "enemy-1"), 1.35f), 1, BattleView.Metre * place.Scale);
        }
        List<BattlePlaces.Body> lying = [];
        foreach (var (id, next) in new[] { ("ally-1", new[] { "player", "ally-2" }), ("ally-2", ["player"]) })
        {
            var falls = Struck(id);
            var spot = BattlePlaces.SpotOf(falls, lying, [.. places, .. next.Select(who => Struck(who).At)], Size(b).Height);
            FallenAt(b, id, "enemy-1");
            Rest(b);
            b.H.Wait(1);
            Near(spot, At(b, id), 1);
            lying.Add(falls with { At = spot });
        }
    }

    [Fact]
    public void WhoeverFleesRunsOffTheStage()
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        var (player, ally, enemy) = (At(b, "player"), At(b, "ally-1"), At(b, "enemy-1"));
        Report(b, new EscapeTried("player", 50, true, 4), new BattleEnded(BattleOutcome.Escaped, 0, 0));
        b.H.Wait(.5);
        Assert.True(b.Figures.Of("player")!.Moves.Fleeing && b.Figures.Of("ally-1")!.Moves.Fleeing && !b.Figures.Of("enemy-1")!.Moves.Fleeing);
        Assert.InRange(At(b, "player").X, player.X - Size(b).Width * .6f + 1, player.X - 20);
        b.H.Wait(.5);
        Near(player - new Vector2(Size(b).Width * .6f, 0), At(b, "player"));
        Near(ally - new Vector2(Size(b).Width * .6f, 0), At(b, "ally-1"));
        Near(enemy, At(b, "enemy-1"));
        // Nobody has the turn there.
        Assert.True(Ring(b, "turn").Hidden);
    }

    /// <summary>They run whatever they were in: a guard, an evade (from where their leap took them), a drink that isn't over.</summary>
    [Theory]
    [InlineData(Stance.Guard, Stance.Evade)]
    [InlineData(Stance.Evade, Stance.Guard)]
    [InlineData(Stance.None, Stance.Evade)]
    public void WhoeverFleesRunsWhateverTheyStoodIn(Stance player, Stance ally)
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        Stands(b, "player", player);
        Takes(b, "ally-1", ally);
        Report(b, player == Stance.None ? new ItemUsed("player", null, new(CauseKind.Item, Health, "Potion"), 3) : new StanceTaken("player", player, 2));
        Rest(b);
        if (player == Stance.None)
            Assert.Equal("drink", Playing(b, "player", "action"));
        var (from, other) = (BodyAt(b, "player"), BodyAt(b, "ally-1"));
        Report(b, new EscapeTried("player", 50, true, 4), new BattleEnded(BattleOutcome.Escaped, 0, 0));
        b.H.Wait(.1);
        Assert.Equal(("flee", "none", "flee"), (Playing(b, "player"), Playing(b, "player", "action"), Playing(b, "ally-1")));
        b.H.Wait(.4);
        Assert.Equal(("flee", "flee"), (Playing(b, "player"), Playing(b, "ally-1")));
        Assert.InRange(BodyAt(b, "player").X, from.X - Size(b).Width * .6f + 1, from.X - 20);
        b.H.Wait(.5);
        Near(from - new Vector2(Size(b).Width * .6f, 0), BodyAt(b, "player"));
        Near(other - new Vector2(Size(b).Width * .6f, 0), BodyAt(b, "ally-1"));
    }

    /// <summary>An evade taken right after one's own blow, or a foe's, is leapt too, once that is over; and stands behind its place at once where the page was closed meanwhile.</summary>
    [Fact]
    public void AnEvadeRightAfterABlowIsLeapt()
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        BattleEvent[] blow = [new AttackBegan("player", "enemy-1", 3), new StrikeLanded("player", "enemy-1", Blade, false, false), new HpLost("enemy-1", 5, 0, null, Something, "player")];
        void Evades(string id, string amid)
        {
            Hp(b, "enemy-1", 5000);
            Report(b, blow);
            Rest(b);
            Assert.Equal(amid, Playing(b, id));
            Stands(b, id, Stance.Evade);
            Report(b, new StanceTaken(id, Stance.Evade, 2));
            b.H.Wait(1.5);
            Only(b, id, "evade-hold");
            Near(Place(b, id) + Leap(b, id), BodyAt(b, id));
            Stands(b, id, Stance.None);
            Report(b, new TurnBegan(id, 5));
            b.H.Wait(1.5);
            Near(Place(b, id), BodyAt(b, id));
        }
        Evades("player", "return");
        Evades("enemy-1", "hurt");
        Hp(b, "enemy-1", 5000);
        Report(b, blow);
        b.H.Wait(.1);
        Assert.Equal("advance", Playing(b, "player"));
        b.Stage.Close();
        Stands(b, "player", Stance.Evade);
        Report(b, new StanceTaken("player", Stance.Evade, 2));
        b.Stage.Open();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Only(b, "player", "evade-hold");
        Near(Place(b, "player") + Leap(b, "player"), BodyAt(b, "player"));
    }

    static BattleEvent[] Hits(string who, string whom, bool critical = false) =>
        [new AttackBegan(who, whom, 3), new StrikeLanded(who, whom, Blade, false, critical), new HpLost(whom, 5, 0, null, Something, who)];

    static BattleEvent[] OwnBlow => Hits("player", "enemy-1");

    static readonly TurnBegan OwnTurn = new("player", 5);

    const string All = "evade guard flee";

    // What came before an evade, a guard or a flight of the player's, reported in the same breath; what it stood in before that; and which of the three it holds up.
    static readonly Dictionary<string, (Stance Stood, Func<BattleEvent[]> Events, string HoldsUp)> Before = new()
    {
        ["blow"] = (Stance.None, () => OwnBlow, All),
        ["blow, answered"] = (Stance.None, () => [.. OwnBlow, .. Hits("enemy-1", "player")], All),
        ["critical"] = (Stance.None, () => [.. Hits("enemy-1", "player", critical: true), OwnTurn], All),
        ["poison"] = (Stance.None, () => [new HpLost("player", 5, 0, null, Something, null), OwnTurn], All),
        ["stumble"] = (Stance.None, () => [new EscapeTried("player", 50, false, 3)], All),
        ["evade"] = (Stance.Evade, () => [OwnTurn], All),
        ["evade, poison"] = (Stance.Evade, () => [new HpLost("player", 5, 0, null, Something, null), OwnTurn], All),
        ["evade, critical"] = (Stance.Evade, () => [.. Hits("enemy-1", "player", critical: true), OwnTurn], All),
        ["evade, blow in the same turn"] = (Stance.Evade, () => OwnBlow, "guard flee"),
        ["guard, blow in the same turn"] = (Stance.Guard, () => OwnBlow, "evade flee"),
        ["evade in the same turn"] = (Stance.Evade, () => [], "guard"),
        ["nothing"] = (Stance.None, () => [], ""),
        ["guard"] = (Stance.Guard, () => [OwnTurn], ""),
        ["guard in the same turn"] = (Stance.Guard, () => [], ""),
        ["hurt"] = (Stance.None, () => [.. Hits("enemy-1", "player"), OwnTurn], ""),
        ["miss"] = (Stance.None, () => [new AttackBegan("enemy-1", "player", 3), new StrikeMissed("enemy-1", "player", Blade, false), OwnTurn], ""),
        ["drink"] = (Stance.None, () => [new ItemUsed("player", null, new(CauseKind.Item, Health, "Potion"), 3)], ""),
        ["throw"] = (Stance.None, () => [new ItemUsed("player", "enemy-1", new(CauseKind.Item, Viper, "Flask"), 3)], ""),
        ["trap"] = (Stance.None, () => [new ItemUsed("player", null, new(CauseKind.Item, Trap, "Trap"), 3)], ""),
        ["meditate"] = (Stance.None, () => [new Meditated("player", 3)], ""),
    };

    // What is told, the states of the body that begin with it (an evade is leapt, whatever it is told amid; a guard is held at once after a clip) and the one it comes to.
    static (BattleEvent Event, Stance Stance, string[] States, string Holds) Told(string order) => order switch
    {
        "flee" => (new EscapeTried("player", 50, true, 0), Stance.None, ["flee"], "flee"),
        "evade" => (new StanceTaken("player", Stance.Evade, 2), Stance.Evade, ["evade"], "evade-hold"),
        _ => (new StanceTaken("player", Stance.Guard, 2), Stance.Guard, ["guard", "guard-hold"], "guard-hold"),
    };

    static AnimationStrip StripOf(StagedBattle b, string id) => b.Figures.Of(id)!.Moves.Animator.Machine!.FadesOf("base").Entries[^1].Strip!;

    // How far the evade it plays has taken it by now, were it leapt from its place, metres.
    static double Leapt(StagedBattle b, string id)
    {
        var evade = StripOf(b, id);
        double At(string marker) => evade.Start + evade.Clip.Clip.Events.Single(e => e.Name == marker).Time;
        return BattleFigure.Leap * Math.Clamp((b.Figures.Of(id)!.Moves.Animator.Time - At("leap")) / (At("land") - At("leap")), 0, 1);
    }

    static readonly (double Frame, bool Slow)[] Paces = [(1 / 60.0, true), (1 / 37.0, false), (.1, false), (.4, false), (.6, false)];

    // Each pair at 60 frames a second; each order at every pace, after another thing each time and after one's own blow.
    public static TheoryData<string, string, double, bool> HoldUps()
    {
        var data = new TheoryData<string, string, double, bool>();
        foreach (var order in new[] { "evade", "guard", "flee" })
        {
            var held = Before.Where(one => one.Value.HoldsUp.Contains(order)).Select(one => one.Key).ToList();
            foreach (var before in held)
                data.Add(before, order, 1 / 60.0, false);
            foreach (var (i, (frame, slow)) in Paces.Index())
                foreach (var before in new[] { "blow", held[1 + (i + order.Length) % (held.Count - 1)] })
                    data.Add(before, order, frame, slow);
        }
        return data;
    }

    /// <summary>
    /// Whoever evades, guards or flees while something still holds them up is done with that first (GM5-195, GM5-197): their own way back, a stagger, a stumble, the step
    /// forward from their last evade, also after a blow on that way. All that is heard and seen of it begins in the frame the leap, the guard or the run begins in, and those
    /// at the very end of what came before, however long the frames are; and a leap is one, from the place to behind it.
    /// </summary>
    [Theory]
    [MemberData(nameof(HoldUps))]
    public void WhateverHoldsSomebodyUpIsOverFirst(string before, string order, double frame, bool slow)
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        foreach (var fighter in b.S.Battle.Fighters)
            Hp(b, fighter.Id, 5000);
        var (stood, events, _) = Before[before];
        if (stood != Stance.None)
            Takes(b, "player", stood);
        var (told, stance, states, holds) = Told(order);
        Stands(b, "player", stance);
        b.Stage.Pace.Slow = slow;
        var flees = order == "flee";
        var begun = false;
        b.Stage.Show.Cued += (beat, cue, skipped) => begun |= beat.Opening == told && cue.Kind == CueKind.Begins && !skipped;
        Report(b, [.. events(), told]);
        var over = double.NaN;
        for (var i = 0; i < 400; i++)
        {
            ((IUiFrameClient)b.Stage).AdvanceFrame(frame);
            ((IUiFrameClient)b.Stage).DispatchFrameEvents(b.H.Document.EventLoop);
            if (begun)
                break;
            Assert.True(b.Stage.Show.Busy);
            Assert.Equal("idle", Playing(b, "ally-1"));
            Assert.DoesNotContain(flees ? "flees" : "evade", b.Figures.Effects.On("player"));
            Assert.DoesNotContain(Playing(b, "player"), states);
            over = StripOf(b, "player").Start + StripOf(b, "player").Clip.Clip.Duration;
        }
        Assert.Contains(Playing(b, "player"), states);
        Assert.Equal(flees ? "flee" : "idle", Playing(b, "ally-1"));
        Assert.Equal(over, StripOf(b, "player").Start, 5);
        if (order == "evade")
            Assert.Equal(Leapt(b, "player"), b.Figures.Of("player")!.Moves.Back, 5);
        // Its dust and its outline, of the ally's flight too. (An evade's are as good as over within the longest frame.)
        if (flees || order == "evade" && frame < .6)
        {
            Assert.Contains(flees ? "flees" : "evade", b.Figures.Effects.On("player"));
            Assert.Equal(flees, b.Figures.Effects.On("ally-1").Contains("flees"));
        }
        if (flees)
            return;
        Rest(b);
        b.H.Wait(1.5);
        Only(b, "player", holds);
        Near(Place(b, "player") + (order == "evade" ? Leap(b, "player") : Vector2.Zero), BodyAt(b, "player"));
    }

    /// <summary>
    /// It is heard then too, a guard as long after it began as ever; and what holds nobody up isn't waited for: a drink, a throw, a blow that only hurts, a guard before, nor
    /// what holds up somebody else.
    /// </summary>
    [Fact]
    public void OnlyWhatHoldsThemUpIsWaitedFor()
    {
        using var b = Fought(0, 2);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        foreach (var fighter in b.S.Battle.Fighters)
            Hp(b, fighter.Id, 5000);
        // (Whoever takes the stance they have already is the next test's.)
        static bool HasIt(string before, string order) => Before[before] is var (stood, events, _) && stood != Stance.None && stood == Told(order).Stance && !events().Contains(OwnTurn);
        // The frames for which the beat waits, and those from its beginning to its sound; the body does what it is told in the first of them.
        (int Waits, int Sounds) After(string before, string order, string id = "player")
        {
            var (stood, events, _) = Before[before];
            if (stood != Stance.None)
                Takes(b, id, stood);
            var (told, stance, states, _) = Told(order);
            if (told is StanceTaken taken)
                told = taken with { Fighter = id };
            Stands(b, id, stance);
            var (waits, frame) = (0, 0);
            int? begun = null, heard = null;
            var asks = b.Stage.Show.Waits!;
            b.Stage.Show.Waits = beat =>
            {
                var wait = asks(beat);
                waits += wait > 0 ? 1 : 0;
                return wait;
            };
            void Cued(BattleBeat beat, Cue cue, bool skipped)
            {
                if (beat.Opening == told && cue.Kind == CueKind.Begins)
                    begun = frame;
            }
            b.Stage.Show.Cued += Cued;
            b.H.Sounds.Clear();
            Report(b, [.. events(), told]);
            for (; !b.Stage.Idle; frame++)
            {
                b.H.Frame();
                if (begun == frame)
                    Assert.Contains(Playing(b, id), states);
                if (heard is null && b.H.Sounds.Contains(order switch { "evade" => SoundNames.EvadeTaken, "guard" => SoundNames.GuardTaken, _ => SoundNames.PartyFlees }))
                    heard = frame;
            }
            b.Stage.Show.Cued -= Cued;
            b.Stage.Show.Waits = asks;
            b.H.Wait(1.5);
            b.Figures.Of(id)!.Moves.Fleeing = false;
            Stands(b, id, Stance.None);
            Report(b, new TurnBegan(id, 5));
            Rest(b);
            b.H.Wait(1.5);
            return (waits, heard!.Value - begun!.Value);
        }
        foreach (var (order, sounds) in new[] { ("evade", 1), ("guard", 10), ("flee", 1) })
        {
            string[] struck = ["blow", "evade, blow in the same turn", "guard, blow in the same turn"];
            foreach (var before in Before.Where(one => !one.Value.HoldsUp.Contains(order)).Select(one => one.Key).Except(struck).Where(one => !HasIt(one, order)))
                Assert.Equal((before, order, (0, sounds)), (before, order, After(before, order)));
            // The way back lasts 28 frames, of which the beat of the blow lasts 6 more; and as long the step forward from an evade.
            foreach (var before in struck.Where(one => !HasIt(one, order)))
            {
                var (waits, sounded) = After(before, order);
                Assert.InRange(waits - (Before[before].Stood == Stance.Evade && order == "guard" ? 28 : 0), 22, 23);
                // (It begins at a frame's end then, not at its start.)
                Assert.InRange(sounded, sounds, sounds + 1);
            }
        }
        Assert.Equal(0, After("blow", "evade", "enemy-2").Waits);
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

    /// <summary>A flight waits for whoever of the party is held up longest, on the way home or by a stagger, and for no enemy.</summary>
    [Fact]
    public void APartyRunsOnceTheLastOfItIsReady()
    {
        using var b = Fought(2, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        foreach (var fighter in b.S.Battle.Fighters)
            Hp(b, fighter.Id, 5000);
        // The frames for which the flight waits; all of them run in the same one then.
        int After(params BattleEvent[] before)
        {
            var (over, frame) = (0, 0);
            var told = new EscapeTried("player", 50, true, 0);
            var asks = b.Stage.Show.Waits!;
            b.Stage.Show.Waits = beat =>
            {
                var wait = asks(beat);
                over += wait > 0 ? 1 : 0;
                return wait;
            };
            Report(b, [.. before, told]);
            string[] party = ["player", "ally-1", "ally-2"];
            for (; frame < 400 && party.All(id => Playing(b, id) != "flee"); frame++)
                b.H.Frame();
            Assert.Equal(["flee", "flee", "flee"], party.Select(id => Playing(b, id)));
            Assert.NotEqual("flee", Playing(b, "enemy-1"));
            Assert.Same(told, b.Stage.Show.Beat!.Opening);
            b.Stage.Show.Waits = asks;
            Rest(b);
            foreach (var figure in b.Figures.All)
                figure.Moves.Fleeing = false;
            b.H.Wait(1);
            return over;
        }
        Assert.Equal(0, After(new AttackBegan("enemy-1", "ally-2", 3), new StrikeMissed("enemy-1", "ally-2", Blade, false)));
        Assert.InRange(After(Hits("ally-1", "enemy-1")), 22, 23);
        Assert.InRange(After(Hits("enemy-1", "ally-2", critical: true)), 27, 28);
        // Both: the ally's stagger ends after the player's way home.
        Assert.InRange(After([.. OwnBlow, .. Hits("enemy-1", "ally-2", critical: true)]), 27, 28);
    }

    /// <summary>
    /// Whoever guards in the turn they evaded in comes forward to their place first: the guard is heard and seen as it is raised there, not on the way (GM5-197).
    /// </summary>
    [Fact]
    public void WhoeverGuardsAfterTheirEvadeComesForwardFirst()
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        Takes(b, "player", Stance.Evade);
        Stands(b, "player", Stance.Guard);
        List<string> cues = [];
        b.Stage.Show.Cued += (beat, cue, _) => cues.Add($"{beat.Kind} {cue.Kind} {Playing(b, "player")}");
        b.H.Sounds.Clear();
        Report(b, new StanceTaken("player", Stance.Guard, 2));
        b.H.Frame();
        var frames = 0;
        for (; cues.Count == 0; frames++)
        {
            Assert.Equal(("evade-return", true), (Playing(b, "player"), b.Stage.Show.Busy));
            b.H.Frame();
        }
        // As long as that clip lasts.
        Assert.InRange(frames, 27, 28);
        Assert.Equal("guard-hold", Playing(b, "player"));
        Near(Place(b, "player"), BodyAt(b, "player"));
        Assert.DoesNotContain(SoundNames.GuardTaken, b.H.Sounds);
        b.H.Wait(11 / 60.0);
        Assert.Contains(SoundNames.GuardTaken, b.H.Sounds);
        Assert.Contains("guard", b.Figures.Effects.On("player"));
    }

    /// <summary>
    /// Whoever loses a turn to a stun and has the next one in the same breath is dazed no longer as it begins: what they do then, they do at once.
    /// </summary>
    [Theory]
    [InlineData("evade")]
    [InlineData("guard")]
    public void ADazeThatIsOverHoldsNobodyUp(string order)
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        var stun = new TimedEffect("artifact-stun:enemy-1", "Stunned", new BattleEffect.Stun()) { Ends = 99 };
        b.S.Battle.Find("player")!.Effects = [stun];
        Report(b, new TurnEnded("player"), new EffectBegan("player", stun), new TurnBegan("enemy-1", 5));
        b.H.Wait(.1);
        Assert.Equal(("stunned", true), (Playing(b, "player"), b.Stage.Show.Busy));
        var (told, stance, states, _) = Told(order);
        Stands(b, "player", stance);
        Report(b, new EffectEnded("player", stun), new TurnLost("player"), OwnTurn, told);
        while (b.Stage.Show.Beat?.Opening != told)
        {
            Assert.False(b.Stage.Idle);
            b.H.Frame();
        }
        Assert.Contains(Playing(b, "player"), states);
    }

    static TimedEffect Stuns(string by) => by == "net" ? new("trap:enemy-1:net-stun", "Weighted Net", new BattleEffect.Stun()) { Ends = 99 }
        : new("status:frozen", "Frozen", new BattleEffect.Status("frozen", BattleElementsRecordTests.Game.Statuses["frozen"], 1, 1, 0, [new BattleEffect.Stun()])) { Ends = 99 };

    static TimedEffect Burning => new("status:burning", "Burning", new BattleEffect.Status("burning", BattleElementsRecordTests.Game.Statuses["burning"], 1, 1, 0, [])) { Ends = 99 };

    // What is seen on somebody of what dazes them.
    static string[] Daze(StagedBattle b, string id) => [.. b.Figures.Effects.On(id).Where(name => name is "trap-weighted-net-holds" or "status-frozen")];

    /// <summary>
    /// Whoever is stunned in the middle of their own turn (a net springs as they strike) may act until it is over, and moves as ever until then: only as the next beat begins are
    /// they dazed and the net or the ice on them (GM5-200), and nobody as the turn after it ends. Not whoever is free of it by then, or has fallen; and whoever is stunned outside of
    /// their own turn is dazed at once. The turn may begin in the same breath.
    /// </summary>
    [Theory]
    [InlineData("net", "evade", "")]
    [InlineData("frozen", "guard", "")]
    [InlineData("net", "guard", "another's ends")]
    [InlineData("net", "evade", "one of two ends")]
    [InlineData("net", "guard", "ends")]
    [InlineData("frozen", "evade", "is cured")]
    [InlineData("net", "evade", "falls")]
    [InlineData("net", "evade", "only begins")]
    public void WhoeverIsStunnedInTheirOwnTurnIsDazedOnceItIsOver(string by, string order, string then)
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        foreach (var fighter in b.S.Battle.Fighters)
            Hp(b, fighter.Id, 5000);
        var (stun, look) = (Stuns(by), by == "net" ? "trap-weighted-net-holds" : "status-frozen");
        var (told, stance, states, holds) = Told(order);
        Stands(b, "player", stance);
        BattleEvent[] after = then switch
        {
            "another's ends" => [new EffectEnded("ally-1", stun)],
            "one of two ends" => [new EffectBegan("player", Stuns("frozen")), new EffectEnded("player", Stuns("frozen"))],
            "ends" => [new EffectEnded("player", stun)],
            "is cured" => [new EffectCured("player", stun, Something)],
            "falls" => [new HpLost("player", 5000, 0, null, Something, null), new Fell("player", null), new RoseAgain("player", 30, Something)],
            _ => [],
        };
        BattleEvent[] first = then == "only begins" ? [new TurnEnded("player"), new TurnBegan("enemy-1", 4), new TurnEnded("enemy-1"), OwnTurn] : [];
        BattleBeat? beat = null;
        b.Stage.Show.Cued += (now, _, _) => beat = now;
        (bool Stunned, string Look) Of(string id) => (b.Figures.Of(id)!.Moves.Stunned, string.Join(' ', Daze(b, id)));
        var (seen, ends) = (false, new TurnBegan("enemy-1", 5));
        Report(b, [.. first, .. OwnBlow, new EffectBegan("player", stun), new EffectBegan("ally-1", stun), told, .. after, new TurnEnded("player"), ends, new TurnEnded("enemy-1"), new TurnBegan("ally-1", 5)]);
        for (; beat?.Opening != ends; b.H.Frame())
        {
            Assert.Equal((false, ""), Of("player"));
            Assert.False(b.Stage.Idle);
            seen |= beat?.Opening == told && states.Contains(Playing(b, "player"));
        }
        Assert.True(seen);
        var dazed = then is "" or "another's ends" or "one of two ends" or "only begins";
        Assert.Equal((true, then == "another's ends" ? "" : look), Of("ally-1"));
        Assert.Equal(dazed ? (true, look) : (false, ""), Of("player"));
        Assert.Equal(dazed ? "stunned" : then == "falls" ? "idle" : holds, Playing(b, "player"));
        while (beat == null || beat.Opening == ends)
            b.H.Frame();
        Assert.Equal(((false, ""), true), (Of("enemy-1"), beat.TurnOver));
    }

    /// <summary>A stun put on somebody in their own turn that is over before the turn is dazes nobody as it ends, whatever else they bear, also where its end isn't seen (it is sped up).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhoeverIsStunnedAndFreeAgainInTheirOwnTurnIsNotDazed(bool played)
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        var (stun, burning, player) = (Stuns("net"), Burning, b.S.Battle.Find("player")!);
        player.Effects = [stun, burning];
        Report(b, new EffectBegan("player", stun), new EffectBegan("player", burning));
        Rest(b);
        player.Effects = [burning];
        var (cured, next) = (new EffectCured("player", stun, Something), new TurnBegan("enemy-1", 5));
        if (!played)
        {
            b.Stage.Pace.Fast = true;
            Report(b, cured);
            b.H.Frame();
            Assert.True(b.Stage.Idle);
            b.Stage.Pace.Fast = false;
        }
        Report(b, [.. played ? new BattleEvent[] { cured } : [], new TurnEnded("player"), next]);
        while (b.Stage.Show.Beat?.Opening != next)
        {
            Assert.False(b.Stage.Idle);
            b.H.Frame();
        }
        Assert.False(b.Figures.Of("player")!.Moves.Stunned);
        Assert.Equal(["status-burning"], b.Figures.Effects.On("player"));
    }

    /// <summary>A stage that opens in the middle of somebody's turn (a battle as a save holds it) knows whose it is: stunned in it they are dazed once it is over.</summary>
    [Fact]
    public void WhoeverIsStunnedInTheTurnTheStageOpensInIsDazedOnceItIsOver()
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        b.Stage.Clear();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Hp(b, "enemy-1", 5000);
        var (struck, next) = (0, new TurnBegan("enemy-1", 5));
        Report(b, [new EffectBegan("player", Stuns("net")), .. OwnBlow, new TurnEnded("player"), next]);
        b.H.Frame();
        for (; b.Stage.Show.Beat?.Opening != next; b.H.Frame(), struck++)
        {
            Assert.False(b.Stage.Idle || b.Figures.Of("player")!.Moves.Stunned);
            Assert.Empty(Daze(b, "player"));
        }
        Assert.True(struck > 30);
        Assert.True(b.Figures.Of("player")!.Moves.Stunned);
        Assert.Single(Daze(b, "player"));
    }

    /// <summary>A battle that was left in somebody's turn has no say in the next one, where they have none yet: stunned as it begins they are dazed at once.</summary>
    [Fact]
    public void WhoHadATurnInAnotherBattleHasNoneInThisOne()
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        b.Stage.Clear();
        Report(b, new EffectBegan("player", Stuns("net")), new TurnBegan("enemy-1", 5));
        b.H.Frame();
        Assert.True(b.Figures.Of("player")!.Moves.Stunned && !b.Stage.Idle);
        Assert.Single(Daze(b, "player"));
    }

    /// <summary>
    /// The rules' own, through the page: whoever strikes one with a net goes on with their turn undazed, also while everything rests and after the page was closed. Dazed they are once
    /// it is the next one's turn, until theirs is lost. So the enemy that strikes the player.
    /// </summary>
    [Theory]
    [InlineData("player", "enemy-1")]
    [InlineData("enemy-1", "player")]
    public void ANetHoldsWhoeverStruckOnceTheirTurnIsOver(string strikes, string bears)
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        foreach (var each in b.S.Battle.Fighters)
            Hp(b, each.Id, 5000);
        var (who, figure) = (b.S.Battle.Find(strikes)!, b.Figures.Of(strikes)!);
        b.S.Battle.Find(bears)!.Effects = [new("trap:net", "Weighted Net", new BattleEffect.Trap(TrapKind.WeightedNet, 1))];
        void Press(string action) => b.S.Press(b.S.Action(action));
        void Frames(int most, Func<bool> until, Action? each = null)
        {
            for (var i = 0; !until(); i++)
            {
                Assert.True(i < most);
                b.H.Frame();
                each?.Invoke();
            }
        }
        void Free()
        {
            Assert.False(figure.Moves.Stunned);
            Assert.Empty(Daze(b, strikes));
        }
        Press(strikes == "player" ? "attack" : "end");
        Frames(900, () => who.Stunned, Free);
        Assert.Equal(strikes, b.S.Battle.Current!.Id);
        var turnOver = false;
        b.Stage.Show.Cued += (beat, _, _) => turnOver |= beat.TurnOver;
        if (strikes == "player")
        {
            Frames(400, () => b.Stage.Idle, Free);
            b.H.Wait(1);
            Free();
            Press("evade");
            Frames(400, () => b.Stage.Idle, Free);
            b.H.Wait(1);
            Assert.Equal("evade-hold", Playing(b, strikes));
            Near(Place(b, strikes) + Leap(b, strikes), BodyAt(b, strikes));
            b.Stage.Close();
            b.Stage.Open();
            b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
            b.H.Frame();
            Free();
            Press("end");
        }
        Frames(2000, () => turnOver, () =>
        {
            if (!turnOver)
                Free();
        });
        Assert.Equal((true, "trap-weighted-net-holds"), (figure.Moves.Stunned, Assert.Single(Daze(b, strikes))));
        Rest(b);
        b.H.Wait(.2);
        Assert.Equal((true, "stunned", "trap-weighted-net-holds"), (who.Stunned, Playing(b, strikes), Assert.Single(Daze(b, strikes))));
        // The turn it costs is lost with the next one's end.
        if (strikes == "enemy-1")
        {
            Press("end");
            Frames(2000, () => b.S.Battle.Current?.Id == "player" && b.Stage.Idle);
            Assert.False(who.Stunned);
            Free();
        }
    }

    /// <summary>While it waits, all that is left can be shown at once (nothing moves any more, or it is sped up) or not at all (the page closes); and whoever has fallen by then lies there.</summary>
    [Theory]
    [InlineData("still", "blow", "evade")]
    [InlineData("reduced", "blow", "evade")]
    [InlineData("fast", "blow", "evade")]
    [InlineData("closed", "blow", "evade")]
    [InlineData("falls", "blow", "evade")]
    [InlineData("still", "blow", "guard")]
    [InlineData("reduced", "stumble", "guard")]
    [InlineData("fast", "critical", "guard")]
    [InlineData("closed", "evade", "guard")]
    [InlineData("falls", "critical", "guard")]
    [InlineData("still", "evade", "evade")]
    [InlineData("closed", "evade, poison", "evade")]
    [InlineData("fast", "evade, critical", "evade")]
    [InlineData("fast", "evade", "flee")]
    [InlineData("closed", "critical", "flee")]
    public void WhatWaitsIsShownAtOnceOrDropped(string how, string before, string order)
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        Hp(b, "enemy-1", 5000);
        var (stood, events, _) = Before[before];
        if (stood != Stance.None)
            Takes(b, "player", stood);
        var (told, stance, _, stands) = Told(order);
        Stands(b, "player", stance);
        Report(b, [.. events(), told]);
        if (how == "falls")
        {
            Report(b, new AttackBegan("enemy-1", "player", 3), new StrikeLanded("enemy-1", "player", Blade, false, false), new HpLost("player", 5000, 0, null, Something, "enemy-1"), new Fell("player", "enemy-1"));
            Hp(b, "player", 0);
        }
        // (Of the page's own the battle ends as they flee; here only the stage is told.)
        var holds = before switch { "blow" => "return", "evade" or "evade, poison" or "evade, critical" => "evade-return", "critical" => "critical-hurt", _ => before };
        while (Playing(b, "player") != holds || b.Stage.Show.Beat is not null)
            b.H.Frame();
        List<string> cues = [];
        b.Stage.Show.Cued += (beat, cue, skipped) => cues.Add($"{beat.Kind} {cue.Kind}{(skipped ? " at once" : "")}");
        b.H.Wait(.1);
        Assert.Empty(cues);
        Assert.False(b.Stage.Idle);
        switch (how)
        {
            case "still":
                b.Stage.Pace.Still = true;
                break;
            case "reduced":
                b.H.Document.Styles.SetEnvironment(b.H.Document.Styles.Environment with { ReducedMotion = true });
                break;
            case "closed":
                b.Stage.Close();
                b.Stage.Open();
                b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
                break;
            default:
                b.Stage.Pace.Fast = true;
                break;
        }
        b.H.Frame();
        Assert.True(b.Stage.Idle);
        var kind = order == "flee" ? BeatKind.Flight : BeatKind.Stance;
        Assert.Equal(how == "closed" ? [] : [$"{kind} Begins at once", $"{kind} Shows at once"], cues.Take(2));
        if (how == "falls")
        {
            Assert.True(b.Figures.Of("player")!.Moves.Fallen);
            return;
        }
        // (As the battle has them: it isn't over, so whoever fled stands there.)
        Only(b, "player", order == "flee" ? "idle" : stands);
        Near(Place(b, "player") + (order == "evade" ? Leap(b, "player") : Vector2.Zero), BodyAt(b, "player"));
    }

    /// <summary>On a stage without a size (a mod's sheet hides it) nobody moves, so nothing is waited for: the battle goes on.</summary>
    [Fact]
    public void AStageWithoutASizeWaitsForNobody()
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        Hp(b, "enemy-1", 5000);
        b.S.Q("#battle-stage").SetStyle("display", "none");
        b.Figures.Fit(0, 0);
        foreach (var order in All.Split(' '))
        {
            var (told, stance, _, _) = Told(order);
            Stands(b, "player", stance);
            Report(b, [.. OwnBlow, told]);
            b.H.Wait(.1);
            Assert.Equal(("idle", false), (Playing(b, "player"), b.Stage.Idle));
            Rest(b);
        }
    }

    /// <summary>
    /// Whoever is stunned as the party flees runs with the others (GM5-196), from the same frame and as far, and what dazed it is seen no
    /// longer: the net over it, the ice. Until then it stands there dazed. The rules' own flight, through the page.
    /// </summary>
    [Theory]
    [InlineData("net", "trap-weighted-net-holds", true)]
    [InlineData("frozen", "status-frozen", true)]
    [InlineData("frozen", "status-frozen", false)]
    public void WhoeverIsStunnedRunsWithTheOthers(string by, string look, bool played)
    {
        using var b = Fought(2, 1);
        b.S.Until("player");
        var (stuns, burning) = (Stuns(by), Burning);
        b.S.Battle.Find("ally-1")!.Effects = [stuns, burning];
        Report(b, new EffectBegan("ally-1", stuns), new EffectBegan("ally-1", burning));
        Rest(b);
        b.H.Wait(1);
        Assert.Equal(("stunned", "idle"), (Playing(b, "ally-1"), Playing(b, "ally-2")));
        Assert.Equal(["status-burning", look], b.Figures.Effects.On("ally-1").Order(StringComparer.Ordinal));
        int Icons() => b.S.Actor("ally-1").Descendants().Count(part => part.HasClass("battle-status"));
        Assert.Equal(2, Icons());
        var (dazed, other) = (At(b, "ally-1"), At(b, "ally-2"));
        b.Stage.Pace.Fast = !played;
        b.S.Press(b.S.Action("run"));
        // (The battle is over: its icons go at once with all that was on anybody.)
        Assert.Equal((BattleOutcome.Escaped, 0), (b.S.Battle.Outcome, Icons()));
        while (played && b.Stage.Show.Beat is not { Kind: BeatKind.Flight })
        {
            Assert.Equal(("stunned", "idle"), (Playing(b, "ally-1"), Playing(b, "ally-2")));
            b.H.Frame();
        }
        foreach (var wait in new[] { 0, .2, .7, 2 })
        {
            b.H.Wait(wait);
            Assert.Equal(("flee", "flee", "flee"), (Playing(b, "ally-1"), Playing(b, "ally-2"), Playing(b, "player")));
            Near(other - At(b, "ally-2"), dazed - At(b, "ally-1"), 1);
            Assert.DoesNotContain(look, b.Figures.Effects.On("ally-1"));
            // What else it bears it bears as it runs.
            if (played && wait < .5)
                Assert.Equal(["flees", "status-burning"], b.Figures.Effects.On("ally-1").Order(StringComparer.Ordinal));
        }
        Assert.True(At(b, "ally-1").X < 0);
    }

    [Fact]
    public void WhoeverFledUnseenIsGone()
    {
        using var b = Fought(1, 1);
        b.Stage.Pace.Fast = true;
        for (var i = 0; i < 60 && b.S.Battle.Outcome is null; i++)
        {
            foreach (var hero in new[] { "player", "ally-1" })
                b.S.Battle.Find(hero)!.Sheet = b.S.Battle.Find(hero)!.Sheet with { Hp = (int)b.S.Battle.Find(hero)!.MaxHp!.Value };
            b.S.Until("player");
            b.S.Press(b.S.Action("run"));
        }
        Assert.Equal(BattleOutcome.Escaped, b.S.Battle.Outcome);
        b.H.Frame();
        Assert.All(new[] { "player", "ally-1" }, id => Assert.True(At(b, id).X < 0));
        Near(Place(b, "enemy-1"), At(b, "enemy-1"));
    }

    [Fact]
    public void GearThatCantBeShownIsLeftOut()
    {
        using var data = new LiveViewData(shipped: true);
        var broken = Directory.CreateTempSubdirectory("statventure-stage-");
        try
        {
            Directory.CreateDirectory(Path.Combine(broken.FullName, "models/humanoid/gear"));
            File.WriteAllText(Path.Combine(broken.FullName, "models/humanoid/gear/sword"), "not a model");
            using var files = new VirtualFileSystem([.. data.Data.Mounts, Mount.Folder(broken.FullName)]);
            using var b = new StagedBattle(gpu.Device, data: data, files: files);
            var log = GameTesting.CaptureLog(() => b.Fight(0, 1));
            Assert.Contains(log, line => line.StartsWith("Warning [Battle] You: the gear can't be shown", StringComparison.Ordinal));
            Assert.Empty(b.Figures.Of("player")!.Actor.Items);
        }
        finally
        {
            broken.Delete(recursive: true);
        }
    }

    [Fact]
    public void AMannequinWhoseRaceCantBeMeasuredIsAsLargeAsAMan()
    {
        using var data = new LiveViewData(shipped: true);
        var broken = Directory.CreateTempSubdirectory("statventure-stage-");
        try
        {
            foreach (var body in LookData.Read(data.Data).Bodies.Values.Where(body => body.Model.Contains("/hobbit-", StringComparison.Ordinal)))
            {
                var file = Path.Combine(broken.FullName, body.Model);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllText(file, "not a model");
            }
            using var files = new VirtualFileSystem([.. data.Data.Mounts, Mount.Folder(broken.FullName)]);
            using var b = new StagedBattle(gpu.Device, data: data, files: files);
            var log = GameTesting.CaptureLog(() => b.Fight(0, 4));
            // The goblin, as large as a hobbit otherwise.
            Assert.Single(log, line => line.StartsWith("Warning [Battle] a figure's size can't be measured", StringComparison.Ordinal));
            Assert.Equal(1, b.Figures.SizeOf("enemy-4"));
            Assert.True(b.Figures.Of("enemy-4")!.IsMannequin);
        }
        finally
        {
            broken.Delete(recursive: true);
        }
    }

    static Statventure.Scene.SceneNode Ring(StagedBattle b, string name) => b.Figures.Scene!.Root.Children.Single(node => node.Name == name);

    [Fact]
    public void TheRingsLieUnderWhoeverHasTheTurnAndUnderTheTarget()
    {
        using var b = Fought(1, 2);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(.5);
        void Lies(string ring, string fighter)
        {
            Near(Place(b, fighter), At(b, Ring(b, ring)));
            Assert.False(Ring(b, ring).Hidden);
            var party = b.Stage.Actors[fighter].Ally;
            Assert.Equal([!party, party], Ring(b, ring).Children.Select(side => side.Hidden));
        }
        Lies("turn", "player");
        b.S.Press(b.S.Actor("enemy-2"));
        Lies("target", "enemy-2");
        b.Stage.Render(b.S.Battle, b.S.Battle.Find("ally-1"), b.S.Battle.Find("enemy-1"));
        b.H.Frame();
        Lies("target", "ally-1");
        Lies("turn", "enemy-1");
        // They swell and shrink: 1.6 s for the turn's, 1.1 for the target's.
        List<float> sizes = [];
        for (var i = 0; i < 97; i++)
        {
            b.Figures.Advance(1 / 60.0);
            sizes.Add(MathF.Cbrt(Ring(b, "turn").World.GetDeterminant()));
        }
        Assert.Equal(1.12f, sizes.Max() / sizes.Min(), .002f);
        Assert.Equal(sizes[0], sizes[96], .001f);
        b.Stage.Render(b.S.Battle, null, null);
        b.H.Frame();
        Assert.True(Ring(b, "turn").Hidden && Ring(b, "target").Hidden);
    }

    [Fact]
    public void ShownAtOnceEverybodyIsWhereTheBattleHasThem()
    {
        using var b = Fought(1, 2);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(2);
        var home = At(b, "player");
        b.S.Press(b.S.Action("attack"));
        b.H.Wait(.35);
        Assert.True(At(b, "player").X > home.X + 100);
        b.Stage.Pace.Fast = true;
        b.H.Frame();
        Near(home, At(b, "player"));
        Assert.Equal(("idle", "none"), (Playing(b, "player"), Playing(b, "player", "action")));
        // They breathe on.
        var time = b.Figures.Of("player")!.Moves.Animator.Time;
        b.H.Wait(.5);
        Assert.Equal(time + .5, b.Figures.Of("player")!.Moves.Animator.Time, .04);
        // Without animations nothing moves at all, and whoever fell lies there or is gone at once.
        b.Stage.Pace.Fast = false;
        b.Stage.Pace.Still = true;
        foreach (var id in new[] { "enemy-1", "ally-1" })
            Hp(b, id, 0);
        Report(b, new Fell("enemy-1", "player"), new Fell("ally-1", "enemy-1"));
        b.H.Frame();
        Assert.Null(b.Figures.Of("enemy-1"));
        Assert.True(b.Figures.Of("ally-1")!.Moves.Fallen);
        Assert.Equal(0, b.Figures.Of("ally-1")!.Moves.Falls);
        Only(b, "ally-1", "death", "action");
        time = b.Figures.Of("ally-1")!.Moves.Animator.Time;
        b.H.Wait(.5);
        Assert.Equal(time, b.Figures.Of("ally-1")!.Moves.Animator.Time);
        Assert.Equal("death", Playing(b, "ally-1", "action"));
        // Slow: the figures as slow as the beats.
        b.Stage.Pace.Still = false;
        b.Stage.Pace.Slow = true;
        time = b.Figures.Of("player")!.Moves.Animator.Time;
        b.H.Wait(.6);
        Assert.Equal(time + .4, b.Figures.Of("player")!.Moves.Animator.Time, .03);
    }

    [Fact]
    public void WhatHappenedBehindTheSheetIsOverWhenThePageOpens()
    {
        using var b = Fought(1, 2);
        b.Stage.Close();
        Hp(b, "ally-1", 0);
        Report(b, new Fell("ally-1", "enemy-1"));
        b.Stage.Open();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        // Lying already, not falling now: past the clip's end.
        Assert.True(b.Figures.Of("ally-1")!.Moves.Fallen);
        Assert.Equal(0, b.Figures.Of("ally-1")!.Moves.Falls);
        Only(b, "ally-1", "death", "action");
        // Raised behind it, too.
        b.Stage.Close();
        Hp(b, "ally-1", 50);
        b.Stage.Open();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        b.H.Frame();
        Assert.False(b.Figures.Of("ally-1")!.Moves.Fallen);
        // What happens from now on takes its time.
        var time = b.Figures.Of("player")!.Moves.Animator.Time;
        Hp(b, "player", 0);
        Report(b, new Fell("player", "enemy-1"));
        b.H.Wait(.2);
        Assert.True(b.Figures.Of("player")!.Moves.Fallen);
        Assert.Equal(time + .2, b.Figures.Of("player")!.Moves.Animator.Time, .04);
    }

    // It is seen in this and nothing else any more: what it was in before has faded out.
    static void Only(StagedBattle b, string id, string state, string layer = "base")
    {
        Assert.Equal(state, Playing(b, id, layer));
        Assert.Single(b.Figures.Of(id)!.Moves.Animator.Machine!.FadesOf(layer).Entries);
    }

    /// <summary>Stances, the way back from an evade and a daze are seen at once too where nothing moves, and when the page opens after them.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HowEverybodyStandsIsShownAtOnceToo(bool behindTheSheet)
    {
        using var b = Fought(1, 1);
        b.S.Until("player");
        Rest(b);
        b.H.Wait(1);
        var ally = b.S.Battle.Find("ally-1")!;
        b.Stage.Pace.Still = !behindTheSheet;
        void Shows(string state, float leapt, params BattleEvent[] events)
        {
            if (behindTheSheet)
                b.Stage.Close();
            Report(b, events);
            if (behindTheSheet)
            {
                b.Stage.Open();
                b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
            }
            b.H.Frame();
            Only(b, "ally-1", state);
            Near(Place(b, "ally-1") + leapt * Leap(b, "ally-1"), BodyAt(b, "ally-1"));
            Assert.False(b.Figures.Of("ally-1")!.Moves.Busy);
        }
        foreach (var (stance, state, leapt) in new[] { (Stance.Guard, "guard-hold", 0), (Stance.Evade, "evade-hold", 1), (Stance.Guard, "guard-hold", 0), (Stance.Evade, "evade-hold", 1), (Stance.None, "idle", 0) })
        {
            Stands(b, "ally-1", stance);
            Shows(state, leapt, stance == Stance.None ? new TurnBegan("ally-1", 5) : new StanceTaken("ally-1", stance, 2));
        }
        var stun = new TimedEffect("stun", "Stunned", new BattleEffect.Stun()) { Ends = 99 };
        ally.Effects = [stun];
        Shows("stunned", 0, new EffectBegan("ally-1", stun));
        ally.Effects = [];
        Shows("idle", 0, new EffectEnded("ally-1", stun));
    }

    [Fact]
    public void ASummonIsSeenWhenItIsCalledAndFadesWhenItGoesHome()
    {
        using var b = Fought(0, 1);
        b.S.Until("player");
        Rest(b);
        var wolf = new Fighter("summon-1", "Grey Wolf", BattleSide.Party, Enemy(9, "").Sheet) { SummonedBy = "player" };
        b.S.Session.LeaveBattle();
        b.S.Fight([wolf, Enemy(1, "Bandit")]);
        b.S.Until("player");
        Rest(b);
        b.Stage.Clear();
        Report(b, new Meditated("player", 1), new Summoned("summon-1", "player", Something));
        b.H.Wait(.6);
        Assert.True(b.Figures.Of("summon-1")!.Hidden);
        float Large() => MathF.Cbrt(b.Figures.Of("summon-1")!.Actor.Node!.World.GetDeterminant());
        b.H.Wait(.12);
        Assert.False(b.Figures.Of("summon-1")!.Hidden);
        var small = Large();
        b.H.Wait(.7);
        Assert.True(small < Large() * .95f);
        Rest(b);
        wolf.Sheet = wolf.Sheet with { Hp = 0 };
        Report(b, new WentHome("summon-1"));
        b.H.Wait(.3);
        Assert.False(b.S.Q("#battle-figures-rest").HasAttribute("hidden"));
        Assert.False(b.Figures.Of("summon-1")!.Moves.Fallen);
        b.H.Wait(.5);
        Assert.Null(b.Figures.Of("summon-1"));
    }

    [Fact]
    public void ThePortraitsShowTheirFightersFaces()
    {
        using var b = Fought(2, 3);
        b.S.Until("player");
        Rest(b);
        List<Statventure.UI.Dom.UiElement> Portraits() => [.. b.S.Q("#combat-view").Descendants().Where(e => e.HasClass("battle-turn-portrait") || e.HasClass("combatant-portrait"))];
        var faces = b.Figures.Faces;
        Assert.Equal((11 + 3, 14, 14), (Portraits().Count, faces.Shown.Count, faces.Stills.Shown));
        b.Paint(1440, 950);
        void AllShow()
        {
            foreach (var portrait in Portraits())
            {
                var surface = Assert.Single(portrait.ElementChildren);
                Assert.Equal("surface", surface.Tag);
                Assert.Same(b.Figures.Of(portrait.GetAttribute("data-face"))!.Built, faces.Shown[surface].Key);
                Assert.Same(faces.Shown[surface], b.Views.PictureOf(surface));
                Assert.NotNull(faces.Shown[surface].Texture);
            }
        }
        AllShow();
        // One picture for a fighter in the list, however often it is there, one for its card.
        HashSet<string> listed = [];
        void Listed() => listed.UnionWith(b.S.Q("#battle-turn-list").Descendants().Select(e => e.GetAttribute("data-face")).OfType<string>());
        Listed();
        Assert.Equal(listed.Count + 3, faces.Stills.DrawCount);
        // Written anew as the turns pass, they are the same pictures.
        b.S.Press(b.S.Action("end"));
        b.S.Until("player");
        Rest(b);
        b.Paint(1440, 950, frames: 1);
        AllShow();
        Listed();
        Assert.Equal(listed.Count + 3, faces.Stills.DrawCount);
        Assert.Equal(Portraits().Count, faces.Stills.Shown);
        // Whoever has no figure has its letters.
        b.Figures.Remove("enemy-1");
        b.S.Press(b.S.Action("end"));
        b.S.Until("player");
        var letters = Portraits().Where(portrait => portrait.GetAttribute("data-face") == "enemy-1").ToList();
        Assert.NotEmpty(letters);
        Assert.All(letters, portrait => Assert.True(portrait.ElementChildren.Single().HasClass("battle-initials")));
        b.S.Session.LeaveBattle();
        Assert.Equal((0, 0, 0L), (faces.Shown.Count, faces.Stills.Shown, faces.Stills.Bytes));
    }

    /// <summary>
    /// GM5-95 and GM5-124: both sides' faces look as they stand on the stage, the heroes' to the right, turned there and lit from there, the
    /// enemies' to the left: two like mannequins on both sides are each other's mirror images.
    /// </summary>
    [Fact]
    public void TheFacesOfBothSidesLookAtEachOther()
    {
        using var b = Fought(0, 1);
        b.S.Session.LeaveBattle();
        var wolf = new Fighter("summon-1", "Grey Wolf", BattleSide.Party, Enemy(1, "").Sheet) { SummonedBy = "player" };
        b.S.Fight([wolf, Enemy(1, "Bandit")]);
        b.S.Until("player");
        Rest(b);
        Assert.Equal(b.Figures.Of("enemy-1")!.Built.Plan.Body, b.Figures.Of("summon-1")!.Built.Plan.Body);
        b.Paint(1440, 950);
        const int size = 26;
        byte[] Face(string id)
        {
            var portrait = b.S.Q("#battle-turn-list").Descendants().First(e => e.GetAttribute("data-face") == id);
            return b.Figures.Faces.Stills.PictureOf(b.Figures.Faces.Shown[portrait.ElementChildren.Single()].Key, size, size, 1)!.ReadPixels();
        }
        var (ours, theirs) = (Face("summon-1"), Face("enemy-1"));
        double Apart(bool mirrored)
        {
            var sum = 0L;
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++)
                    for (var c = 0; c < 4; c++)
                        sum += Math.Abs(ours[(y * size + x) * 4 + c] - theirs[(y * size + (mirrored ? size - 1 - x : x)) * 4 + c]);
            return sum / (double)ours.Length;
        }
        Assert.True(Apart(mirrored: true) < 4 && Apart(mirrored: false) > 12, $"mirrored {Apart(true):0.0}, as they are {Apart(false):0.0} apart");
        // Where the figure looks there, its face does.
        foreach (var id in new[] { "player", "summon-1", "enemy-1" })
            Assert.Equal(MathF.Sign(Looks(b, id).X), MathF.Sign(Portraits.TurnOf(StageFaces.LightOf(b.S.Battle.Find(id)!))));
        // It is the heroes' that are turned: the enemies' look as the sheet's own portrait does.
        Assert.Equal(PortraitLight.SunMirrored, StageFaces.LightOf(wolf));
        Assert.Equal(PortraitLight.SunMirrored, StageFaces.LightOf(b.S.Battle.Find("player")!));
        Assert.Equal(Portraits.Light, StageFaces.LightOf(b.S.Battle.Find("enemy-1")!));
    }

    [Fact]
    public void ALeftBattleGivesEverythingBack()
    {
        using var data = new LiveViewData(shipped: true);
        using var b = new StagedBattle(gpu.Device, data: data);
        long Held()
        {
            gpu.Device.WaitIdle();
            gpu.Device.Collect();
            Brutal.VulkanApi.Vma.VmaAllocatorEx.CalculateStatistics(gpu.Device.Allocator, out var statistics);
            return (long)statistics.Total.Statistics.AllocationBytes;
        }
        var before = Held();
        for (var round = 0; round < 3; round++)
        {
            b.Fight(1, 3);
            b.H.Wait(.5);
            Assert.NotNull(b.Figures.Scene);
            Assert.True(Held() > before);
            b.S.Session.LeaveBattle();
            Assert.Null(b.Figures.Scene);
            Assert.False(b.S.Q("#battle-stage").HasClass("has-figures"));
            Assert.Equal(before, Held());
        }
    }

    [Fact]
    public void WithoutItsDataTheStageIsItsPlates()
    {
        using var b = new StagedBattle(gpu.Device, files: new VirtualFileSystem([]));
        var log = GameTesting.CaptureLog(() => b.Fight(1, 2));
        b.H.Wait(.5);
        Assert.Null(b.Figures.Of("player"));
        Assert.False(b.S.Q("#battle-stage").HasClass("has-figures"));
        Assert.Equal(4, b.Stage.Actors.Count);
        b.S.Until("player");
        b.S.Press(b.S.Action("attack"));
        Rest(b);
        // Said once.
        Assert.Single(log, line => line.StartsWith("Warning [Battle] no figures on the stage", StringComparison.Ordinal));
    }

    [Fact]
    public void AFrameOfTheStageMakesNoGarbage()
    {
        using var b = Fought(3, 4);
        b.H.Wait(3);
        void Frame() => b.Figures.Move(1 / 60.0);
        Frame();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
            Frame();
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
