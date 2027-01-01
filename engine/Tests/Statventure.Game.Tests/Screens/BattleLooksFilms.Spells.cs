using System.Collections;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using Statventure.Game.Data.Battles;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Imaging;
using Statventure.Render3D;
using Statventure.UI.Style;
using static Statventure.Game.Tests.BattleScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// How spells look on the stage, as samples (GM7 steps D1 and D2): what <c>Tools/Models/stage-drawings/spells.py</c> has written into its folder
/// <c>samples/</c> lies over the game's data as a mod's folder does, and a made-up cast plays it, at the times a cast is to have
/// (<see cref="CastTimes"/>): the battle has no spells to show yet.
/// </summary>
public partial class BattleLooksFilms
{
    internal static readonly string SpellSamples = Path.Combine(RaceOracle.Engine, "Tools", "Models", "stage-drawings", "samples");

    /// <summary>The elements that have their samples.</summary>
    internal static readonly string[] SpellElements = ["fire", "basic", "water", "earth", "wind"];

    /// <summary>When what happens in a cast, seconds at the full pace. The step that builds the cast (C4) takes them over into <see cref="BeatTimes"/>.</summary>
    internal static class CastTimes
    {
        /// <summary>The marker of the clip <c>cast</c>: the hand is thrown at the foe.</summary>
        public const double Thrown = 24 / 60.0;

        /// <summary>At all enemies the low fire is thrown to the ground and runs from there, so much later; it arrives when an arrow would.</summary>
        public const double Drops = .07;

        /// <summary>From one who is struck to the next, and from the first to the last at most: low, high, helped.</summary>
        public const double Apart = .06, All = .24, AllHigh = .3, AllHelped = .18;

        /// <summary>How long it falls on each; how long after its sign on the ground a newcomer begins to rise, and how long that takes.</summary>
        public const double Falls = .34, Opens = .24, Comes = .36;

        /// <summary>What follows after the last number: low, high, a help, a newcomer who stands.</summary>
        public const double After = BeatTimes.AfterShot, AfterHigh = .3, AfterHelp = .24, AfterCall = .12;

        /// <summary>A status takes hold so long after the blow that lays it: its flames fly apart then.</summary>
        public const double Lays = .22;

        /// <summary>The number of a help comes a little after its light.</summary>
        public const double Helped = .1;

        /// <summary>
        /// What will miss is aimed beside its target from the first, metres of the stage from the target's feet: a flight passes behind the neck, a run behind the
        /// feet, a fall comes down between the ranks. (<c>BESIDE</c> in spells.py has the same: the misses' entries begin there.)
        /// </summary>
        public static readonly Vector3 FliesPast = new(0, 0, -1.2f), RunsPast = new(0, 0, -.9f), FallsBeside = new(.6f, -.75f, -1.5f);

        /// <summary>The bolt flies as an arrow does, the great one slower.</summary>
        public static double FlightOf(double px, bool high) => high ? Math.Min(.46, .2 + px * .00038) : BeatTimes.FlightOf(px);

        public static double ApartOf(int count, double all) => count < 2 ? 0 : Math.Min(Apart, all / (count - 1));
    }

    /// <summary>A made-up cast.</summary>
    sealed record Spell(string Element, string Kind, bool High = false, bool Many = false)
    {
        public string By { get; init; } = "player";
        public BattleMove Pose { get; init; } = BattleMove.Cast;
        public double Amount { get; init; } = 46;
        public string[] Missed { get; init; } = [];

        /// <summary>It lays Burning on whoever it strikes, seen <see cref="CastTimes.Lays"/> after the hit.</summary>
        public string[] Burns { get; init; } = [];

        /// <summary>The folder of the other way's entries, for the moments it has.</summary>
        public bool Other { get; init; }

        /// <summary>The names looked for, the particular first (GM7-P18): "impact-fire-offensive-many-high", "impact-fire-offensive-many", "impact-fire-offensive-high", "impact-fire-offensive".</summary>
        public string[] Names(string moment) => SpellNames(Element, moment, Kind, Many, High);
    }

