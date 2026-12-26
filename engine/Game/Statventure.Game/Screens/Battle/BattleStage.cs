using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Looks;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Sheet;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>A fighter on the stage: its element, where it stands, and what of it was shown so far.</summary>
sealed class StageActor(Fighter fighter, UiElement element)
{
    public string Id => fighter.Id;
    public Fighter Fighter => fighter;
    public UiElement Element => element;
    public bool Ally => fighter.Side == BattleSide.Party;

    /// <summary>Where it stands; none before the stage has a size.</summary>
    public BattlePlace? Place { get; set; }

    /// <summary>The room its plate has beside its neighbours' (<see cref="BattlePlaces.RoomOf"/>).</summary>
    public float Room { get; set; } = float.PositiveInfinity;

    /// <summary>The HP and Mana its bars show: behind the battle while beats are left.</summary>
    public double Hp { get; set; } = fighter.Sheet.Hp;
    public double Mana { get; set; } = fighter.Sheet.Mana;

    /// <summary>It joined, but the beat that brings it is still to come.</summary>
    public bool Awaited { get; set; }

    /// <summary>It was seen to fall.</summary>
    public bool Fallen { get; set; }

    /// <summary>Seconds of the stage's clock until it may fade away (<see cref="BeatTimes.Fades"/>); none: it stays.</summary>
    public double? Leaves { get; set; }

    /// <summary>What the element was written with last.</summary>
    public string Name { get; set; } = fighter.Name;
    public string Statuses { get; set; } = "";

    public UiElement Part(string name) => element.Descendants().First(part => part.HasClass(name));
}

/// <summary>
/// The battlefield (GM5 step C4; Docs/Game/Combat.md, "How it works"; the old <c>battle-stage.js</c>): the fighters at their
/// places (<see cref="BattlePlaces"/>) with their plates, what the rules reported played as beats
/// (<see cref="BattleShow"/>), the numbers that float up, the banners; their figures are <see cref="StageFigures"/>'.
/// <see cref="Render"/> writes the battle as it is; the bars, who has fallen and who has come follow the beats, and are the
/// battle's own once nothing is left to show.
/// </summary>
sealed class BattleStage : IUiFrameClient
{
    /// <summary>How far to the side of a head a number floats at most, both ways together, px (<c>floatText</c>).</summary>
    const float Spread = 26;

    /// <summary>Where the numbers start, in the box of <see cref="BattlePlaces.Figure"/> (the drawn human's <c>top</c>), and px above it.</summary>
    static readonly Vector2 Head = new(31.72f, 6);
    const float Above = 6;

    /// <summary>How much of the way in depth whoever strikes from near goes (the old <c>strike</c>).</summary>
    const float InDepth = .85f;

    /// <summary>
    /// How far from a foe's feet a blow from near is struck, metres for the average man: where the hand or the tip of a sword is
    /// when the clip's blow lands (.93, 1.28 and 1.7), less what a body is deep. (The old stage's cards stood nearer: their
    /// weapons were drawn over the foe.) A spear in both hands reaches farther than a sword: its point is 2.1 m ahead.
    /// </summary>
    internal static float ReachOf(string attack) => attack switch { "punch" => .75f, "stab" => 1, WeaponMoves.BothHandsThrust => 2.1f, _ => 1.35f };

    /// <summary>A number is taken away after so many milliseconds if its animation doesn't end.</summary>
    const double FloatsAtMost = 2600;

    readonly UiDocument _document;
    readonly UiElement _stage, _field, _fx, _banner;
    readonly Dictionary<string, StageActor> _actors = [];
    // Who is fading away now, all at once, and since when.
    readonly List<string> _fading = [];
    double _faded;
    // What only the show draws for: the battle's own draws are the rules' (GM5-P3).
    readonly System.Random _random;
    Battle? _battle;
    bool _shown;
    // Something was shown at once: the figures haven't moved to where it put them.
    bool _skipped;
    int _bannerTimer;

