using System.Text;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Sheet;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>
/// The battle's document (GM5 step C2; Docs/Game/Combat.md): the old page's markup (<c>old-game/index.html</c>,
/// <c>#combat-view</c> and the <c>#combat-…</c> windows) with its stage view alone (GM5-1), so <c>game.css</c> draws it as
/// the old page. The log puts itself into <c>#battle-stage</c> (<see cref="BattleLog"/>).
/// </summary>
static class BattleMarkup
{
    /// <summary>The battle's page, a section of the body beside the sheet's page.</summary>
    public const string View = """
        <section id="combat-view" class="combat-view" aria-label="Combat" data-battle-ui="stage" hidden>
          <header class="combat-header"><button id="combat-sheet-button" class="spellbook-button combat-view-toggle" type="button">Character sheet</button><h1>Field of <em>battle</em></h1><span id="combat-outcome" role="status"></span></header>
          <section id="battle-stage" class="battle-stage" aria-label="Battlefield">
            <div class="battle-scenery" id="battle-scenery" aria-hidden="true"><surface id="battle-figures-rest" hidden></surface><surface id="battle-figures"></surface></div>
            <div class="battle-field" id="battle-field"></div>
            <div class="battle-fx" id="battle-fx" aria-hidden="true"></div>
            <aside class="battle-turns" aria-labelledby="battle-turns-title"><p class="battle-turns-title" id="battle-turns-title">Turn order</p><ol id="battle-turn-list"></ol></aside>
            <button id="battle-speed" class="battle-speed" type="button" aria-pressed="false" title="Speed up: skip battle animations"><span aria-hidden="true">»</span><span class="battle-speed-label">Speed up</span></button>
            <p class="battle-banner" id="battle-banner" aria-hidden="true"></p>
          </section>
          <p id="combat-turn-status" class="combat-turn-status" role="status"></p>
          <div class="combat-arena-scroll"><div class="combat-arena"><section id="combat-player" class="combat-friendlies" aria-label="Friendlies"></section></div></div>
          <section class="combat-controls" aria-label="Combat actions">
            <div class="combat-selection">
              <div class="combat-ap-panel"><span>AP</span><strong id="combat-ap" role="status"></strong></div>
              <div class="combat-equipped-panel"><span>Weapon</span><strong id="combat-equipped-weapon"></strong></div>
              <button id="combat-spell-button" class="combat-picker-open" type="button">Spells<small>2–3 AP</small></button>
              <button id="combat-item-button" class="combat-picker-open" type="button">Use an Item<small>1 AP</small></button>
            </div>
            <div id="combat-actions" class="combat-actions"><button type="button" data-action="attack"><span class="combat-action-icon" aria-hidden="true">⚔</span>Attack<small>2 AP</small></button><button type="button" data-action="guard"><span class="combat-action-icon" aria-hidden="true">◈</span>Guard<small>2 AP</small></button><button type="button" data-action="evade"><span class="combat-action-icon" aria-hidden="true">≈</span>Evade<small>2 AP</small></button><button type="button" data-action="meditate"><span class="combat-action-icon" aria-hidden="true">✺</span>Meditate<small>4 AP</small></button><button type="button" data-action="run"><span class="combat-action-icon" aria-hidden="true">↶</span>Run<small>1 AP</small></button><button type="button" data-action="end"><span class="combat-action-icon" aria-hidden="true">»</span>End turn<small>Finish acting</small></button></div>
            <div id="combat-skills" class="combat-skills"><p class="eyebrow">SKILLS</p><span>No skills unlocked.</span></div>
          </section>
          <details class="combat-rules"><summary>Combat rules</summary><p>All counters advance together at each participant’s Speed, pausing at 1,000 for a turn. The acting counter spends 1,000; other counters keep their progress. Ties use roster order. Each turn grants 5 base AP before class modifiers. Zero Speed does not advance; if nobody has any Speed, all count as equally quick.</p><p>Weapon attacks pit the attacker’s Accuracy against the target’s Evasion: hit chance = Accuracy ÷ (Accuracy + Evasion). Ranged attacks face only half of the target’s Evasion. Heavy armor lowers Evasion, light armor lowers it a little and clothing raises it. After a hit lands, Crit Chance is rolled separately. Crit Rating adds up the weapon type's base (daggers and crossbows high, heavy weapons low), 0.15 × Luck (another 0.1 × Luck with a weapon that scales with Luck) and every class, artifact, weapon-part and rune bonus. Rating becomes Crit Chance on a smooth curve with no hard cap: 10 rating ≈ 10%, 50 ≈ 39%, 100 ≈ 63%, 150 ≈ 78%; only skills guarantee a crit. Crit momentum: every landed hit that does not crit makes the next one more likely and a crit resets it, so crits arrive steadily at the shown rate. Critical hits deal 25% more damage; class bonuses and the weapon type's own bonus (heavy weapons hit hardest) add to that, up to a total of 75% more. Crits do not pierce Armor by themselves; explicit Armor Pierce effects still work. Resistance applies first (worn armor adds elemental resistances), then damage × 100 / (100 + 2 × Armor), rounded down with a minimum of 1 for a positive, non-immune hit. Enemies without worn armor have natural armor: 20, thicker on young beasts around level 8. Spells ignore Armor and hit unless an effect makes them miss; elemental resistance reduces them.</p><p>Guard and Evade replace each other and expire at the start of your next turn. Durations count whole turns of whoever the effect is on. Meditate restores 20% of maximum Mana + 0.5 × Mind + 0.2 × Luck, rounded down. Run chance is 50 + 0.5 × Speed + 0.2 × Luck − 0.4 × fastest living enemy Speed, at least 5%. Enemies go on while you are on your character sheet or in a window. Equipment and attributes can't be changed during a battle.</p></details>
        </section>
        """;

