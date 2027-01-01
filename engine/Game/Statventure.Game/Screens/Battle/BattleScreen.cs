using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Races;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Session;
using Statventure.Game.Settings;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>
/// The battle's screen (GM5 step C2; Docs/Game/Combat.md, "How it works"): the old stage view (GM5-1) over the open
/// character's battle (<see cref="GameSession.Battle"/>). Whoever starts a battle hands it to
/// <see cref="GameSession.EnterBattle"/>; this screen shows it, begins it, and plays it to its end, and opens again the one the character's
/// save has (GM5-2). The rules decide
/// everything (<see cref="Data.Battles.Battle"/>) and are always ahead of what is shown: an action has happened, and the
/// hero is saved, before the page is written anew, so the page may be left, closed or skipped at any moment.
/// <para><b>What the player does:</b> press a fighter or a card to choose the target; Attack, Guard, Evade, Meditate, Run and
/// End turn; the pickers for spells (empty until GM7) and items. What can't be done is grey and says why in a tooltip
/// (GM5-19). Whoever isn't one of the party's heroes acts by itself (<see cref="Mind"/>), a moment after the other,
/// whatever the player looks at (GM5-51), up to the next moment that needs them. Then the sheet's button calls them back
/// (GM5-53, <see cref="BattleTexts.Call"/>); the question's and the result's windows open only over this page, with no other open.</para>
/// <para><b>The stage</b> (<see cref="BattleStage"/>, step C4) shows what happened after the fact, one beat after another; the next
/// enemy's action and the windows wait until it rests. Its log (<see cref="BattleLog"/>, step C3) tells each part as it is shown.
/// How fast it all goes is the settings' (step C5, <see cref="ApplyPace"/>), "Speed up" the stage's own button.
/// <b>For the next steps:</b> <see cref="Happened"/> tells what the rules reported, in order; the show's
/// <see cref="BattleShow.Cued"/> is the effects' and the sounds' (D1–D5). The windows are in BattleScreen.Windows.cs.</para>
/// </summary>
public sealed partial class BattleScreen : IGameScreen
{
    /// <summary>The screen's own sheet (<c>Assets/UI/styles/battle.css</c>).</summary>
    public const string Stylesheet = "ui/styles/battle";

    /// <summary>The command that shows the battle again from the sheet ("Return to combat").</summary>
    public const string OpenCommand = "open-battle";

    /// <summary>The command that opens Dev Mode's combat test.</summary>
    public const string SetupCommand = "open-battle-setup";

    /// <summary>The body's class while the battle shows: the sheet's page is hidden by it (game.css).</summary>
    public const string ViewClass = "in-combat-view";

    /// <summary>The body's class without combat animations: nothing of the battle's page and windows moves by it (game.css).</summary>
    public const string StillClass = "combat-animations-off";

    GameParts? _parts;
    UiDocument? _document;
    UiElement? _view, _turns, _party;
    BattleLog? _log;
    // Beside the header while the battle has a weather (GM5-154).
    UiElement? _weather;
    // The bar's button that had the focus as it greyed out (GM5-73).
    UiElement? _greyed;
    BattleStage? _stage;
    readonly Dictionary<string, UiElement> _cards = [];
    readonly Dictionary<UiElement, string> _written = [];
    string? _target, _acting;
    double? _escapeChance;
    // Whether the turn began with what happened last.
    bool _begins;
    int _timer;

    /// <summary>What the rules reported of the battle, in their order, as soon as it happened and before the page shows it.</summary>
    internal event Action<Battle, IReadOnlyList<BattleEvent>>? Happened;

    /// <summary>The battlefield.</summary>
    internal BattleStage Stage => _stage!;

    /// <summary>Whether the battle's page shows.</summary>
    public bool Showing => _view is { Hidden: false };

    /// <summary>The stage's log.</summary>
    internal BattleLog StageLog => _log!;

    Battle? Now => _parts!.Session.Battle;

