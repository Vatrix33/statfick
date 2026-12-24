using Statventure.Game.Data.Battles;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>What the log needs to know of an event as it happened, and couldn't ask the battle later (GM5 step C3).</summary>
public class BattleEventsTests
{
    const string Tonic = "consumable-barkskin-tonic", Trap = "consumable-spring-trap";

    [Fact]
    public void AnEffectSaysHowManyTurnsOfItsBearersItLasts()
    {
        // "Lasts 3 turns." The player's own turn is running (their second), their friend's isn't, who had none yet.
        foreach (var bearer in new[] { "hero", "friend" })
        {
            var table = Begun(Carrying(Hero(), Tonic, Trap), Friend(speed: 5), Foe(speed: 5));
            table.Do(battle => battle.EndTurn());
            Assert.Equal(("hero", 2, 0), (table.Battle.Current!.Id, table.Battle.Current.Turns, table.Battle.Find("friend")!.Turns));
            var began = table.Do(battle => battle.Use(Tonic, battle.Find(bearer)), 0.999).OfType<EffectBegan>().Single();
            Assert.Equal((bearer, 3), (began.Fighter, began.Turns));
            // The turn it was used in is one of them.
            var (turns, running) = (bearer == "hero" ? 1 : 0, true);
            while (running)
                foreach (var one in table.Do(battle => battle.EndTurn()))
                {
                    running &= one is not EffectEnded;
                    turns += running && one is TurnBegan turn && turn.Fighter == bearer ? 1 : 0;
                }
            Assert.Equal(3, turns);
        }
        // No turn ends a trap.
        var placed = Begun(Carrying(Hero(), Tonic, Trap), Foe()).Do(battle => battle.Use(Trap, battle.Find("hero")), 0.999).OfType<EffectBegan>().Single();
        Assert.Null(placed.Turns);
    }
}