    public BattleStage(UiDocument document, int seed = 0)
    {
        _document = document;
        _random = new(seed);
        SizeOf = fighter => Figures?.SizeOf(fighter) ?? 1;
        UiElement Q(string id) => document.QuerySelector(id) ?? throw new InvalidOperationException($"the battle's page has no {id}");
        _stage = Q("#battle-stage");
        _field = Q("#battle-field");
        _fx = Q("#battle-fx");
        _banner = Q("#battle-banner");
        Show = new(Pace) { Distance = beat => DistanceOf(beat), Rising = fighter => Figures?.ReadyIn(fighter) ?? 0, Waits = beat => Figures?.MakeReady(beat) ?? 0 };
        Show.Cued += Cued;
        Show.Rested += () =>
        {
            Settle();
            Rested?.Invoke();
        };
        new UiResizeObserver(document, _ => Place()).Observe(_stage);
    }

    /// <summary>How fast everything goes (the settings, C5).</summary>
    public StagePace Pace { get; } = new();

    /// <summary>What is played; its <see cref="BattleShow.Cued"/> tells the effects and the sounds what happens now.</summary>
    public BattleShow Show { get; }

    /// <summary>The figures; none without a window.</summary>
    public StageFigures? Figures { get; set; }

    /// <summary>How large a fighter is beside the average man, which its place and the plates' go by: its figure's; a man's without one.</summary>
    public Func<string, float> SizeOf { get; set; }

    /// <summary>The open character's own look (<c>look.hero</c>).</summary>
    public Func<LookHero?>? HeroLook { get; set; }

    /// <summary>Whether everything the rules reported was shown.</summary>
    public bool Idle => !Show.Busy;

    /// <summary>All of it was shown now.</summary>
    public event Action? Rested;

    /// <summary>Whether nothing is animated: every beat is over at once and only its numbers show.</summary>
    public bool Instant => Pace.Fast || Unmoved;

    /// <summary>Whether nothing moves at all, not even whoever stands and breathes (the old page without combat animations).</summary>
    public bool Unmoved => Pace.Still || _document.Styles.Environment.ReducedMotion;

    /// <summary>Whether what happens is played at all: the page shows, and animated.</summary>
    public bool Plays => _shown && !Instant;

    /// <summary>The battle that is shown.</summary>
    internal Battle? Fought => _battle;

    /// <summary>The fighters on the stage.</summary>
    public IReadOnlyDictionary<string, StageActor> Actors => _actors;

    /// <summary>What the rules reported, to be played; followed by <see cref="Render"/>, which shows what it made of the battle.</summary>
    public void Report(Battle battle, IReadOnlyList<BattleEvent> events)
    {
        if (_shown)
            Show.Add(BattleBeat.Of(battle, events, Figures?.Plays(WeaponMoves.BothHandsThrust) == true, Figures?.Plays(BattleFigure.GetsUp) == true));
    }

    /// <summary>The page's own style for a battle at once (<c>is-instant</c>) follows <see cref="Pace"/>.</summary>
    public void ShowPace() => _stage.ToggleClass("is-instant", Instant);

    /// <summary>The page shows (<see cref="Render"/> follows).</summary>
    public void Open()
    {
        if (_shown)
            return;
        (_shown, _skipped) = (true, true);
        _document.AddFrameClient(this);
    }

    /// <summary>The page is hidden: what is left isn't shown any more. The fighters are the battle's again when it opens.</summary>
    public void Close()
    {
        if (!_shown)
            return;
        _shown = false;
        _document.RemoveFrameClient(this);
        Markup.SetInnerHtml(_fx, "");
        EndBanner();
        foreach (var gone in _actors.Values.Where(actor => actor.Leaves is not null).ToList())
            Remove(gone);
        Figures?.Effects.Hide();
        Show.Clear();
    }

    /// <summary>The battle was left: nobody is on the stage.</summary>
    public void Clear()
    {
        foreach (var actor in _actors.Values.ToList())
            Remove(actor);
        Figures?.Clear();
        _stage.RemoveClass("has-figures");
        _battle = null;
    }

    // ---------- The battle as it is ----------

