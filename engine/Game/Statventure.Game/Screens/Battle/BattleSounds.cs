using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

/// <summary>A sound of a moment of the show: <paramref name="After"/> seconds later, <paramref name="Volume"/> times as loud as its patch.</summary>
readonly record struct BeatSound(string Name, double After = 0, double Volume = 1);

/// <summary>
/// What is heard of a battle (GM5 step D5; Docs/Game/Combat.md, "How it works"): <see cref="Of"/> gives the sounds of each
/// moment the show tells (<see cref="BattleShow.Cued"/>), and nothing else on the stage sounds, neither a figure's clip nor
/// an effect, so nothing is heard twice. What sounds together is thinned (<see cref="Sound"/>). The buttons have the
/// interface's sounds; a refusal is never on the stage.
/// </summary>
sealed class BattleSounds
{
    /// <summary>No sound comes again within so many seconds, and what the show skips is gathered for as long.</summary>
    public const double Again = .12;

    /// <summary>Soon after itself a sound is softer: <see cref="Least"/> times as loud after <see cref="Again"/>, as loud as ever after so many seconds.</summary>
    public const double Fresh = .4, Least = .5;

    /// <summary>The same sound several times in one moment is heard once: louder by so much for each more, at most <see cref="Loudest"/> times as loud (3 dB).</summary>
    public const double Each = .2, Loudest = 1.4;

    /// <summary>The most different sounds of one moment, those that say most; more than <see cref="Full"/> of them are each a little softer.</summary>
    public const int AtOnce = 4, Full = 2;

    /// <summary>The end is heard so many seconds after its banner came: once the last one to fall is down.</summary>
    public const double End = .3;

    /// <summary>A trap goes off so many seconds after the blow that set it off.</summary>
    public const double Answer = .12;

    /// <summary>A step back lands softer than the one that carries a blow.</summary>
    public const double Landing = .8;

    readonly UiDocument _document;
    readonly Action<string, double> _play;
    readonly Func<bool> _heard;
    readonly IReadOnlyCollection<string> _silent;
    // What this moment asks for: how often, and how loud at most.
    readonly Dictionary<string, (int Times, double Volume)> _asked = new(StringComparer.Ordinal);
    readonly Dictionary<string, double> _played = new(StringComparer.Ordinal);
    double _last = double.NegativeInfinity;
    bool _waits;
    // The battle's beginning was heard and nobody has had a turn yet.
    bool _begins;

    BattleSounds(UiDocument document, Action<string, double> play, Func<bool> heard, IReadOnlyCollection<string> silent) =>
        (_document, _play, _heard, _silent) = (document, play, heard, silent);

    /// <summary>
    /// Hangs the sounds on <paramref name="stage"/>'s show: <paramref name="item"/> an item of the game by its id,
    /// <paramref name="play"/> a sound's name and how loud, <paramref name="heard"/> whether the battle's page shows,
    /// <paramref name="silent"/> the sounds nobody wants (<see cref="SoundNames.BattleUnheard"/>).
    /// </summary>
    public static void Attach(UiDocument document, BattleStage stage, Func<string, GameItem?> item, Action<string, double> play, Func<bool> heard, IReadOnlyCollection<string>? silent = null)
    {
        var sounds = new BattleSounds(document, play, heard, silent ?? SoundNames.BattleUnheard);
        stage.Show.Cued += (beat, cue, skipped) =>
        {
            // The beginning stands for the first turn too, however much the turn's start brings between the two.
            var first = sounds.IsFirstTurn(beat, cue);
            foreach (var sound in Of(beat, cue, skipped, stage.Show.Times, id => stage.Actors.GetValueOrDefault(id)?.Fighter.IsHero ?? false, item))
                if (!first || sound.Name != SoundNames.HeroTurn)
                    sounds.Ask(sound, skipped, stage.Pace.Rate);
        };
    }

