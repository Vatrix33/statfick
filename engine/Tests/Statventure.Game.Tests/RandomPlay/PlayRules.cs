using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Settings;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;
using Statventure.UI.Style;

namespace Statventure.Game.Tests;

/// <summary>Something that must always hold and didn't: which rule, and what was seen.</summary>
sealed partial record PlayFault(string Rule, string What)
{
    /// <summary>The same fault met with other numbers or names is the same.</summary>
    public string Kind => $"{Rule}: {Numbers().Replace(What.Split(" ~ ")[0], "#")}";

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex Numbers();
}

/// <summary>
/// What must hold after every step of a game played at random. Each rule has a word: <c>quiet</c> (nothing red in the log, nothing thrown),
/// <c>alive</c> (something can be done, or something happens), <c>focus</c> (the keyboard is somewhere to be seen, or nowhere),
/// <c>escape</c> (Escape does what it says), <c>fits</c> (texts in their boxes, buttons in the window and under nothing), <c>accounts</c>
/// (coins and items add up), <c>bounds</c> (HP, Mana, Action Points), <c>truth</c> (the page says what the rules say), <c>off</c> (what
/// looks off does nothing and says why), <c>end</c> (the sheet after a battle is what the battle left), <c>closed</c> (nothing lives on
/// after the page).
/// </summary>
sealed class PlayRules(PlayWorld world)
{
    readonly PlayWorld _w = world;
    double _since, _idle;
    string? _waits;
    SaveGame? _ended;
    // The character left in a battle, and how it stood then.
    (string Slot, string Battle)? _left;
    Before _before = null!;

    sealed record Before(SaveGame? Save, string? Slot, TownState Town, Battle? Battle, UiElement? Top, int Windows, UiElement? On, bool Off, bool Disabled, string? Popup, bool Showing, int Sounds, BattleOutcome? Outcome, bool Loot, bool Dialog,
        bool Drawer, string Said, UiElement? Focused, int Openings, bool Card);

    ItemRules Items => _w.Rules;
    UiDocument Document => _w.Document;
    GameParts Parts => _w.S.Parts;

    UiElement? Q(string selector) => Document.QuerySelector(selector);

    static UiElement? In(UiElement element, string name) => element.Descendants().FirstOrDefault(one => one.HasClass(name));

    static bool Off(UiElement? element) => element is not null && (element.IsDisabled || element.Ancestors().Prepend(element).Any(one => one.GetAttribute("aria-disabled") == "true"));

    bool Card => Document.QuerySelectorAll(".reforge-part-card").Any(PlayWorld.Laid);

    string Said() => string.Join("|", new[] { "#shop-status", "#apothecary-status", "#inventory-status", "#backup-status" }.Select(id => Q(id)?.TextContent));

    /// <summary>What stands before a step.</summary>
    public void Look(PlayStep step)
    {
        _w.Events.Clear();
        _w.Saves.Clear();
        var windows = _w.H.Ui.Windows;
        var on = step.Act is "click" or "twice" ? _w.Find(step.On.Split("&&")[0]) : step is { Act: "key", On: "Enter" or " " } ? Document.FocusedElement : null;
        var battle = _w.Session.Battle;
        _before = new(_w.Session.Current, _w.Session.CurrentSlot, _w.Towns.State, battle, windows.Top, windows.Layers.Count, on, Off(on), on?.IsDisabled == true, Document.Input.OpenSelectElement?.Id, _w.Battles.Showing, _w.H.Sounds.Count,
            battle?.Outcome, battle?.Spoils.Loot.Count > 0, windows.Top is { Id: null or "" }, _w.S.Sheet.Tools is { IsOpen: true, Compact: true }, Said(), Document.FocusedElement, _w.Openings, Card);
    }

    /// <summary>What doesn't hold after it.</summary>
    /// <param name="did">Whether there was something to do it to.</param>
    /// <param name="log">The program's log of the step.</param>
    /// <param name="closely">Whether the page is looked over too (its texts and buttons: that takes a while).</param>
    public IEnumerable<PlayFault> Check(PlayStep step, bool did, IReadOnlyList<string> log, bool closely)
    {
        Count();
        // (What a damaged mod has wrong is said, and left out.)
        foreach (var line in log.Where(line => _w.Setup.Mod.Length == 0 || !line.Contains("left out", StringComparison.Ordinal)).Where(line => line.StartsWith("Error", StringComparison.Ordinal) || line.StartsWith("Warning", StringComparison.Ordinal) || line.StartsWith("Fatal", StringComparison.Ordinal)))
            yield return new("quiet", line.Split('\n')[0]);
        foreach (var line in _w.H.Reported)
            yield return new("quiet", $"reported: {line}");
        foreach (var fault in Bounds().Concat(Alive()).Concat(Focus(step)).Concat(Escape(step)).Concat(OffDoesNothing(step, did)).Concat(Accounts(step)).Concat(Truth()).Concat(End(step)).Concat(Closed(step)).Concat(Figures()))
            yield return fault;
        if (closely)
            foreach (var fault in Fits())
                yield return fault;
    }