    // A fighter has its place while it stands; a hero and an enemy keep theirs when they fall, as on the old stage. A summon
    // that fell or went home leaves its place to the others once it is gone.
    bool HasPlace(Fighter fighter) => fighter.Alive || fighter.SummonedBy is null || _actors.ContainsKey(fighter.Id);

    // Who is to be seen: whoever stands, heroes where they fell; the others until they are gone.
    static bool Stands(Fighter fighter) => fighter.Alive || fighter.IsHero;

    /// <summary>Writes the fighters as the battle has them; <paramref name="target"/>: the player's choice.</summary>
    public void Render(Battle battle, Fighter? target, Fighter? current)
    {
        if (!_shown)
            return;
        _battle = battle;
        ShowPace();
        foreach (var fighter in battle.Fighters.OrderBy(fighter => fighter.Side))
            if (Stands(fighter) && !_actors.ContainsKey(fighter.Id))
                Add(battle, fighter);
        Figures?.Mark(current?.Id, target?.Id);
        foreach (var actor in _actors.Values)
        {
            var (fighter, element) = (actor.Fighter, actor.Element);
            element.ToggleClass("is-current", fighter == current);
            element.ToggleClass("is-targeted", fighter == target);
            element.ToggleClass("is-summoned", fighter.SummonedBy is not null);
            element.ToggleClass("is-unique", fighter.Traits.Boss);
            element.ToggleClass("is-sparkling", fighter.Traits.Sparkling);
            element.ToggleClass("is-stunned", fighter.Stunned);
            element.ToggleAttribute("disabled", battle.Outcome is not null || !fighter.Alive);
            element.SetAttribute("aria-pressed", fighter == target ? "true" : "false");
            // It has a number once another of its name has come (GM5-133).
            if (actor.Name != fighter.Name)
            {
                actor.Name = fighter.Name;
                element.SetAttribute("title", actor.Name);
                actor.Part("battle-actor-name").TextContent = actor.Name;
            }
            element.SetAttribute("aria-label", (battle.Outcome is null && fighter.Alive ? "Target " : "") + fighter.Name
                + (actor.Ally ? $", {fighter.Sheet.Hp} of {SheetTexts.Number(fighter.MaxHp ?? 1)} HP, {fighter.Sheet.Mana} of {SheetTexts.Number(fighter.MaxMana ?? 1)} Mana" : "") + (fighter.Alive ? "" : ", fallen"));
            var statuses = BattleMarkup.Statuses(fighter, fighter == current, Figures?.Effects);
            if (actor.Statuses != statuses)
                Markup.SetInnerHtml(actor.Part("battle-actor-status"), actor.Statuses = statuses);
        }
        // (What was reported is played, or shown at once, from the next frame.)
        if (Idle)
            Settle();
        else
            Place();
    }

    void Add(Battle battle, Fighter fighter)
    {
        var actor = new StageActor(fighter, Markup.Element(BattleMarkup.Actor(fighter))) { Awaited = Show.Brings(fighter.Id) };
        actor.Element.ToggleClass("is-spawning", actor.Awaited);
        _actors.Add(fighter.Id, actor);
        _field.Append(actor.Element);
        Bars(actor);
        Figures?.Add(battle, fighter, HeroLook?.Invoke());
        if (Figures?.Of(fighter.Id) is { } figure)
        {
            figure.Hidden = actor.Awaited;
            Figures.Effects.Come(fighter, Unmoved);
            Show.Times = Figures.Times!;
            _stage.AddClass("has-figures");
        }
    }

    void Remove(StageActor actor)
    {
        actor.Element.Remove();
        _actors.Remove(actor.Id);
        _fading.Remove(actor.Id);
        Figures?.Remove(actor.Id);
    }