    /// <summary>The names a moment of a spell is looked for by, the particular first.</summary>
    internal static string[] SpellNames(string element, string moment, string kind, bool many, bool high)
    {
        var name = $"{moment}-{element}-{kind}";
        return [.. new[] { (true, true), (true, false), (false, true), (false, false) }.Where(way => (many || !way.Item1) && (high || !way.Item2))
            .Select(way => name + (way.Item1 ? "-many" : "") + (way.Item2 ? "-high" : ""))];
    }

    // The stage's own ways to show an effect and what an event says, which it goes when a beat of the battle asks for them.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Play")]
    internal static extern void PlayEffect(StageEffects effects, string[] names, string fighter, string? by, bool still, bool already, bool slopes, double? flies, bool thrown);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Last")]
    static extern void LastEffect(StageEffects effects, string fighter, string name, bool still, bool already);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Seen")]
    static extern void SeenEvent(BattleStage stage, BattleEvent e, bool critical, bool skipped);

    static readonly Cause SpellCause = new(CauseKind.Item, "spell", "Spell");

    /// <summary>What happens when in the cast of <paramref name="spell"/> on <paramref name="whom"/>, from <paramref name="from"/> on; and when the next beat could begin.</summary>
    static (List<(double At, Action Does)> Happens, double Over) Cast(StagedBattle b, Spell spell, double from, params string[] whom)
    {
        List<(double At, Action Does)> happens = [];
        var effects = b.Figures.Effects;
        void Play(string[] names, string fighter, string? by, double? flies = null, bool slopes = false)
        {
            // (The other way's entry, where it has one.)
            var folder = effects.Folder;
            if (spell.Other && File.Exists(Path.Combine(SpellSamples, folder + "-other", names[0] + ".json")))
                effects.Folder = folder + "-other";
            PlayEffect(effects, names, fighter, by, false, false, slopes, flies, false);
            effects.Folder = folder;
        }
        void Seen(params BattleEvent[] events)
        {
            var beat = new BattleBeat(BeatKind.Loose);
            beat.Parts[0].Events.AddRange(events);
            b.Figures.Cued(beat, new Cue(0, CueKind.Shows), b.Stage);
            foreach (var e in events)
                SeenEvent(b.Stage, e, false, false);
        }
        double Far(string target) => Vector2.Distance(b.Figures.Of(spell.By)!.Place.At, b.Figures.Of(target)!.Place.At);
        void Struck(string target, string by, bool slopes)
        {
            if (spell.Missed.Contains(target))
            {
                Play(spell.Names("miss"), target, by, slopes: slopes);
                Seen(new StrikeMissed(by, target, Longsword, false));
                return;
            }
            Play(spell.Names("impact"), target, by, slopes: slopes);
            Seen(Hurts(b, target, spell.Amount, SpellCause, by, spell.Element));
        }
        // What it lays takes hold once its own fire is seen: both at once were one heap of flames.
        void Lays(string target, double at)
        {
            if (spell.Burns.Contains(target))
                happens.Add((at + CastTimes.Lays, () =>
                {
                    b.S.Battle.Find(target)!.Effects = [Bears("burning")];
                    LastEffect(effects, target, "status-burning", false, false);
                    b.Stage.Render(b.S.Battle, b.S.Battle.Find("enemy-1"), b.S.Battle.Current);
                }));
        }

        var leaves = from + (spell.Pose == BattleMove.Skill ? b.Stage.Show.Times.At("skill", "skill") : CastTimes.Thrown);
        happens.Add((from, () =>
        {
            b.Figures.Of(spell.By)!.Moves.Play(spell.Pose);
            Play(spell.Names("cast"), spell.By, null);
        }));
        whom = [.. whom.OrderBy(Far)];
        switch (spell)
        {
            case { Kind: "summon" }:
                happens.Add((leaves, () => Play(spell.Names("impact"), whom[0], null)));
                happens.Add((leaves + CastTimes.Opens, () =>
                {
                    b.Figures.Of(whom[0])!.Hidden = false;
                    b.Stage.Actors[whom[0]].Element.RemoveClass("is-spawning");
                }));
                return (happens, leaves + CastTimes.Opens + CastTimes.Comes + CastTimes.AfterCall);
            case { Kind: "support" }:
                var helped = CastTimes.ApartOf(whom.Length, CastTimes.AllHelped);
                foreach (var (i, target) in whom.Index())
                {
                    happens.Add((leaves + i * helped, () => Play(spell.Names("impact"), target, null)));
                    happens.Add((leaves + i * helped + CastTimes.Helped, () => Seen(new HpRestored(target, spell.Amount, SpellCause, spell.By))));
                }
                return (happens, leaves + (whom.Length - 1) * helped + CastTimes.Helped + CastTimes.AfterHelp);
            case { Many: false }:
                var flies = CastTimes.FlightOf(Far(whom[0]), spell.High);
                happens.Add((leaves, () =>
                {
                    Play(spell.Names("flies"), whom[0], spell.By, flies);
                    if (spell is { Element: "earth" or "wind", High: true })
                        Level(effects);
                    if (spell.Missed.Contains(whom[0]))
                        Beside(effects, whom[0], CastTimes.FliesPast);
                }));
                happens.Add((leaves + flies, () =>
                {
                    StopFlying(effects, whom[0]);
                    Struck(whom[0], spell.By, true);
                }));
                Lays(whom[0], leaves + flies);
                return (happens, leaves + flies + (spell.High ? CastTimes.AfterHigh : CastTimes.After));
            default:
                var apart = CastTimes.ApartOf(whom.Length, spell.High ? CastTimes.AllHigh : CastTimes.All);
                var first = spell.High ? CastTimes.Falls : BeatTimes.FlightOf(Far(whom[0]));
                foreach (var (i, target) in whom.Index())
                {
                    var arrives = first + i * apart;
                    if (spell.High)
                        happens.Add((leaves + i * apart, () =>
                        {
                            Play(spell.Names("falls")[..1], target, spell.By);
                            AsLargeAsCast(effects, b.Figures.Of(spell.By)!, b.Figures.Of(target)!);
                            if (spell.Missed.Contains(target))
                                Beside(effects, target, CastTimes.FallsBeside);
                        }));
                    else
                        happens.Add((leaves + CastTimes.Drops, () =>
                        {
                            Play(spell.Names("flies"), target, spell.By, arrives - CastTimes.Drops);
                            Level(effects);
                            if (spell.Missed.Contains(target))
                                Beside(effects, target, CastTimes.RunsPast);
                        }));
                    happens.Add((leaves + arrives, () =>
                    {
                        StopFlying(effects, target);
                        Struck(target, spell.By, false);
                    }));
                    Lays(target, leaves + arrives);
                }
                return (happens, leaves + first + (whom.Length - 1) * apart + (spell.High ? CastTimes.AfterHigh : CastTimes.After));
        }
    }

