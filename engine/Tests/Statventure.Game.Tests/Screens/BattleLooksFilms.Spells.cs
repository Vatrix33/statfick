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
/// How spells look on the stage, as samples (GM7 step D1): what <c>Tools/Models/stage-drawings/spells.py</c> has written into its folder
/// <c>samples/</c> lies over the game's data as a mod's folder does, and a made-up cast plays it, at the times a cast is to have
/// (<see cref="CastTimes"/>): the battle has no spells to show yet.
/// </summary>
public partial class BattleLooksFilms
{
    internal static readonly string SpellSamples = Path.Combine(RaceOracle.Engine, "Tools", "Models", "stage-drawings", "samples");

    /// <summary>When what happens in a cast, seconds at the full pace. The step that builds the cast (C4) takes them over into <see cref="BeatTimes"/>.</summary>
    internal static class CastTimes
    {
        /// <summary>The marker of the clip <c>cast</c>: the hand is thrown at the foe.</summary>
        public const double Thrown = 24 / 60.0;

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

        /// <summary>The bolt flies as an arrow does, the great one slower.</summary>
        public static double FlightOf(double px, bool high) => high ? Math.Min(.46, .2 + px * .00038) : BeatTimes.FlightOf(px);

        public static double ApartOf(int count, double all) => count < 2 ? 0 : Math.Min(Apart, all / (count - 1));
    }

    /// <summary>A made-up cast.</summary>
    sealed record Spell(string Kind, bool High = false, bool Many = false)
    {
        public string By { get; init; } = "player";
        public BattleMove Pose { get; init; } = BattleMove.Cast;
        public double Amount { get; init; } = 46;
        public string[] Missed { get; init; } = [];
        public string[] Critical { get; init; } = [];

        /// <summary>It lays Burning on whoever it strikes, seen <see cref="CastTimes.Lays"/> after the hit.</summary>
        public string[] Burns { get; init; } = [];

        /// <summary>The folder of the other way's entries, for the moments it has.</summary>
        public bool Other { get; init; }

        /// <summary>The whole stage takes a warm tint.</summary>
        public bool Warms { get; init; }

        /// <summary>The names looked for, the particular first (GM7-P18): "impact-fire-offensive-many-high", "impact-fire-offensive-many", "impact-fire-offensive-high", "impact-fire-offensive".</summary>
        public string[] Names(string moment)
        {
            var name = $"{moment}-fire-{Kind}";
            return [.. new[] { (true, true), (true, false), (false, true), (false, false) }.Where(way => (Many || !way.Item1) && (High || !way.Item2))
                .Select(way => name + (way.Item1 ? "-many" : "") + (way.Item2 ? "-high" : ""))];
        }
    }

