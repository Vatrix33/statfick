using System.Globalization;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Races;
using Statventure.Game.Data.Saves;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Races;
using Statventure.Game.Settings;
using Statventure.Game.Sounds;
using Statventure.Game.Ui;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Sheet;

/// <summary>
/// The character's page: GM1's frame (the top bar, the status lines, ⚙ Settings; Docs/Game/Foundation.md, "How it works",
/// step 9) and GM2's sheet (Docs/Game/Hero.md, "The sheet with the live figure", step 7): the old page's markup
/// (<see cref="SheetMarkup"/>) with the hero's name as its heading (Q30), the race's emblem on the seal button, the paper
/// doll round the portrait panel (Q29, Q32), the whole Field tools rail and its drawer under 840 px (Q34,
/// <see cref="FieldTools"/>). Every number and control state is the sheet's rules' (<see cref="ActorRules.Evaluate"/>), every
/// control calls its rule's action and the result is saved (<see cref="Session.GameSession.Change"/>, which lights the
/// dot as the old <c>saveCharacter</c> did), with GM2-P17's sounds. Dev Mode's controls follow the setting live (GM1-12,
/// GM1-13). <b>The sheet opens only with a race and a look</b> (Q26, <see cref="HeroFlow.Needs(SaveGame, SheetContext)"/>,
/// the rule's one place): a character opened without them (a GM1 save, the new-hero flow left unfinished) asks for
/// <c>open-races</c>, the new-hero flow's (GM2 step 8), and the page stays hidden; a hero of an enemy-only race chosen in
/// Dev Mode has no look and opens on the sheet (Q27). <c>open-sheet</c> shows it
/// (the flow's end runs it). It shows while a character is open (<c>game-opened</c> on every open), the dot lights for
/// 350 ms on every save, and the status line says what <see cref="GameUi.Status"/> says. <b>The gear</b> (GM3 step 16,
/// Docs/Game/Arms.md, "The gear, the equip rules and the paper doll"): the doll's five slots (<see cref="DollSlots"/>, Q15's
/// compact ones), a filled slot's click taking the item off (<c>unequip-item=&lt;slot&gt;</c>), <c>equip-item=&lt;slot&gt; &lt;id&gt;</c>
/// putting one on by the old rules (<see cref="ItemRules.Equip"/>; the inventory's buttons run it), their messages on the
/// inventory's status line as the old <c>setInventoryStatus</c> writes them; the sheet's numbers counting the gear
/// (<see cref="ItemRules.Context"/>), the figure wearing its weapons and shield (<see cref="WornGear"/>).
/// </summary>
public sealed class SheetScreen : IGameScreen
{
    /// <summary>The page's own sheet (<c>Assets/UI/styles/sheet.css</c>).</summary>
    public const string Stylesheet = "ui/styles/sheet";

    /// <summary>The command that shows the sheet of the open character (the new-hero flow's end runs it).</summary>
    public const string OpenCommand = "open-sheet";

    /// <summary>The new-hero flow's first screen, the race carousel (GM2 step 8's), asked for a hero without a race or a look, and by the seal button in Dev Mode.</summary>
    public const string RacesCommand = HeroFlow.RacesCommand;

    /// <summary>The command the rail's Inventory tool runs (the inventory's, GM3 step 15); an empty slot runs it with its old key.</summary>
    public const string InventoryCommand = "open-inventory";

    /// <summary>
    /// The command that puts an item on (<c>equip-item=&lt;slot&gt; &lt;id&gt;</c>: the slot by its old key, <c>primaryHand</c> …,
    /// a space, the item's id; step 15's inventory runs it with the same argument; GM3 step 16).
    /// </summary>
    public const string EquipCommand = "equip-item";

    /// <summary>The command that takes a slot's item off (<c>unequip-item=&lt;slot&gt;</c>; a filled slot's click runs it).</summary>
    public const string UnequipCommand = "unequip-item";

    /// <summary>How long the autosave dot stays lit after a save (the old <c>saveCharacter</c>'s 350 ms).</summary>
    public const double SavingMilliseconds = 350;

    /// <summary>The class the dot has while lit (the old game's).</summary>
    public const string SavingClass = "is-saving";

    /// <summary>The body's class while the sheet shows: the page keeps the rail's room on its left (the old body's <c>padding-left</c>, Q34; GM1's Q32 had it taken away).</summary>
    public const string RailRoomClass = "has-field-tools";

