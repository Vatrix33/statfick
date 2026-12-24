using Statventure.Game.Data.Battles;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>
/// <b>Stand-in until step A10</b>, which brings the enemies' judgement: what a fighter the player doesn't move does, an enemy
/// or a summon of either side. It strikes the first of its living foes as long as it can, then ends its turn. The one place
/// that decides for them.
/// </summary>
static class EnemyStandIn
{
    /// <summary>One action of the fighter whose turn it is, and what happened.</summary>
    public static IReadOnlyList<BattleEvent> Act(Battle battle) =>
        battle.Current is { } fighter && battle.FoesOf(fighter).FirstOrDefault() is { } foe && battle.WhyNotAttack(foe) is null
            ? battle.Attack(foe)
            : battle.EndTurn();
}
