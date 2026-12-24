using System.Numerics;
using Statventure.Game.Data.Battles;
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

    /// <summary>The HP and Mana its bars show: behind the battle while beats are left.</summary>
    public double Hp { get; set; } = fighter.Sheet.Hp;
    public double Mana { get; set; } = fighter.Sheet.Mana;

    /// <summary>It joined, but the beat that brings it is still to come.</summary>
    public bool Awaited { get; set; }

    /// <summary>It was seen to fall.</summary>
    public bool Fallen { get; set; }

    /// <summary>Seconds of the stage's clock until it is taken away; none: it stays.</summary>
    public double? Leaves { get; set; }

    /// <summary>What the element was written with last.</summary>
    public string Statuses { get; set; } = "";

    public UiElement Part(string name) => element.Descendants().First(part => part.HasClass(name));
}

/// <summary>
/// The battlefield (GM5 step C4; Docs/Game/Combat.md, "How it works"; the old <c>battle-stage.js</c>): the fighters at their
/// places (<see cref="BattlePlaces"/>) with their plates, what the rules reported played as beats
/// (<see cref="BattleShow"/>), the numbers that float up, the banners. <see cref="Render"/> writes the battle as it is; the
/// bars, who has fallen and who has come follow the beats, and are the battle's own once nothing is left to show.
/// </summary>
sealed class BattleStage : IUiFrameClient
{
    /// <summary>How far to the side of a head a number floats at most, both ways together, px (<c>floatText</c>).</summary>
    const float Spread = 26;

    /// <summary>Where the numbers start, in the box of <see cref="BattlePlaces.Figure"/> (the drawn human's <c>top</c>), and px above it.</summary>
    static readonly Vector2 Head = new(31.72f, 6);
    const float Above = 6;

    /// <summary>A number is taken away after so many milliseconds if its animation doesn't end.</summary>
    const double FloatsAtMost = 2600;

    readonly UiDocument _document;
    readonly UiElement _stage, _field, _fx, _banner;
    readonly Dictionary<string, StageActor> _actors = [];
    // What only the show draws for: the battle's own draws are the rules' (GM5-P3).
    readonly System.Random _random;
    Battle? _battle;
    bool _shown;
    int _bannerTimer;

    public BattleStage(UiDocument document, int seed = 0)
    {
        _document = document;
        _random = new(seed);
        UiElement Q(string id) => document.QuerySelector(id) ?? throw new InvalidOperationException($"the battle's page has no {id}");
        _stage = Q("#battle-stage");
        _field = Q("#battle-field");
        _fx = Q("#battle-fx");
        _banner = Q("#battle-banner");
        Show = new(Pace) { Distance = beat => DistanceOf(beat) };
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

    /// <summary>Whether everything the rules reported was shown.</summary>
    public bool Idle => !Show.Busy;

    /// <summary>All of it was shown now.</summary>
    public event Action? Rested;

    /// <summary>Whether nothing is animated: every beat is over at once and only its numbers show.</summary>
    public bool Instant => Pace.Fast || Pace.Still || _document.Styles.Environment.ReducedMotion;

    /// <summary>Whether what happens is played at all: the page shows, and animated.</summary>
    public bool Plays => _shown && !Instant;

    /// <summary>The fighters on the stage.</summary>
    public IReadOnlyDictionary<string, StageActor> Actors => _actors;

    /// <summary>What the rules reported, to be played; followed by <see cref="Render"/>, which shows what it made of the battle.</summary>
    public void Report(Battle battle, IReadOnlyList<BattleEvent> events)
    {
        if (_shown)
            Show.Add(BattleBeat.Of(battle, events));
    }

    /// <summary>The page shows (<see cref="Render"/> follows).</summary>
    public void Open()
    {
        if (_shown)
            return;
        _shown = true;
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
        Show.Clear();
    }

    /// <summary>The battle was left: nobody is on the stage.</summary>
    public void Clear()
    {
        foreach (var actor in _actors.Values.ToList())
            Remove(actor);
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
        if (_battle != battle)
            Clear();
        _battle = battle;
        _stage.ToggleClass("is-instant", Instant);
        foreach (var fighter in battle.Fighters.OrderBy(fighter => fighter.Side))
            if (Stands(fighter) && !_actors.ContainsKey(fighter.Id))
                Add(fighter);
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
            element.SetAttribute("aria-label", (battle.Outcome is null && fighter.Alive ? "Target " : "") + fighter.Name
                + (actor.Ally ? $", {fighter.Sheet.Hp} of {SheetTexts.Number(fighter.MaxHp ?? 1)} HP, {fighter.Sheet.Mana} of {SheetTexts.Number(fighter.MaxMana ?? 1)} Mana" : "") + (fighter.Alive ? "" : ", fallen"));
            var statuses = BattleMarkup.Statuses(fighter, fighter == current);
            if (actor.Statuses != statuses)
                Markup.SetInnerHtml(actor.Part("battle-actor-status"), actor.Statuses = statuses);
        }
        // (What was reported is played, or shown at once, from the next frame.)
        if (Idle)
            Settle();
        else
            Place();
    }