    public void Attach(GameParts parts)
    {
        _parts = parts;
        var ui = parts.Ui;
        ui.UseStylesheet(Stylesheet);
        var document = _document = ui.Document;
        document.Body.Append(_view = Markup.Element(BattleMarkup.View));
        _stage = new(document);
        _stage.HeroLook = () => parts.Session.Current?.Look;
        if (ui.Host is { } host)
            _stage.Figures = new(parts.Game.Gpu, host.Views, document, () => document.Files, _stage.Pace);
        _log = new(document, Q("#battle-stage"), () => Showing);
        _stage.Show.Cued += (beat, cue, _) =>
        {
            if (cue.Kind == CueKind.Shows)
                _log.Show(beat.Parts[cue.Part].Events);
        };
        _stage.Rested += GoOn;
        BattleSounds.Attach(document, _stage, id => Rules()?.Items.Get(id), ui.SoundNow, () => Showing);
        var field = Q("#battle-field");
        _turns = Q("#battle-turn-list");
        _party = Q("#combat-player");
        Q("#combat-sheet-button").AddEventListener("click", _ => ToSheet());
        foreach (var button in Q("#combat-actions").ElementChildren)
            button.AddEventListener("click", _ => Do(button.GetAttribute("data-action")!));
        field.AddEventListener("click", Choose);
        _party.AddEventListener("click", Choose);
        // A card is no button, so the keys of one are its own (combat.js 6965–6968).
        _party.AddEventListener("keydown", e =>
        {
            if (e is not UiKeyboardEvent { Key: "Enter" or " " })
                return;
            e.PreventDefault();
            Choose(e);
        });
        AttachWindows();
        Q("#battle-speed").AddEventListener("click", _ =>
            parts.Settings.BattleSpeed = parts.Settings.BattleSpeed == BattleSpeed.Instant ? BattleSpeed.Normal : BattleSpeed.Instant);
        ApplyPace();
        parts.Settings.Changed += key =>
        {
            if (key is not (SettingKey.BattlePace or SettingKey.CombatAnimations or SettingKey.BattleSpeed))
                return;
            ApplyPace();
            // An enemy that waits to act begins again, at the new pace.
            GoOn();
        };
        ui.Commands.Register(OpenCommand, _ => Show(), () => Now is not null);
        ui.Commands.Register(SetupCommand, _ => OpenSetup(), () => parts.Session.Current is not null && parts.Settings.DevMode);
        parts.Session.BattleChanged += Changed;
        parts.Session.Opened += Opened;
        parts.Session.Closed += Hide;
        // What waited for the last window to close.
        ui.Windows.Closed += _ =>
        {
            AskThePlayer();
            GiveFocusBack();
        };
    }

    // The settings' pace on the stage, and on its button.
    void ApplyPace()
    {
        var settings = _parts!.Settings;
        var fast = settings.BattleSpeed == BattleSpeed.Instant;
        var pace = _stage!.Pace;
        (pace.Slow, pace.Still, pace.Fast) = (settings.BattlePace == BattlePace.Slow, !settings.CombatAnimations, fast);
        _document!.Body.ToggleClass(StillClass, pace.Still);
        var button = Q("#battle-speed");
        button.ToggleClass("is-on", fast);
        button.SetAttribute("aria-pressed", fast ? "true" : "false");
        button.SetAttribute("title", fast ? "Speed up is on: animations are skipped" : "Speed up: skip battle animations");
        _stage.ShowPace();
    }

    UiElement Q(string selector) => _document!.QuerySelector(selector) ?? throw new InvalidOperationException($"the battle has no {selector}");

    /// <summary>The rules of a battle on the game's data (<see cref="GameSession.RulesOfBattles"/>); none without data, or when it can't be read.</summary>
    internal BattleRules? Rules()
    {
        if (_parts!.Session.RulesOfBattles() is { } rules)
            return rules;
        Log.Info("Battle", "the game's items or races can't be read: no battle can start");
        return null;
    }

    // ---------- The page ----------

    /// <summary>What the page shows beside the fighters, for a save.</summary>
    internal BattlePage Page => new() { Target = _target, EscapeChance = _escapeChance, Log = _log!.Lines, EndedIn = Now?.Outcome is null ? null : _acting };

    // A character was opened: back in the battle the save has. Where the rules can't be read, or while the hero isn't finished (a file
    // written by hand), it waits there; one there is no going on with goes (the session has looked at it already).
    void Opened()
    {
        var session = _parts!.Session;
        if (session.Current is { Battle: { } state } save && session.RulesOfBattles() is { } rules && !HeroFlow.Needs(save, rules.Sheets) && !Reopen(state))
            session.LeaveBattle();
    }

