using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.World;
using Statventure.Game.Data.World.Weather;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Session;

// The battle the open character is in (GM5 step C2; Docs/Game/Combat.md, "How it works"): kept here because the sheet and
// the inventory are locked by it (GM5-11, GM5-15) and the save holds it (GM5-2, save.game's version 4): with the hero after every
// action, and once more as the character is left. Whoever starts one hands it over by EnterBattle; the battle's screen shows it and
// plays it (Screens/Battle/BattleScreen.cs), and opens again the one a save has.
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

    /// <summary>The open character and the battle as they stand now, saved in one: after everything that happened in it.</summary>
    /// <param name="page">What the battle's page shows now; none: as it was.</param>
    public void SaveBattle(BattlePage? page = null)
    {
        if (Battle is null)
            return;
        KeepPage(page ?? BattlePage);
        // The favourites stay the save's: they can be changed during a battle, which doesn't know them; one goes with the last copy (fault T 12).
        var hero = Battle.Find(HeroInBattle)!.Sheet;
        Change(save => WithBattle(save) with
        {
            Hero = hero.Gear is { } gear ? hero with { Gear = gear with { Favourites = [.. save.Hero.GearOrEmpty.Favourites.Where(gear.Items.Contains)] } } : hero,
        });
    }

    /// <summary>What the battle's page shows now, where nothing happened (a target chosen): saved with what happens next, or as the character is left.</summary>
    public void KeepPage(BattlePage page) => BattlePage = Battle is null ? BattlePage.Empty : page;

    /// <summary>The battle is left behind: it is over and its result was seen, its loot taken or left. Or the save has one that can't be gone on with.</summary>
    /// <param name="takes">What the hero takes along of it, saved in one with the end of the battle: nothing can be taken twice.</param>
    public void LeaveBattle(Func<ActorSheet, ActorSheet>? takes = null)
    {
        if (Battle is null && Current?.Battle is null)
            return;
        (Battle, BattlePage) = (null, BattlePage.Empty);
        Change(save => save with { Hero = takes?.Invoke(save.Hero) ?? save.Hero, Battle = null });
        BattleChanged?.Invoke();
    }

    /// <summary>
    /// <paramref name="save"/> with the battle as it stands now and what its page shows; the very same in no battle. Its hero has been the
    /// battle's since the last action, and may be more by now: once it is over the sheet can be changed before its result is left.
    /// </summary>
    SaveGame WithBattle(SaveGame save)
    {
        if (Battle is not { } battle)
            return save;
        var state = battle.ToState([HeroInBattle], BattlePage);
        // What no save takes (data nobody checked can have brought it in) is fought to its end and not saved: the hero is.
        if (RecordChecks.Check(state) is [var problem, ..])
        {
            Log.Warning("Session", $"the battle can't be saved: {problem}");
            return save with { Battle = null };
        }
        return save with { Battle = state };
    }

    BattleRules? _battleRules;

    /// <summary>
    /// The rules of a battle on the game's data, read when the first one needs them; none without it, or when its items or races can't be
    /// read: then no battle can start, and one a save has waits in it. (What a battle's state names must be known here, or a saved one loses it
    /// as it is opened.)
    /// </summary>
    internal BattleRules? RulesOfBattles()
    {
        if (_battleRules is null && _data is { } data && GearRules() is { } gear)
            _battleRules = new(gear.Items, gear.Context) { Elements = BattleElements.Read(data), Weathers = BattleWeathers.Read(data) };
        return _battleRules;
    }

    WeatherRules? _weather;
    bool _weatherRead;

    /// <summary>The weather's rules on the game's world (read once, when a battle in the open first asks; none without a world, or when its weather can't be read).</summary>
    WeatherRules? Weather()
    {
        if (!_weatherRead && Continent is not null)
        {
            _weatherRead = true;
            try
            {
                _weather = WeatherRecords.Rules(WorldTables.Load(_data!));
            }
            catch (Exception e) when (e is DataFileException or ArgumentException)
            {
                Log.Warning("Session", $"the weather can't be read: {e.Message}");
            }
        }
        return _weather;
    }

    /// <summary>
    /// The weather a battle in the open starts in where the open character stands now (WX2, GM5-P9), for whoever starts one on the map to hand to
    /// the battle with its fighters; none under a clear sky, and where there is no world. Indoors and underground a battle has none
    /// (WX17): who starts one there doesn't ask.
    /// </summary>
    internal BattleWeather? WeatherForABattle()
    {
        if (Current?.World is not { } world || Weather() is not { } weather || RulesOfBattles() is not { } rules)
            return null;
        var at = world.Standing();
        return rules.Weathers.InTheOpen(weather.WeatherAt(world.Seed, new(at.X, at.Y), world.Minute).Kind.Id);
    }

    /// <summary>
    /// The battle of a save that is opened (<see cref="BattleState.Corrected"/>, silently as the old game), for <paramref name="save"/>'s hero, whose
    /// sheet stays the save's own; or none when there is no going on with it: the hero is then as the last action left them. Where the
    /// rules can't be read it stays as it is, or one start with broken data would cost it.
    /// </summary>
    BattleState? CorrectedBattle(string from, SaveGame save)
    {
        if (save.Battle is not { } battle)
            return null;
        var good = battle;
        if (RulesOfBattles() is { } rules)
        {
            good = battle.Corrected(rules, new Dictionary<string, ActorSheet> { [HeroInBattle] = save.Hero });
            good = good?.Fighters.Any(fighter => fighter is { Id: HeroInBattle, Side: BattleSide.Party, SummonedBy: null }) == true
                ? good with { Fighters = [.. good.Fighters.Select(fighter => fighter.Id == HeroInBattle ? fighter with { Sheet = null } : fighter)] } : null;
        }
        // (What the save's checks refuse could never be saved again.)
        if (good is null || RecordChecks.Check(good).Count > 0)
        {
            Log.Info("Session", $"{from}: the battle can't go on, it is dropped");
            return null;
        }
        if (good != battle)
            Log.Info("Session", $"{from}: the battle corrected as the old game did");
        return good;
    }
}
