using Statventure.Game.Data.Battles;

namespace Statventure.Game.Session;

// The battle the open character is in (GM5 step C2; Docs/Game/Combat.md, "How it works"): kept here because the sheet and
// the inventory are locked by it (GM5-11, GM5-15) and the save will hold it (step A11: until then leaving the character
// or closing the game ends it, with the hero as the last action left them). Whoever starts one hands it over by
// EnterBattle; the battle's screen shows it and plays it (Screens/Battle/BattleScreen.cs).
public sealed partial class GameSession
{
    /// <summary>The hero's id in a battle (the old <c>player</c>).</summary>
    public const string HeroInBattle = "player";

    /// <summary>The battle the open character is in, or none: also one that is over, until its screen is left.</summary>
    public Battle? Battle { get; private set; }

    /// <summary>Whether a battle is being fought: equipment, attributes and everything else on the sheet are locked.</summary>
    public bool InBattle => Battle is { Outcome: null };

    /// <summary>A battle was entered or left.</summary>
    public event Action? BattleChanged;

    /// <summary>
    /// The open character enters <paramref name="battle"/>, begun or not. Its hero is the fighter <see cref="HeroInBattle"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">No character is open, or it is in a battle.</exception>
    public void EnterBattle(Battle battle)
    {
        if (Current is null)
            throw new InvalidOperationException("no character is open");
        if (Battle is not null)
            throw new InvalidOperationException("the character is in a battle already");
        if (battle.Find(HeroInBattle) is not { IsHero: true })
            throw new ArgumentException($"the battle has no hero \"{HeroInBattle}\"", nameof(battle));
        Battle = battle;
        BattleChanged?.Invoke();
    }

    /// <summary>
    /// The open character as the battle has it now, saved: after everything that happened in it. The favourites stay the
    /// save's: they can be changed during a battle, which doesn't know them.
    /// </summary>
    public void SaveBattle()
    {
        if (Battle is not { } battle)
            return;
        var hero = battle.Find(HeroInBattle)!.Sheet;
        Change(save => save with { Hero = hero.Gear is { } gear ? hero with { Gear = gear with { Favourites = save.Hero.GearOrEmpty.Favourites } } : hero });
    }

    /// <summary>The battle is left behind: it is over and its result was seen, its loot taken or left.</summary>
    public void LeaveBattle()
    {
        if (Battle is null)
            return;
        Battle = null;
        BattleChanged?.Invoke();
    }
}