    // Nothing is left to show: the bars, who fell and who came are the battle's.
    void Settle()
    {
        foreach (var actor in _actors.Values.ToList())
        {
            if (!Stands(actor.Fighter))
            {
                // Whoever is on the way out is seen to go.
                if (actor.Leaves is null)
                    Remove(actor);
                continue;
            }
            Come(actor);
            actor.Leaves = null;
            (actor.Hp, actor.Mana) = (actor.Fighter.Sheet.Hp, actor.Fighter.Sheet.Mana);
            Bars(actor);
            Fall(actor, !actor.Fighter.Alive);
        }
        Place();
        if (_battle is { } battle)
        {
            Figures?.Settle(battle, still: _skipped || Instant);
            Figures?.Effects.Settle(Unmoved);
        }
        _skipped = false;
    }

    static void Bars(StageActor actor)
    {
        var bar = actor.Part("hp");
        var share = Math.Clamp(actor.Hp / Math.Max(1, actor.Fighter.MaxHp ?? 1), 0, 1);
        bar.ToggleClass("is-low", share <= .3);
        Fill(bar, share);
        if (actor.Ally)
            Fill(actor.Part("mp"), Math.Clamp(actor.Mana / Math.Max(1, actor.Fighter.MaxMana ?? 1), 0, 1));
    }

    static void Fill(UiElement bar, double share) => bar.ElementChildren.First().SetStyle("transform", $"scaleX({SheetTexts.Number(share)})");

    static void Fall(StageActor actor, bool fallen)
    {
        actor.Fallen = fallen;
        actor.Element.ToggleClass("is-fallen", fallen);
    }

    static void Come(StageActor actor)
    {
        actor.Awaited = false;
        actor.Element.RemoveClass("is-spawning");
    }

    /// <summary>Every fighter at its place, by the stage's size.</summary>
    void Place()
    {
        if (!_shown || _battle is not { } battle)
            return;
        _document.UpdateLayout();
        float width = _stage.ClientWidth, height = _stage.ClientHeight;
        if (width <= 0 || height <= 0)
            return;
        var compact = width < BattlePlaces.CompactBelow;
        _stage.ToggleClass("is-compact", compact);
        _stage.SetStyle("--turn-width", $"{(compact ? BattlePlaces.CompactTurnWidth : BattlePlaces.TurnWidth)}px");
        Figures?.Fit(width, height);
        foreach (var side in new[] { BattleSide.Party, BattleSide.Enemies })
        {
            var there = battle.Fighters.Where(fighter => fighter.Side == side && HasPlace(fighter)).ToList();
            var places = BattlePlaces.Of(side, [.. there.Select(fighter => SizeOf(fighter.Id))], width, height);
            var room = BattlePlaces.RoomOf(there.Count, width);
            for (var i = 0; i < there.Count; i++)
            {
                if (!_actors.TryGetValue(there[i].Id, out var actor))
                    continue;
                if (actor.Room != room)
                {
                    actor.Room = room;
                    // Where the plates would lie over each other, only some show their names (GM5-87; battle.css).
                    var crowded = room < BattlePlaces.Plate;
                    actor.Element.ToggleClass("is-crowded", crowded);
                    actor.Element.SetStyle("--plate-room", crowded ? SheetTexts.Number(Math.Round(room, 1)) + "px" : null);
                }
                if (actor.Place != places[i])
                {
                    var place = places[i];
                    Figures?.Stand(actor.Id, place, glides: actor.Place is not null && !Instant);
                    actor.Place = place;
                    foreach (var (name, value) in new[] { ("left", place.Left), ("top", place.Top), ("width", place.Width), ("height", place.Height), ("--feet-x", place.Feet.X), ("--feet-y", place.Feet.Y) })
                        actor.Element.SetStyle(name, SheetTexts.Number(Math.Round(value, 3)) + "px");
                    actor.Element.SetStyle("--sprite-scale", SheetTexts.Number(Math.Round(place.Scale, 4)));
                    actor.Element.SetStyle("--depth", SheetTexts.Number(place.Depth));
                }
            }
        }
    }

    double DistanceOf(BattleBeat beat) => WayOf(beat).Between.Length();