    /// <summary>
    /// The open character's battle again where their save left it; false: there is no going on with it, or none of its rules without
    /// the data. The player isn't told (as in the old game), the program's log is.
    /// </summary>
    internal bool Reopen(BattleState state)
    {
        var session = _parts!.Session;
        if (session.Current is not { } save || session.Battle is not null || Rules() is not { } rules)
            return false;
        var sheets = new Dictionary<string, ActorSheet> { [GameSession.HeroInBattle] = save.Hero };
        if (state.Corrected(rules, sheets) is not { } good || Battle.Open(rules, good, sheets, _parts.Random.Next) is not { } battle
            || battle.Find(GameSession.HeroInBattle) is not { IsHero: true })
        {
            Log.Info("Battle", $"{save.Name}'s battle can't go on: it is dropped");
            return false;
        }
        Log.Info("Battle", $"{save.Name} is back in the battle");
        session.EnterBattle(battle, good.Page);
        return true;
    }

    // A battle was entered: shown, and begun if it isn't yet; one opened again with what its page showed. Or left: the sheet again.
    void Changed()
    {
        if (Now is not { } battle)
        {
            Hide();
            return;
        }
        var page = _parts!.Session.BattlePage;
        (_target, _acting, _escapeChance) = (page.Target, battle.Current?.Id ?? page.EndedIn, page.EscapeChance);
        _log!.Fill(page.Log);
        Show();
        if (battle is { Current: null, Waiting: null, Outcome: null })
            Went(battle.Start());
        else
            GoOn();
    }

    /// <summary>Shows the battle in the sheet's place, every window closed, and asks what it wants to know (the old <c>switchView(true)</c>).</summary>
    void Show()
    {
        if (Showing)
            return;
        while (_parts!.Ui.Windows.CloseTop())
        {
        }
        _view!.Hidden = false;
        _stage!.Open();
        _document!.Body.AddClass(ViewClass);
        _document.ScrollTo(_document.Root, default, ScrollMode.Instant);
        Render();
        // The button that was pressed is gone with the sheet: the focus goes to the one that leads back.
        MoveFocus(Q("#combat-sheet-button"));
        AskThePlayer();
    }

    // From a page that is hidden now to what stands for it on the other.
    void MoveFocus(UiElement to)
    {
        if (_document!.FocusedElement is not null)
            to.Focus();
    }

    void Hide()
    {
        _view!.Hidden = true;
        _stage!.Close();
        _document!.Body.RemoveClass(ViewClass);
        CloseWindows();
        _log!.Hide();
        if (Now is not null)
            return;
        _document.ClearTimeout(_timer);
        Clear();
    }

    /// <summary>"Character sheet": the sheet, the battle going on behind it.</summary>
    void ToSheet()
    {
        Hide();
        _document!.ScrollTo(_document.Root, default, ScrollMode.Instant);
        if (_document.QuerySelector("#combat-view-toggle") is { } toggle)
            MoveFocus(toggle);
    }

    void Clear()
    {
        _stage!.Clear();
        foreach (var element in _cards.Values)
            element.Remove();
        _cards.Clear();
        _written.Clear();
        _greyed = null;
        _log!.Clear();
    }

    // ---------- What happens ----------

    // After everything the rules did: the hero saved, whoever listens told, the page written, and on once the stage has shown it.
    void Went(IReadOnlyList<BattleEvent> events)
    {
        var battle = Now!;
        if (events.OfType<EscapeTried>().LastOrDefault() is { } tried)
            _escapeChance = tried.Chance;
        if (events.OfType<TurnBegan>().LastOrDefault() is { } began)
            _acting = began.Fighter;
        _begins = events.Any(e => e is TurnBegan);
        // The lines wait for the stage. (Every action has a beat; a line of what has nothing to be seen comes with the next part shown.)
        _log!.Take(battle, events);
        _parts!.Session.SaveBattle(Page);
        Happened?.Invoke(battle, events);
        _stage!.Report(battle, events);
        if (battle.Outcome is not null)
            Log.Info("Battle", BattleTexts.Result(battle, _escapeChance));
        Render();
        GoOn();
    }

    /// <summary>
    /// What comes next once the stage has shown what happened: in a moment the next one's action, whatever the player looks at
    /// (GM5-51), or what needs the player.
    /// </summary>
    void GoOn()
    {
        _document!.ClearTimeout(_timer);
        if (!_stage!.Idle)
            return;
        // (Nobody's turn: the battle is over.)
        if (Now is { Waiting: null, Current.IsHero: false } battle)
            _timer = _document.SetTimeout(() => Went(Mind.Act(battle)), _stage.Pace.Pause(_begins, _stage.Plays));
        else
            AskThePlayer();
    }