    /// <summary>The pickers' window: the spells' (GM7 fills it) and the items'.</summary>
    public const string Picker = """
        <div class="modal-layer" id="combat-ability-picker" hidden>
          <div class="modal-backdrop" data-combat-picker-close></div>
          <section class="spell-picker-dialog combat-ability-dialog" role="dialog" aria-modal="true" aria-labelledby="combat-ability-title">
            <header class="dialog-header"><div><p class="eyebrow">COMBAT ACTION</p><h2 id="combat-ability-title"></h2></div><button class="modal-close" type="button" data-combat-picker-close aria-label="Close action picker">×</button></header>
            <p id="combat-picker-resources" class="picker-intro"></p>
            <div id="combat-ability-list" class="combat-ability-list"></div>
          </section>
        </div>
        """;

    /// <summary>The question whether to answer damage (Greater Hellish Rebuke), in the pickers' frame with their list's spacing (GM5-20).</summary>
    public const string Reaction = """
        <div class="modal-layer" id="combat-reaction-modal" hidden>
          <div class="modal-backdrop" aria-hidden="true"></div>
          <section class="spell-picker-dialog combat-ability-dialog" role="dialog" aria-modal="true" aria-labelledby="combat-reaction-title">
            <header class="dialog-header"><div><p class="eyebrow">OPTIONAL REACTION · 0 AP</p><h2 id="combat-reaction-title"></h2></div><button class="modal-close" type="button" id="combat-reaction-close" aria-label="Decline retaliation">×</button></header>
            <p class="picker-intro" id="combat-reaction-description"></p>
            <div class="combat-ability-list"><div class="combat-ability-entry"><div><strong id="combat-reaction-cost"></strong><p id="combat-reaction-note"></p></div></div></div>
            <footer class="combat-loot-actions"><button class="available-spell-add" type="button" id="combat-reaction-decline">Decline</button><button class="spell-use-button" type="button" id="combat-reaction-use"></button></footer>
          </section>
        </div>
        """;

    /// <summary>The rewards after a victory.</summary>
    public const string Rewards = """
        <div class="modal-layer" id="combat-loot-modal" hidden>
          <div class="modal-backdrop" aria-hidden="true"></div>
          <section class="spell-picker-dialog combat-loot-dialog" role="dialog" aria-modal="true" aria-labelledby="combat-loot-title">
            <header class="dialog-header"><div><p class="eyebrow">VICTORY · SPOILS</p><h2 id="combat-loot-title">Battle <em>rewards</em></h2></div></header>
            <div class="combat-reward-summary" role="group" aria-label="Combat rewards">
              <div><span>Experience earned</span><div id="combat-loot-exp"></div></div>
              <div><span>Money recovered</span><strong id="combat-loot-money"></strong></div>
            </div>
            <p class="picker-intro combat-reward-note" id="combat-loot-note"></p>
            <div class="combat-loot-list" id="combat-loot-list"></div>
            <footer class="combat-loot-actions"><button class="available-spell-add" id="combat-loot-discard" type="button">Discard items</button><button class="spell-use-button" id="combat-loot-keep" type="button">Keep all items</button></footer>
          </section>
        </div>
        """;