    /// <summary>
    /// The way of an attack, px of the stage: from its fighter's place to its foe's; as far as whoever strikes from near goes of
    /// it (up to where its weapon reaches the foe, and a little less than all of it in depth); and where the foe is from there.
    /// </summary>
    public (Vector2 Between, Vector2 Goes, Vector2 Seen) WayOf(BattleBeat beat)
    {
        if (beat is not { Fighter: { } fighter, Aim: { } foe } || fighter == foe
            || _actors.GetValueOrDefault(fighter)?.Place is not { } from || _actors.GetValueOrDefault(foe)?.Place is not { } to)
            return default;
        var way = to.Ground - from.Ground;
        if (beat.Ranged || beat.Moves is not { } moves)
            return (way, Vector2.Zero, way);
        var goes = StandsAt(from.Ground, from.Scale, to.Ground, ReachOf(moves.Attack)) - from.Ground;
        return (way, goes, way - goes);
    }

    /// <summary>Where whoever has its place at <paramref name="from"/> stands to strike whoever has it at <paramref name="to"/> with what reaches <paramref name="reach"/> metres, px.</summary>
    internal static Vector2 StandsAt(Vector2 from, float scale, Vector2 to, float reach)
    {
        var way = to - from;
        return from + new Vector2(way.X - (way.X < 0 ? -1 : 1) * reach * BattleView.Metre * scale, way.Y * InDepth);
    }

    // ---------- The show ----------

    void IUiFrameClient.AdvanceFrame(double seconds)
    {
        // (A heavy blow holds the stage for a moment.)
        if (Figures is { } held)
            seconds = held.Effects.Held(seconds * Pace.Rate) / Pace.Rate;
        if (Plays)
            Show.Advance(seconds);
        else
            Show.Skip();
        Go(seconds * Pace.Rate);
        Figures?.Effects.Fade(_fading, Unmoved);
        Figures?.Effects.Advance(seconds * Pace.Rate, Unmoved);
        Figures?.Advance(Unmoved ? 0 : seconds);
        Figures?.Fade(_fading, 1 - _faded / BeatTimes.Fades);
    }

    void IUiFrameClient.DispatchFrameEvents(UiEventLoop loop) => Figures?.Dispatch(loop);

    // Whoever lay long enough, or went home, fades away: those who are due together, whoever is due meanwhile after them.
    void Go(double seconds)
    {
        foreach (var actor in _actors.Values)
            if (actor.Leaves is { } left)
                actor.Leaves = Math.Max(0, left - seconds);
        if (_fading.Count > 0 && (_faded += seconds) >= BeatTimes.Fades)
        {
            foreach (var gone in _fading.ToList())
                Remove(_actors[gone]);
            // The others take a summon's place.
            Place();
        }
        if (_fading.Count > 0)
            return;
        _faded = 0;
        foreach (var actor in _actors.Values)
            if (actor.Leaves <= 0)
                _fading.Add(actor.Id);
    }

    void Cued(BattleBeat beat, Cue cue, bool skipped)
    {
        if (skipped)
            _skipped = true;
        else
            Figures?.Cued(beat, cue, this);
        Figures?.Effects.Cued(beat, cue, this, skipped);
        if (cue.Kind != CueKind.Shows)
            return;
        var part = beat.Parts[cue.Part];
        // A critical blow's own damage is the first its foe loses.
        var critical = part.Blow is StrikeLanded { Critical: true } landed ? landed.Target : null;
        foreach (var e in part.Events)
        {
            var hits = e is HpLost { Amount: > 0 } lost && lost.Fighter == critical;
            Seen(e, hits, skipped);
            if (hits)
                critical = null;
        }
        if (!skipped)
            Banner(beat);
    }

