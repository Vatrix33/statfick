using Statventure.Game.Data.Battles;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// One thing a spell does (record union <c>spell.part</c>; GM7 step A3; Docs/Game/Magic.md, "How the parts fit together" and "How it
/// works", step A3). A spell's parts happen in their order, each to all it is for before the next begins; a status that goes to those a
/// hit or a healing before it goes to comes with that hit (the reactions need both). Every part says whom it is for
/// (<see cref="To"/>), and may say when (<see cref="When"/>) and how likely (<see cref="Chance"/>).
/// <para>
/// <b>Percent</b> alone is a share of the spell's power (<see cref="Spell.Power"/>, [X] in its text); every other share says in its
/// field's name of what it is.
/// </para>
/// <para>
/// <b>Parts inside a part.</b> Some hold others: a barrier, a hold, a field, a shape and a summon while they stand (those inside last as
/// long and need no turns of their own); a trigger and a charge do theirs at each of their moments.
/// </para>
/// Those that hit and heal are SpellPart.Hits.cs', statuses and what lasts SpellPart.Lasting.cs', what waits for something and what
/// guards SpellPart.Moments.cs', the rest SpellPart.Others.cs'. What each does is code; a kind no rule knows yet is in the tests' list.
/// </summary>
[Record("spell.part", 1)]
[Kind("Part of a spell")]
[Help("One thing a spell does: whom it is for, when and how likely, and what is its own. A spell's parts happen one after another.")]
[Subtype(1, typeof(Damage))]
[Subtype(2, typeof(Drain))]
[Subtype(3, typeof(ManaBurn))]
[Subtype(4, typeof(Heal))]
[Subtype(5, typeof(Mana))]
[Subtype(6, typeof(GiveMana))]
[Subtype(7, typeof(Barrier))]
[Subtype(8, typeof(PutStatus))]
[Subtype(9, typeof(ChangeStatus))]
[Subtype(10, typeof(SpendStatus))]
[Subtype(11, typeof(EndStatuses))]
[Subtype(12, typeof(Cure))]
[Subtype(13, typeof(Dispel))]
[Subtype(14, typeof(Lasting))]
[Subtype(15, typeof(Hold))]
[Subtype(16, typeof(ActionPoints))]
[Subtype(17, typeof(TurnMeter))]
[Subtype(18, typeof(Trigger))]
[Subtype(19, typeof(Charge))]
[Subtype(20, typeof(NextSpell))]
[Subtype(21, typeof(SpellGuard))]
[Subtype(22, typeof(HitGuard))]
[Subtype(23, typeof(DebuffGuard))]
[Subtype(24, typeof(DeathGuard))]
[Subtype(25, typeof(Images))]
[Subtype(26, typeof(DrawSpells))]
[Subtype(27, typeof(Link))]
[Subtype(28, typeof(RiseAgain))]
[Subtype(29, typeof(Revive))]
[Subtype(30, typeof(Defeat))]
[Subtype(31, typeof(SpellField))]
[Subtype(32, typeof(Weather))]
[Subtype(33, typeof(Summon))]
[Subtype(34, typeof(Dominate))]
[Subtype(35, typeof(Puppet))]
[Subtype(36, typeof(ShadowClone))]
[Subtype(37, typeof(Shape))]
[Subtype(38, typeof(WeaponAttack))]
[Subtype(39, typeof(SealWound))]
[Subtype(40, typeof(StormSurge))]
public abstract partial record SpellPart
{
    /// <summary>The enemy the caster picked.</summary>
    public const string Target = "target";
    /// <summary>The living ally the caster picked; where the spell allows it, the caster.</summary>
    public const string Ally = "ally";
    /// <summary>The fallen ally the caster picked.</summary>
    public const string FallenAlly = "fallen-ally";
    /// <summary>The caster.</summary>
    public const string Self = "self";
    /// <summary>Every enemy, one after another. After a hit of theirs: each one struck, since who is missed is passed over by all parts (GM7-4).</summary>
    public const string AllEnemies = "all-enemies";
    /// <summary>Every enemy but the one the caster picked; inside a part that waits, but its bearer.</summary>
    public const string OtherEnemies = "other-enemies";
    /// <summary>An enemy drawn anew for each strike.</summary>
    public const string RandomEnemy = "random-enemy";
    /// <summary>
    /// One drawn among <see cref="OtherEnemies"/> whom no part of this cast has struck; inside a part that waits for its bearer's hits neither
    /// the one just struck (<see cref="Other"/>) nor one that the parts in there have struck since.
    /// </summary>
    public const string AnotherEnemy = "another-enemy";
    /// <summary>The caster's whole side.</summary>
    public const string AllAllies = "all-allies";
    /// <summary>The caster's side without the caster.</summary>
    public const string OtherAllies = "other-allies";
    /// <summary>The ally with the smallest share of its HP, the caster among them.</summary>
    public const string MostWoundedAlly = "most-wounded-ally";
    /// <summary>The same without the ally the caster picked.</summary>
    public const string MostWoundedOtherAlly = "most-wounded-other-ally";
    /// <summary>The ally with the most harmful effects.</summary>
    public const string MostAfflictedAlly = "most-afflicted-ally";
    /// <summary>Every fallen ally.</summary>
    public const string AllFallenAllies = "all-fallen-allies";
    /// <summary>What the spell summoned (only among the parts of a <see cref="Summon"/>).</summary>
    public const string Summoned = "summon";
    /// <summary>Whoever bears the part this one is inside of.</summary>
    public const string Bearer = "bearer";
    /// <summary>The other one of a moment: who struck its bearer, whom its bearer struck, healed or put a status on.</summary>
    public const string Other = "other";

