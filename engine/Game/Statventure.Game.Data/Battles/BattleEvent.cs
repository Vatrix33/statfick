using Statventure.Records;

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

    /// <summary>A reaction of two elements (its id).</summary>
    Reaction,

    /// <summary>A passive or a skill of the fighter's classes (its id).</summary>
    Class,

    /// <summary>A spell somebody cast (its id).</summary>
    Spell,
}

/// <summary>What made something happen: its kind, its id and the name a player knows it by.</summary>
[NotAPackKind]
[Record("battle.cause", 1)]
public sealed record Cause([property: Field(1)] CauseKind Kind, [property: Field(2)] string Id, [property: Field(3)] string Name);

/// <summary>What takes Action Points off a turn's start.</summary>
public enum ActionPointLoss
{
    Roots,
    Stagger,
    Traps,
    Shock,
    Spell,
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
public sealed record TurnLost(string Fighter) : BattleEvent
{
    /// <summary>The way a spell holds it (<see cref="Magic.SpellPart.Hold.As"/>: held, stone, ice, asleep); none: it is stunned.</summary>
    public string? How { get; init; }
}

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
public sealed record HpLost(string Fighter, double Amount, double Absorbed, string? Element, Cause Cause, string? By) : BattleEvent
{
    /// <summary>The other element of a blow that has two (a weapon with an elemental rune).</summary>
    public string? SecondElement { get; init; }

