using Statventure.Animation;
using Statventure.Game.Figures;

namespace Statventure.Game.Screens.Battle;

/// <summary>What happens at a moment of a beat.</summary>
enum CueKind
{
    /// <summary>Its fighter begins what the beat is; an attack from near: it dashes to its foe.</summary>
    Begins,
    /// <summary>A blow is struck with the part's hand.</summary>
    Strikes,
    /// <summary>What was shot or thrown leaves the weapon or the hand and flies for as long as the cue lasts.</summary>
    Flies,
    /// <summary>The part's events are seen: the numbers, who is hurt, who falls.</summary>
    Shows,
    /// <summary>Its fighter hops back to its place.</summary>
    Returns,
}

/// <summary>A moment of a beat, seconds after its beginning.</summary>
readonly record struct Cue(double At, CueKind Kind, int Part = 0, double Lasts = 0);

/// <summary>
/// When everything on the stage happens (GM5 step C4), in one place, seconds at the full pace; the settings' pace (C5)
/// slows all of it (<see cref="StagePace"/>). What an action does is seen when its fighter's clip says so (the marker of the
/// blow, the shot, the drink), what the old stage waited after it follows then: its own times
/// (<c>old-game/scripts/battle-stage.js</c>, <c>perform</c>), where no clip says otherwise.
/// </summary>
sealed class BeatTimes
{
    /// <summary>A turn begins; what nobody did; a try to flee is seen to fail; the flight.</summary>
    public const double Turn = .12, Loose = .16, Stumble = .38, Flight = .7;

    /// <summary>How long the fleeing run (<c>run</c>'s 900 ms, going on under what comes next).</summary>
    public const double FlightRun = .9;

    /// <summary>What follows after what an action did is seen: a blow, a shot, an item, a stance, meditation, a skill.</summary>
    public const double AfterBlow = .3, AfterShot = .22, AfterItem = .22, AfterStance = .2, AfterMeditation = .22, AfterSkill = .24;

    /// <summary>From a blow seen to the next of the same attack, and to the way back (the old stage went back between two blows).</summary>
    public const double BetweenBlows = .2;

    /// <summary>The end of the battle: the last fall and the banner are seen before the result's window comes (the old stage's 400 ms, under a window that came at once).</summary>
    public const double Finish = 1.2;

    /// <summary>A miss is dodged; whoever joins the stage or leaves it; one who falls lies there, then fades away (GM5-55); the others move to other places.</summary>
    public const double Dodge = .38, Appear = .52, Lies = .9, Fades = .6, Move = .42;

    /// <summary>A banner shows, "Victory" and "Defeat" too (GM5-91); a number floats (their animations' own length, after which they are taken away).</summary>
    public const double Banner = 1.4, Number = 1.25;

    /// <summary>What a shot or a flask takes to its foe: at least, more for each px, at most (<c>battle-effects.js</c>, <c>projectile</c>).</summary>
    public static double FlightOf(double distance) => Math.Min(.38, .16 + distance * .0003);

    /// <summary>The clips' markers the beats wait for, as the game's own clips have them (at 60 frames a second); another library's are read from it.</summary>
    static readonly Dictionary<(string Clip, string Marker), int> Frames = new()
    {
        [("advance", "step2")] = 18, [("return", "land")] = 19,
        [("swing", "hit")] = 17, [("swing-two-handed", "hit")] = 17, [("thrust-two-handed", "hit")] = 16, [("swing-off-hand", "hit")] = 13, [("thrust", "hit")] = 14, [("stab", "hit")] = 9, [("punch", "hit")] = 9, [("strike", "hit")] = 18,
        [("bow", "shoot")] = 36, [("crossbow", "shoot")] = 26, [("skill", "skill")] = 17, [("item", "use")] = 23, [("drink", "drink")] = 32, [("meditate", "restore")] = 42,
        [("guard", "guard")] = 9, [("evade", "evade")] = 19, [("death", "fall")] = 26, [("death", "down")] = 34, [("rise", "stands")] = 64, [("stumble", "step")] = 8,
    };

    readonly Dictionary<(string Clip, string Marker), double> _markers;

    /// <param name="clips">The figures' clip library; none: the game's own numbers.</param>
    public BeatTimes(IReadOnlyList<AnimationClip>? clips = null)
    {
        _markers = Frames.ToDictionary(at => at.Key, at => at.Value / 60.0);
        foreach (var clip in clips ?? [])
            foreach (var marker in clip.Events)
                if (_markers.ContainsKey((clip.Name, marker.Name)))
                    _markers[(clip.Name, marker.Name)] = marker.Time;
    }

    /// <summary>The markers waited for (the tests hold them to the game's clips).</summary>
    internal static IEnumerable<(string Clip, string Marker)> Waited => Frames.Keys;