    /// <summary>The page's markup (<see cref="SheetMarkup.Markup"/>).</summary>
    internal static string Markup => SheetMarkup.Markup;

    GameParts? _parts;
    SheetContext _races = SheetContext.Plain;
    SheetContext? _gearContext;
    ItemRules? _items;
    bool _itemsRead;
    readonly Dictionary<EquipmentSlot, string> _slotMarkup = [];
    UiDocument? _document;
    UiElement? _page, _settingsButton, _toggle, _dot, _status, _figure;
    FieldTools? _tools;
    EmblemPictures? _pictures;
    int _dotTimer;
    bool _showing;

    /// <summary>
    /// The 3D view of the portrait panel (GM2 step 11): the game's live one on its window (<see cref="LiveHeroViews"/>,
    /// the hero's figure standing in <c>surface#hero-view</c>), none on a document without one; a test's own.
    /// </summary>
    internal IHeroViews Views { get; set; } = NoHeroViews.Instance;

    /// <summary>The slots' item pictures (step 15's views, GM3-P36): none until the live views (step 20); a test's own.</summary>
    internal IItemViews ItemViews { get; set; } = NoItemViews.Instance;

    public void Attach(GameParts parts)
    {
        _parts = parts;
        var ui = parts.Ui;
        ui.UseStylesheet(Stylesheet);
        var document = _document = ui.Document;
        if (Views is NoHeroViews)
            Views = LiveHeroViews.For(parts, () => document.Files);
        foreach (var node in Statventure.UI.Dom.Markup.Parse(Markup))
            document.Body.Append(node);
        _settingsButton = Q("#settings-open-button");
        _toggle = Q("#field-tools-toggle");
        _page = Q("main.game-page");
        _figure = Q($"#{SheetMarkup.ViewId}");
        _dot = Q("main.game-page .status-dot");
        _status = Q("#backup-status");
        _tools = new FieldTools(document, ui.Windows);
        _pictures = new EmblemPictures(document);
        _races = Context(document.Files);
        _settingsButton.AddEventListener("click", _ => ui.Commands.Run("open-settings"));
        Q("#menu-button").AddEventListener("click", _ => ui.Commands.Run(GameUi.MenuCommand));
        // The rail's tools enabled so far (Q34): the Inventory (GM3 step 15).
        Q("#inventory-open-button").AddEventListener("click", _ => ui.Commands.Run(InventoryCommand));
        // The battle's two (GM5 step C2): back to the one that waits, and Dev Mode's combat test.
        Q("#combat-view-toggle").AddEventListener("click", _ => ui.Commands.Run(BattleScreen.OpenCommand));
        Q("#combat-open-button").AddEventListener("click", _ => ui.Commands.Run(BattleScreen.SetupCommand));
        Wire();
        ui.Commands.Register(OpenCommand, _ => OpenSheet(), () => parts.Session.Current is not null);
        ui.Commands.Register(EquipCommand, Equip, () => parts.Session.Current is not null);
        ui.Commands.Register(UnequipCommand, Unequip, () => parts.Session.Current is not null);
        parts.Session.Opened += Opened;
        parts.Session.Closed += Closed;
        parts.Session.Saved += Saved;
        parts.Session.BattleChanged += () =>
        {
            if (_showing)
                Render();
        };
        parts.Settings.Changed += SettingChanged;
        ui.StatusShown += StatusShown;
    }

    /// <summary>The sheet's rules' context: the game's races (<see cref="RaceCatalogue.Load"/>; Hero.md, "How it works", step 2).</summary>
    static SheetContext Context(Statventure.Packs.VirtualFileSystem? data) =>
        data is null ? SheetContext.Plain : SheetContext.Plain.WithRaces(RaceCatalogue.Load(data));

    /// <summary>
    /// The game's item rules (<see cref="ItemRules.Read"/>, read when the sheet first needs them); none without data, or when
    /// the data's forge tables can't make rules (the mods' checks say why).
    /// </summary>
    internal ItemRules? Items
    {
        get
        {
            if (!_itemsRead)
            {
                _itemsRead = true;
                _items = _document?.Files is { } data ? ItemRules.Read(data) : null;
            }
            return _items;
        }
    }