    const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    /// <summary>What runs along the ground stays upright: at all, and Earth's great slab and Wind's whirl. (The stage turns whatever flies as its way leads.)</summary>
    static void Level(StageEffects effects)
    {
        foreach (var one in (IEnumerable)typeof(StageEffects).GetField("_playing", Inside)!.GetValue(effects)!)
            if (one.GetType().GetField("_way", Inside)!.GetValue(one) is { } way)
                way.GetType().GetField("<Slope>k__BackingField", Inside)!.SetValue(way, 0f);
    }

    /// <summary>
    /// What has just begun to fall on <paramref name="on"/> is as large as whoever cast it, as what flies is, and still comes to the target's chest. (The stage gives it the
    /// target's size: on a goblin a small sun appeared in the middle of the sky.)
    /// </summary>
    static void AsLargeAsCast(StageEffects effects, StageFigure by, StageFigure on)
    {
        const float chest = 1.15f;
        var node = (Statventure.Scene.SceneNode)Sent(effects).GetType().GetField("_node", Inside)!.GetValue(Sent(effects))!;
        node.Scale *= by.Size / on.Size;
        node.Translation -= new Vector3(0, chest * (by.Size - on.Size) * on.Ground.World.M11, 0);
    }

    static object Sent(StageEffects effects) => ((IEnumerable)typeof(StageEffects).GetField("_playing", Inside)!.GetValue(effects)!).Cast<object>().Last();