    // One thing that happened, on whom it happened to.
    void Seen(BattleEvent e, bool critical, bool skipped)
    {
        if (e is HpLost or HpRestored or ManaLost or ManaRestored && _actors.GetValueOrDefault(WhoseIs(e)) is { } changed)
        {
            switch (e)
            {
                case HpLost lost:
                    changed.Hp -= lost.Amount;
                    break;
                case HpRestored got:
                    changed.Hp += got.Amount;
                    break;
                case ManaLost lost:
                    changed.Mana -= lost.Amount;
                    break;
                case ManaRestored got:
                    changed.Mana += got.Amount;
                    break;
            }
            Bars(changed);
        }
        if (StageSign.Of(e, critical, _actors.GetValueOrDefault(WhoseIs(e))?.Ally ?? true) is { } sign)
            Float(sign, skipped);
        switch (e)
        {
            case Summoned came when _actors.TryGetValue(came.Fighter, out var actor):
                Come(actor);
                break;
            case RoseAgain rose when _actors.TryGetValue(rose.Fighter, out var actor):
                Log.Info("Stage", $"rises again: {actor.Fighter.Name}");
                actor.Hp = rose.Hp;
                actor.Leaves = null;
                _fading.Remove(actor.Id);
                Bars(actor);
                Fall(actor, false);
                break;
            case Fell fell when _actors.TryGetValue(fell.Fighter, out var actor):
                Log.Info("Stage", $"falls: {actor.Fighter.Name}");
                Fall(actor, true);
                if (!skipped && !actor.Fighter.IsHero)
                    actor.Leaves = Show.Times.At("death", "down") + BeatTimes.Lies;
                break;
            case WentHome went when _actors.TryGetValue(went.Fighter, out var actor) && !skipped:
                actor.Leaves = 0;
                break;
        }
    }

    static string WhoseIs(BattleEvent e) => e switch
    {
        HpLost lost => lost.Fighter,
        HpRestored got => got.Fighter,
        ManaLost lost => lost.Fighter,
        ManaRestored got => got.Fighter,
        _ => "",
    };

    /// <summary>
    /// A number or a word floats up over a fighter, wherever its body is now (GM5-173): over whoever struck and is hurt beside its
    /// foe, or stands behind its place after a leap. (On the old stage it was over its place.) It stays where it began.
    /// <paramref name="skipped"/>: nobody is on the way any more.
    /// </summary>
    internal void Float(StageSign sign, bool skipped)
    {
        if (_actors.GetValueOrDefault(sign.Fighter) is not { Place: { } place } actor)
            return;
        var element = _document.CreateElement("span");
        element.ClassName = "battle-float float-" + sign.Look;
        element.TextContent = sign.Text;
        var at = HeadOf(actor, place) + (Figures?.FeetOf(sign.Fighter, skipped) - place.Ground ?? Vector2.Zero) + new Vector2((_random.NextSingle() - .5f) * Spread, -Above);
        element.SetStyle("left", SheetTexts.Number(Math.Round(at.X, 3)) + "px");
        element.SetStyle("top", SheetTexts.Number(Math.Round(at.Y, 3)) + "px");
        _fx.Append(element);
        element.AddEventListener("animationend", _ => element.Remove());
        _document.SetTimeout(element.Remove, FloatsAtMost);
    }

    static Vector2 HeadOf(StageActor actor, BattlePlace place) =>
        new(place.Left + (actor.Ally ? Head.X : BattlePlaces.Figure.Width - Head.X) * place.Scale, place.Top + Head.Y * place.Scale);

    // A hero's turn, and the end.
    void Banner(BattleBeat beat)
    {
        var (text, look) = beat.Opening switch
        {
            TurnBegan began when _battle?.Find(began.Fighter) is { IsHero: true } hero => (BattleTexts.Banner(hero), "is-ally"),
            BattleEnded { Outcome: BattleOutcome.Victory } => ("Victory", "is-victory"),
            BattleEnded { Outcome: BattleOutcome.Defeat } => ("Defeat", "is-defeat"),
            BattleEnded => ("Escaped", ""),
            _ => ("", ""),
        };
        if (text.Length == 0)
            return;
        EndBanner();
        // Its animation starts anew also if it showed the same.
        _document.UpdateLayout();
        _banner.TextContent = text;
        _banner.ClassName = $"battle-banner is-showing {look}".TrimEnd();
        _bannerTimer = _document.SetTimeout(EndBanner, BeatTimes.Banner / Pace.Rate * 1000);
    }

    void EndBanner()
    {
        _document.ClearTimeout(_bannerTimer);
        _banner.ClassName = "battle-banner";
    }
}
