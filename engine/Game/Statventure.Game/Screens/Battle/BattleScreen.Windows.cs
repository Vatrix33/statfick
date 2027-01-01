using Statventure.Core;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Session;
using Statventure.Game.Ui;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

// The battle's windows (GM5 step C2): the pickers, the question whether to answer damage, the rewards, the result of a battle
// that wasn't won and Dev Mode's combat test. Each only asks; the answer goes to the rules at once.
public sealed partial class BattleScreen
{
    UiElement? _picker, _reaction, _rewards, _result, _setup;

    // What the picker shows: the items, or the spells (GM7).
    bool _items;

    void AttachWindows()
    {
        var windows = _parts!.Ui.Windows;
        var body = _document!.Body;
        body.Append(_picker = Markup.Element(BattleMarkup.Picker));
        body.Append(_reaction = Markup.Element(BattleMarkup.Reaction));
        body.Append(_rewards = Markup.Element(BattleMarkup.Rewards));
        body.Append(_result = Markup.Element(BattleMarkup.ResultWindow));
        body.Append(_setup = Markup.Element(BattleMarkup.Setup));

        Q("#combat-spell-button").AddEventListener("click", _ => OpenPicker(items: false));
        Q("#combat-item-button").AddEventListener("click", _ => OpenPicker(items: true));
        foreach (var close in _picker.Descendants().Where(e => e.HasAttribute("data-combat-picker-close")))
            close.AddEventListener("click", _ => windows.Close(_picker));
        Q("#combat-ability-list").AddEventListener("click", e =>
        {
            if (e.Target is { } button && button.GetAttribute("data-combat-ability") is { } id)
                Use(id);
        });

        Q("#combat-reaction-use").AddEventListener("click", _ => Answer(true));
        Q("#combat-reaction-decline").AddEventListener("click", _ => Answer(false));
        Q("#combat-reaction-close").AddEventListener("click", _ => Answer(false));

        Q("#combat-loot-keep").AddEventListener("click", _ => Resolve(keep: true));
        Q("#combat-loot-discard").AddEventListener("click", _ => Resolve(keep: false));
        Q("#combat-result-continue").AddEventListener("click", _ => _parts!.Session.LeaveBattle());

        foreach (var close in _setup.Descendants().Where(e => e.HasAttribute("data-combat-close")))
            close.AddEventListener("click", _ => windows.Close(_setup));
        Q("#combat-setup-form").AddEventListener("submit", e =>
        {
            e.PreventDefault();
            if (int.TryParse(Q("#combat-enemy-select").Value, out var chosen) && chosen >= 0 && chosen < TestEnemies.All.Count
                && int.TryParse(Q("#combat-enemy-quantity").Value, out var count))
                StartTest(TestEnemies.All[chosen], count, Rules()?.Weathers.InTheOpen(Q("#combat-weather-select").Value));
        });
    }

    void CloseWindows()
    {
        foreach (var layer in new[] { _picker, _reaction, _rewards, _result, _setup })
            _parts!.Ui.Windows.Close(layer!);
    }

    // ---------- The pickers ----------

    void OpenPicker(bool items)
    {
        if (Now is not { } battle || Moved(battle) is not { } user)
            return;
        _items = items;
        Text("#combat-ability-title", items ? "Use an item" : "Choose a spell");
        FillPicker(battle, user);
        _parts!.Ui.Windows.Open(_picker!);
    }

    // Written anew as the battle changes. It stays when the turn it was opened in is over (nothing closes by itself, GM5-53): its
    // buttons say why not.
    void RenderPicker()
    {
        if (_parts!.Ui.Windows.IsOpen(_picker!) && Now is { } battle)
            FillPicker(battle, Moved(battle) ?? battle.Find(GameSession.HeroInBattle)!);
    }

    void FillPicker(Battle battle, Fighter user)
    {
        var target = Target(battle);
        var why = NotNow(battle);
        Text("#combat-picker-resources", BattleTexts.Resources(battle, user, target, traps: _items, why));
        var list = Q("#combat-ability-list");
        if (!_items)
        {
            // GM7: the spells the user knows.
            Write(list, BattleMarkup.NoSpells);
            return;
        }
        var html = string.Concat(from same in user.Sheet.GearOrEmpty.Items.GroupBy(id => id)
                                 let item = battle.Rules.Items.Get(same.Key)
                                 where item?.Consumable is { Use: not ItemConsumable.Camp }
                                 select BattleMarkup.Item(item, same.Count(), why ?? battle.WhyNotUse(item.Id, target), battle, user));
        FocusKept.Over(list, () => Write(list, html.Length > 0 ? html : BattleMarkup.NoItems), otherwise: Q("#combat-ability-picker .modal-close"));
    }

    void Use(string item)
    {
        if (Now is not { } battle || Moved(battle) is null)
            return;
        var target = Target(battle);
        if (battle.WhyNotUse(item, target) is not null)
            return;
        _parts!.Ui.Windows.Close(_picker!);
        Went(battle.Use(item, target));
    }

    // ---------- The question whether to answer damage ----------