    /// <summary>When a clip's marker comes, seconds after it began.</summary>
    public double At(string clip, string marker) => _markers[(clip, marker)];

    /// <summary>
    /// The moments of <paramref name="beat"/> in their order, written into <paramref name="cues"/>; gives when it is over and
    /// the next may begin. <paramref name="distance"/>: how far away its foe stands, px.
    /// </summary>
    public double Of(BattleBeat beat, double distance, List<Cue> cues)
    {
        cues.Clear();
        return beat.Kind switch
        {
            BeatKind.Attack => Attack(beat, distance, cues),
            BeatKind.Item when beat.Thrown => Throw(distance, cues),
            BeatKind.Item => Then(At("item", "use"), AfterItem),
            BeatKind.Drink => Then(At("drink", "drink"), AfterItem),
            BeatKind.Skill => Then(At("skill", "skill"), AfterSkill),
            BeatKind.Stance => Then(beat.Opening is Data.Battles.StanceTaken { Stance: Data.Battles.Stance.Guard } ? At("guard", "guard") : At("evade", "evade"), AfterStance),
            BeatKind.Meditate => Then(At("meditate", "restore"), AfterMeditation),
            BeatKind.Stumble => Then(Stumble, 0),
            BeatKind.Flight => Then(Flight, 0),
            BeatKind.Turn => Then(0, Turn),
            BeatKind.Finish => Then(0, Finish),
            // Nothing to be seen takes no time.
            _ => Then(0, beat.Parts[0].Events.Any(Seen) ? Loose : 0),
        };

        double Then(double seen, double after)
        {
            cues.Add(new(0, CueKind.Begins));
            cues.Add(new(seen, CueKind.Shows));
            return seen + after;
        }
    }

    double Throw(double distance, List<Cue> cues)
    {
        var (leaves, flies) = (At("item", "use"), FlightOf(distance));
        cues.AddRange([new(0, CueKind.Begins), new(leaves, CueKind.Flies, 0, flies), new(leaves + flies, CueKind.Shows)]);
        return leaves + flies + AfterItem;
    }

    double Attack(BattleBeat beat, double distance, List<Cue> cues)
    {
        var ranged = beat.Ranged;
        cues.Add(new(0, CueKind.Begins));
        // The blow begins with the dash's second step, so that it lands as the fighter arrives.
        double strikes = ranged ? 0 : At("advance", "step2"), shown = 0;
        for (var i = 0; i < beat.Parts.Count; i++)
        {
            cues.Add(new(strikes, CueKind.Strikes, i));
            if (ranged)
            {
                var leaves = strikes + At(beat.Moves!.Attack, "shoot");
                var flies = FlightOf(distance);
                cues.Add(new(leaves, CueKind.Flies, i, flies));
                shown = leaves + flies;
            }
            else
                shown = strikes + At(beat.Parts[i].OffHand ? WeaponMoves.OffHand : beat.Moves!.Attack, "hit");
            cues.Add(new(shown, CueKind.Shows, i));
            strikes = shown + BetweenBlows;
        }
        if (ranged)
            return shown + AfterShot;
        cues.Add(new(strikes, CueKind.Returns));
        return shown + AfterBlow;
    }

    /// <summary>Whether an event is to be seen on the stage: a number, a word, a fall, somebody who comes or goes.</summary>
    public static bool Seen(Data.Battles.BattleEvent e) => StageSign.Of(e) is not null
        || e is Data.Battles.Fell or Data.Battles.Summoned or Data.Battles.WentHome or Data.Battles.RoseAgain;
}

/// <summary>
/// How fast the stage plays, in one place for step C5's settings (the old <c>battlePace</c>, <c>combatAnimations</c> and
/// <c>battleSpeed</c>), and how long a fighter the player doesn't move takes before it acts (<c>enemyDelay</c>).
/// </summary>
sealed class StagePace
{
    /// <summary>The setting "Slow": everything takes half as long again.</summary>
    public bool Slow { get; set; }

    /// <summary>Combat animations off: every beat is over at once, only its numbers float.</summary>
    public bool Still { get; set; }

    /// <summary>"Speed up": as without animations, and nobody takes time to act.</summary>
    public bool Fast { get; set; }

    /// <summary>How fast the stage's clock runs.</summary>
    public double Rate => Slow ? 1 / 1.5 : 1;

    /// <summary>
    /// Milliseconds before the next action of a fighter that acts by itself, once everything before it was shown;
    /// <paramref name="first"/>: its turn's first; <paramref name="shown"/>: whether its beats are played. Unseen or without
    /// animations it takes longer, so that the page can be read.
    /// </summary>
    public double Pause(bool first, bool shown) =>
        Fast ? 0
        : !shown || Still ? Slow ? first ? 2400 : 1800 : 650
        : Slow ? first ? 1100 : 750 : first ? 420 : 260;
}