    /// <summary>The rules' context: the races, and the gear's seams (<see cref="ItemRules.Context"/>: the artifacts' and the worn equipment's totals).</summary>
    SheetContext _context => _gearContext ??= Items is { } items ? items.Context(_races) : _races;

    UiElement Q(string selector) => _document!.QuerySelector(selector) ?? throw new InvalidOperationException($"the sheet has no {selector}");

    IEnumerable<UiElement> All(string selector) => _document!.QuerySelectorAll(selector);

    /// <summary>Whether the page shows (a character with a race and a look is open).</summary>
    public bool Showing => _showing;

    /// <summary>The drawer of the Field tools rail.</summary>
    internal FieldTools Tools => _tools!;

    /// <summary>A character opened: the sheet shown when its hero has a race and a look, else the new-hero flow asked for.</summary>
    void Opened()
    {
        var parts = _parts!;
        _status!.TextContent = "";
        _status.ClassName = "backup-status topbar-file-status";
        parts.Ui.Sound(SoundNames.Opened);
        OpenSheet();
    }

    /// <summary><c>open-sheet</c>, and every open: the open character's sheet, or the flow (<c>open-races</c>) for a hero that isn't ready.</summary>
    void OpenSheet()
    {
        if (_parts!.Session.Current is not { } save)
            return;
        if (!HeroFlow.Needs(save, _context))
        {
            Show();
            return;
        }
        Hide();
        Log.Info("Game", $"the hero has no {(save.Hero.Race is { Length: > 0 } ? "look" : "race")}: the new hero's flow asked for");
        _parts.Ui.Commands.Run(RacesCommand);
    }

    void Show()
    {
        if (!_showing)
        {
            _showing = true;
            _page!.Hidden = false;
            _settingsButton!.Hidden = false;
            _toggle!.Hidden = false;
            _document!.Body.AddClass(RailRoomClass);
        }
        Render();
        if (_parts!.Session.Current is { } save)
            Log.Info("Sheet", $"{_parts.Session.CurrentSlot} shown: {save.Name}, {(save.Hero.Race is { Length: > 0 } race ? race : "no race")}; {Said(save)}; " +
                $"look {(save.Look is { } look ? HeroLines.Look(look) : "none")}");
    }

    /// <summary>The hero's numbers as the log says them (GM2 step 13, <see cref="HeroLines.Numbers"/>), as the sheet shows them now.</summary>
    string Said(SaveGame save) => HeroLines.Numbers(save.Hero, ActorRules.Evaluate(save.Hero, _context, DevMode));

    void Hide()
    {
        _tools!.Close(restoreFocus: false);
        // The portrait's view and the slots' pictures let go (GM2-P16: a screen keeps only the views it shows); shown again
        // with the slots written again.
        Views.Hide(_figure!);
        foreach (var slot in Data.Actors.EquipmentSlots.All)
            HideSlotPicture(slot);
        _slotMarkup.Clear();
        _showing = false;
        _page!.Hidden = true;
        _settingsButton!.Hidden = true;
        _toggle!.Hidden = true;
        _document!.Body.RemoveClass(RailRoomClass);
    }

    void Closed()
    {
        Hide();
        _dot!.RemoveClass(SavingClass);
    }

    /// <summary>A save of the open character: the dot lit ember for 350 ms, the timer started again (the old <c>saveCharacter</c>); the sheet shown again.</summary>
    void Saved()
    {
        var document = _document!;
        _dot!.AddClass(SavingClass);
        document.ClearTimeout(_dotTimer);
        _dotTimer = document.SetTimeout(() => _dot.RemoveClass(SavingClass), SavingMilliseconds);
        if (_showing)
            Render();
    }

    void SettingChanged(SettingKey key)
    {
        if (key == SettingKey.DevMode && _showing)
            Render();
    }

    /// <summary>
    /// A file message on the page's status line (the old <c>setBackupStatus</c>: "success" or "error") while the page is the
    /// topmost surface: it shows and no window is open (the manager's rule for the status lines, 2026-11-14).
    /// </summary>
    void StatusShown(string text, StatusKind kind)
    {
        if (!Showing || _parts!.Ui.Windows.Top is not null)
            return;
        _status!.TextContent = text;
        _status.ClassName = $"backup-status topbar-file-status {(kind == StatusKind.Problem ? "is-error" : "is-success")}";
    }

    // ---------- The sheet's numbers and controls ----------