    /// <summary>What was come across, and how often: whether the player gets anywhere.</summary>
    public static SortedDictionary<string, int> Met { get; } = new(StringComparer.Ordinal);

    void Count()
    {
        void One(string what) => Met[what] = Met.GetValueOrDefault(what) + 1;
        if (_w.H.Ui.Windows.Top is { } top && top != _before.Top)
            One("window " + top.Id);
        var (town, was) = (_w.Towns.State, _before.Town);
        foreach (var (what, more) in new[] { ("sold", town.ItemsSold - was.ItemsSold), ("brewed", town.PotionsBrewed - was.PotionsBrewed), ("reforged", town.ItemsReforged - was.ItemsReforged), ("learned", town.Recipes.Count - was.Recipes.Count) })
            if (more > 0)
                One(what);
        if (_before.Battle is { Outcome: { } outcome } && _before.Outcome is null)
            One("battle ended: " + outcome);
        if (_before.Save?.Hero is not { } then || _w.Session.Current?.Hero is not { } now || _before.Top?.Id is not { Length: > 0 } window)
            return;
        if (Math.Sign(ShopRules.WalletValue(now.Purse) - ShopRules.WalletValue(then.Purse)) is not 0 and var coins)
            One($"{window}: {(coins > 0 ? "more" : "fewer")} coins");
        else if (now.GearOrEmpty.Items.Count != then.GearOrEmpty.Items.Count)
            One($"{window}: {(now.GearOrEmpty.Items.Count > then.GearOrEmpty.Items.Count ? "more" : "fewer")} items");
        else if (!ReferenceEquals(now, then))
            One($"{window}: changed the hero");
    }

    // ---------- bounds ----------

    IEnumerable<PlayFault> Bounds()
    {
        if (_w.Session.Battle is { } battle)
        {
            foreach (var fighter in battle.Fighters)
            {
                if (fighter.Sheet.Hp < 0 || fighter.Sheet.Hp > (fighter.MaxHp ?? 0))
                    yield return new("bounds", $"HP {fighter.Sheet.Hp} of {fighter.MaxHp} ~ {fighter.Name}");
                if (fighter.Sheet.Mana < 0 || fighter.Sheet.Mana > (fighter.MaxMana ?? 0))
                    yield return new("bounds", $"Mana {fighter.Sheet.Mana} of {fighter.MaxMana} ~ {fighter.Name}");
                if (fighter.Barrier < 0 || double.IsNaN(fighter.Barrier))
                    yield return new("bounds", $"a barrier of {fighter.Barrier}");
            }
            if (battle.ActionPoints < 0 || battle.Current is { } current && battle.ActionPoints > Math.Max(battle.ActionPointsOf(current), 0) + 3 || double.IsNaN(battle.ActionPoints))
                yield return new("bounds", $"{battle.ActionPoints} AP of {(battle.Current is { } one ? battle.ActionPointsOf(one) : 0)}");
        }
        if (_w.Session.Current is { } save)
        {
            var values = ActorRules.Evaluate(save.Hero, Context, _w.H.Settings.DevMode);
            if (save.Hero.Hp < 0 || save.Hero.Mana < 0 || _w.Session.Battle is null && (save.Hero.Hp > values.MaxHp || save.Hero.Mana > values.MaxMana) && _before.Save != save)
                yield return new("bounds", $"the save's HP {save.Hero.Hp} of {values.MaxHp}, Mana {save.Hero.Mana} of {values.MaxMana}");
            var purse = save.Hero.Purse;
            if (purse.Silver < 0 || purse.Gold < 0 || purse.Platinum < 0 || purse.Silver % 1 != 0)
                yield return new("bounds", $"a purse of {purse}");
        }
    }