    bool IsFirstTurn(BattleBeat beat, Cue cue)
    {
        if (cue.Kind != CueKind.Shows)
            return false;
        var first = false;
        foreach (var e in beat.Parts[cue.Part].Events)
            if (e is BattleBegan)
                _begins = !_silent.Contains(SoundNames.BattleBegun);
            else if (e is TurnBegan)
                (first, _begins) = (_begins, false);
        return first;
    }

    // ---------- Which sound ----------

    /// <summary>
    /// The sounds of a moment. <paramref name="skipped"/>: what came of it only, no way there. Silent on purpose: a blow on its
    /// way (its hit or its miss says it), an enemy's turn, HP and Mana that come back, a barrier, an effect that begins or ends
    /// (its icon), a summon, a rise and a skill (they come with GM7's and GM8's).
    /// </summary>
    internal static IEnumerable<BeatSound> Of(BattleBeat beat, Cue cue, bool skipped, BeatTimes times, Func<string, bool> hero, Func<string, GameItem?> item)
    {
        switch (cue.Kind)
        {
            case CueKind.Begins when beat.Opening is StanceTaken { Stance: Stance.Evade }:
                return [new(SoundNames.EvadeTaken)];
            case CueKind.Begins when beat.Kind == BeatKind.Meditate:
                return [new(SoundNames.Meditated)];
            case CueKind.Begins when beat.Kind == BeatKind.Flight:
                return [new(SoundNames.PartyFlees)];
            case CueKind.Begins when beat.Kind == BeatKind.Stumble && !skipped:
                return [new(SoundNames.Step, times.At("stumble", "step"))];
            // The dash's last step, which carries the first blow.
            case CueKind.Strikes when cue.Part == 0 && !beat.Ranged && !skipped:
                return [new(SoundNames.Step)];
            case CueKind.Flies when !skipped:
                return [new(SoundNames.BowReleased)];
            // (Whoever fell of its own blow, to a trap or spikes, doesn't come back.)
            case CueKind.Returns when !skipped && !beat.Parts.Any(part => part.Events.Any(e => e is Fell fell && fell.Fighter == beat.Fighter)):
                return [new(SoundNames.Step, times.At("return", "land"), Landing)];
            case CueKind.Shows:
                return beat.Parts[cue.Part].Events.SelectMany(Seen);
            default:
                return [];
        }

        IEnumerable<BeatSound> Seen(BattleEvent e) => e switch
        {
            StrikeLanded landed => [new(HitOf(landed.Weapon)), .. landed.Critical ? [new(SoundNames.CriticalHit)] : Nothing, .. landed.Guarded ? [new(SoundNames.BlowGuarded)] : Nothing],
            StrikeMissed => [new(SoundNames.Missed)],
            ElementsReacted reacted => [new(SoundNames.Reaction(reacted.Reaction.Id))],
            // It answers the blow.
            TrapSprung sprung => [new(SprungOf(sprung.Trap), Answer)],
            // As the body reaches the ground.
            Fell => [new(SoundNames.Falls, times.At("death", "fall"))],
            StanceTaken { Stance: Stance.Guard } => [new(SoundNames.GuardTaken)],
            ItemUsed used when UseOf(item(used.Item.Id)) is { } sound => [new(sound)],
            BattleBegan => [new(SoundNames.BattleBegun)],
            TurnBegan began when hero(began.Fighter) => [new(SoundNames.HeroTurn)],
            BattleEnded { Outcome: BattleOutcome.Victory } => [new(SoundNames.Victory, End)],
            BattleEnded { Outcome: BattleOutcome.Defeat } => [new(SoundNames.Defeat, End)],
            _ => [],
        };
    }

    static readonly BeatSound[] Nothing = [];

    /// <summary>What a trap that goes off sounds like: a cord snaps, a rune discharges, smoke comes out; else iron jaws, those of a kind added later too.</summary>
    internal static string SprungOf(TrapKind trap) => trap switch
    {
        TrapKind.Tripwire or TrapKind.WeightedNet => SoundNames.CordSprung,
        TrapKind.SpellRune or TrapKind.FrostGlyph or TrapKind.GravityWell => SoundNames.RuneSprung,
        TrapKind.Smoke => SoundNames.SmokeSprung,
        _ => SoundNames.TrapSprung,
    };