    /// <summary>The question to a hero, the rewards or the result, once the player has seen what led to it, on this page with no window open (GM5-53).</summary>
    void AskThePlayer()
    {
        if (!Showing || Now is not { } battle || _parts!.Ui.Windows.Top is not null || !_stage!.Idle)
            return;
        if (battle.Waiting is { } reaction)
            Ask(reaction);
        else if (battle.Outcome == BattleOutcome.Victory)
            ShowRewards();
        else if (battle.Outcome is not null)
            ShowResult();
    }

    /// <summary>The hero or companion whose turn it is, if it is one's: the player moves them.</summary>
    static Fighter? Moved(Battle battle) => battle is { Waiting: null, Current: { IsHero: true } fighter } ? fighter : null;

    /// <summary>Why the player can't do anything now; none: it is one of their heroes' turn.</summary>
    static Refusal? NotNow(Battle battle) => Moved(battle) is not null ? null : battle.Waiting is null ? Refusal.NotItsTurn : Refusal.AnswerFirst;

    /// <summary>The target chosen, if it still stands, else the first enemy that does (the old <c>renderBattle</c>).</summary>
    Fighter? Target(Battle battle)
    {
        if (_target is null || battle.Find(_target) is not { Alive: true })
            _target = battle.Fighters.FirstOrDefault(fighter => fighter.Side == BattleSide.Enemies && fighter.Alive)?.Id;
        return _target is { } id ? battle.Find(id) : null;
    }

    void Choose(UiEvent e)
    {
        for (var element = e.Target; element is not null && element != _view; element = element.Parent)
            if (element.GetAttribute("data-combat-target") is { } id)
            {
                if (Now is { Outcome: null } battle && battle.Find(id) is { Alive: true })
                {
                    _target = id;
                    _parts!.Session.KeepPage(Page);
                    Render();
                }
                return;
            }
    }

    /// <summary>Why an action of the bar can't be done now, as its tooltip says it; none: it can.</summary>
    string? WhyNot(string action, Battle battle)
    {
        if (NotNow(battle) is { } notNow)
            return BattleTexts.Why(notNow, battle, 0, action);
        var fighter = battle.Current!;
        var (refusal, cost) = action switch
        {
            "attack" => (Target(battle) is { } target ? battle.WhyNotAttack(target) : Refusal.NoTarget, battle.LoadoutOf(fighter).Cost),
            "guard" => (battle.WhyNotGuard, Battle.StanceCost),
            "evade" => (battle.WhyNotEvade, Battle.StanceCost),
            "meditate" => (battle.WhyNotMeditate, Battle.MeditateCost),
            "run" => (battle.WhyNotRun, Battle.RunCost),
            _ => ((Refusal?)null, 0.0),
        };
        return refusal is { } why ? BattleTexts.Why(why, battle, cost, action) : null;
    }

    void Do(string action)
    {
        // A button that can't be pressed is grey, so what is asked for can be done.
        if (Now is not { } battle)
            return;
        Went(action switch
        {
            "attack" => battle.Attack(Target(battle)!),
            "guard" => battle.Guard(),
            "evade" => battle.Evade(),
            "meditate" => battle.Meditate(),
            "run" => battle.Run(),
            _ => battle.EndTurn(),
        });
    }

    // ---------- What the page shows ----------

    void Render()
    {
        if (!Showing || Now is not { } battle)
            return;
        var target = Target(battle);
        var current = battle.Current;
        Text("#combat-outcome", BattleTexts.Result(battle, _escapeChance));
        RenderWeather(battle);
        Q("#combat-sheet-button").ToggleClass("is-active", battle.Outcome is null);
        Text("#combat-turn-status", BattleTexts.Turn(battle, _escapeChance));

        _stage!.Render(battle, target, current);
        RenderParty(battle, target, current);
        // Over, nothing is forecast: only whose turn it ended in, as the old list.
        var turns = battle.Forecast(10);
        Write(_turns!, string.Concat((_acting is { } acting ? turns.Prepend(acting) : turns).Select((id, index) => BattleMarkup.Turn(battle.Find(id)!, index))));
        _stage.Figures?.ShowFaces(_view!.Descendants().Where(element => element.HasAttribute("data-face")));

        // The bar is the one's whose turn the player has, else the hero's.
        var moved = Moved(battle);
        var shown = moved ?? battle.Find(GameSession.HeroInBattle)!;
        var loadout = battle.LoadoutOf(shown);
        Text("#combat-ap", BattleTexts.Points(battle, current ?? shown));
        Text("#combat-equipped-weapon", BattleTexts.Weapons(loadout));
        foreach (var button in Q("#combat-actions").ElementChildren)
        {
            var action = button.GetAttribute("data-action")!;
            AllowInBar(button, WhyNot(action, battle));
            if (action == "attack")
                Write(button.ElementChildren.Last(), $"{loadout.Cost} AP");
        }
        foreach (var opener in new[] { "#combat-spell-button", "#combat-item-button" })
            AllowInBar(Q(opener), WhyNot("", battle));
        RenderPicker();
    }

