using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Game.Screens.Sheet;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>
/// The battle screen's words (GM5 step C2): the old screen's where it has them (<c>old-game/scripts/combat.js</c>), in
/// correct English (GM5-14), and what it only greyed out, the reason (GM5-19). The log's sentences are step C3's.
/// </summary>
static class BattleTexts
{
    /// <summary>What can't be changed on the sheet and in the inventory while a battle is fought (GM5-11, GM5-15).</summary>
    public const string Locked = "Locked during a battle";

    /// <summary>
    /// The sheet's button back to the battle: what the battle needs the player for (GM5-53), and whether it calls them; else it
    /// goes on by itself. A companion's turn has their name (GM5-69).
    /// </summary>
    public static (string Text, bool Calls) Call(Battle? battle) => battle switch
    {
        { Outcome: not null } => ("Battle over", true),
        { Waiting: not null } => ("Retaliate?", true),
        { Current: { IsHero: true } hero } => (Banner(hero), true),
        _ => ("Return to combat", false),
    };

    /// <summary>The header while the battle goes on.</summary>
    public const string Active = "Combat active";

    /// <summary>How the battle ended (the old <c>finish</c>'s sentences); <paramref name="chance"/>: an escape's, in percent.</summary>
    public static string Result(Battle battle, double? chance = null) => battle.Outcome switch
    {
        BattleOutcome.Victory => "Victory — all enemies defeated."
            + (battle.Spoils.Learned.GetValueOrDefault(Session.GameSession.HeroInBattle) is > 0 and var experience ? $" {Number(experience)} EXP earned." : "")
            + (battle.Spoils.Silver > 0 ? $" {ShopRules.FormatPrice(battle.Spoils.Silver)} found." : ""),
        // Where the party wakes up is GM4's: the old sentence goes on "You were returned to Alderkeep."
        BattleOutcome.Defeat => "Defeat — your party has fallen.",
        BattleOutcome.Escaped => "Escaped — you fled the battle" + (chance is { } percent ? $" ({Number(percent)}% chance)." : "."),
        _ => Active,
    };

    /// <summary>The line under the stage: whose turn it is and the Action Points left; the result of a battle that is over.</summary>
    public static string Turn(Battle battle, double? chance = null) =>
        battle.Outcome is not null ? Result(battle, chance)
        : battle.Current is { } current ? $"{Whose(current)} turn · {Points(battle, current)} AP"
        : "";

    /// <summary>"Your" or "Bandit's".</summary>
    public static string Whose(Fighter fighter) => fighter.Id == Session.GameSession.HeroInBattle ? "Your" : fighter.Name + "'s";

    /// <summary>The banner as a hero's turn begins: "Your turn", "Mira Fenwick's turn".</summary>
    public static string Banner(Fighter hero) => Whose(hero) + " turn";

    /// <summary>"5 / 5": the Action Points <paramref name="fighter"/> has left of a turn's.</summary>
    public static string Points(Battle battle, Fighter fighter) => $"{Number(battle.ActionPoints)} / {Number(battle.ActionPointsOf(fighter))}";

    /// <summary>What <paramref name="fighter"/> strikes with: "Longsword", "Dagger + Dagger (off-hand)".</summary>
    public static string Weapons(Loadout loadout) => loadout.Primary.Name + (loadout.OffHand is { } second ? $" + {second.Name} (off-hand)" : "");

    /// <summary>
    /// Why an action that costs <paramref name="cost"/> Action Points can't be done now (GM5-19): the tooltip of its button. What a class or a
    /// skill forbids names the passive, the skill or the effect (GM5-74), the first of several (<see cref="Battle.ForbiddenBy"/>).
    /// </summary>
    /// <param name="action">What it is to the rules (<see cref="ActionRestriction"/>'s names).</param>
    public static string Why(Refusal refusal, Battle battle, double cost, string action) => refusal switch
    {
        Refusal.TooFewActionPoints => $"You need {Number(cost)} AP, you have {Number(battle.ActionPoints)}",
        Refusal.NoTarget => ChooseEnemy,
        Refusal.AnswerFirst => "Answer the question first",
        Refusal.HeldFast when Battle.HeldBy(battle.Current!) is { } held => held.Effect is BattleEffect.Status ? $"You can't flee while {held.Name}" : $"{held.Name} keeps you from fleeing",
        Refusal.Forbidden => battle.ForbiddenBy(action) is { Name.Length: > 0 } cause ? $"{cause.Name} forbids it" : "A class or a skill forbids it",
        // What only a skill is refused for gets its words with the skills' row (GM8).
        _ => battle.Outcome is not null ? "The battle is over" : NotYourTurn,
    };