    /// <summary>What has just been sent to <paramref name="target"/> will miss: it goes <paramref name="aside"/> of it (X toward whoever cast it), from the first.</summary>
    static void Beside(StageEffects effects, string target, Vector3 aside)
    {
        var sent = Sent(effects);
        var type = sent.GetType();
        Assert.Equal(target, (string)type.GetProperty("Fighter", Inside)!.GetValue(sent)!);
        aside = aside with { X = aside.X * (int)type.GetField("_side", Inside)!.GetValue(sent)! } * (float)type.GetField("_size", Inside)!.GetValue(sent)!;
        if (type.GetField("_way", Inside)!.GetValue(sent) is { } way)
        {
            var to = way.GetType().GetField("_to", Inside)!;
            to.SetValue(way, (Vector3)to.GetValue(way)! + aside);
        }
        else
            ((Statventure.Scene.SceneNode)type.GetField("_node", Inside)!.GetValue(sent)!).Translation += aside;
    }

    /// <summary>What flies to <paramref name="target"/> is there. (The stage's own Shows stops all that flies: of several, the cast must stop the one.)</summary>
    static void StopFlying(StageEffects effects, string target)
    {
        var playing = (IEnumerable)typeof(StageEffects).GetField("_playing", Inside)!.GetValue(effects)!;
        foreach (var one in playing.Cast<object>().Where(one => (bool)one.GetType().GetProperty("Flies", Inside)!.GetValue(one)! && (string)one.GetType().GetProperty("Fighter", Inside)!.GetValue(one)! == target).ToList())
            typeof(StageEffects).GetMethod("Stop", Inside)!.Invoke(effects, [one]);
    }

    // ---------- The films ----------

    static readonly (int Width, int Height) Wide = (1440, 950);

    /// <summary>What is cut out for two, for a fight of seven, and for sixteen.</summary>
    static readonly Cut Two = new(112, 92, 650, 406), Seven = new(50, 92, 800, 480), Higher = new(50, 62, 800, 500), Sixteen = new(40, 80, 1360, 560);

    /// <summary>
    /// A film of casts one after another, thirty pictures a second: <paramref name="casts"/> gives each with when it begins and whom
    /// it is for. Beside it <c>times.txt</c>: when what happens.
    /// </summary>
    static void Casts(Studio studio, string name, Cut cut, (int Width, int Height) window, Action<StagedBattle> before, double lasts, params (double At, Spell Spell, string[] Whom)[] casts)
    {
        if (!studio.Wants(name))
            return;
        using var b = studio.Stage(1, window);
        b.Fight(0, 1);
        before(b);
        Rest(b);
        b.H.Wait(1.5);
        using var camera = new Camera(b, window.Width, window.Height);
        var film = Path.Combine(studio.Folder, name);
        Directory.CreateDirectory(film);
        foreach (var old in Directory.GetFiles(film))
            File.Delete(old);
        List<(double At, Action Does)> happens = [];
        List<string> times = [];
        List<(string Whom, double From)> comes = [];
        foreach (var (at, spell, whom) in casts)
        {
            var (these, over) = Cast(b, spell, at, whom);
            happens.AddRange(these);
            times.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{string.Join(' ', spell.Names("cast")[..1])}: {string.Join(' ', these.Select(one => (one.At - at).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)))}, over {over - at:0.000}"));
            if (spell.Kind == "summon")
            {
                b.Figures.Of(whom[0])!.Hidden = true;
                b.Stage.Actors[whom[0]].Element.AddClass("is-spawning");
                comes.Add((whom[0], these[2].At));
            }
        }
        File.WriteAllLines(Path.Combine(film, "times.txt"), times);
        camera.Take(cut, 3);
        // (Every how many of the sixty frames a second: a quick look takes fewer.)
        var step = int.TryParse(Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_STEP"), out var given) ? given : 2;
        var next = 0;
        happens = [.. happens.OrderBy(one => one.At)];
        for (var frame = 0; frame <= lasts * 60; frame++)
        {
            var now = frame / 60.0;
            while (next < happens.Count && happens[next].At <= now + 1e-6)
                happens[next++].Does();
            b.H.Frame();
            // (The newcomer rises out of the ground, which hides what of it is below. The figure can't yet: C4.)
            foreach (var (whom, from) in comes)
                if (now >= from && now < from + CastTimes.Comes && b.Figures.Of(whom) is { } newcomer)
                {
                    // (Its scene looks at the places once a frame: again, for the one that is moved.)
                    var left = 1 - TimingFunction.EaseOut.Apply((float)((now - from) / CastTimes.Comes));
                    newcomer.Ground.Translation -= new Vector3(0, 2.1f * left * newcomer.Size * newcomer.Ground.World.M11, 0);
                    b.Figures.Scene!.Advance(0);
                }
            if (frame % step == 0)
                ImageFile.SavePng(Path.Combine(film, $"{frame:000}.png"), camera.Take(cut));
        }
    }

