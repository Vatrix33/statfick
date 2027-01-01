using System.Globalization;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// What floats up over a fighter (the old stage's <c>floatText</c>): the words, whose, and how it looks (the class
/// <c>float-…</c> of <c>game.css</c>: damage, crit, heal, mana, miss, buff, debuff).
/// </summary>
readonly record struct StageSign(string Fighter, string Text, string Look)
{
    /// <summary>
    /// What <paramref name="e"/> shows, or nothing: HP and Mana that come and go, a miss, and the few words the old stage had
    /// (a lost turn, roots, a rise). Mana the enemies get isn't shown (<paramref name="party"/>: whether the fighter is one of
    /// the player's side), nor what a barrier took: the number is what reached HP. The other effects have their icons.
    /// </summary>
    public static StageSign? Of(BattleEvent e, bool critical = false, bool party = true) => e switch
    {
        HpLost { Amount: > 0 } lost => new(lost.Fighter, Number(lost.Amount), critical ? "crit" : "damage"),
        HpRestored { Amount: > 0 } got => new(got.Fighter, "+" + Number(got.Amount), "heal"),
        ManaRestored { Amount: > 0 } got when party => new(got.Fighter, $"+{Number(got.Amount)} MP", "mana"),
        StrikeMissed missed => new(missed.Target, "Miss", "miss"),
        TurnLost lost => new(lost.Fighter, lost.How switch
        {
            SpellPart.Hold.Held => "Held",
            SpellPart.Hold.Stone => "Stone",
            SpellPart.Hold.Ice => "In ice",
            SpellPart.Hold.Asleep => "Asleep",
            _ => "Stunned",
        }, lost.How == SpellPart.Hold.Ice ? "buff" : "debuff"),
        LossAwaits { Loss: ActionPointLoss.Roots } roots => new(roots.Fighter, "Rooted", "debuff"),
        RoseAgain rose => new(rose.Fighter, "Risen", "buff"),
        _ => null,
    };

    static string Number(double amount) => amount.ToString("0", CultureInfo.InvariantCulture);
}