    void Ask(Reaction reaction)
    {
        var battle = Now!;
        var cost = BattleTexts.Number(reaction.ManaCost);
        Text("#combat-reaction-title", $"{reaction.Item.Name} · {battle.Find(reaction.Fighter)!.Name}");
        Text("#combat-reaction-description", BattleTexts.Question(reaction, battle));
        Text("#combat-reaction-cost", $"{cost} Mana · {battle.Find(reaction.Fighter)!.Sheet.Mana} available · 0 AP");
        Text("#combat-reaction-note", $"Normal {BattleTexts.Element(reaction.Element)} resistance and Armor apply. Combat pauses until you choose.");
        Text("#combat-reaction-use", $"Retaliate · {cost} Mana");
        _parts!.Ui.Windows.Open(_reaction!, Q("#combat-reaction-use"), escape: () => Answer(false));
    }

    void Answer(bool use)
    {
        if (Now is not { Waiting: not null } battle)
            return;
        // Closed last: what the answer brings (another question, the end) opens once this window is gone.
        Went(battle.Answer(use));
        _parts!.Ui.Windows.Close(_reaction!);
    }

    // ---------- The rewards ----------

    /// <summary>After every victory: what it brought, and with loot whether to keep it (GM5-21: without any, one button).</summary>
    void ShowRewards()
    {
        var battle = Now!;
        var loot = battle.Spoils.Loot.Count > 0;
        Markup.SetInnerHtml(Q("#combat-loot-exp"), BattleMarkup.Learned(battle));
        Text("#combat-loot-money", ShopRules.FormatPrice(battle.Spoils.Silver));
        Text("#combat-loot-note", "Experience and money have already been added." + (loot ? " Choose whether to keep the items below." : ""));
        Markup.SetInnerHtml(Q("#combat-loot-list"), BattleMarkup.Loot(battle.Spoils, battle.Rules.Items, battle.Rules.Sheets.Limitless));
        Q("#combat-loot-discard").Hidden = !loot;
        Text("#combat-loot-keep", loot ? "Keep all items" : "Continue");
        // With loot Escape does nothing, as in the old game: it could only mean one of the two.
        _parts!.Ui.Windows.Open(_rewards!, Q("#combat-loot-keep"), escape: () =>
        {
            if (!loot)
                Resolve(keep: true);
        });
    }

    /// <summary>After an escape or a defeat (GM5-49): the result, and "Continue" back to the sheet, by Enter and Escape too.</summary>
    void ShowResult()
    {
        var battle = Now!;
        Text("#combat-result-eyebrow", battle.Outcome == BattleOutcome.Defeat ? "Defeat" : "Escaped");
        Text("#combat-result-text", BattleTexts.Result(battle, _escapeChance));
        _parts!.Ui.Windows.Open(_result!, Q("#combat-result-continue"), escape: () => _parts.Session.LeaveBattle());
    }

    void Resolve(bool keep)
    {
        if (Now is not { Outcome: BattleOutcome.Victory } battle)
            return;
        var loot = battle.Spoils.Loot.Count;
        if (loot > 0)
            Log.Info("Battle", $"{loot} items {(keep ? "kept" : "left behind")}");
        _parts!.Session.LeaveBattle(keep && loot > 0 ? battle.Spoils.Take : null);
    }

    // ---------- Dev Mode's combat test ----------

    void OpenSetup()
    {
        if (Now is not null)
        {
            Show();
            return;
        }
        var fallen = _parts!.Session.Current!.Hero.Hp <= 0;
        Write(Q("#combat-enemy-select"), string.Concat(TestEnemies.All.Select((enemy, index) => $"<option value=\"{index}\">{Inventory.InventoryMarkup.E(enemy.Name)}</option>")));
        // None first: as indoors, and as under a clear sky, which therefore isn't named.
        Write(Q("#combat-weather-select"), "<option value=\"\">None</option>"
            + string.Concat((Rules()?.Weathers.OfTheOpen ?? []).Select(weather => $"<option value=\"{Inventory.InventoryMarkup.E(weather.Id)}\">{Inventory.InventoryMarkup.E(weather.Name)}</option>")));
        Text("#combat-setup-status", fallen ? "Restore some HP before starting combat." : "");
        Q("#combat-start").ToggleAttribute("disabled", fallen);
        _parts.Ui.Windows.Open(_setup!, Q("#combat-enemy-select"));
    }

    /// <summary>A battle of the open hero against <paramref name="count"/> of <paramref name="enemy"/>, in <paramref name="weather"/> if there is to be any; false when it can't be.</summary>
    internal bool StartTest(TestEnemy enemy, int count, BattleWeather? weather = null)
    {
        var session = _parts!.Session;
        if (session.Current is not { Hero.Hp: > 0 } save || session.Battle is not null || count is < 1 or > 50 || Rules() is not { } rules)
            return false;
        var hero = new Fighter(GameSession.HeroInBattle, "You", BattleSide.Party, save.Hero);
        Log.Info("Battle", $"{save.Name} against {count} × {enemy.Name}{(weather is null ? "" : $", {weather.Name}")}");
        session.EnterBattle(new Battle(rules, TestEnemies.Fighters(enemy, count, rules.Items, _parts.Random.Next).Prepend(hero), _parts.Random.Next, weather));
        return true;
    }
}