    /// <summary>A share of what somebody else took, which a link passes on or moves (<see cref="BattleEffect.Link"/>).</summary>
    public bool Shared { get; init; }
}

/// <summary>A fighter fell; <paramref name="By"/>: whose doing it is, if a fighter's.</summary>
public sealed record Fell(string Fighter, string? By) : BattleEvent;

/// <summary>An effect took hold.</summary>
public sealed record EffectBegan(string Fighter, TimedEffect Effect) : BattleEvent
{
    /// <summary>How many turns of the fighter's it lasts, counted as it began; none: no turn ends it.</summary>
    public int? Turns { get; init; }
}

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

/// <summary>A fighter attacks: what it has left of its Action Points. Its strikes follow.</summary>
public sealed record AttackBegan(string Fighter, string Target, double ActionPoints) : BattleEvent;

/// <summary>A strike landed; what it does follows (<see cref="HpLost"/> with the weapon as its cause; none: it did nothing).</summary>
public sealed record StrikeLanded(string Fighter, string Target, Weapon Weapon, bool OffHand, bool Critical) : BattleEvent
{
    /// <summary>The one struck guards, and the Armor its guard adds took some of the damage.</summary>
    public bool Guarded { get; init; }
}

/// <summary>A strike missed.</summary>
public sealed record StrikeMissed(string Fighter, string Target, Weapon Weapon, bool OffHand) : BattleEvent;

/// <summary>A strike that landed strikes once more by itself (Noble Hero).</summary>
public sealed record StruckAgain(string Fighter, string Target, Weapon Weapon) : BattleEvent;

/// <summary>A part of a hit: its element and its damage.</summary>
public readonly record struct LightPart(string Element, double Amount);

/// <summary>Basic damage split into light of four elements (the Golden Apex); what it does in all follows.</summary>
public sealed record LightSplit(string Fighter, string Target, IReadOnlyList<LightPart> Parts) : BattleEvent;

/// <summary>What would have brought a fighter down leaves it at <paramref name="Hp"/> HP.</summary>
public sealed record Saved(string Fighter, double Hp, Cause Cause) : BattleEvent
{
    /// <summary>The chance in percent it came true at; none: it was certain.</summary>
    public double? Chance { get; init; }
}

/// <summary>A fighter that was down stands again, with <paramref name="Hp"/> HP.</summary>
public sealed record RoseAgain(string Fighter, double Hp, Cause Cause) : BattleEvent;

/// <summary>A Phoenix Plume has claimed a fallen hero: they rise as its wearer's next turn starts.</summary>
public sealed record PlumeKindled(string Fighter, string Wearer, Cause Cause) : BattleEvent;

/// <summary>A hit was made weaker by <paramref name="Amount"/> before it hurt.</summary>
public sealed record DamageSoftened(string Fighter, double Amount, Cause Cause) : BattleEvent;

/// <summary>
/// A part of the damage or healing a fighter would get went to its allies instead, <paramref name="Each"/> to each of them
/// (nobody there to take it: it is gone).
/// </summary>
public sealed record BurdenShared(string Fighter, double Amount, double Each, int Allies, bool Healing, Cause Cause) : BattleEvent;

/// <summary>Mana was spent or taken; <paramref name="By"/>: who took it, if a fighter did.</summary>
public sealed record ManaLost(string Fighter, double Amount, Cause Cause, string? By) : BattleEvent;

/// <summary>Something worn has <paramref name="Charges"/> charges of at most <paramref name="Most"/> now.</summary>
public sealed record Charged(string Fighter, int Charges, double Most, Cause Cause) : BattleEvent;

/// <summary>What was gathered goes into this action or strike: its damage + <paramref name="Percent"/> %.</summary>
public sealed record PowerReleased(string Fighter, double Percent, Cause Cause) : BattleEvent;

/// <summary>A fighter's next attack will do <paramref name="Percent"/> % more damage.</summary>
public sealed record AttackReadied(string Fighter, double Percent, Cause Cause) : BattleEvent;

/// <summary>An effect that would have come didn't take hold: the fighter can't have it.</summary>
public sealed record EffectRefused(string Fighter, TimedEffect Effect, Cause Cause) : BattleEvent;

/// <summary>A hero may answer damage; the battle waits for the word (<see cref="Battle.Answer"/>).</summary>
public sealed record ReactionOffered(Reaction Reaction) : BattleEvent;

/// <summary>A hero let an answer to damage pass.</summary>
public sealed record ReactionDeclined(Reaction Reaction) : BattleEvent;

/// <summary>A fighter answers damage: the Mana it costs and what it does follow.</summary>
public sealed record Reacted(Reaction Reaction) : BattleEvent;

/// <summary>Somebody came into the battle to <paramref name="Summoner"/>'s side.</summary>
public sealed record Summoned(string Fighter, string Summoner, Cause Cause) : BattleEvent;

/// <summary>The season of something worn turned, or a spell that goes by the season is cast in this one (Wheel of the Year).</summary>
public sealed record SeasonTurned(string Fighter, string Season, Cause Cause) : BattleEvent;

/// <summary>
/// A fighter uses an item: on whom (nobody chosen: on whoever it is made for) and what it has left of its Action Points. What
/// it does follows.
/// </summary>
public sealed record ItemUsed(string Fighter, string? Target, Cause Item, double ActionPoints) : BattleEvent;

/// <summary>A cure of everything gave back the Action Points that waited to be taken off a fighter's next turn.</summary>
public sealed record LossesLifted(string Fighter, WaitingLosses Losses, Cause Cause) : BattleEvent;

/// <summary>A cure found nothing harmful on a fighter.</summary>
public sealed record NothingToCure(string Fighter, Cause Cause) : BattleEvent;

/// <summary>A fighter's next turn will start with fewer Action Points: <paramref name="Amount"/> by this cause.</summary>
public sealed record LossAwaits(string Fighter, double Amount, ActionPointLoss Loss, Cause Cause) : BattleEvent;

/// <summary>A loss of Action Points didn't take hold: the fighter can't have it.</summary>
public sealed record LossRefused(string Fighter, ActionPointLoss Loss, Cause Cause) : BattleEvent;

/// <summary>A trap of <paramref name="Fighter"/>'s goes off against <paramref name="Attacker"/> and is gone. What it does follows.</summary>
public sealed record TrapSprung(string Fighter, string Attacker, TrapKind Trap, Cause Cause) : BattleEvent;

/// <summary>
/// <paramref name="Fighter"/>'s spell sets off a reaction with statuses <paramref name="Target"/> bears (their ids); its hit does
/// <paramref name="DamagePercent"/> % more. What it does follows, the hit too, if the reaction comes with it.
/// </summary>
public sealed record ElementsReacted(string Fighter, string Target, Cause Reaction, IReadOnlyList<string> Statuses, double DamagePercent) : BattleEvent;

/// <summary>A fighter guards or evades until its next turn: what it has left of its Action Points.</summary>
public sealed record StanceTaken(string Fighter, Stance Stance, double ActionPoints) : BattleEvent
{
    /// <summary>Whether it had this stance already: the log tells it all the same, but nobody is seen or heard doing it (GM5-201).</summary>
    public bool Again { get; init; }
}

/// <summary>A fighter meditates: what it has left of its Action Points. The Mana follows (none: it had all of it).</summary>
public sealed record Meditated(string Fighter, double ActionPoints) : BattleEvent;

/// <summary>A fighter tried to flee with its side, at a chance in percent: the battle is over if it <paramref name="Escaped"/>.</summary>
public sealed record EscapeTried(string Fighter, double Chance, bool Escaped, double ActionPoints) : BattleEvent;

/// <summary>A fall was <paramref name="Fighter"/>'s doing (or their summon's): their kill number <paramref name="Kills"/> in this battle.</summary>
public sealed record KillCredited(string Fighter, string Fallen, int Kills) : BattleEvent;

/// <summary>
/// A fallen enemy pays: the EXP each hero gets, before their own bonus and if they can still get any, and the party's
/// silver. Both are on the sheets already.
/// </summary>
public sealed record Paid(string Enemy, double Experience, double Silver) : BattleEvent;

/// <summary>A hero won with nobody else of their side standing.</summary>
public sealed record WonAlone(string Fighter) : BattleEvent;

/// <summary>A hero won without having lost any HP to damage.</summary>
public sealed record WonUnhurt(string Fighter) : BattleEvent;

/// <summary>The battle is over, and what it brought in EXP and silver; the loot is in <see cref="Battle.Spoils"/>.</summary>
public sealed record BattleEnded(BattleOutcome Outcome, double Experience, double Silver) : BattleEvent;

/// <summary>A skill is used; <paramref name="Target"/>: whom its user picked, if anybody; <paramref name="ActionPoints"/>: what is left.</summary>
public sealed record SkillUsed(string Fighter, string? Target, Cause Skill, double ActionPoints) : BattleEvent;

/// <summary>
/// Somebody casts a spell; <paramref name="Target"/>: whom it is for, whoever stepped in; none: nobody was picked. <paramref name="Cost"/>: the Action Points it costs,
/// <paramref name="ActionPoints"/>: what is left. The Mana and the HP it costs follow, then what it does.
/// </summary>
public sealed record SpellCast(string Fighter, string? Target, Cause Spell, double Cost, double ActionPoints) : BattleEvent;

/// <summary>A spell missed one it was for: it does nothing to them.</summary>
public sealed record SpellMissed(string Fighter, string Target, Cause Spell) : BattleEvent;

/// <summary>A guard on <paramref name="Fighter"/> stops an enemy's spell: it does nothing to them. <paramref name="TurnedBack"/>: it comes back on its caster; what it does there follows.</summary>
public sealed record SpellStopped(string Fighter, string Caster, Cause Spell, bool TurnedBack, Cause By) : BattleEvent;

/// <summary>A rod draws an enemy's spell: it strikes <paramref name="Fighter"/> alone; <paramref name="Meant"/>: whom it was aimed at; none: all of their side, or whoever it would have found.</summary>
public sealed record SpellDrawn(string Fighter, string? Meant, string Caster, Cause Spell, Cause By) : BattleEvent;

/// <summary>An attack or a spell aimed at <paramref name="Fighter"/> strikes an image of theirs: it does nothing to them. <paramref name="Attack"/>: the weapon, the skill or the spell.</summary>
public sealed record ImageStruck(string Fighter, string Attacker, Cause Attack, Cause By) : BattleEvent;

/// <summary>A guard on <paramref name="Fighter"/> turns one hit aside: it does no damage, and nothing else of it takes hold.</summary>
public sealed record HitStopped(string Fighter, string Attacker, Cause By) : BattleEvent;

/// <summary>A spell has laid a field over the whole battle, for so many whole turns; the same one again (<see cref="Battle.Fields"/>) lasts as long as the longer.</summary>
public sealed record FieldLaid(string Fighter, BattleField Field, int Turns) : BattleEvent;

/// <summary>A field's turns are over, or nobody is left who counts them.</summary>
public sealed record FieldOver(BattleField Field) : BattleEvent;

/// <summary>A boss resists what a spell would put on it. What the spell does else isn't touched by that.</summary>
public sealed record SpellResisted(string Fighter, Cause Spell) : BattleEvent;

/// <summary>A spell can't hold somebody in this way again yet (<paramref name="How"/>: <see cref="Magic.SpellPart.Hold.As"/>).</summary>
public sealed record HoldWaits(string Fighter, string How, Cause Spell) : BattleEvent;

/// <summary>Damage reaches nobody: something keeps all of it off <paramref name="Fighter"/>.</summary>
public sealed record DamageKeptOff(string Fighter, Cause By) : BattleEvent;

/// <summary>A blow ends something lasting before its time: it wakes one who sleeps. That it is over (<see cref="EffectEnded"/>) comes right after.</summary>
public sealed record EffectBroken(string Fighter, TimedEffect Effect) : BattleEvent;

/// <summary>A spell goes on to a second target, by what its caster holds (Lament). What it does there follows.</summary>
public sealed record SpellCarried(string Fighter, string Target, Cause Spell, Cause By) : BattleEvent;

/// <summary>A spell is cast a second time at once, for nothing, by what waited for it (Recursion). What it does then follows.</summary>
public sealed record SpellRepeated(string Fighter, string? Target, Cause Spell, Cause By) : BattleEvent;

/// <summary>A skill's die was rolled. Below its highest number nothing more happens and the skill stays ready.</summary>
public sealed record DieRolled(string Fighter, int Roll, int Sides, Cause Skill) : BattleEvent;

/// <summary>Its user stops a running skill by hand; that it is over (<see cref="SkillEnded"/>) and what follows come after.</summary>
public sealed record SkillStopped(string Fighter, Cause Skill) : BattleEvent;

/// <summary>A skill that ran is over.</summary>
public sealed record SkillEnded(string Fighter, Cause Skill) : BattleEvent;

/// <summary>All of a fighter's other skills can be used again.</summary>
public sealed record SkillsRefreshed(string Fighter, Cause Cause) : BattleEvent;

/// <summary>Somebody steps in: what was meant for <paramref name="Meant"/> strikes <paramref name="Fighter"/>.</summary>
public sealed record SteppedIn(string Fighter, string Meant, string Attacker, Cause Cause) : BattleEvent;

/// <summary>Ki came back; <paramref name="Left"/>: what there is now.</summary>
public sealed record KiRestored(string Fighter, double Amount, double Left, Cause Cause) : BattleEvent;

/// <summary>Blood Supplies gained, or used up (below 0); <paramref name="Left"/>: what there is now.</summary>
public sealed record BloodSuppliesChanged(string Fighter, int Amount, int Left, Cause Cause) : BattleEvent;

/// <summary>A turn meter is pushed on, or back (below 0).</summary>
public sealed record MeterPushed(string Fighter, double Amount, Cause Cause) : BattleEvent;

/// <summary>A turn meter isn't pushed back: the fighter can't be harmed so, or stands fast.</summary>
public sealed record PushRefused(string Fighter, Cause Cause) : BattleEvent;

/// <summary>A helpful effect is taken away before its time.</summary>
public sealed record EffectDispelled(string Fighter, TimedEffect Effect, Cause Cause) : BattleEvent
{
    /// <summary>Who takes it for themselves; that it began for them (<see cref="EffectBegan"/>) comes right after, unless they have a better one. None: it is only gone.</summary>
    public string? StolenBy { get; init; }
}

/// <summary>A spell that takes good effects away, and does nothing else to this one, found none.</summary>
public sealed record NothingToDispel(string Fighter, Cause Cause) : BattleEvent;

/// <summary>A weapon changes hands: it is in <paramref name="Fighter"/>'s pack now.</summary>
public sealed record WeaponStolen(string Fighter, string From, string Item, Cause Cause) : BattleEvent;

/// <summary>A fighter did what somebody foretold, or something else.</summary>
public sealed record ForetellingTold(string Foreteller, string Fighter, string Action, bool Right, Cause Cause) : BattleEvent;

/// <summary>
/// Somebody reads what <paramref name="Fighter"/> would do first in its next turn as things stand: what it is, which stance, item,
/// spell or skill, and at whom; all of them none: it would end its turn, or loses it.
/// </summary>
public sealed record IntentRead(string Reader, string Fighter, ChoiceKind? Kind, string? Name, string? Target, Cause Cause) : BattleEvent;

/// <summary>Somebody changes the weather for everybody (<see cref="BattleWeather.Ends"/>: for how long).</summary>
public sealed record WeatherSet(string Fighter, BattleWeather Weather, Cause Cause) : BattleEvent;

/// <summary>The weather somebody set has had its turns; <paramref name="Now"/>: the place's own, which is back, or none.</summary>
public sealed record WeatherOver(BattleWeather Weather, BattleWeather? Now) : BattleEvent;

/// <summary>Action Points lost at once.</summary>
public sealed record TurnForfeited(string Fighter, double ActionPoints, Cause Cause) : BattleEvent;