    bool DevMode => _parts!.Settings.DevMode;

    /// <summary>Whether the sheet can only be read: a battle is being fought (GM5-11, GM5-15).</summary>
    bool Locked => _parts!.Session.InBattle;

    const string HandControls = "#exp-form input, #exp-form button, .resource-adjust-button, #hp-adjust, #mana-adjust, .resource-restore-button, #restore-button";

    /// <summary>A control's state by its own rule; during a battle every one is locked, and its tooltip says so.</summary>
    void Allow(UiElement control, bool allowed)
    {
        control.ToggleAttribute("disabled", !allowed || Locked);
        if (Locked)
            control.SetAttribute("title", BattleTexts.Locked);
        else if (control.GetAttribute("title") == BattleTexts.Locked)
            control.RemoveAttribute("title");
    }

    /// <summary>
    /// The open hero shown (the old <c>updateDerivedValues</c>, <c>updateBonusInputs</c>, <c>updateEditingControls</c> and
    /// <c>updateRaceHero</c>): every number from <see cref="ActorRules.Evaluate"/>, written as the old page writes it
    /// (<see cref="SheetTexts"/>), every control's state, Dev Mode's controls shown or hidden.
    /// </summary>
    void Render()
    {
        if (_parts!.Session.Current is not { } save)
            return;
        var hero = save.Hero;
        var dev = DevMode;
        var values = ActorRules.Evaluate(hero, _context, dev);
        var race = ActorRules.RaceOf(hero, _context);

        // The heading (Q30) and the race's seal (updateRaceHero; Q27, Q36).
        Text("#page-title", save.Name);
        Text("#hero-standing", SheetTexts.Standing(race, hero));
        var seal = Q("#race-select-button");
        var title = Locked ? BattleTexts.Locked : SheetTexts.SealTitle(race, dev);
        seal.SetAttribute("title", title);
        seal.SetAttribute("aria-label", title);
        seal.ToggleAttribute("disabled", !dev || Locked);
        seal.SetStyle("--race-accent", race?.Accent ?? "var(--ember)");
        // The race's emblem picture (Q36, GM2 step 10), else the ✦.
        Q(".hero-sigil-fallback").Hidden = _pictures!.Show(Q("#race-icon"), race?.Emblem);
        Text("#hero-race-name", SheetTexts.RaceName(race));

        // The hero's figure standing in the portrait panel (GM2-2, Q31; GM2 step 11), holding its weapons and shield (GM3
        // step 16): built again only when the look or what it holds changes (a Dev Mode hero of an enemy-only race has none:
        // the panel's ground alone).
        Views.ShowFigure(_figure!, hero.Race ?? "", save.Look, Items is { } items ? WornGear.Of(items, hero.Gear) : WornGear.None);

        // The paper doll's slots (GM3 step 16).
        RenderSlots(hero);

        // The EXP card.
        Text("#exp-current", SheetTexts.Value(hero.Experience));
        Text("#exp-threshold", SheetTexts.Threshold(values));
        Text("#exp-helper", SheetTexts.Helper(hero, values, dev));
        Q("#exp-bar").SetStyle("width", SheetTexts.BarWidth(values));
        var track = Q("#exp-track");
        track.SetAttribute("aria-valuemax", SheetTexts.BarMaximum(values));
        track.SetAttribute("aria-valuenow", SheetTexts.BarValue(hero, values));

        // Level, HP and Mana.
        Text("#level-value", SheetTexts.Value(hero.Level));
        Text(".level-card .level-cap", SheetTexts.Cap(values));
        Allow(Q("#level-up-button"), values.LevelUpEnabled);
        Q("#level-icon").ToggleClass("has-level-up", values.LevelUpAlert);
        Text("#hp-current", SheetTexts.Value(values.Hp));
        Text("#hp-max", SheetTexts.Value(values.MaxHp));
        Text("#mana-current", SheetTexts.Value(values.Mana));
        Text("#mana-max", SheetTexts.Value(values.MaxMana));
        Q("#hp-meter").SetStyle("transform", SheetTexts.Meter(values.Hp, values.MaxHp));
        Q("#mana-meter").SetStyle("transform", SheetTexts.Meter(values.Mana, values.MaxMana));

        // Armor and Evasion.
        Text("#armor-base-value", SheetTexts.Value(values.Defenses.Armor.Base));
        Text("#armor-modified-value", SheetTexts.Value(values.Defenses.Armor.Modified));
        Text("#armor-value", SheetTexts.Number(values.Defenses.Armor.Current));
        Text("#evasion-base-value", SheetTexts.Number(values.Defenses.Evasion.Base));
        Text("#evasion-modified-value", SheetTexts.Number(values.Defenses.Evasion.Modified));
        Text("#evasion-value", SheetTexts.Number(values.Defenses.Evasion.Current));
        foreach (var input in All(".defense-bonus-input"))
        {
            Field(input, SheetTexts.Number(values.ShownDefenseBonuses[input.GetAttribute("data-defense")!]));
            Allow(input, dev);
        }

        // The eight attributes, the free points and the respec.
        foreach (var (key, _, _, _) in SheetMarkup.Attributes)
        {
            var input = Q($"#stat-{key}");
            Field(input, SheetTexts.Number(values.BaseAttributes[key]));
            Allow(input, dev);
            var bonus = Q($"#stat-permanent-bonus-{key}");
            Field(bonus, SheetTexts.Number(values.ShownBonuses[key]));
            Allow(bonus, dev);
            var current = values.CurrentAttributes[key];
            Text($"#stat-current-{key}", SheetTexts.Number(current));
            var card = input.Ancestors().First(e => e.HasClass("stat-card"));
            card.Descendants().First(e => e.Matches(".stat-bar span")).SetStyle("width", SheetTexts.StatBar(current));
        }
        foreach (var stepper in All(".stat-stepper"))
            Allow(stepper, stepper.GetAttribute("data-action") == "decrease" ? dev : values.RaiseEnabled);
        Text("#points-value", SheetTexts.Number(hero.FreePoints));
        Allow(Q("#respec-button"), values.RespecEnabled);
        Q("#stats-grid").ToggleClass("is-locked", !dev);

        // The purse: only Dev Mode edits it by hand.
        foreach (var input in All(".currency-input"))
        {
            Field(input, SheetTexts.Number(hero.Purse[Coin(input)]));
            Allow(input, dev);
            input.Ancestors().First(e => e.HasClass("sidebar-currency")).SetAttribute("title", dev ? "" : "Enable Dev Mode to edit money");
        }
        Q(".sidebar-purse").ToggleClass("is-locked", !dev);

        // What everyone may do outside a battle: HP and Mana by hand, and Dev Mode's EXP.
        foreach (var control in All(HandControls))
            Allow(control, true);

        // The battle's two buttons (GM5 step C2; combat.js 6220–6222). The way back says when the battle needs the player, and
        // pulses then (GM5-53; the old one did all the time: game.css's is-active, still with reduced motion).
        var battle = _parts.Session.Battle;
        var (call, calls) = BattleTexts.Call(battle);
        var back = Q("#combat-view-toggle");
        Text("#combat-view-toggle", call);
        back.ToggleAttribute("disabled", battle is null);
        back.ToggleClass("is-active", calls);
        Q("#combat-open-button").ToggleAttribute("disabled", battle is not null);

        // Dev Mode's own controls.
        foreach (var control in All("[data-dev-only]"))
            control.Hidden = !dev;
    }