    void Add(Fighter fighter)
    {
        var actor = new StageActor(fighter, Markup.Element(BattleMarkup.Actor(fighter))) { Awaited = Show.Brings(fighter.Id) };
        actor.Element.ToggleClass("is-spawning", actor.Awaited);
        _actors.Add(fighter.Id, actor);
        _field.Append(actor.Element);
        Bars(actor);
    }

    void Remove(StageActor actor)
    {
        actor.Element.Remove();
        _actors.Remove(actor.Id);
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
        foreach (var side in new[] { BattleSide.Party, BattleSide.Enemies })
        {
            var there = battle.Fighters.Where(fighter => fighter.Side == side && HasPlace(fighter)).ToList();
            var places = BattlePlaces.Of(side, [.. there.Select(_ => 1f)], width, height);
            for (var i = 0; i < there.Count; i++)
                if (_actors.TryGetValue(there[i].Id, out var actor) && actor.Place != places[i])
                {
                    var place = places[i];
                    actor.Place = place;
                    foreach (var (name, value) in new[] { ("left", place.Left), ("top", place.Top), ("width", place.Width), ("height", place.Height), ("--feet-x", place.Feet.X), ("--feet-y", place.Feet.Y) })
                        actor.Element.SetStyle(name, SheetTexts.Number(Math.Round(value, 3)) + "px");
                    actor.Element.SetStyle("--sprite-scale", SheetTexts.Number(Math.Round(place.Scale, 4)));
                    actor.Element.SetStyle("--depth", SheetTexts.Number(place.Depth));
                }
        }
    }

    double DistanceOf(BattleBeat beat) =>
        beat is { Fighter: { } who, Target: { } whom } && _actors.GetValueOrDefault(who)?.Place is { } from && _actors.GetValueOrDefault(whom)?.Place is { } to
            ? Vector2.Distance(from.Ground, to.Ground) : 0;

    // ---------- The show ----------

    void IUiFrameClient.AdvanceFrame(double seconds)
    {
        if (Plays)
            Show.Advance(seconds);
        else
            Show.Skip();
        var gone = false;
        foreach (var actor in _actors.Values)
            if (actor.Leaves is { } left)
            {
                actor.Leaves = left - seconds * Pace.Rate;
                gone |= actor.Leaves <= 0;
            }
        if (gone)
            TakeAway();
    }

    void IUiFrameClient.DispatchFrameEvents(UiEventLoop loop)
    {
    }

    // Whoever lay long enough, or went home: the others take a summon's place.
    void TakeAway()
    {
        foreach (var actor in _actors.Values.Where(actor => actor.Leaves <= 0).ToList())
            Remove(actor);
        Place();
    }

    void Cued(BattleBeat beat, Cue cue, bool skipped)
    {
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
            Float(sign);
        switch (e)
        {
            case Summoned came when _actors.TryGetValue(came.Fighter, out var actor):
                Come(actor);
                break;
            case RoseAgain rose when _actors.TryGetValue(rose.Fighter, out var actor):
                actor.Hp = rose.Hp;
                actor.Leaves = null;
                Bars(actor);
                Fall(actor, false);
                break;
            case Fell fell when _actors.TryGetValue(fell.Fighter, out var actor):
                Fall(actor, true);
                if (!skipped && !actor.Fighter.IsHero)
                    actor.Leaves = Show.Times.At("death", "down") + BeatTimes.Lies + BeatTimes.Fades;
                break;
            case WentHome went when _actors.TryGetValue(went.Fighter, out var actor) && !skipped:
                actor.Leaves = BeatTimes.Appear;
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

    void Float(StageSign sign)
    {
        if (_actors.GetValueOrDefault(sign.Fighter) is not { Place: { } place } actor)
            return;
        var element = _document.CreateElement("span");
        element.ClassName = "battle-float float-" + sign.Look;
        element.TextContent = sign.Text;
        var at = HeadOf(actor, place) + new Vector2((_random.NextSingle() - .5f) * Spread, -Above);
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
        _bannerTimer = _document.SetTimeout(EndBanner, (look is "is-victory" or "is-defeat" ? BeatTimes.LastBanner : BeatTimes.Banner) / Pace.Rate * 1000);
    }

    void EndBanner()
    {
        _document.ClearTimeout(_bannerTimer);
        _banner.ClassName = "battle-banner";
    }
}