    /// <summary>
    /// What an element's looks must not be taken for, each at its own best moment on the same enemy, a picture each: <c>fire-apart/&lt;entry&gt;.png</c>.
    /// </summary>
    static void Apart(Studio studio, string name, Cut cut, Action<StagedBattle> before, params (string Entry, double At)[] looks)
    {
        if (!studio.Wants(name))
            return;
        using var b = studio.Stage(1, Window);
        b.Fight(0, 1);
        before(b);
        Rest(b);
        b.H.Wait(1.5);
        using var camera = new Camera(b, Window.Width, Window.Height);
        camera.Take(cut, 3);
        Directory.CreateDirectory(Path.Combine(studio.Folder, name));
        foreach (var (entry, at) in looks)
        {
            PlayEffect(b.Figures.Effects, [entry], "enemy-1", "player", false, false, false, null, false);
            for (var frame = 0; frame < at * 60; frame++)
                b.H.Frame();
            ImageFile.SavePng(Path.Combine(studio.Folder, name, entry + ".png"), camera.Take(cut));
            // (A status would last: all of it goes, and the sparks with it.)
            b.Figures.Effects.Clear();
            b.H.Wait(.5);
        }
    }

    [Fact]
    public void Spells()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS") is not { Length: > 0 } folder || Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_ONLY") is null or "costs")
            return;
        using var studio = new Studio(gpu.Device, folder, SpellSamples);
        var models = new List<Model>();
        const string wand = "weapon-forged-wand-8-ctjad1-ctmoo-hfblk";
        string[] one = ["enemy-1"], four = ["enemy-1", "enemy-2", "enemy-3", "enemy-4"], eight = [.. four, "enemy-5", "enemy-6", "enemy-7", "enemy-8"], party = ["player", "ally-1", "ally-2"];
        // The hero with a staff before one enemy or with two companions before four, with a wand, with nothing in the hand.
        void Staff(StagedBattle b) => Dress(b, studio.Files, "elf-female-1", BattleScenes.Staff, null, models);
        void Wand(StagedBattle b) => Dress(b, studio.Files, "human-female-1", wand, null, models);
        void Hand(StagedBattle b) => Arm(b, null);
        void Fight(StagedBattle b) => Dress(b, studio.Files, "elf-female-1", BattleScenes.Staff, null, models, [b.S.Mira(), b.S.Torvald, .. Enumerable.Range(1, 4).Select(i => Enemy(i, i == 1 ? "Bandit Captain" : $"Bandit {i}", 15, 47, 44, 34))]);
        Action<StagedBattle> Calls(string who) => b => Dress(b, studio.Files, "elf-female-1", BattleScenes.Staff, null, models,
            [new Fighter("ally-1", who, BattleSide.Party, Enemy(9, who, 15, 47, 44, 34).Sheet), Enemy(1, "Bandit Captain", 15, 47, 44, 34)]);
        Action<StagedBattle> ByNight(Action<StagedBattle> before) => b =>
        {
            before(b);
            Night(b);
        };
        void Beside(StagedBattle b) => Dress(b, studio.Files, "elf-female-1", BattleScenes.Staff, null, models, [b.S.Mira(), Enemy(1, "Bandit Captain", 15, 47, 44, 34)]);

        // Every element's: each moment, weak and strong.
        foreach (var element in SpellElements)
        {
            var (weak, strong, weakAll, strongAll) = (new Spell(element, "offensive"), new Spell(element, "offensive", High: true), new Spell(element, "offensive", Many: true), new Spell(element, "offensive", High: true, Many: true));
            var (helps, calls) = (new Spell(element, "support") { Pose = BattleMove.Skill }, new Spell(element, "summon") { Pose = BattleMove.Skill });
            void Film(string name, Cut cut, Action<StagedBattle> before, double lasts, params (double At, Spell Spell, string[] Whom)[] casts) =>
                Casts(studio, $"{element}-{name}", cut, cut == Sixteen ? Wide : Window, before, lasts, casts);
            Film("weak-one", Two, Staff, 2, (.1, weak, one));
            Film("strong-one", Two, Staff, 2.4, (.1, strong, one));
            Film("weak-all", Seven, Fight, 2, (.1, weakAll, four));
            Film("strong-all", Seven, Fight, 2.6, (.1, strongAll, four));
            Film("weak-misses", Two, Staff, 2, (.1, weak with { Missed = one }, one));
            Film("strong-misses", Two, Staff, 2.4, (.1, strong with { Missed = one }, one));
            Film("weak-all-misses", Seven, Fight, 2, (.1, weakAll with { Missed = ["enemy-1", "enemy-4"] }, four));
            Film("strong-all-misses", Seven, Fight, 2.6, (.1, strongAll with { Missed = ["enemy-3", "enemy-4"] }, four));
            Film("help-weak", Higher, Beside, 1.9, (.1, helps, ["ally-1"]));
            Film("help-strong", Higher, Beside, 2.2, (.1, helps with { High = true }, ["ally-1"]));
            Film("help-strong-all", Seven, Fight, 2.4, (.1, helps with { High = true, Many = true }, party));
            Film("call-weak", Higher, Calls("Sprite"), 2, (.1, calls, ["ally-1"]));
            Film("call-strong", Higher, Calls("Elemental"), 2.4, (.1, calls with { High = true }, ["ally-1"]));
            Film("strong-night", Two, ByNight(Staff), 2.4, (.1, strong, one));
            Film("strong-all-night", Seven, ByNight(Fight), 2.6, (.1, strongAll, four));
            Film("help-strong-night", Higher, ByNight(Beside), 2.2, (.1, helps with { High = true }, ["ally-1"]));
            Film("strong-sixteen", Sixteen, b => b.Fight(7, 8), 2.8, (.1, strongAll, eight));
            Film("weak-sixteen", Sixteen, b => b.Fight(7, 8), 2, (.1, weakAll, eight));
            // One right behind the other: their light is one.
            Film("strong-twice", Two, Staff, 3.6, (.1, strong, one), (1.2, strong with { By = "enemy-1" }, ["player"]));
        }
        // What they stand apart from. (At all, as it falls to pieces and what is left of a miss: each was once taken for ice there.)
        var own = new Func<string, (string, double)[]>(element => [($"impact-{element}-offensive", .14), ($"impact-{element}-offensive-high", .22), ($"impact-{element}-offensive-many", .16), ($"impact-{element}-offensive-many-high", .1), ($"miss-{element}-offensive-many-high", .13), ($"impact-{element}-support-high", .35)]);
        Apart(studio, "fire-apart", new(430, 92, 320, 406), Staff, [.. own("fire"), ("status-burning", .3), ("reaction-wildfire", .2), ("reaction-melt", .2), ("reaction-steam", .2), ("masterwork-hellish-rebuke-acts", .2)]);
        Apart(studio, "basic-apart", new(430, 92, 320, 406), Staff, [.. own("basic"), ("status-exposed", .3), ("status-exposed-3", .3), ("masterwork-hellish-rebuke-acts", .2), ("trap-spell-rune-springs", .2), ("guard", .2), ("status-chilled-3", .3), ("status-frozen", .3)]);
        Apart(studio, "water-apart", new(430, 92, 320, 406), Staff, [("impact-water-offensive", .14), ("impact-water-offensive-high", .13), ("impact-water-offensive-many", .16), ("impact-water-offensive-many-high", .12), ("miss-water-offensive-many-high", .13), ("impact-water-support-high", .35),
            ("impact-water-support", .5), ("status-soaked", .3), ("reaction-steam", .25), ("status-chilled-3", .3), ("status-frozen", .3), ("reaction-flash-freeze", .4)]);
        Apart(studio, "earth-apart", new(430, 92, 320, 406), Staff, [("impact-earth-offensive", .14), ("impact-earth-offensive-high", .13), ("impact-earth-offensive-many", .16), ("impact-earth-offensive-many-high", .16), ("miss-earth-offensive-many-high", .13),
            ("impact-earth-support", .5), ("impact-earth-support-high", .35), ("status-cracked-3", .3), ("reaction-topple", .2), ("guard", .2), ("masterwork-jackhammer", .2), ("status-frozen", .3)]);
        Apart(studio, "wind-apart", new(430, 92, 320, 406), Staff, [("impact-wind-offensive", .14), ("impact-wind-offensive-high", .13), ("impact-wind-offensive-many", .16), ("impact-wind-offensive-many-high", .16), ("miss-wind-offensive-many-high", .13),
            ("impact-wind-support", .5), ("impact-wind-support-high", .35), ("status-off-balance", .3), ("miss", .09), ("hit", .09), ("critical", .09), ("reaction-wildfire", .2), ("reaction-resonance", .2), ("trap-gravity-well-springs", .2)]);

        // Fire's films of step D1, by the names they were shown under.
        var (bolt, sun, run, rain) = (new Spell("fire", "offensive"), new Spell("fire", "offensive", High: true), new Spell("fire", "offensive", Many: true), new Spell("fire", "offensive", High: true, Many: true));
        var (help, call) = (new Spell("fire", "support") { Pose = BattleMove.Skill }, new Spell("fire", "summon") { Pose = BattleMove.Skill });

        // At one enemy.
        Casts(studio, "01-bolt-burns", Two, Window, Staff, 2.6, (.1, bolt with { Burns = one }, one));
        Casts(studio, "02-bolt-wand-misses", Two, Window, Wand, 1.9, (.1, bolt with { Missed = one }, one));
        Casts(studio, "03-high-one", Two, Window, Staff, 2.2, (.1, sun, one));
        Casts(studio, "04-enemy-casts", Two, Window, Hand, 1.9, (.1, bolt with { By = "enemy-1" }, ["player"]));
        // At all.
        Casts(studio, "05-low-all", Seven, Window, Fight, 2, (.1, run with { Missed = ["enemy-4"] }, four));
        Casts(studio, "06-high-all", Seven, Window, Fight, 2.2, (.1, rain with { Burns = ["enemy-1", "enemy-3"] }, four));
        Casts(studio, "07-sixteen", Sixteen, Wide, b => b.Fight(7, 8), 2.2, (.1, rain, eight));
        Casts(studio, "08-sixteen-low", Sixteen, Wide, b => b.Fight(7, 8), 2, (.1, run, eight));
        // Help and a call.
        Casts(studio, "09-help-one", Higher, Window, Beside, 1.9, (.1, help, ["ally-1"]));
        Casts(studio, "10-help-all-high", Seven, Window, Fight, 2.1, (.1, help with { High = true, Many = true }, party));
        Casts(studio, "11-call", Higher, Window, Calls("Flame Sprite"), 2, (.1, call, ["ally-1"]));
        Casts(studio, "12-call-high", Higher, Window, Calls("Fire Elemental"), 2.2, (.1, call with { High = true }, ["ally-1"]));
        // What the others don't show: the great ones missed, a high help for one.
        Casts(studio, "15-high-misses", Two, Window, Staff, 2, (.1, sun with { Missed = one }, one));
        Casts(studio, "16-high-all-misses", Seven, Window, Fight, 2.1, (.1, rain with { Missed = ["enemy-3", "enemy-4"] }, four));
        Casts(studio, "17-help-one-high", Higher, Window, Beside, 1.9, (.1, help with { High = true }, ["ally-1"]));
        // By night.
        Casts(studio, "13-night-high-one", Two, Window, ByNight(Staff), 2.2, (.1, sun, one));
        Casts(studio, "14-night-low-all", Seven, Window, ByNight(Fight), 2, (.1, run, four));
        // Two ways each, to be seen beside each other.
        Casts(studio, "20-sign-quiet", Two, Window, Staff, 1.7, (.1, bolt, one));
        Casts(studio, "20-sign-flames", Two, Window, Staff, 1.7, (.1, bolt with { Other = true }, one));
        Casts(studio, "21-high-other-shape", Two, Window, Staff, 1.9, (.1, sun, one));
        Casts(studio, "21-high-larger", Two, Window, Staff, 1.9, (.1, sun with { Other = true }, one));
        Casts(studio, "23-help-raised", Seven, Window, Fight, 1.8, (.1, help, ["ally-1"]));
        Casts(studio, "23-help-thrown", Seven, Window, Fight, 1.8, (.1, help with { Pose = BattleMove.Cast, Other = true }, ["ally-1"]));
        gpu.Device.WaitIdle();
        foreach (var model in models)
            model.Dispose();
    }
}