    // The stage's own ways to show an effect and what an event says, which it goes when a beat of the battle asks for them.
    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Play")]
    static extern void PlayEffect(StageEffects effects, string[] names, string fighter, string? by, bool still, bool already, bool slopes, double? flies, bool thrown);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Last")]
    static extern void LastEffect(StageEffects effects, string fighter, string name, bool still, bool already);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "Seen")]
    static extern void SeenEvent(BattleStage stage, BattleEvent e, bool critical, bool skipped);

    static readonly Cause SpellCause = new(CauseKind.Item, "spell", "Fire Bolt");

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
                SeenEvent(b.Stage, e, e is HpLost lost && spell.Critical.Contains(lost.Fighter), false);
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
            Seen(Hurts(b, target, spell.Critical.Contains(target) ? spell.Amount * 2.4 : spell.Amount, SpellCause, by, "fire"));
            if (spell.Critical.Contains(target))
                b.Figures.Of(target)!.Moves.Play(BattleMove.CriticalHurt);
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
                happens.Add((leaves, () => Play(spell.Names("flies"), whom[0], spell.By, flies)));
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
                        happens.Add((leaves + i * apart, () => Play(["falls-fire-offensive-many-high"], target, spell.By)));
                    else
                        happens.Add((leaves, () =>
                        {
                            Play(spell.Names("flies"), target, spell.By, arrives);
                            Level(effects);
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

    /// <summary>What runs along the ground stays upright. (The stage turns whatever flies as its way leads.)</summary>
    static void Level(StageEffects effects)
    {
        foreach (var one in (IEnumerable)typeof(StageEffects).GetField("_playing", Inside)!.GetValue(effects)!)
            if (one.GetType().GetField("_way", Inside)!.GetValue(one) is { } way)
                way.GetType().GetField("<Slope>k__BackingField", Inside)!.SetValue(way, 0f);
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
        List<(double From, double Over)> warm = [];
        List<(string Whom, double From)> comes = [];
        foreach (var (at, spell, whom) in casts)
        {
            var (these, over) = Cast(b, spell, at, whom);
            happens.AddRange(these);
            times.Add(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{string.Join(' ', spell.Names("cast")[..1])}: {string.Join(' ', these.Select(one => (one.At - at).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)))}, over {over - at:0.000}"));
            if (spell.Warms)
                warm.Add((at, over + .15));
            if (spell.Kind == "summon")
            {
                b.Figures.Of(whom[0])!.Hidden = true;
                b.Stage.Actors[whom[0]].Element.AddClass("is-spawning");
                comes.Add((whom[0], these[2].At));
            }
        }
        File.WriteAllLines(Path.Combine(film, "times.txt"), times);
        // (The highest tiers' warm light, as a layer over the stage's picture and under its plates and numbers.)
        var light = b.H.Document.CreateElement("div");
        light.SetStyle("position", "absolute");
        light.SetStyle("inset", "0");
        light.SetStyle("pointer-events", "none");
        light.SetStyle("opacity", "0");
        light.SetStyle("background", "radial-gradient(circle at 60% 40%, #ff9a3c55, #b23a1499)");
        if (warm.Count > 0)
            b.H.Document.QuerySelector(".battle-scenery")!.Append(light);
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
            foreach (var (from, over) in warm)
                light.SetStyle("opacity", Math.Clamp(Math.Min((now - from) / .3, (over - now) / .3), 0, 1).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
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
        var (bolt, sun, run, rain) = (new Spell("offensive"), new Spell("offensive", High: true), new Spell("offensive", Many: true), new Spell("offensive", High: true, Many: true));
        var (help, call) = (new Spell("support") { Pose = BattleMove.Skill }, new Spell("summon") { Pose = BattleMove.Skill });

        // At one enemy.
        Casts(studio, "01-bolt-burns", Two, Window, Staff, 2.6, (.1, bolt with { Burns = one }, one));
        Casts(studio, "02-bolt-wand-misses", Two, Window, Wand, 1.9, (.1, bolt with { Missed = one }, one));
        Casts(studio, "03-high-one", Two, Window, Staff, 2.2, (.1, sun with { Critical = one }, one));
        Casts(studio, "04-enemy-casts", Two, Window, Hand, 1.9, (.1, bolt with { By = "enemy-1" }, ["player"]));
        // At all.
        Casts(studio, "05-low-all", Seven, Window, Fight, 2, (.1, run with { Missed = ["enemy-4"] }, four));
        Casts(studio, "06-high-all", Seven, Window, Fight, 2.2, (.1, rain with { Burns = ["enemy-1", "enemy-3"] }, four));
        Casts(studio, "07-sixteen", Sixteen, Wide, b => b.Fight(7, 8), 2.2, (.1, rain, eight));
        Casts(studio, "08-sixteen-low", Sixteen, Wide, b => b.Fight(7, 8), 2, (.1, run, eight));
        // Help and a call.
        Casts(studio, "09-help-one", Higher, Window, b => Dress(b, studio.Files, "elf-female-1", BattleScenes.Staff, null, models, [b.S.Mira(), Enemy(1, "Bandit Captain", 15, 47, 44, 34)]), 1.9, (.1, help, ["ally-1"]));
        Casts(studio, "10-help-all-high", Seven, Window, Fight, 2.1, (.1, help with { High = true, Many = true }, party));
        Casts(studio, "11-call", Higher, Window, Calls("Flame Sprite"), 2, (.1, call, ["ally-1"]));
        Casts(studio, "12-call-high", Higher, Window, Calls("Fire Elemental"), 2.2, (.1, call with { High = true }, ["ally-1"]));
        // By night.
        Casts(studio, "13-night-high-one", Two, Window, ByNight(Staff), 2.2, (.1, sun, one));
        Casts(studio, "14-night-low-all", Seven, Window, ByNight(Fight), 2, (.1, run, four));
        // Two ways each, to be seen beside each other.
        Casts(studio, "20-sign-quiet", Two, Window, Staff, 1.7, (.1, bolt, one));
        Casts(studio, "20-sign-flames", Two, Window, Staff, 1.7, (.1, bolt with { Other = true }, one));
        Casts(studio, "21-high-other-shape", Two, Window, Staff, 1.9, (.1, sun, one));
        Casts(studio, "21-high-larger", Two, Window, Staff, 1.9, (.1, sun with { Other = true }, one));
        Casts(studio, "22-light-none", Seven, Window, Fight, 2, (.1, rain, four));
        Casts(studio, "22-light-warm", Seven, Window, Fight, 2, (.1, rain with { Warms = true }, four));
        Casts(studio, "23-help-raised", Seven, Window, Fight, 1.8, (.1, help, ["ally-1"]));
        Casts(studio, "23-help-thrown", Seven, Window, Fight, 1.8, (.1, help with { Pose = BattleMove.Cast }, ["ally-1"]));
        gpu.Device.WaitIdle();
        foreach (var model in models)
            model.Dispose();
    }
}
