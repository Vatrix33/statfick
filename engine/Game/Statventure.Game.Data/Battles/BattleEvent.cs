namespace Statventure.Game.Data.Battles;

/// <summary>What kind of thing made something happen in a battle.</summary>
public enum CauseKind
{
    /// <summary>An item's effect (its id).</summary>
    Item,

    /// <summary>An effect that lasts on the fighter (its <see cref="TimedEffect.Key"/>).</summary>
    Effect,

    /// <summary>The fighter's race (its id).</summary>
    Race,

    /// <summary>What the fighter is by itself (an enemy's own Mana).</summary>
    Nature,
}

/// <summary>What made something happen: its kind, its id and the name a player knows it by.</summary>
public sealed record Cause(CauseKind Kind, string Id, string Name);

/// <summary>What takes Action Points off a turn's start.</summary>
public enum ActionPointLoss
{
    Roots,
    Stagger,
    Traps,
}

/// <summary>
/// Something that happened in a battle (GM5-P2; Docs/Game/Combat.md, "How it works", step A3). The rules report these in
/// their order; the stage, the log and the sounds read them. No text is in them: sentences are the log's (step C3).
/// Fighters are named by id.
/// </summary>
public abstract record BattleEvent;

/// <summary>The battle begins: everybody stands.</summary>
public sealed record BattleBegan : BattleEvent;

/// <summary>A fighter's turn: it can act.</summary>
public sealed record TurnBegan(string Fighter, double ActionPoints) : BattleEvent;

/// <summary>A fighter ends its turn.</summary>
public sealed record TurnEnded(string Fighter) : BattleEvent;

/// <summary>A stunned fighter loses its turn.</summary>
public sealed record TurnLost(string Fighter) : BattleEvent;

/// <summary>A summon's time is over and it goes home. Not a fall.</summary>
public sealed record WentHome(string Fighter) : BattleEvent;

/// <summary>HP came back; <paramref name="By"/>: who healed, if a fighter did.</summary>
public sealed record HpRestored(string Fighter, double Amount, Cause Cause, string? By) : BattleEvent;

/// <summary>Mana came back.</summary>
public sealed record ManaRestored(string Fighter, double Amount, Cause Cause) : BattleEvent;

/// <summary>
/// Damage: <paramref name="Amount"/> of it reached HP, <paramref name="Absorbed"/> a barrier (either may be 0);
/// <paramref name="By"/>: whose doing it is, if a fighter's.
/// </summary>
public sealed record HpLost(string Fighter, double Amount, double Absorbed, string? Element, Cause Cause, string? By) : BattleEvent;

/// <summary>A fighter fell; <paramref name="By"/>: whose doing it is, if a fighter's.</summary>
public sealed record Fell(string Fighter, string? By) : BattleEvent;

/// <summary>An effect took hold.</summary>
public sealed record EffectBegan(string Fighter, TimedEffect Effect) : BattleEvent;

/// <summary>An effect's time is over.</summary>
public sealed record EffectEnded(string Fighter, TimedEffect Effect) : BattleEvent;

/// <summary>An effect was taken away before its time.</summary>
public sealed record EffectCured(string Fighter, TimedEffect Effect, Cause Cause) : BattleEvent;

/// <summary>A barrier that lasts was raised to <paramref name="Barrier"/>.</summary>
public sealed record BarrierRaised(string Fighter, double Barrier, Cause Cause) : BattleEvent;

/// <summary>A banner rose over a side for the battle: more damage and more Armor, in percent.</summary>
public sealed record BannerRaised(string Fighter, BattleSide Side, double DamagePercent, double ArmorPercent, Cause Cause) : BattleEvent;

/// <summary>A turn starts with fewer Action Points.</summary>
public sealed record ActionPointsLost(string Fighter, double Amount, ActionPointLoss Loss) : BattleEvent;

/// <summary>A turn starts with more Action Points.</summary>
public sealed record ActionPointsGained(string Fighter, double Amount, Cause Cause) : BattleEvent;

/// <summary>A steadfast fighter loses none of the Action Points it would have lost.</summary>
public sealed record FootingKept(string Fighter) : BattleEvent;