    public const string NotYourTurn = "It isn't your turn";
    public const string ChooseEnemy = "Choose an enemy";
    public const string ChooseFriend = "Choose yourself or an ally";

    /// <summary>What an item's button says: what pressing it does, or why it can't be used (the old picker's <c>reason</c>).</summary>
    public static string Use(ItemConsumable consumable, Refusal? refusal, Battle battle, Fighter user) => refusal switch
    {
        null => consumable.Use == ItemConsumable.Poison ? "Throw" : "Use",
        Refusal.NotForBattle => "No usable effect",
        Refusal.NoTarget => consumable.Use == ItemConsumable.Poison ? ChooseEnemy : ChooseFriend,
        Refusal.TooManyTraps => $"Trap limit reached ({battle.TrapsOf(user.Side)}/{battle.TrapLimitOf(user)})",
        Refusal.TooFewActionPoints => "Not enough AP",
        _ => Why(refusal.Value, battle, Battle.ItemCost, ActionRestriction.Item),
    };

    /// <summary>What a spell's button says: that pressing it casts it, or why it can't be cast (the old picker's <c>reason</c>).</summary>
    public static string Cast(Spell spell, Refusal? refusal, Battle battle) => refusal switch
    {
        null => "Cast",
        Refusal.NotItsSpell => "You don't know this spell",
        Refusal.OthersSpell => "Only others can cast it",
        Refusal.RaceCannotCast => "Your race can't cast spells",
        Refusal.NoTarget => spell.Target switch
        {
            Spell.Enemy => ChooseEnemy,
            Spell.OtherAlly => "Choose an ally",
            Spell.FallenAlly => "Choose a fallen ally",
            Spell.EnemyOrAlly => "Choose an enemy, yourself or an ally",
            _ => ChooseFriend,
        },
        Refusal.NoSecondTarget => "No second target",
        Refusal.NoFallenEnemy => "No defeated enemy",
        Refusal.NoSuchCreature => "Its creature isn't in the game yet",
        Refusal.TooManySummons => "Summon already active",
        Refusal.SpellUnfinished => "It can't be cast yet",
        Refusal.TooFewActionPoints => "Not enough AP",
        Refusal.TooLittleMana => "Not enough Mana",
        Refusal.TooFewHp => "Not enough HP",
        _ => Why(refusal.Value, battle, 0, ActionRestriction.Spell),
    };

    /// <summary>
    /// The pickers' line: "4 AP remaining · 94 Mana · Traps 1/1 · Bandit targeted" (the traps with the items only);
    /// <paramref name="notNow"/> stands in place of the Action Points: why the player can't do anything now.
    /// </summary>
    public static string Resources(Battle battle, Fighter user, Fighter? target, bool traps, Refusal? notNow = null) => string.Join(" · ", new[]
    {
        notNow is { } refusal ? Why(refusal, battle, 0, "") : $"{Number(battle.ActionPoints)} AP remaining",
        $"{Number(user.Sheet.Mana)} Mana",
        traps ? $"Traps {battle.TrapsOf(user.Side)}/{battle.TrapLimitOf(user)}" : null,
        target is null ? "No target" : $"{target.Name} targeted",
    }.OfType<string>());

    /// <summary>How many whole turns of its bearer's an effect still lasts (GM5-16), this one counted; none: no turn ends it, or it ends as its next turn begins.</summary>
    public static int? TurnsLeft(TimedEffect effect, Fighter bearer, bool acting) =>
        effect.Ends is { } ends && ends - bearer.Turns - (acting ? 0 : 1) is > 0 and var left ? left : null;