    /// <summary>The result of a battle that was lost or fled from (GM5-49), in the rewards' frame.</summary>
    public const string ResultWindow = """
        <div class="modal-layer" id="combat-result-modal" hidden>
          <div class="modal-backdrop" aria-hidden="true"></div>
          <section class="spell-picker-dialog combat-loot-dialog" role="dialog" aria-modal="true" aria-labelledby="combat-result-title" aria-describedby="combat-result-text">
            <header class="dialog-header"><div><p class="eyebrow" id="combat-result-eyebrow"></p><h2 id="combat-result-title">Battle <em>over</em></h2></div></header>
            <p class="picker-intro combat-reward-note" id="combat-result-text"></p>
            <footer class="combat-loot-actions"><button class="spell-use-button" id="combat-result-continue" type="button">Continue</button></footer>
          </section>
        </div>
        """;

    /// <summary>Dev Mode's combat test.</summary>
    public const string Setup = """
        <div class="modal-layer" id="combat-setup" hidden>
          <div class="modal-backdrop" data-combat-close></div>
          <section class="spell-picker-dialog combat-setup-dialog" role="dialog" aria-modal="true" aria-labelledby="combat-setup-title">
            <header class="dialog-header"><div><p class="eyebrow">ENCOUNTER</p><h2 id="combat-setup-title">Choose your <em>opponent</em></h2></div><button class="modal-close" type="button" data-combat-close aria-label="Close combat setup">×</button></header>
            <form id="combat-setup-form" class="combat-setup-form">
              <label>Enemy<select id="combat-enemy-select" required></select></label>
              <label>How many?<input id="combat-enemy-quantity" type="number" value="1" min="1" max="50" step="1" required /></label>
              <label>Weather<select id="combat-weather-select"></select></label>
              <p id="combat-setup-status" role="status"></p>
              <button id="combat-start" class="spellbook-button" type="submit" disabled>Start combat</button>
            </form>
          </section>
        </div>
        """;

    /// <summary>
    /// The weather beside the header (GM5-154), as the map's header has it; there while a battle has one. Pointed at, or with the
    /// keyboard's focus, it says what it does.
    /// </summary>
    public const string Weather = """<div class="battle-weather" id="battle-weather" tabindex="0" aria-describedby="battle-weather-does"></div>""";

    /// <summary>Its name, what it does (<see cref="BattleTexts.Weather"/>) and for how long, if somebody made it (GM5-177).</summary>
    public static string WeatherSays(BattleWeather weather, Battle battle) =>
        $"<span class=\"battle-weather-name\">{E(weather.Name)}</span><span class=\"battle-weather-does\" id=\"battle-weather-does\" role=\"tooltip\"><strong>For everyone in the battle</strong>"
        + string.Concat(BattleTexts.Weather(weather, battle.Rules).Append(BattleTexts.WeatherLasts(battle)).OfType<string>().Select(line => $"<span>{E(line)}</span>")) + "</span>";

    static string E(string text) => InventoryMarkup.E(text);

    /// <summary>
    /// A fighter on the stage (the old <c>createActor</c>): its plate, its status icons, its marker and its shadow, and the
    /// place its figure had on the old stage (<c>.battle-actor-body</c>, empty: the figures are the 3D stage's). Pressing it chooses it as the target.
    /// </summary>
    public static string Actor(Fighter fighter) =>
        $"<button type=\"button\" class=\"battle-actor {Team(fighter)}\" data-combat-target=\"{E(fighter.Id)}\" title=\"{E(fighter.Name)}\">"
        + "<span class=\"battle-actor-shadow\" aria-hidden=\"true\"></span>"
        + "<span class=\"battle-actor-body\"><span class=\"battle-actor-sprite\"></span></span>"
        + "<span class=\"battle-actor-status\" aria-hidden=\"true\"></span><span class=\"battle-actor-marker\" aria-hidden=\"true\"></span>"
        + $"<span class=\"battle-actor-plate\"><span class=\"battle-actor-name\">{E(fighter.Name)}</span><span class=\"battle-bar hp\" aria-hidden=\"true\"><span></span></span>"
        + (fighter.Side == BattleSide.Party ? "<span class=\"battle-bar mp\" aria-hidden=\"true\"><span></span></span>" : "") + "</span></button>";