    /// <summary>
    /// The doll's five slots as the old <c>renderEquipmentSlots</c> makes them (<see cref="DollSlots"/>): each slot's content
    /// written again only when it changed (a slot under the pointer keeps its tooltip), the off hand's card blocked under a
    /// two-handed weapon, a filled slot's picture shown by <see cref="ItemViews"/> (the one it replaces let go). Without item
    /// rules every slot is empty.
    /// </summary>
    void RenderSlots(ActorSheet hero)
    {
        foreach (var slot in Data.Actors.EquipmentSlots.All)
        {
            var content = Q($"#{DollSlots.ContentId(slot)}");
            var (markup, blocked, item) = Items is { } items ? DollSlots.Content(slot, hero, items, _context, Locked) : (DollSlots.Empty, false, null);
            content.Ancestors().First(e => e.HasClass("equipment-slot")).ToggleClass("is-blocked", blocked);
            if (_slotMarkup.GetValueOrDefault(slot) == markup)
                continue;
            HideSlotPicture(slot);
            _slotMarkup[slot] = markup;
            // The locks end while the player may be in a slot (GM5-51).
            FocusKept.Over(content, () => Statventure.UI.Dom.Markup.SetInnerHtml(content, markup));
            if (item is not null && content.Descendants().FirstOrDefault(e => e.HasClass("equipment-slot-picture")) is { } picture)
                ItemViews.ShowStill(picture, item);
            // A forged piece's tooltip placed beside the slot when the pointer enters it or it takes the focus (4161).
            if (content.Descendants().FirstOrDefault(e => e.Matches(".equipment-slot-control.is-forged")) is { } control)
                foreach (var type in new[] { "pointerenter", "focus" })
                    control.AddEventListener(type, _ => DollSlots.PlaceTooltip(control));
        }
    }

