using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Session;
using Statventure.Packs;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>
/// The battle's screen (GM5 step C2; Docs/Game/Combat.md, "How it works"): the old stage view (GM5-1) over the open
/// character's battle (<see cref="GameSession.Battle"/>). Whoever starts a battle hands it to
/// <see cref="GameSession.EnterBattle"/>; this screen shows it, begins it, and plays it to its end. The rules decide
/// everything (<see cref="Data.Battles.Battle"/>) and are always ahead of what is shown: an action has happened, and the
/// hero is saved, before the page is written anew, so the page may be left, closed or skipped at any moment.
/// <para><b>What the player does:</b> press a fighter or a card to choose the target; Attack, Guard, Evade, Meditate, Run and
/// End turn; the pickers for spells (empty until GM7) and items. What can't be done is grey and says why in a tooltip
/// (GM5-19). Whoever isn't one of the party's heroes acts by itself (<see cref="Mind"/>), a moment after the other,
/// whatever the player looks at (GM5-51), up to the next moment that needs them. Then the sheet's button calls them back
/// (GM5-53, <see cref="BattleTexts.Call"/>); the question's and the result's windows open only over this page, with no other open.</para>
/// <para><b>For the next steps:</b> <see cref="Happened"/> tells what the rules reported, in order (the stage C4, the
/// sounds D5); <see cref="StageLog"/> has it at once and tells each part as it is shown (<see cref="BattleLog.Show"/>).
/// <see cref="BattlePlaces"/> says where the fighters stand (C4). <see cref="Pause"/> is the time between two
/// enemy actions (C4, C5). The windows are in BattleScreen.Windows.cs.</para>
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

    /// <summary>The time before each action of a fighter the player doesn't move, milliseconds: the old one's with nothing animated (<c>settings.js</c> 35).</summary>
    internal static double Pause => 650;

    GameParts? _parts;
    UiDocument? _document;
    UiElement? _view, _stage, _field, _turns, _party;
    BattleLog? _log;
    // The bar's button that had the focus as it greyed out (GM5-73).
    UiElement? _greyed;
    (VirtualFileSystem Data, BattleRules Rules)? _rules;
    readonly Dictionary<string, UiElement> _actors = [], _cards = [];
    readonly Dictionary<UiElement, string> _written = [];
    string? _target, _acting;
    double? _escapeChance;
    int _timer;

    /// <summary>What the rules reported of the battle, in their order, as soon as it happened and before the page shows it.</summary>
    internal event Action<Battle, IReadOnlyList<BattleEvent>>? Happened;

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
        _stage = Q("#battle-stage");
        _log = new(document, _stage, () => Showing);
        _field = Q("#battle-field");
        _turns = Q("#battle-turn-list");
        _party = Q("#combat-player");
        Q("#combat-sheet-button").AddEventListener("click", _ => ToSheet());
        foreach (var button in Q("#combat-actions").ElementChildren)
            button.AddEventListener("click", _ => Do(button.GetAttribute("data-action")!));
        _field.AddEventListener("click", Choose);
        _party.AddEventListener("click", Choose);
        // A card is no button, so the keys of one are its own (combat.js 6965–6968).
        _party.AddEventListener("keydown", e =>
        {
            if (e is not UiKeyboardEvent { Key: "Enter" or " " })
                return;
            e.PreventDefault();
            Choose(e);
        });
        new UiResizeObserver(document, _ => Place()).Observe(_stage);
        AttachWindows();
        ui.Commands.Register(OpenCommand, _ => Show(), () => Now is not null);
        ui.Commands.Register(SetupCommand, _ => OpenSetup(), () => parts.Session.Current is not null && parts.Settings.DevMode);
        parts.Session.BattleChanged += Changed;
        parts.Session.Closed += Hide;
        // What waited for the last window to close.
        ui.Windows.Closed += _ => AskThePlayer();
    }

    UiElement Q(string selector) => _document!.QuerySelector(selector) ?? throw new InvalidOperationException($"the battle has no {selector}");

    /// <summary>The rules of a battle on the game's data, read when the first one needs them; none without data.</summary>
    internal BattleRules? Rules()
    {
        if (_document!.Files is not { } data)
            return null;
        if (_rules is not { } rules || !ReferenceEquals(rules.Data, data))
        {
            if (ItemRules.Read(data) is not { } items)
            {
                Log.Info("Battle", "the game's items can't be read: no battle can start");
                return null;
            }
            _rules = rules = (data, new(items, SheetContext.Plain.WithRaces(RaceCatalogue.Load(data))) { Elements = BattleElements.Read(data) });
        }
        return rules.Rules;
    }

    // ---------- The page ----------

    // A battle was entered: shown, and begun if it isn't yet. Or left: the sheet again.
    void Changed()
    {
        if (Now is not { } battle)
        {
            Hide();
            return;
        }
        (_target, _acting, _escapeChance) = (null, battle.Current?.Id, null);
        _log!.Clear();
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
        foreach (var element in _actors.Values.Concat(_cards.Values))
            element.Remove();
        _actors.Clear();
        _cards.Clear();
        _written.Clear();
        _greyed = null;
        _log!.Clear();
    }

    // ---------- What happens ----------

    // After everything the rules did: the hero saved, whoever listens told, the page written, and on.
    void Went(IReadOnlyList<BattleEvent> events)
    {
        var battle = Now!;
        if (events.OfType<EscapeTried>().LastOrDefault() is { } tried)
            _escapeChance = tried.Chance;
        if (events.OfType<TurnBegan>().LastOrDefault() is { } began)
            _acting = began.Fighter;
        _parts!.Session.SaveBattle();
        Happened?.Invoke(battle, events);
        _log!.Take(battle, events);
        // Nothing is played yet (C4): what happened is shown at once.
        _log.ShowAll();
        if (battle.Outcome is not null)
            Log.Info("Battle", BattleTexts.Result(battle, _escapeChance));
        Render();
        GoOn();
    }

    /// <summary>What comes next: in a moment the next one's action, whatever the player looks at (GM5-51), or what needs the player.</summary>
    void GoOn()
    {
        // (Nobody's turn: the battle is over.)
        if (Now is { Waiting: null, Current.IsHero: false } battle)
            _timer = _document!.SetTimeout(() => Went(Mind.Act(battle)), Pause);
        else
            AskThePlayer();
    }

    /// <summary>The question to a hero, the rewards or the result, once the player is on this page with no window open (GM5-53).</summary>
    void AskThePlayer()
    {
        if (!Showing || Now is not { } battle || _parts!.Ui.Windows.Top is not null)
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
        for (var element = e.Target; element is not null && element != _field && element != _party; element = element.Parent)
            if (element.GetAttribute("data-combat-target") is { } id)
            {
                if (Now is { Outcome: null } battle && battle.Find(id) is { Alive: true })
                {
                    _target = id;
                    Render();
                }
                return;
            }
    }

    /// <summary>Why an action of the bar can't be done now, as its tooltip says it; none: it can.</summary>
    string? WhyNot(string action, Battle battle)
    {
        if (NotNow(battle) is { } notNow)
            return BattleTexts.Why(notNow, battle, 0);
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
        return refusal is { } why ? BattleTexts.Why(why, battle, cost) : null;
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
        Q("#combat-sheet-button").ToggleClass("is-active", battle.Outcome is null);
        Text("#combat-turn-status", BattleTexts.Turn(battle, _escapeChance));

        RenderField(battle, target, current);
        RenderParty(battle, target, current);
        // Over, nothing is forecast: only whose turn it ended in, as the old list.
        var turns = battle.Forecast(10);
        Write(_turns!, string.Concat((_acting is { } acting ? turns.Prepend(acting) : turns).Select((id, index) => BattleMarkup.Turn(battle.Find(id)!, index))));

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

    // A button that greys out can't keep the focus. It has it again as soon as it can be pressed, unless something else has it by then.
    void AllowInBar(UiElement button, string? why)
    {
        if (why is not null && button.IsFocused)
            _greyed = button;
        Allow(button, why);
        if (why is not null || button != _greyed)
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

    // A fallen enemy is gone and the others close up; one of the party stays where they fell. A summon that fell or went home is gone.
    static IEnumerable<Fighter> Standing(Battle battle, BattleSide side) =>
        battle.Fighters.Where(fighter => fighter.Side == side && (fighter.Alive || fighter.IsHero));

    void RenderField(Battle battle, Fighter? target, Fighter? current)
    {
        var there = Standing(battle, BattleSide.Party).Concat(Standing(battle, BattleSide.Enemies)).ToList();
        Keep(_actors, there, _field!, fighter => Markup.Element(BattleMarkup.Actor(fighter)));
        foreach (var fighter in there)
        {
            var actor = _actors[fighter.Id];
            var ally = fighter.Side == BattleSide.Party;
            double maxHp = fighter.MaxHp ?? 1, maxMana = fighter.MaxMana ?? 1;
            actor.ToggleClass("is-current", fighter == current);
            actor.ToggleClass("is-targeted", fighter == target);
            actor.ToggleClass("is-summoned", fighter.SummonedBy is not null);
            actor.ToggleClass("is-unique", fighter.Traits.Boss);
            actor.ToggleClass("is-sparkling", fighter.Traits.Sparkling);
            actor.ToggleClass("is-stunned", fighter.Stunned);
            actor.ToggleClass("is-fallen", !fighter.Alive);
            actor.ToggleAttribute("disabled", battle.Outcome is not null || !fighter.Alive);
            actor.SetAttribute("aria-pressed", fighter == target ? "true" : "false");
            actor.SetAttribute("aria-label", (battle.Outcome is null && fighter.Alive ? "Target " : "") + fighter.Name
                + (ally ? $", {fighter.Sheet.Hp} of {SheetTexts.Number(maxHp)} HP, {fighter.Sheet.Mana} of {SheetTexts.Number(maxMana)} Mana" : "") + (fighter.Alive ? "" : ", fallen"));
            Write(Part(actor, "battle-actor-status"), BattleMarkup.Statuses(fighter, fighter == current));
            var bar = Part(actor, "hp");
            var share = Math.Clamp(fighter.Sheet.Hp / Math.Max(1, maxHp), 0, 1);
            bar.ToggleClass("is-low", share <= .3);
            Fill(bar, share);
            if (ally)
                Fill(Part(actor, "mp"), Math.Clamp(fighter.Sheet.Mana / Math.Max(1, maxMana), 0, 1));
        }
        Place();
    }

    static UiElement Part(UiElement actor, string name) => actor.Descendants().First(element => element.HasClass(name));

    static void Fill(UiElement bar, double share) => bar.ElementChildren.First().SetStyle("transform", $"scaleX({SheetTexts.Number(share)})");

    /// <summary>Every fighter on the stage at its place (step C4's own: <see cref="BattlePlaces"/>), by the stage's size.</summary>
    void Place()
    {
        if (!Showing || Now is not { } battle)
            return;
        _document!.UpdateLayout();
        float width = _stage!.ClientWidth, height = _stage.ClientHeight;
        if (width <= 0 || height <= 0)
            return;
        var compact = width < BattlePlaces.CompactBelow;
        _stage.ToggleClass("is-compact", compact);
        _stage.SetStyle("--turn-width", $"{(compact ? BattlePlaces.CompactTurnWidth : BattlePlaces.TurnWidth)}px");
        foreach (var side in new[] { BattleSide.Party, BattleSide.Enemies })
        {
            var there = Standing(battle, side).ToList();
            for (var i = 0; i < there.Count; i++)
                if (_actors.TryGetValue(there[i].Id, out var actor))
                {
                    var place = BattlePlaces.Of(side, i, there.Count, width, height);
                    foreach (var (name, value) in new[] { ("left", place.Left), ("top", place.Top), ("width", place.Width), ("height", place.Height), ("--feet-x", place.Feet.X), ("--feet-y", place.Feet.Y) })
                        actor.SetStyle(name, SheetTexts.Number(Math.Round(value, 3)) + "px");
                    actor.SetStyle("--sprite-scale", SheetTexts.Number(Math.Round(place.Scale, 4)));
                    actor.SetStyle("--depth", SheetTexts.Number(place.Depth));
                }
        }
    }

    void RenderParty(Battle battle, Fighter? target, Fighter? current)
    {
        var there = Standing(battle, BattleSide.Party).ToList();
        Keep(_cards, there, _party!, fighter =>
        {
            var card = Markup.Element("<article class=\"combatant combat-friendly-target\" role=\"button\" tabindex=\"0\"></article>");
            card.SetAttribute("data-combat-target", fighter.Id);
            card.SetAttribute("aria-label", "Target " + fighter.Name);
            return card;
        });
        foreach (var fighter in there)
        {
            var card = _cards[fighter.Id];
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