    public static string Team(Fighter fighter) => fighter.Side == BattleSide.Party ? "team-ally" : "team-enemy";

    /// <summary>
    /// The icons over a fighter, six at most (the old <c>stageStatuses</c>), each with its name and time as its tooltip. All that a spell gave whom it called is one, or it would hide what
    /// comes later.
    /// </summary>
    /// <param name="effects">Has the statuses' own icons (step D1); without it the plain ones.</param>
    public static string Statuses(Fighter fighter, bool acting, StageEffects? effects = null) => string.Concat(fighter.Effects
        .Where((effect, i) => !effect.Key.StartsWith(Data.Battles.Battle.OfSummon, StringComparison.Ordinal) || fighter.Effects.Take(i).All(other => other.Key != effect.Key)).Take(6).Select(effect =>
    {
        var icon = effect.Effect is BattleEffect.Status status && effects?.IconOf(status.Id) is { } own && effects.Drawing(own.Drawing) is { } drawing ? Icon(drawing, own.Colours) : "";
        return $"<span class=\"battle-status kind-{Kind(effect.Effect)}{(icon.Length > 0 ? " is-drawn" : "")}\" title=\"{E(BattleTexts.Effect(effect, fighter, acting))}\">{icon}</span>";
    }));

    /// <summary>The first picture of a drawing as an icon.</summary>
    internal static string Icon(StageDrawing drawing, IReadOnlyDictionary<string, string> colours) =>
        "<svg viewBox=\"-50 -50 100 100\" aria-hidden=\"true\">" + string.Concat(drawing.Pictures.FirstOrDefault()?.Shapes.Select(shape =>
            $"<path d=\"{E(shape.Outline)}\" fill=\"{E(colours.GetValueOrDefault(shape.Colour, "#000000"))}\"/>") ?? []) + "</svg>";

    static string Kind(BattleEffect effect) => effect switch
    {
        BattleEffect.Stanced { Stance: Stance.Guard } => "guard",
        BattleEffect.Stanced => "evade",
        BattleEffect.Stun { Given: false } or BattleEffect.Status { Kind.Stuns: true } => "stun",
        BattleEffect.Trap => "trap",
        { Harmful: true } => "debuff",
        _ => "buff",
    };

    /// <summary>A place in the turn list: who, and "Now" or how many turns away.</summary>
    public static string Turn(Fighter fighter, int index) =>
        $"<li class=\"{(index == 0 ? "is-now " : "")}{Team(fighter)}\"><span class=\"battle-turn-portrait\" data-face=\"{E(fighter.Id)}\" aria-hidden=\"true\">{Portrait(fighter)}</span>"
        + $"<span class=\"battle-turn-name\">{E(fighter.Name)}</span><small>{(index == 0 ? "Now" : index)}</small></li>";

    /// <summary>
    /// What stands in a portrait's disc where its fighter has no figure, whose face <see cref="StageFaces"/> puts there: it
    /// tells the turns apart in a narrow stage, where the list has no names.
    /// </summary>
    static string Portrait(Fighter fighter) => $"<span class=\"battle-initials\">{E(Initials(fighter.Name))}</span>";

    /// <summary>The first letters of a name's first two words ("Bandit Captain": BC), or its first and its number ("Highway Bandit 2": H2).</summary>
    internal static string Initials(string name)
    {
        var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
            return "";
        var second = words.Length == 1 ? "" : char.IsAsciiDigit(words[^1][0]) ? words[^1] : words[1][..1];
        return (words[0][..1] + second).ToUpperInvariant();
    }

    /// <summary>The card of one of the party (the old <c>actorCard</c>), inside its <c>article</c>: portrait, race and level, HP and Mana, three numbers, and what is on it.</summary>
    public static string Card(Fighter fighter, Battle battle)
    {
        var values = battle.ValuesOf(fighter);
        var race = ActorRules.RaceOf(fighter.Sheet, battle.Rules.Sheets);
        var meta = fighter.IsHero ? $"{(race is null ? "Adventurer" : SheetTexts.RaceName(race))} · Level {BattleTexts.Number(fighter.Sheet.Level)}" : "Summoned ally";
        var badges = string.Join(" · ", battle.GatheredBy(fighter).Select(BattleTexts.Charges)
            .Concat(fighter.Effects.Select(effect => BattleTexts.Effect(effect, fighter, battle.Current == fighter))).Distinct());
        return $"<div class=\"combatant-heading\"><span class=\"combatant-portrait\" data-face=\"{E(fighter.Id)}\" aria-hidden=\"true\">{Portrait(fighter)}</span><div><h2>{E(fighter.Name)}</h2><p class=\"combatant-meta\">{E(meta)}</p></div></div>"
            + Resource("HP", "", fighter.Sheet.Hp, fighter.MaxHp ?? 1) + Resource("Mana", " mana", fighter.Sheet.Mana, fighter.MaxMana ?? 1)
            + $"<dl>{Row("Armor", values.Armor)}{Row("Evasion", values.Evasion)}{Row("Speed", values.Attributes.Speed)}</dl>"
            + (badges.Length > 0 ? $"<p class=\"combat-buffs\" title=\"{E(badges)}\">{E(badges)}</p>" : "");
    }

    static string Resource(string label, string kind, double value, double maximum) =>
        $"<div class=\"combat-resource{kind}\"><span>{label} <b>{SheetTexts.Number(value)} / {SheetTexts.Number(maximum)}</b></span><progress value=\"{SheetTexts.Number(value)}\" max=\"{SheetTexts.Number(Math.Max(1, maximum))}\"></progress></div>";

    static string Row(string label, double value) => $"<div><dt>{label}</dt><dd>{SheetTexts.Number(value)}</dd></div>";

    public const string NoSpells = "<p class=\"combat-picker-empty\">No spells learned yet.</p>";
    public const string NoItems = "<p class=\"combat-picker-empty\">No usable items in your inventory.</p>";

    /// <summary>An item in the picker: its name, copies and price in Action Points, what it does, and its button, which says why when it can't be used.</summary>
    public static string Item(GameItem item, int copies, Refusal? refusal, Battle battle, Fighter user)
    {
        var why = refusal == Refusal.TooFewActionPoints ? $" title=\"{E(BattleTexts.Why(refusal.Value, battle, Battle.ItemCost, ActionRestriction.Item))}\"" : "";
        return $"<article class=\"combat-ability-entry\"><div><strong>{E(item.Name)}</strong><small>×{copies} owned · {BattleTexts.Number(Battle.ItemCost)} AP</small><p>{E(item.Description)}</p></div>"
            + $"<button type=\"button\" data-combat-ability=\"{E(item.Id)}\"{(refusal is null ? "" : " disabled")}{why}>{E(BattleTexts.Use(item.Consumable!, refusal, battle, user))}</button></article>";
    }

    /// <summary>What each hero learned (GM5-27): one hero alone the old "565 EXP", several a line each with their name.</summary>
    public static string Learned(Battle battle)
    {
        var heroes = battle.Fighters.Where(fighter => fighter.IsHero).ToList();
        return string.Concat(heroes.Select(hero =>
            $"<strong>{(heroes.Count > 1 ? $"<span>{E(hero.Name)}</span> " : "")}{BattleTexts.Number(battle.Spoils.Learned.GetValueOrDefault(hero.Id))} EXP</strong>"));
    }

    /// <summary>The loot, the same items together in the order they were found; none: the old sentence.</summary>
    public static string Loot(BattleSpoils spoils, ItemRules items, bool limitless)
    {
        if (spoils.Loot.Count == 0)
            return "<p class=\"combat-loot-empty\">The enemies carried no usable items.</p>";
        var html = new StringBuilder();
        foreach (var same in spoils.Loot.GroupBy(loot => loot.Item))
        {
            var item = items.GetOrUnavailable(same.Key);
            html.Append($"<article class=\"combat-loot-item {InventoryMarkup.RarityClass(item, limitless)}\"><div><strong>{E(item.Name)}</strong><span>{E(item.Rarity)} · {E(item.Category)}</span></div><b>×{same.Count()}</b></article>");
        }
        return html.ToString();
    }
}