    static string? UseOf(GameItem? item) => item?.Consumable?.Use switch
    {
        ItemConsumable.Potion => SoundNames.PotionDrunk,
        ItemConsumable.Poison => SoundNames.FlaskBroken,
        ItemConsumable.Trap => SoundNames.TrapLaid,
        _ => null,
    };

    /// <summary>What a blow with <paramref name="weapon"/> sounds like, whoever strikes it: one the lists don't name (a mod's) cuts, or pierces if it is shot.</summary>
    internal static string HitOf(Weapon weapon)
    {
        if (weapon.Unarmed)
            return SoundNames.FistHits;
        var kind = weapon.Item!.Forge switch
        {
            ForgeNaturalWeaponItem natural => natural.Natural,
            // (A crossbow is one too.)
            ForgeWeaponItem { IsBow: true } => "bow",
            ForgeWeaponItem forged => forged.AttacksAs ?? weapon.Item.ForgedSpec?.Type,
            _ => null,
        };
        return kind switch
        {
            "mace" or "club" or "greatclub" or "greathammer" or "flail" or "quarterstaff" or "staff" or "wand" or "vulcanic-ram-horns" => SoundNames.BluntHits,
            "bow" or "spear" or "lance" or "rapier" or "sunhorn-antlers" => SoundNames.PointHits,
            _ => SoundNames.BladeHits,
        };
    }

    // ---------- When, and how loud ----------

    /// <summary>How much a sound says: of too many in one moment the ones that say least are left out.</summary>
    internal static int Weight(string name) => name switch
    {
        SoundNames.Victory or SoundNames.Defeat or SoundNames.PartyFlees or SoundNames.BattleBegun => 6,
        SoundNames.CriticalHit or SoundNames.Falls => 5,
        SoundNames.TrapSprung or SoundNames.CordSprung or SoundNames.RuneSprung or SoundNames.SmokeSprung => 4,
        _ when name.StartsWith(SoundNames.Reaction(""), StringComparison.Ordinal) => 4,
        SoundNames.BladeHits or SoundNames.BluntHits or SoundNames.PointHits or SoundNames.FistHits => 3,
        SoundNames.HeroTurn => 1,
        SoundNames.Step or SoundNames.BowReleased => 0,
        _ => 2,
    };

    void Ask(BeatSound sound, bool skipped, double rate)
    {
        if (sound.After > 0 && !skipped)
        {
            _document.SetTimeout(() => Ask(sound with { After = 0 }, false, rate), sound.After / rate * 1000);
            return;
        }
        if (_silent.Contains(sound.Name))
            return;
        var (times, volume) = _asked.GetValueOrDefault(sound.Name);
        _asked[sound.Name] = (times + 1, Math.Max(volume, sound.Volume));
        if (_waits)
            return;
        _waits = true;
        // At "Speed up" the moments come as fast as the frames: what falls into the same instant is heard as one.
        _document.SetTimeout(Sound, skipped ? Math.Max(0, _last + Again - Now) * 1000 : 0);
    }

    double Now => _document.PerformanceNow / 1000;

    /// <summary>What was asked for in this moment, each sound once.</summary>
    void Sound()
    {
        _waits = false;
        var asked = _asked.ToList();
        _asked.Clear();
        if (!_heard())
            return;
        double Since(string name) => Now - _played.GetValueOrDefault(name, double.NegativeInfinity);
        var heard = asked.Where(sound => Since(sound.Key) > Again - .001)
            .OrderByDescending(sound => Weight(sound.Key)).Take(AtOnce).ToList();
        foreach (var (name, (times, volume)) in heard)
        {
            var many = Math.Min(Loudest, 1 + Each * (times - 1));
            var soon = Math.Clamp(Least + (1 - Least) * (Since(name) - Again) / (Fresh - Again), Least, 1);
            var crowd = Math.Sqrt(Math.Min(1, (double)Full / heard.Count));
            _played[name] = _last = Now;
            _play(name, volume * many * soon * crowd);
        }
    }
}