    // The weather there is now: the place's own, one somebody set, or none (GM5-154).
    void RenderWeather(Battle battle)
    {
        if (battle.Weather is { } weather)
        {
            _weather ??= Markup.Element(BattleMarkup.Weather);
            if (_weather.Parent is null)
                Q(".combat-header").InsertBefore(_weather, Q("#combat-outcome"));
            Write(_weather, BattleMarkup.WeatherSays(weather, battle));
        }
        else if (_weather?.Parent is not null)
        {
            // (What goes can't keep the focus.)
            if (_weather.IsFocused)
                Q("#combat-sheet-button").Focus();
            _weather.Remove();
        }
    }

    // A button that greys out can't keep the focus. It has it again as soon as it can be pressed, unless something else has it by then.
    void AllowInBar(UiElement button, string? why)
    {
        if (why is not null && button.IsFocused)
            _greyed = button;
        Allow(button, why);
        if (button == _greyed)
            GiveFocusBack();
    }

    // Not behind a window: once it is closed.
    void GiveFocusBack()
    {
        if (_greyed is not { IsDisabled: false } button || _parts!.Ui.Windows.Top is not null)
            return;
        _greyed = null;
        if (_document!.FocusedElement is null)
            button.Focus();
    }

    // Grey with its reason, or neither.
    static void Allow(UiElement button, string? why)
    {
        button.ToggleAttribute("disabled", why is not null);
        if (why is null)
            button.RemoveAttribute("title");
        else
            button.SetAttribute("title", why);
    }

    void RenderParty(Battle battle, Fighter? target, Fighter? current)
    {
        // Whoever stands, and heroes where they fell; a summon that fell or went home has no card.
        var there = battle.Fighters.Where(fighter => fighter.Side == BattleSide.Party && (fighter.Alive || fighter.IsHero)).ToList();
        Keep(_cards, there, _party!, fighter =>
        {
            var card = Markup.Element("<article class=\"combatant combat-friendly-target\" role=\"button\" tabindex=\"0\"></article>");
            card.SetAttribute("data-combat-target", fighter.Id);
            return card;
        });
        foreach (var fighter in there)
        {
            var card = _cards[fighter.Id];
            card.SetAttribute("aria-label", "Target " + fighter.Name);
            card.ToggleClass("is-current", fighter == current);
            card.ToggleClass("is-targeted", fighter == target);
            card.SetAttribute("aria-pressed", fighter == target ? "true" : "false");
            Write(card, BattleMarkup.Card(fighter, battle));
        }
    }

    // One element for each fighter, kept from one writing to the next: a focused or pressed one stays so, and what moves can.
    void Keep(Dictionary<string, UiElement> elements, List<Fighter> there, UiElement parent, Func<Fighter, UiElement> make)
    {
        foreach (var gone in elements.Keys.Except(there.Select(fighter => fighter.Id)).ToList())
        {
            foreach (var part in elements[gone].Descendants().Prepend(elements[gone]))
                _written.Remove(part);
            elements[gone].Remove();
            elements.Remove(gone);
        }
        foreach (var fighter in there)
            if (!elements.ContainsKey(fighter.Id))
                parent.Append(elements[fighter.Id] = make(fighter));
    }

    // An element's inside, written only when it is another.
    void Write(UiElement element, string html)
    {
        if (_written.GetValueOrDefault(element) == html)
            return;
        _written[element] = html;
        Markup.SetInnerHtml(element, html);
    }

    void Text(string selector, string text)
    {
        var element = Q(selector);
        if (element.TextContent != text)
            element.TextContent = text;
    }
}