    SpellPart() { }

    [Field(1)]
    [Help("Whom it is for: the enemy the caster picked (target), the ally (ally) or fallen ally (fallen-ally) the caster picked, the caster (self); every enemy (all-enemies), every one but the picked (other-enemies), one drawn for each strike (random-enemy), one drawn among those not struck yet (another-enemy); the whole side (all-allies), the others (other-allies), the most wounded (most-wounded-ally), the most wounded but the one picked (most-wounded-other-ally), the one with the most debuffs (most-afflicted-ally), every fallen ally (all-fallen-allies). Inside another part also whoever bears that (bearer), the attacker or the one struck, healed or given a status (other), and what was summoned (summon). Not set where it can only be the caster's.")]
    [Choices(Target, Ally, FallenAlly, Self, AllEnemies, OtherEnemies, RandomEnemy, AnotherEnemy, AllAllies, OtherAllies, MostWoundedAlly, MostWoundedOtherAlly, MostAfflictedAlly, AllFallenAllies, Summoned, Bearer, Other)]
    public string? To { get; init; }

    [Field(2)] [Help("Only if this holds, asked of each one it is for (not set: always).")] public SpellCondition? When { get; init; }

    [Field(3)] [Help("How likely it is, drawn for each one it is for (not set: always).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? Chance { get; init; }

    /// <summary>Whether only the caster can do or get it, so that <see cref="To"/> says nothing.</summary>
    internal virtual bool IsTheCasters => false;

    /// <summary>For how many turns it lasts, for a part that lasts until they are over; <see cref="Lasts"/> says whether it is one.</summary>
    internal virtual int? ForTurns => null;

    /// <summary>Whether it lasts for turns that must be said (inside a part that ends by itself it may last as long).</summary>
    internal virtual bool Lasts => false;

    /// <summary>The parts it holds.</summary>
    internal virtual IReadOnlyList<SpellPart> Parts => [];

    /// <summary>Whether it can be so as long as a part around it stands; else it happens once, and there only a moment can say when.</summary>
    internal virtual bool CanBeHeld => Lasts;

    /// <summary>Whether the parts it holds last as long as it does; else they happen at its moments.</summary>
    internal virtual bool HoldsWhileItStands => true;

    /// <summary>The field that asks for a share of the spell's power, or none.</summary>
    internal virtual string? ShareOfPower => null;

    /// <summary>
    /// Whether whoever it is for is on the caster's side, and not an enemy (GM7-50).
    /// </summary>
    /// <param name="holder">The part it is inside of; none: it is the spell's own.</param>
    /// <param name="bearer">Whether that one's bearer is.</param>
    /// <param name="statuses">The statuses there are.</param>
    internal bool IsForTheCastersSide(SpellPart? holder, bool bearer, IReadOnlyDictionary<string, BattleStatus> statuses) => To switch
    {
        Target or AllEnemies or OtherEnemies or RandomEnemy or AnotherEnemy => false,
        Bearer => bearer,
        // Whom somebody heals is of its own side, and so is whoever it gives a status that helps; all others of a moment are its enemies.
        Other => holder is Trigger { At: Trigger.Heals }
            || holder is Trigger { At: Trigger.PutsStatus or Trigger.SidePutsStatus, Status: { } status } && statuses.GetValueOrDefault(status) is { Helps: true } ? bearer : !bearer,
        _ => true,
    };

    /// <summary>What is wrong with it alone, beside its fields' limits: the field, or null for the whole part, and what a modder reads.</summary>
    internal virtual IEnumerable<(string? Field, string Problem)> Problems() => [];

    /// <summary>Its own part of the check (what depends on the spell around it is <see cref="Spell"/>'s).</summary>
    [Check]
    static void Usable(SpellPart part, CheckContext check)
    {
        if (part.IsTheCasters && part.To is not null)
            check.Report(RecordPath.Root.Field("to"), "it can only be the caster's: leave it out");
        if (!part.IsTheCasters && part.To is null)
            check.Report(RecordPath.Root.Field("to"), "whom is it for? Say target, ally, self, all-enemies, all-allies …");
        foreach (var (field, problem) in part.Problems())
            check.Report(field is null ? RecordPath.Root : RecordPath.Root.Field(field), problem);
    }
}