    SheetContext Context => _context ??= Items.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));
    SheetContext? _context;

    // ---------- alive ----------

    // Nothing can be done, nothing happens, for so long.
    IEnumerable<PlayFault> Alive()
    {
        var (battle, now) = (_w.Session.Battle, _w.Now);
        var waits = battle switch
        {
            null => null,
            { Outcome: null, Waiting: null, Current.IsHero: false } => "an enemy's turn",
            _ when !_w.Battles.Showing || _w.H.Ui.Windows.Top is not null => null,
            { Waiting: not null } => "the question to a hero",
            { Outcome: BattleOutcome.Victory } => "the rewards",
            { Outcome: not null } => "the result",
            { Current.IsHero: true } when _w.Battles.Stage.Idle => null,
            { Current.IsHero: true } => "the stage",
            _ => "nobody's turn",
        };
        if (waits is null || waits != _waits || _w.Events.Count > 0 || Document.Hidden)
            (_waits, _since, _idle) = (waits, now, now);
        // (What was done before it is shown first, however long that takes.)
        else if (!_w.Battles.Stage.Idle)
            _idle = now;
        if (now - _idle > 5 || now - _since > 40)
            yield return new("alive", $"{waits} doesn't come for {now - _since:0} s, the stage {(_w.Battles.Stage.Idle ? "idle" : "busy")}");
        if (battle is { Outcome: null, Waiting: null, Current.IsHero: true } && _w.Battles.Showing && Q("#combat-actions [data-action=end]") is { IsDisabled: true })
            yield return new("alive", "a hero's turn can't be ended");
        if (!_w.Battles.Showing && !_w.S.Start.Showing && !PlayWorld.Laid(Q("#hp-max")!))
            yield return new("alive", "no page shows");
    }

    // ---------- focus ----------

    IEnumerable<PlayFault> Focus(PlayStep step)
    {
        Document.UpdateLayout();
        // (What can't keep the focus loses it a frame later.)
        if (Document.FocusedElement is { IsFocusable: false })
            _w.H.Frame();
        if (Document.FocusedElement is not { } focused)
        {
            // The keyboard used, a window open, and the focus nowhere: Tab brings it back, but nothing shows where one is.
            if (_w.H.Ui.Windows.Top is { } open && _before.Top == open && _before.Focused is { } was && step.Act == "key" && step.On != "Escape" && !was.IsFocused && open.Descendants().Any(one => one.Tag is "button" && one.IsFocusable))
                yield return new("focus", $"lost from {_w.Name(was) ?? was.Tag} in {open.Id}");
            yield break;
        }
        var name = _w.Name(focused) ?? focused.Tag;
        if (focused.Document is null)
            yield return new("focus", $"on {name}, which isn't in the document");
        else if (!PlayWorld.Laid(focused))
            yield return new("focus", $"on {name}, which isn't to be seen");
        else if (focused.IsDisabled)
            yield return new("focus", $"on {name}, which is off");
        else if (_w.H.Ui.Windows.Top is { } top && focused != Document.Body && focused != top && !focused.IsDescendantOf(top))
            yield return new("focus", $"on {name} behind {top.Id}");
        // Reached by the keyboard, it is to be seen. (An open popup takes the key and only closes.)
        else if (step is { Act: "key", On: "Tab" or "Shift+Tab" } && _before.Popup is null && !Seen(focused) && !SlidesIn(focused))
            yield return new("focus", $"on {name}, out of sight");
    }

    // Whether some of it is in the window and in every box that cuts it off.
    // What it stands in is on its way into the window (the field tools on a narrow page).
    bool SlidesIn(UiElement element)
    {
        _w.H.Wait(.6);
        return Seen(element);
    }

    bool Seen(UiElement element)
    {
        var rect = element.GetBoundingClientRect();
        foreach (var up in element.Ancestors())
            if (up.Style is { IsScrollContainer: true } && up.Box is not null && up != Document.Root && up != Document.Body)
                rect = rect.Intersect(up.GetBoundingClientRect());
        var view = Document.ViewportSize / Document.Zoom;
        return rect.Width > 1 && rect.Height > 1 && rect.Right > 1 && rect.Bottom > 1 && rect.X < view.X - 1 && rect.Y < view.Y - 1;
    }

    // ---------- escape ----------

    IEnumerable<PlayFault> Escape(PlayStep step)
    {
        if (step is not { Act: "key", On: "Escape" })
            yield break;
        var windows = _w.H.Ui.Windows;
        if (_before.Popup is not null)
        {
            if (Document.Input.OpenSelectElement is not null)
                yield return new("escape", "a select's list stays open");
            yield break;
        }
        if (_before.Top is not { } top)
        {
            // The narrow page's drawer closes first.
            if (_before.Drawer)
                yield break;
            if (windows.Top?.Id != "game-menu")
                yield return new("escape", $"without a window the menu doesn't open ({windows.Top?.Id ?? "nothing"})");
            yield break;
        }
        var stays = top.Id == "combat-loot-modal" && _before.Loot;
        // (The card of a part on the anvil closes before the window.)
        var card = _before.Card;
        if (stays && !windows.IsOpen(top))
            yield return new("escape", "the rewards with loot closed");
        // (Another question of the same window may come at once.)
        if (!stays && !card && windows.IsOpen(top) && _w.Events.Count == 0)
            yield return new("escape", $"{top.Id} stays open");
        if (!windows.IsOpen(top) && windows.Layers.Count > _before.Windows)
            yield return new("escape", $"{top.Id} closed, and {windows.Top?.Id} opened");
    }

    // ---------- off ----------

    IEnumerable<PlayFault> OffDoesNothing(PlayStep step, bool did)
    {
        // (What lies over it was pressed: the click was that one's. A worn piece's open tooltip over the sheet's buttons takes the piece off, as in the old game.)
        if (!did || !_before.Off || _before.On is not { } on || step.Act != "key" && _w.Pressed is { } pressed && pressed != on && !pressed.IsDescendantOf(on))
            yield break;
        var name = _w.Name(on) ?? on.Tag;
        if (!ReferenceEquals(_before.Save, _w.Session.Current) && _w.Events.Count == 0)
            yield return new("off", $"{name} is off and changed the save");
        if (!ReferenceEquals(_before.Town, _w.Towns.State))
            yield return new("off", $"{name} is off and changed the town");
        if (_before.Disabled)
            yield break;
        // One that can be pressed to hear why says it. (The anvil's main part has it on its card.)
        if (!Card && _before.Said == Said() && Said().Trim('|').Length == 0 && on.Ancestors().Prepend(on).All(up => up.GetAttribute("title") is not { Length: > 0 }))
            yield return new("off", $"{name} is off and doesn't say why");
    }

    // ---------- accounts ----------

    static Dictionary<string, int> Count(ActorSheet hero) => hero.GearOrEmpty.Items.GroupBy(id => id).ToDictionary(same => same.Key, same => same.Count());

    IEnumerable<PlayFault> Accounts(PlayStep step)
    {
        if (_w.Session.Current is not { } save || _before.Save is not { } was || ReferenceEquals(save, was) || save.Name != was.Name)
            yield break;
        var gear = save.Hero.GearOrEmpty;
        var have = Count(save.Hero);
        foreach (var worn in Items.RequiredCounts(gear.Equipment))
            if (have.GetValueOrDefault(worn.Id) < worn.Count)
                yield return new("accounts", $"worn but not owned ~ {worn.Id}");
        var had = Count(was.Hero);
        // (A scene's battle gives its hero other things than the open one had.)
        if (step.Act != "fight")
            foreach (var star in gear.Favourites)
                if (!have.ContainsKey(star) && had.ContainsKey(star))
                    yield return new("accounts", $"a star without its item after {_before.Top?.Id ?? "the page"} ~ {star}");
        var more = have.SelectMany(one => Enumerable.Repeat(one.Key, Math.Max(0, one.Value - had.GetValueOrDefault(one.Key)))).ToList();
        var fewer = had.SelectMany(one => Enumerable.Repeat(one.Key, Math.Max(0, one.Value - have.GetValueOrDefault(one.Key)))).ToList();
        var silver = ShopRules.WalletValue(save.Hero.Purse) - ShopRules.WalletValue(was.Hero.Purse);
        if (_before.Battle is not null || _w.Session.Battle is not null)
            yield break;
        if (_before.Top?.Id is not ("shop-modal" or "apothecary-modal" or "inventory-modal") && !_before.Dialog)
            yield break;
        string What() => $"{string.Join(",", more)} came, {string.Join(",", fewer)} went, {silver} silver";
        var bonuses = new TradeRules(Items).BonusesOf([was.Hero]);
        switch (more.Count, fewer.Count, silver)
        {
            case (0, 0, 0):
                break;
            // A sale: what was paid for each, no more than half the price or so (the rules' own reckoning).
            case (0, > 0, > 0):
                if (Math.Abs(silver - fewer.Sum(id => TradeRules.SalePriceOf(Items.GetOrUnavailable(id), bonuses))) > .5)
                    yield return new("accounts", $"a sale that doesn't add up ~ {What()}");
                break;
            // Given away for nothing: a piece worth nothing, or a potion drunk.
            case (0, 1, 0) when _before.Top?.Id == "inventory-modal":
                break;
            case (0, > 0, 0):
                if (fewer.Any(id => TradeRules.SalePriceOf(Items.GetOrUnavailable(id), bonuses) >= 1))
                    yield return new("accounts", $"items gone for nothing ~ {What()}");
                break;
            // Bought for coins (twice in one frame: two).
            case ( > 0, 0, <= 0):
                if (_before.Top?.Id != "inventory-modal" && Math.Abs(-silver - more.Sum(id => TradeRules.PriceOf(Items.GetOrUnavailable(id), bonuses))) > .5)
                    yield return new("accounts", $"a purchase that doesn't add up ~ {What()}");
                break;
            // A lesson, the carriage, a reforge of a piece into itself: only coins go.
            case (0, 0, < 0):
                break;
            // Reforged, brewed, or bought for items.
            case ( > 0, > 0, <= 0):
                break;
            default:
                yield return new("accounts", $"nothing explains it ~ {What()}");
                break;
        }
    }

    // ---------- truth ----------

    IEnumerable<PlayFault> Truth()
    {
        if (_w.Session.Battle is { } battle && _w.Battles.Showing)
            foreach (var fault in BattlePage(battle))
                yield return fault;
        if (_w.Session.Current is not { } save)
            yield break;
        if (_w.S.Sheet.Showing)
        {
            var values = ActorRules.Evaluate(save.Hero, Context, _w.H.Settings.DevMode);
            foreach (var (id, value) in new[] { ("hp-current", values.Hp), ("hp-max", values.MaxHp), ("mana-current", values.Mana), ("mana-max", values.MaxMana), ("level-value", save.Hero.Level) })
                if (Q($"#{id}")!.TextContent != Screens.Sheet.SheetTexts.Value(value))
                    yield return new("truth", $"the sheet's {id} is {Q($"#{id}")!.TextContent}, the save's {value}");
            if (Q("#combat-view-toggle")!.TextContent != BattleTexts.Call(_w.Session.Battle).Text)
                yield return new("truth", $"the sheet's button says {Q("#combat-view-toggle")!.TextContent}, the battle {BattleTexts.Call(_w.Session.Battle).Text}");
        }
        if (_w.Inventory.IsOpen)
        {
            if (Q("#inventory-count")!.TextContent != $"{save.Hero.GearOrEmpty.Items.Count}")
                yield return new("truth", $"the pack counts {Q("#inventory-count")!.TextContent}, the save {save.Hero.GearOrEmpty.Items.Count}");
            var had = Count(save.Hero);
            foreach (var row in Document.QuerySelectorAll("#owned-items-list [data-item-id].inventory-entry"))
                if (had.GetValueOrDefault(row.GetAttribute("data-item-id")!) is var copies && In(row, "item-quantity")?.TextContent != $"×{copies}")
                    yield return new("truth", $"the pack's row says {In(row, "item-quantity")?.TextContent}, the save has {copies} ~ {row.GetAttribute("data-item-id")}");
            if (_w.Inventory.Filter == "all" && _w.Inventory.Slot is null && Document.QuerySelectorAll("#owned-items-list .inventory-entry").Count() != had.Count)
                yield return new("truth", "the pack's rows aren't the save's items");
        }
        foreach (var (open, prefix) in new[] { (_w.Shops.IsOpen, "shop"), (_w.Apothecary.IsOpen, "apothecary") })
        {
            if (!open)
                continue;
            if (_w.Session.InBattle)
                yield return new("truth", $"the {prefix} is open in a battle");
            var purse = ShopRules.FormatPrice(ShopRules.WalletValue(save.Hero.Purse));
            if (Q($"#{prefix}-purse")!.TextContent != purse)
                yield return new("truth", $"the {prefix}'s purse says {Q($"#{prefix}-purse")!.TextContent}, the save {purse}");
            foreach (var button in Document.QuerySelectorAll($"#{prefix}-stock-list [data-buy-item]"))
            {
                var item = Items.GetOrUnavailable(button.GetAttribute("data-buy-item")!);
                var can = new TradeRules(Items).CanPay(item, save.Hero, new TradeRules(Items).BonusesOf([save.Hero]));
                if (button.TextContent == "Buy" != (can && !button.IsDisabled) && button.TextContent != "Sold out")
                    yield return new("truth", $"a good says {button.TextContent} and {(can ? "can" : "can't")} be paid ~ {item.Id}");
            }
            foreach (var button in Document.QuerySelectorAll($"#{prefix}-stock-list [data-sell-item]"))
                if (Count(save.Hero).GetValueOrDefault(button.GetAttribute("data-sell-item")!) == 0)
                    yield return new("truth", $"the {prefix} would buy what the hero hasn't ~ {button.GetAttribute("data-sell-item")}");
        }
    }

    IEnumerable<PlayFault> BattlePage(Battle battle)
    {
        var current = battle.Current;
        var shown = battle is { Waiting: null, Current: { IsHero: true } fighter } ? fighter : battle.Find("player")!;
        if (Q("#combat-ap")!.TextContent != BattleTexts.Points(battle, current ?? shown))
            yield return new("truth", $"the bar says {Q("#combat-ap")!.TextContent} AP, the battle {BattleTexts.Points(battle, current ?? shown)}");
        var turns = Document.QuerySelectorAll("#battle-turn-list li .battle-turn-name").Select(one => one.TextContent).ToList();
        var forecast = battle.Forecast(10).Select(id => battle.Find(id)!.Name).ToList();
        if (battle.Outcome is null && !turns.Skip(1).SequenceEqual(forecast))
            yield return new("truth", $"the turn list isn't the battle's ~ {string.Join(",", turns)} / {current?.Name}: {string.Join(",", forecast)}");
        if (battle.Outcome is null && current is not null && turns.FirstOrDefault() != current.Name)
            yield return new("truth", $"the turn list begins with another than whose turn it is ~ {turns.FirstOrDefault()} / {current.Name}");
        foreach (var member in battle.Fighters.Where(one => one.Side == BattleSide.Party && (one.Alive || one.IsHero)))
        {
            if (Q($"#combat-player [data-combat-target=\"{member.Id}\"]") is not { } card)
                yield return new("truth", $"no card ~ {member.Id}");
            else if (In(card, "combat-resource")?.Descendants().First(one => one.Tag == "b").TextContent is var text && text != $"{Screens.Sheet.SheetTexts.Number(member.Sheet.Hp)} / {Screens.Sheet.SheetTexts.Number(member.MaxHp ?? 1)}")
                yield return new("truth", $"a card's HP {text}, the battle's {member.Sheet.Hp} / {member.MaxHp}");
        }
        if (!_w.Battles.Stage.Idle)
            yield break;
        foreach (var one in battle.Fighters)
        {
            var actor = Q($"#battle-field [data-combat-target=\"{one.Id}\"]");
            if (one.Alive && actor is null)
                yield return new("truth", $"who stands isn't on the stage ~ {one.Id}");
            if (one.Alive && actor is not null && actor.HasClass("is-fallen"))
                yield return new("truth", $"who stands lies on the stage ~ {one.Id}");
            if (!one.Alive && actor is not null && !actor.HasClass("is-fallen"))
                yield return new("truth", $"who fell stands on the stage ~ {one.Id}");
            if (one.Alive && _w.Battles.Stage.Actors.TryGetValue(one.Id, out var staged) && (staged.Hp != one.Sheet.Hp || staged.Mana != one.Sheet.Mana))
                yield return new("truth", $"a bar of {staged.Hp} HP, the battle's {one.Sheet.Hp}");
        }
        if (Document.QuerySelectorAll("#battle-field [aria-pressed=true]").Count() > 1)
            yield return new("truth", "two targets");
    }

    // ---------- end ----------

    IEnumerable<PlayFault> End(PlayStep step)
    {
        if (_before.Battle is { Outcome: not null } && _before.Outcome is null)
            _ended = _w.Session.Current;
        // (Once it is over the sheet goes on: its hero is the save's.)
        static string Of(Battle? one, ActorSheet? hero = null) => one is null ? "no battle" : string.Join("; ", one.Fighters.Select(who => (Who: who, Sheet: who.Id == "player" && one.Outcome is not null && hero is not null ? hero : who.Sheet))
            .Select(it => $"{it.Who.Id} {it.Sheet.Hp}/{it.Sheet.Mana}/{it.Who.Effects.Count}/{it.Who.Stance}")) + $"; {one.Current?.Id}, {one.ActionPoints} AP, {one.Outcome?.ToString() ?? "going on"}";
        // The character left, by whatever way: in the battle again as it is opened again. (An enemy whose turn it is goes on with it; a scene's
        // battle has rules the game doesn't know.)
        if (_before.Battle is { } there && _w.Session.Battle != there && (_w.Session.Current is null || _w.Openings != _before.Openings))
            _left = _w.Setup.Fight == "scene" || there is { Outcome: null, Waiting: null, Current.IsHero: false } ? null : (_before.Slot!, Of(there, _before.Save?.Hero));
        if (_left is { } left && !_w.H.Storage.Saves.Exists(left.Slot))
            _left = null;
        else if (_left is { } was && _w.Openings != _before.Openings && _w.Session.CurrentSlot == was.Slot)
        {
            _left = null;
            if (was.Battle != Of(_w.Session.Battle))
                yield return new("end", $"begun again, the battle is another ~ {was.Battle} ~ {Of(_w.Session.Battle)}");
        }
        if (_before.Battle is not { } battle || _w.Session.Battle == battle || _w.Session.Current is not { } save || _w.Openings != _before.Openings)
            yield break;
        var hers = battle.Find("player")!.Sheet;
        if (battle.Outcome is null)
        {
            yield return new("end", "a battle was left that wasn't over");
            yield break;
        }
        // (A battle that is over may wait while the sheet is changed by hand.)
        if (!ReferenceEquals(_before.Save, _ended))
            yield break;
        if (save.Hero.Hp != hers.Hp || save.Hero.Mana != hers.Mana)
            yield return new("end", $"the save has {save.Hero.Hp} HP, {save.Hero.Mana} Mana, the battle left {hers.Hp} and {hers.Mana}");
        if (ShopRules.WalletValue(save.Hero.Purse) != ShopRules.WalletValue(hers.Purse) || save.Hero.Experience != hers.Experience)
            yield return new("end", "the save's coins or experience aren't the battle's");
        var (now, then) = (save.Hero.GearOrEmpty.Items.Count, hers.GearOrEmpty.Items.Count);
        if (now != then && now != then + battle.Spoils.Loot.Count)
            yield return new("end", $"{now} items, {then} after the battle and {battle.Spoils.Loot.Count} found");
    }

    // ---------- closed ----------

    static readonly string[] OfABattle = [SoundNames.BladeHits, SoundNames.BluntHits, SoundNames.PointHits, SoundNames.FistHits, SoundNames.CriticalHit, SoundNames.BlowGuarded, SoundNames.Missed, SoundNames.BowReleased, SoundNames.GuardTaken,
        SoundNames.EvadeTaken, SoundNames.Falls, SoundNames.PotionDrunk, SoundNames.FlaskBroken, SoundNames.TrapLaid, SoundNames.TrapSprung, SoundNames.BattleBegun, SoundNames.HeroTurn, SoundNames.Step, SoundNames.Meditated, SoundNames.PartyFlees];

    IEnumerable<PlayFault> Closed(PlayStep step)
    {
        if (step.Act == "end" && _w.Lives() != _w.Alive)
            yield return new("closed", $"with the character left: {_w.Lives()}, before one was open: {_w.Alive}");
        if (!_w.Battles.Showing && !_before.Showing && _w.H.Sounds.Skip(_before.Sounds).FirstOrDefault(OfABattle.Contains) is { } sound)
            yield return new("closed", $"the battle sounds, and its page doesn't show: {sound}");
        if (_w.Battles.Showing)
            yield break;
        if (Q("#battle-fx")!.ElementChildren.Any())
            yield return new("closed", "effects on a stage that is closed");
        if (Q("#battle-banner")!.TextContent.Length > 0 && PlayWorld.Laid(Q("#battle-banner")!))
            yield return new("closed", "a banner on a stage that is closed");
        if (Document.Body.HasClass("in-combat-view"))
            yield return new("closed", "the body still says a battle shows");
        if (_w.Session.Battle is null && (Q("#battle-field")!.ElementChildren.Any() || Q("#combat-player")!.ElementChildren.Any() || Q("#battle-log-history")!.ElementChildren.Any()))
            yield return new("closed", "fighters, cards or lines of a battle that was left");
        if (_w.H.Ui.Windows.Layers.FirstOrDefault(layer => layer.Id is "combat-ability-picker" or "combat-reaction-modal" or "combat-loot-modal" or "combat-result-modal") is { } window)
            yield return new("closed", $"{window.Id} over another page");
    }

    // ---------- figures ----------

    IEnumerable<PlayFault> Figures()
    {
        if (_w.Battles.Stage.Figures is not { } figures)
            yield break;
        if (_w.Session.Battle is not { } battle)
        {
            var (left, effects, faces) = (figures.All.Count, figures.Effects.Count, figures.Faces.Shown.Count);
            if (left + effects + faces + figures.Faces.Stills.Shown > 0 || figures.Faces.Stills.Bytes > 0 || figures.Scene is not null || figures.Rest is not null)
                yield return new("figures", $"a battle was left, and there still are: {left} figures, {effects} effects, {faces} faces");
            yield break;
        }
        if (!_w.Battles.Showing)
            yield break;
        var actors = _w.Battles.Stage.Actors.Keys.Order(StringComparer.Ordinal).ToList();
        var stand = figures.All.Select(figure => figure.Fighter.Id).Order(StringComparer.Ordinal).ToList();
        if (!actors.SequenceEqual(stand))
            yield return new("figures", $"the stage has not one figure for each fighter ~ {string.Join(", ", actors)} and {string.Join(", ", stand)}");
        foreach (var figure in figures.All)
        {
            var (at, scale) = figure.Place;
            if (!float.IsFinite(at.X + at.Y + scale))
                yield return new("figures", $"{figure.Fighter.Id} stands nowhere ~ {at} {scale}");
            if (_w.Battles.Stage.Idle && figure.Moves.Fallen && figure.Fighter.Alive)
                yield return new("figures", $"{figure.Fighter.Id} lies, and is alive");
        }
    }

    // ---------- fits ----------

    static readonly string[] Ours = ["combat-", "shop-", "apothecary-", "inventory-", "item-", "catalogue-"];

    /// <summary>Texts that run out of their boxes, and buttons that lie outside the window or under something, of the topmost window (without one: of the page).</summary>
    IEnumerable<PlayFault> Fits()
    {
        Document.UpdateLayout();
        var top = _w.H.Ui.Windows.Top;
        // The other pages are laid out as the old game's, to the pixel (their own tests).
        if ((top ?? (_w.Battles.Showing ? Q("#combat-view") : null)) is not { } looked || top is { Id.Length: > 0 } && !Ours.Any(ours => top.Id!.StartsWith(ours, StringComparison.Ordinal))
            || top?.Descendants().Any(one => one.Id == "picker-listing") == true)
            yield break;
        var view = Document.ViewportSize / Document.Zoom;
        // (No page is laid out narrower than 320 px: with a UI scale that leaves less, the smallest window shows a part of it.)
        if (view.X < 320)
            yield break;
        foreach (var element in looked.Descendants().ToList())
        {
            if (!PlayWorld.Laid(element) || element.Style is not { IsInert: false } style)
                continue;
            // (For screen readers alone.)
            if (element.Ancestors().Prepend(element).Any(up => up.HasClass("visually-hidden") || up.HasClass("sr-only")))
                continue;
            var text = element.Children.Any(node => node is UiText { Text: var words } && !string.IsNullOrWhiteSpace(words));
            // Words in a box without room for one: letter under letter, or beside it.
            if (text && element.TextContent.Trim().Length > 5 && element.OffsetWidth < 24 && element.OffsetHeight > 60)
                yield return new("fits", $"{Where(element)} has {element.OffsetWidth} px for its words ~ {element.TextContent}");
            if (element.OffsetWidth <= 1)
                continue;
            var (wide, high) = (element.ScrollWidth - element.ClientWidth, element.ScrollHeight - element.ClientHeight);
            if (text && element.ClientWidth > 0 && wide > 1 && !(style.TextOverflow == TextOverflow.Ellipsis && Told(element)))
                yield return new("fits", $"{Where(element)} is {wide} px too wide{(style.TextOverflow == TextOverflow.Ellipsis ? ", cut with nothing that says it" : "")} ~ {element.TextContent}");
            if (text && element.ClientHeight > 0 && high > 2 && style.OverflowY is not (Overflow.Auto or Overflow.Scroll) && !Clamped(element))
                yield return new("fits", $"{Where(element)} is {high} px too high ~ {element.TextContent}");
            // (The party's cards stand in one line, which scrolls: game.css.)
            if (style.OverflowX is Overflow.Auto or Overflow.Scroll && !text && wide > 1 && element.Id != "combat-player")
                yield return new("fits", $"{Where(element)} scrolls {wide} px sideways");
            if (element.Tag is not ("button" or "input" or "select" or "summary") || element.HasClass("modal-backdrop") || element.HasClass("battle-actor"))
                continue;
            var rect = element.GetBoundingClientRect();
            var scrolls = element.Ancestors().Any(up => up.Style is { OverflowY: Overflow.Auto or Overflow.Scroll } && up.ScrollHeight > up.ClientHeight) || top is null && Document.MaxScroll(Document.Root).Y > 0;
            if (rect.X < -1 || rect.Right > view.X + 1 || !scrolls && (rect.Y < -1 || rect.Bottom > view.Y + 1))
                yield return new("fits", $"{Where(element)} is outside the window ~ {rect} of {view}");
            if (!Seen(element) || !Whole(element) || style.PointerEvents == PointerEvents.None)
                continue;
            var middle = new System.Numerics.Vector2(rect.X + rect.Width / 2, rect.Y + rect.Height / 2) * Document.PageZoom;
            if (middle.X < 0 || middle.Y < 0 || middle.X >= _w.Window.X || middle.Y >= _w.Window.Y)
                continue;
            if (_w.HitAt(middle) is { } hit && hit != element && !hit.Tag.StartsWith("sv-select", StringComparison.Ordinal) && !hit.IsDescendantOf(element) && !element.IsDescendantOf(hit) && !Freed(rect, hit, view.Y))
                yield return new("fits", $"{Where(element)} lies under {Where(hit)}");
        }

        // Under something that keeps its place, it comes free when the page is scrolled.
        bool Freed(Core.RectF rect, UiElement over, float height)
        {
            if (over.Ancestors().Prepend(over).FirstOrDefault(up => up.Style?.Position == PositionKind.Fixed) is not { } still || top is not null)
                return false;
            var (cover, at, most) = (still.GetBoundingClientRect(), Document.ScrollOffsetOf(Document.Root).Y / Document.Zoom, Document.MaxScroll(Document.Root).Y / Document.Zoom);
            var middle = rect.Y + rect.Height / 2;
            return Enumerable.Range(0, 41).Select(part => middle + at - most * part / 40).Any(y => y > 0 && y < height && (y < cover.Y || y > cover.Bottom));
        }

        static bool Clamped(UiElement element) => element.Style is { OverflowY: Overflow.Hidden } && Told(element);
    }

    // A text cut short is told in full by a tooltip, its own or one around it.
    // A row's name is in the details beside the list as soon as the row is pointed at.
    static bool Told(UiElement element) => element.Ancestors().Any(up => up.HasClass("shop-row") || up.HasClass("inventory-entry")) || element.Ancestors().Prepend(element).Any(up => up.GetAttribute("title") is { Length: > 0 } || up.GetAttribute("aria-label") is { Length: > 0 });

    bool Whole(UiElement element)
    {
        var rect = element.GetBoundingClientRect();
        var (x, y) = (rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
        return element.Ancestors().All(up => up.Style is not { IsScrollContainer: true } || up == Document.Root || up == Document.Body || up.GetBoundingClientRect() is var box && x > box.X && x < box.Right && y > box.Y && y < box.Bottom);
    }

    static string Where(UiElement element) => element.Id is { Length: > 0 } id ? "#" + id
        : (element.Ancestors().FirstOrDefault(up => up.Id is { Length: > 0 })?.Id is { } above ? $"#{above} " : "") + element.Tag + string.Concat(element.Classes.Where(one => !one.StartsWith("is-", StringComparison.Ordinal)).Take(2).Select(one => "." + one));
}