    /// <summary>The picture a slot shows, if any, let go (its content about to be written again, or the sheet hidden).</summary>
    void HideSlotPicture(EquipmentSlot slot)
    {
        if (_slotMarkup.ContainsKey(slot) && Q($"#{DollSlots.ContentId(slot)}").Descendants().FirstOrDefault(e => e.HasClass("equipment-slot-picture")) is { } picture)
            ItemViews.Hide(picture);
    }

    /// <summary>A click in a slot: a filled slot's control takes its item off, an empty slot's button opens the inventory filtered to it (step 15's).</summary>
    void SlotClicked(EquipmentSlot slot, UiEvent e)
    {
        for (var element = e.Target; element is not null && !element.Matches(".equipment-slot-content"); element = element.Parent)
        {
            if (element.HasAttribute("data-unequip-slot"))
            {
                _parts!.Ui.Commands.Run(UnequipCommand, Data.Actors.EquipmentSlots.Key(slot));
                return;
            }
            if (element.HasAttribute("data-open-inventory"))
            {
                _parts!.Ui.Commands.Run(InventoryCommand, Data.Actors.EquipmentSlots.Key(slot));
                return;
            }
        }
    }

    /// <summary>
    /// <c>equip-item=&lt;slot&gt; &lt;id&gt;</c>: the old <c>equipItem</c> (4092–4114): the item in the slot by the rules, saved, or
    /// the rules' refusal; either message on the inventory's status line.
    /// </summary>
    void Equip(string? argument)
    {
        var parts = argument?.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries) ?? [];
        if (parts.Length != 2 || Data.Actors.EquipmentSlots.OfKey(parts[0]) is not { } slot)
        {
            Log.Warning("Sheet", $"{EquipCommand}: \"{argument}\" names no slot and item (<slot> <id>)");
            return;
        }
        if (Items is not { } items || _parts!.Session.Current is not { } save)
            return;
        var item = items.GetOrUnavailable(parts[1]);
        Gear(items.Equip(item, slot, save.Hero, _context), EquippedSound(item));
    }

    /// <summary><c>unequip-item=&lt;slot&gt;</c>: the old <c>unequipItem</c> (4116–4133): the slot's item off, saved; nothing for a slot it can't empty (Q72).</summary>
    void Unequip(string? argument)
    {
        if (Data.Actors.EquipmentSlots.OfKey(argument) is not { } slot)
        {
            Log.Warning("Sheet", $"{UnequipCommand}: \"{argument}\" names no slot");
            return;
        }
        if (Items is not { } items || _parts!.Session.Current is not { } save)
            return;
        Gear(items.Unequip(slot, save.Hero), SoundNames.ItemUnequipped);
    }

    /// <summary>
    /// A gear action's result: its message on the inventory's status line (Q101), and, done, the hero saved and logged
    /// (<c>[Sheet] &lt;message&gt;: &lt;numbers&gt;</c>) with <paramref name="sound"/>; a refusal saves and logs nothing, as
    /// every refused sheet action (GM2 step 13), and sounds <c>ui-refused</c> (GM3 step 17).
    /// </summary>
    void Gear(GearAction action, string sound)
    {
        if (action.Message is not { } message)
            return;
        if (Refused())
            return;
        InventoryStatus(message, action.Success);
        if (action.Success)
            // (What was worn may have raised the maxima.)
            Act(message, _ => ActorRules.Settle(action.Sheet, _context), sound);
        else
            _parts!.Ui.Sound(SoundNames.Refused);
    }

    /// <summary>
    /// Whether a battle forbids it: then it sounds <c>ui-refused</c> and says so where it was tried, on the sheet's status line
    /// or the inventory's (GM5-11, GM5-15). Every change of the hero by the sheet goes through <see cref="Act"/> or
    /// <see cref="Gear"/>, which ask here, whatever the controls show.
    /// </summary>
    bool Refused()
    {
        if (!Locked)
            return false;
        InventoryStatus(BattleTexts.Locked, success: false);
        StatusShown(BattleTexts.Locked, StatusKind.Problem);
        _parts!.Ui.Sound(SoundNames.Refused);
        return true;
    }

    /// <summary>An equip's sound by the item's category (GM3 step 17): a weapon's, an artifact's, else armour's (a shield's too).</summary>
    static string EquippedSound(GameItem item) => item.Category switch
    {
        "weapon" => SoundNames.WeaponEquipped,
        "artifact" => SoundNames.ArtifactEquipped,
        _ => SoundNames.ArmorEquipped,
    };

    /// <summary>
    /// The old <c>setInventoryStatus</c> (4169–4172): the message on the inventory's status line (step 15's window, its one
    /// writer <see cref="InventoryMarkup.SetStatus"/>; as in the old game, a slot's "Remove" on the sheet writes there too,
    /// out of sight).
    /// </summary>
    void InventoryStatus(string message, bool success)
    {
        if (_document!.QuerySelector($"#{InventoryMarkup.StatusId}") is { } status)
            InventoryMarkup.SetStatus(status, message, success ? "success" : "error");
    }

    void Text(string selector, string text)
    {
        var element = Q(selector);
        if (element.TextContent != text)
            element.TextContent = text;
    }

    /// <summary>A field's value written (only when it differs, so a field being typed in keeps its caret).</summary>
    static void Field(UiElement input, string value)
    {
        if (input.Value != value)
            input.Value = value;
    }

    static Coin Coin(UiElement input) => input.GetAttribute("data-currency") switch
    {
        "silver" => Data.Actors.Coin.Silver,
        "gold" => Data.Actors.Coin.Gold,
        _ => Data.Actors.Coin.Platinum,
    };

    /// <summary>A field's text as the old page reads it (<c>toNumber</c>: JavaScript's <c>Number</c>, not a finite number: the fallback).</summary>
    internal static double NumberOf(string text, double fallback = 0)
    {
        var trimmed = JsValues.Trim(text);
        if (trimmed.Length == 0)
            return 0;
        return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) ? number : fallback;
    }

    /// <summary>
    /// A sheet action (<paramref name="what"/>: "level up", "a point spent on strength" …): <paramref name="act"/> on the
    /// open hero, and, unless the rule refused it (the same sheet back), the result saved, <paramref name="sound"/> played
    /// (GM2-P17) and the hero's numbers logged as they are now (GM2 step 13). Gives whether it was done.
    /// </summary>
    bool Act(string what, Func<ActorSheet, ActorSheet> act, string? sound = null)
    {
        var session = _parts!.Session;
        if (session.Current is not { } save)
            return false;
        var next = act(save.Hero);
        if (ReferenceEquals(next, save.Hero) || Refused())
            return false;
        session.Change(current => current with { Hero = next });
        if (sound is not null)
            _parts.Ui.Sound(sound);
        if (session.Current is { } saved)
            Log.Info("Sheet", $"{what}: {Said(saved)}");
        return true;
    }

    /// <summary>Every control to its rule (the old page's handlers, <c>app.js</c> 1674–1716 and 2008–2139).</summary>
    void Wire()
    {
        // The race's seal: in Dev Mode the race carousel (Q27); outside it the button is disabled ("Race locked"). The sheet
        // hides first, as each of the flow's screens hides itself before it runs the next one's command (GM2 step 8: the
        // carousel is a section of the page with no sheet under it, Q26; found by GM2 step 13's flow, where it had opened
        // below the sheet, out of sight). In Dev Mode the carousel can always open for the open hero (HeroFlow.CanOpen).
        Q("#race-select-button").AddEventListener("click", _ =>
        {
            if (!DevMode)
                return;
            Hide();
            _parts!.Ui.Commands.Run(RacesCommand);
        });

        // Dev Mode's EXP form (2037–2046).
        Q("#exp-form").AddEventListener("submit", e =>
        {
            e.PreventDefault();
            var input = Q("#exp-input");
            if (Act("EXP added", hero => ActorRules.AddExperience(hero, _context, NumberOf(input.Value), DevMode)))
                input.Value = "";
        });

        // HP and Mana by hand, for everyone (2008–2019, 2048–2056): the amount's whole value, nothing when it isn't above 0.
        foreach (var button in All(".resource-adjust-button"))
            button.AddEventListener("click", _ =>
            {
                var resource = button.GetAttribute("data-resource") == "hp" ? ActorResource.Hp : ActorResource.Mana;
                var input = Q($"#{button.GetAttribute("data-resource")}-adjust");
                var amount = Math.Abs(JsValues.ToInteger(NumberOf(input.Value)));
                if (amount <= 0)
                    return;
                var change = int.Parse(button.GetAttribute("data-change")!, CultureInfo.InvariantCulture);
                Act($"{(resource == ActorResource.Hp ? "HP" : "Mana")} {(change > 0 ? "+" : "-")}{amount}",
                    hero => ActorRules.ChangeResource(hero, _context, resource, JsNumbers.ToInt(amount * change)));
                input.Value = "";
            });
        Q("#restore-button").AddEventListener("click", _ => Act("HP and Mana restored", hero => ActorRules.RestoreBoth(hero, _context)));
        foreach (var button in All(".resource-restore-button"))
            button.AddEventListener("click", _ =>
            {
                var hp = button.GetAttribute("data-restore-resource") == "hp";
                Act(hp ? "HP restored" : "Mana restored", hero => ActorRules.RestoreResource(hero, _context, hp ? ActorResource.Hp : ActorResource.Mana));
            });

        // Dev Mode's purse (2066–2073).
        foreach (var input in All(".currency-input"))
            input.AddEventListener("input", _ =>
            {
                Act($"{input.GetAttribute("data-currency")} set", hero => ActorRules.SetPurse(hero, Coin(input), JsValues.ToInteger(NumberOf(input.Value)), DevMode));
                if (_parts!.Session.Current is { } save)
                    Field(input, SheetTexts.Number(save.Hero.Purse[Coin(input)]));
            });

        // Dev Mode's Armor and Evasion bonuses (2081–2090).
        foreach (var input in All(".defense-bonus-input"))
            input.AddEventListener("input", _ => Act($"{input.GetAttribute("data-defense")} bonus set",
                hero => ActorRules.SetDefenseBonus(hero, _context, input.GetAttribute("data-defense")!, NumberOf(input.Value), DevMode)));

        // The attributes: Dev Mode's fields and bonuses (1674–1693), the steppers (1696–1713).
        foreach (var input in All(".stat-input"))
            input.AddEventListener("input", _ => Act($"{input.GetAttribute("data-stat")} set",
                hero => ActorRules.SetBaseAttribute(hero, _context, input.GetAttribute("data-stat")!, NumberOf(input.Value), DevMode)));
        foreach (var input in All(".stat-bonus-input"))
            input.AddEventListener("input", _ => Act($"{input.GetAttribute("data-stat")} bonus set",
                hero => ActorRules.SetBonus(hero, _context, input.GetAttribute("data-stat")!, NumberOf(input.Value), DevMode)));
        foreach (var stepper in All(".stat-stepper"))
            stepper.AddEventListener("click", _ =>
            {
                var key = stepper.GetAttribute("data-stat")!;
                if (stepper.GetAttribute("data-action") == "decrease")
                {
                    Act($"{key} lowered", hero => ActorRules.Lower(hero, _context, key, DevMode));
                    return;
                }
                // A free point spent sounds its ink drop (GM2-P17); Dev Mode's raise with none left keeps GM1's press.
                var spends = _parts!.Session.Current?.Hero.FreePoints > 0;
                Act(spends ? $"a point spent on {key}" : $"{key} raised", hero => ActorRules.Raise(hero, _context, key, DevMode), spends ? SoundNames.PointSpent : null);
            });

        // The doll's slots (GM3 step 16): one listener on each slot's content, whatever it holds now.
        foreach (var slot in Data.Actors.EquipmentSlots.All)
            Q($"#{DollSlots.ContentId(slot)}").AddEventListener("click", e => SlotClicked(slot, e));

        Q("#respec-button").AddEventListener("click", _ => Act("respec", hero => ActorRules.Respec(hero, _context), SoundNames.Respec));
        Q("#level-up-button").AddEventListener("click", _ => Act("level up", hero => ActorRules.LevelUp(hero, _context, DevMode), SoundNames.LevelUp));
    }
}