    /// <summary>An effect as the card and the icons name it: "Barkskin Tonic · 3 turns", "Arcane Infusion · 2 attacks", "Ice Mirror · 2 images · 3 turns", "Spring Trap · Armed", "Guard" (GM5-14; the old "3 turn(s)").</summary>
    public static string Effect(TimedEffect effect, Fighter bearer, bool acting) =>
        effect.Effect is BattleEffect.Trap ? $"{effect.Name} · Armed"
        : (effect.Effect switch
            {
                BattleEffect.Charge { Left: { } left } => $"{effect.Name} · {(left == 1 ? "1 attack" : $"{left} attacks")}",
                BattleEffect.Images { Left: var left } => $"{effect.Name} · {(left == 1 ? "1 image" : $"{left} images")}",
                _ => effect.Name,
            })
            + (effect.Effect is not BattleEffect.Stanced && TurnsLeft(effect, bearer, acting) is { } turns ? $" · {(turns == 1 ? "1 turn" : $"{turns} turns")}" : "");

    /// <summary>
    /// What a weather does, in plain words, a line each (GM5-154): what each element's spells deal more or less (those with the same
    /// on one line, the best first), then what else it changes for everybody, worded as what a consumable does (<see cref="EffectWords"/>).
    /// </summary>
    public static IReadOnlyList<string> Weather(BattleWeather weather, BattleRules rules)
    {
        static string Deal(string spells, double percent) =>
            $"{spells} deal {(percent == 0 ? "the usual" : $"{Number(Math.Abs(percent))}% {(percent > 0 ? "more" : "less")}")} damage";
        var does = weather.Does;
        // (What every spell has and its element's are added.)
        var lines = does.SpellDamage.Where(spell => spell.Value != 0).GroupBy(spell => does.EverySpellDamage + spell.Value, spell => Element(spell.Key))
            .OrderByDescending(group => group.Key).Select(group => Deal(BattleStory.All([.. group]) + " spells", group.Key)).ToList();
        if (does.EverySpellDamage != 0)
            lines.Add(Deal(lines.Count > 0 ? "All other spells" : "Spells", does.EverySpellDamage));
        lines.AddRange(does.Effects.Where(effect => BattleStatus.Kinds.Contains(effect.GetType())).Select(effect => effect switch
        {
            // (Those are worded for whoever drinks something: "spells aimed at you", a weapon's damage.)
            IncomingSpellMissChance misses => $"Spells miss {Number(misses.Amount)}% of the time",
            OutgoingAttackDamagePercent { AttackKinds.Count: 0 } all => Deal("Attacks and spells", all.Amount),
            IncomingRaceDamagePercent => rules.Items.EffectLabel(effect, rules.Sheets),
            _ => EffectLabels.Capital(EffectWords.Of(effect)),
        }));
        return lines.Count > 0 ? lines : ["Changes nothing in battle"];
    }

    /// <summary>
    /// How long the weather still lasts, if somebody made it (GM5-177): "2 turns left"; none: it is the place's own. Not who made it, and
    /// not whose turns they are: those of whoever made it, or of another of that side.
    /// </summary>
    public static string? WeatherLasts(Battle battle) => battle.WeatherTurnsLeft switch
    {
        null => null,
        0 => "Less than 1 turn left",
        1 => "1 turn left",
        { } turns => $"{turns} turns left",
    };

    /// <summary>A field that lies over the battle and how long it still does, counted as the weather's turns are: "Static Field · 2 turns".</summary>
    public static string Field(BattleField field, Battle battle) => battle.TurnsLeft(field) switch
    {
        0 => field.Name,
        1 => $"{field.Name} · 1 turn",
        var turns => $"{field.Name} · {turns} turns",
    };

    /// <summary>What a piece of armour has gathered: "Stormplate · 2/5 charges · +20% next damage" (the old card's line).</summary>
    public static string Charges(Gathered gathered) =>
        $"{gathered.Item} · {gathered.Charges}/{Number(gathered.Most)} charges · +{Number(gathered.Percent)}% next damage";

    /// <summary>The question an artifact asks after damage: "You took 27 damage. Return 5.4 Fire power to Bandit Captain?"</summary>
    public static string Question(Reaction reaction, Battle battle) =>
        $"{battle.Find(reaction.Fighter)!.Name} took {Number(reaction.Damage)} damage. Return {Number(reaction.Power)} {Element(reaction.Element)} power to {battle.Find(reaction.Attacker)!.Name}?";

    public static string Element(string element) => element.Length == 0 ? "" : char.ToUpperInvariant(element[0]) + element[1..];

    /// <summary>The old <c>formatValue</c>.</summary>
    public static string Number(double value) => SheetTexts.Value(value);
}
