using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Session;

// The battle the open character is in (GM5 step C2; Docs/Game/Combat.md, "How it works"): kept here because the sheet and
// the inventory are locked by it (GM5-11, GM5-15) and the save will hold it (step A11: Battle.ToState and BattlePage are what
// it will hold; until it has the field, leaving the character or closing the game ends the battle, with the hero as the last
// action left them). Whoever starts one hands it over by EnterBattle; the battle's screen shows it and plays it
// (Screens/Battle/BattleScreen.cs).
public sealed partial class GameSession
{
    /// <summary>The hero's id in a battle (the old <c>player</c>).</summary>
    public const string HeroInBattle = "player";

    /// <summary>The battle the open character is in, or none: also one that is over, until its screen is left.</summary>
    public Battle? Battle { get; private set; }

    /// <summary>What the battle's page showed as it was last saved: what it starts with.</summary>
    public BattlePage BattlePage { get; private set; } = BattlePage.Empty;

    /// <summary>Whether a battle is being fought: equipment, attributes and everything else on the sheet are locked.</summary>
    public bool InBattle => Battle is { Outcome: null };

    /// <summary>A battle was entered or left.</summary>
    public event Action? BattleChanged;

    /// <summary>
    /// The open character enters <paramref name="battle"/>, begun or not. Its hero is the fighter <see cref="HeroInBattle"/>.
    /// </summary>
    /// <param name="page">What its page showed when it was left, one opened again.</param>
    /// <exception cref="InvalidOperationException">No character is open, or it is in a battle.</exception>
    public void EnterBattle(Battle battle, BattlePage? page = null)
    {
        if (Current is null)
            throw new InvalidOperationException("no character is open");
        if (Battle is not null)
            throw new InvalidOperationException("the character is in a battle already");
        if (battle.Find(HeroInBattle) is not { IsHero: true })
            throw new ArgumentException($"the battle has no hero \"{HeroInBattle}\"", nameof(battle));
        (Battle, BattlePage) = (battle, page ?? BattlePage.Empty);
        BattleChanged?.Invoke();
    }

    /// <summary>
    /// The open character as the battle has it now, saved: after everything that happened in it. The favourites stay the
    /// save's: they can be changed during a battle, which doesn't know them; one goes with the last copy (fault T 12).
    /// </summary>
    /// <param name="page">What the battle's page shows now; none: as it was.</param>
    public void SaveBattle(BattlePage? page = null)
    {
        if (Battle is not { } battle)
            return;
        BattlePage = page ?? BattlePage;
        var hero = battle.Find(HeroInBattle)!.Sheet;
        Change(save => save with { Hero = hero.Gear is { } gear ? hero with { Gear = gear with { Favourites = [.. save.Hero.GearOrEmpty.Favourites.Where(gear.Items.Contains)] } } : hero });
    }

    /// <summary>The battle is left behind: it is over and its result was seen, its loot taken or left.</summary>
    /// <param name="takes">What the hero takes along of it, saved in one with the end of the battle: nothing can be taken twice.</param>
    public void LeaveBattle(Func<ActorSheet, ActorSheet>? takes = null)
    {
        if (Battle is null)
            return;
        (Battle, BattlePage) = (null, BattlePage.Empty);
        if (takes is not null)
            Change(save => save with { Hero = takes(save.Hero) });
        BattleChanged?.Invoke();
    }
}
