using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

// The parts of a spell that hit and heal, and what comes of the damage they do (GM7 step A3): spell.part's kinds 1 to 7, 19, 20 and 38.
public abstract partial record SpellPart
{
    /// <summary>What a hit or a status passes by (<see cref="Damage.Ignores"/>, <see cref="PutStatus.Ignores"/>).</summary>
    public const string Resistance = "resistance", Barriers = "barriers", Immunity = "immunity", Cures = "cures";

    /// <summary>
    /// A hit. The statuses for the same ones that follow it come with it, drawn for each strike; a <see cref="Drain"/> or a
    /// <see cref="ManaBurn"/> goes by the damage of the hits before it.
    /// </summary>
    [Record("spell.damage", 1)]
    [Kind("Damage")]
    [Help("A hit of the spell's element. Statuses that follow it for the same ones come with it, drawn anew for each strike.")]
    public sealed record Damage : SpellPart
    {
        /// <summary><see cref="Element"/>: that of the twelve the target resists least; of several one is drawn (GM7-21).</summary>
        public const string LeastResisted = "least-resisted";

        [Field(4)] [Help("The share of the spell's power it deals.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }
        [Field(5)] [Help("Instead: a share of the damage the hits before it dealt, or without one inside a part that waits for a blow, of that blow's.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? DamagePercent { get; init; }
        [Field(6)] [Help("How many times it strikes, each time with all of it (not set: once).")] [Limits(1, 100)] public int? Strikes { get; init; }
        [Field(7)] [Help("How many points of the target's resistance it doesn't meet; never below 0 (not set: none).")] [Limits(0, 100, MinExclusive = true)] public double? Penetration { get; init; }
        [Field(8)] [Help("What it passes by: all resistance (resistance), barriers (barriers).")] [Choices(Resistance, Barriers)] public IReadOnlyList<string>? Ignores { get; init; }
        [Field(9)] [Help("Its element (not set: the spell's): one of the twelve, or the one the target resists least (least-resisted), which it then counts as for the reactions too.")]
        [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood", LeastResisted)]
        public string? Element { get; init; }
        [Field(10)] [Help("What is added to its damage, in percent of it.")] public IReadOnlyList<SpellMore>? More { get; init; }
        [Field(11)] [Help("The factor on what the reactions it sets off do (2: twice as much; not set: 1).")] [Limits(0, 100, MinExclusive = true)] public double? ReactionStrength { get; init; }

        internal override string? ShareOfPower => Percent is null ? null : "percent";

        internal override IEnumerable<(string?, string)> Problems() => OneAmount("it deals no damage: say how much", (nameof(Percent), Percent), (nameof(DamagePercent), DamagePercent));
    }

    /// <summary>
    /// What the caster regains by the damage the spell's hits before it dealt. Whatever goes by a hit means those in the same list before it (Crimson
    /// Shroud heals by its answer, not by the blow it answers), and where there is none in a part that waits for a blow, that blow.
    /// </summary>
    [Record("spell.drain", 1)]
    [Kind("Drain")]
    [Help("The caster regains HP or Mana, a share of the damage dealt by the hits before it, or without one inside a part that waits for a blow, by that blow. Its condition asks the one struck.")]
    public sealed record Drain : SpellPart
    {
        [Field(4)] [Help("The share of the damage regained as HP.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }
        [Field(5)] [Help("The share of the damage regained as Mana.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? ManaPercent { get; init; }

        internal override bool IsTheCasters => true;

        internal override IEnumerable<(string?, string)> Problems() => AnAmount("it gives nothing back: say how much", Percent, ManaPercent);
    }

    /// <summary>The one struck loses Mana, a share of the damage; stolen, the caster gains what it lost.</summary>
    [Record("spell.mana-burn", 1)]
    [Kind("Mana burn")]
    [Help("Whoever the hit before it struck loses Mana, a share of the damage.")]
    public sealed record ManaBurn : SpellPart
    {
        [Field(4)] [Help("The share of the damage lost as Mana.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double Percent { get; init; }
        [Field(5)] [Help("The caster gains the Mana lost.")] public bool Steals { get; init; }
    }

    /// <summary>Healing: its amounts are added up.</summary>
    [Record("spell.heal", 1)]
    [Kind("Healing")]
    [Help("Healing. What is set below is added up. Statuses that follow it for the same ones come with it.")]
    public sealed record Heal : SpellPart
    {
        [Field(4)] [Help("A share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }
        [Field(5)] [Help("A share of the maximum HP of the one healed.")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? MaxHpPercent { get; init; }
        [Field(6)] [Help("So many HP.")] [Unit("HP")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Amount { get; init; }
        [Field(7)] [Help("A share of all the damage the spell dealt before it.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? DamagePercent { get; init; }
        [Field(8)] [Help("A share of the HP the caster paid for the spell (hpPercent).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? PaidPercent { get; init; }
        [Field(9)] [Help("A share of what the healing before it had left over, past the maximum HP of whom it healed.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? SurplusPercent { get; init; }
        [Field(10)] [Help("It is shared out evenly among those it is for; else each gets all of it.")] public bool? Shared { get; init; }
        [Field(11)] [Help("What is added to the healing, in percent of it.")] public IReadOnlyList<SpellMore>? More { get; init; }

        internal override string? ShareOfPower => Percent is null ? null : "percent";

        internal override IEnumerable<(string?, string)> Problems() => AnAmount("it heals nothing: say how much", Percent, MaxHpPercent, Amount, DamagePercent, PaidPercent, SurplusPercent);
    }

    /// <summary>Mana regained: its amounts are added up.</summary>
    [Record("spell.mana", 1)]
    [Kind("Mana")]
    [Help("Mana regained. What is set below is added up.")]
    public sealed record Mana : SpellPart
    {
        [Field(4)] [Help("A share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }
        [Field(5)] [Help("A share of the maximum Mana of the one who regains it.")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? MaxManaPercent { get; init; }
        [Field(6)] [Help("A share of the Mana the spell cost.")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? CostPercent { get; init; }
        [Field(7)] [Help("A share of the maximum HP of whoever bears the part this one is inside of (a summon's, as it falls).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? BearerMaxHpPercent { get; init; }

        internal override string? ShareOfPower => Percent is null ? null : "percent";

        internal override IEnumerable<(string?, string)> Problems() => AnAmount("it gives no Mana: say how much", Percent, MaxManaPercent, CostPercent, BearerMaxHpPercent);
    }

    /// <summary>The caster's own Mana handed on, as much as the caster has up to a share of the power.</summary>
    [Record("spell.give-mana", 1)]
    [Kind("Gives Mana")]
    [Help("The caster gives of its own Mana, as much as it has up to a share of the spell's power.")]
    public sealed record GiveMana : SpellPart
    {
        [Field(4)] [Help("The most it gives, a share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double Percent { get; init; } = 100;
        [Field(5)] [Help("How much of the Mana given the other gains (120: a fifth more).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double GainPercent { get; init; } = 100;

        internal override string? ShareOfPower => "percent";
    }

    /// <summary>A barrier: its amounts are added up. What it holds lasts while it stands; a <see cref="Trigger"/> inside may wait for its end.</summary>
    [Record("spell.barrier", 1)]
    [Kind("Barrier")]
    [Help("A barrier that takes damage before HP do. What is set below is added up.")]
    public sealed record Barrier : SpellPart
    {
        [Field(4)] [Help("A share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }
        [Field(5)] [Help("A share of all the damage the spell dealt before it.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? DamagePercent { get; init; }
        [Field(6)] [Help("A share of the HP the caster paid for the spell (hpPercent).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? PaidPercent { get; init; }
        [Field(7)] [Help("A share of what the healing before it had left over, past the maximum HP of whom it healed.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? SurplusPercent { get; init; }
        [Field(8)] [Help("How many of its bearer's turns it lasts.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(9)] [Help("What holds as long as the barrier stands, and what happens as it ends (a trigger at \"ends\").")] public IReadOnlyList<SpellPart>? While { get; init; }

        internal override string? ShareOfPower => Percent is null ? null : "percent";
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
        internal override IReadOnlyList<SpellPart> Parts => While ?? [];

        internal override IEnumerable<(string?, string)> Problems() => AnAmount("the barrier takes no damage: say how much", Percent, DamagePercent, PaidPercent, SurplusPercent);
    }

    /// <summary>
    /// A weapon charged with the spell's element: its bearer's next attacks, or all for some turns, each deal more. What it holds happens
    /// with each such hit: to <see cref="Other"/>, whom it strikes; a <see cref="Drain"/> goes by the damage added.
    /// </summary>
    [Record("spell.charge", 1)]
    [Kind("Weapon charge")]
    [Help("Its bearer's weapon attacks each deal more damage of the spell's element, for some attacks or some turns.")]
    public sealed record Charge : SpellPart
    {
        [Field(4)] [Help("The damage added to each attack, a share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double Percent { get; init; } = 100;
        [Field(5)] [Help("How many attacks it lasts (not set: attacks don't end it).")] [Unit("attacks")] [Limits(1, 1000)] public int? Attacks { get; init; }
        [Field(6)] [Help("How many of its bearer's turns it lasts (not set: until its attacks are over).")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(7)] [Help(EffectHelp.WeaponType)] public string? WeaponType { get; init; }
        [Field(8)] [Help("Armor these attacks pass by (not set: none).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? ArmorPiercePercent { get; init; }
        [Field(9)] [Help("What is added to the added damage, in percent of it.")] public IReadOnlyList<SpellMore>? More { get; init; }
        [Field(10)] [Help("What happens with each such hit: to the one struck (other); a drain goes by the damage added.")] public IReadOnlyList<SpellPart>? Then { get; init; }

        internal override string? ShareOfPower => "percent";
        internal override bool Lasts => Attacks is null;
        internal override bool CanBeHeld => true;
        internal override int? ForTurns => Turns;
        internal override IReadOnlyList<SpellPart> Parts => Then ?? [];
        internal override bool HoldsWhileItStands => false;

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (WeaponType is not null && !WeaponFit.Types.Contains(WeaponType, StringComparer.Ordinal))
                yield return ("weaponType", $"\"{WeaponType}\" isn't a type of weapon: {string.Join(", ", WeaponFit.Types)}");
        }
    }

    /// <summary>The next spell its bearer casts is another one than it would be.</summary>
    [Record("spell.next-spell", 1)]
    [Kind("The next spell")]
    [Help("The next spell its bearer casts within some turns is stronger, costs less or more, or is cast again.")]
    public sealed record NextSpell : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns it waits for one.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("The percentage added to its power (not set: none).")] [Unit("%")] [Limits(-100, 1_000_000)] public double? PowerPercent { get; init; }
        [Field(6)] [Help("The percentage added to its Mana cost, below 0 taken off it (not set: none).")] [Unit("%")] [Limits(-100, 1_000_000)] public double? ManaPercent { get; init; }
        [Field(7)] [Help("It is cast a second time at once, for nothing, with this share of its power (not set: it isn't).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? RepeatPercent { get; init; }
        [Field(8)] [Help("Only a spell of one of these elements (not set: any spell).")]
        [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
        public IReadOnlyList<string>? Elements { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;

        internal override IEnumerable<(string?, string)> Problems() => AnAmount("it changes nothing of that spell: set its power, its Mana or its repeat", PowerPercent, ManaPercent, RepeatPercent);
    }

    /// <summary>An attack with the weapon in hand; one that lands is followed by damage of the spell's element (Vulcanic Charge's old <c>weapon-charge-all-enemies</c>, combat.js 4100–4115).</summary>
    [Record("spell.weapon-attack", 1)]
    [Kind("Weapon attack")]
    [Help("The caster attacks with the weapon in its hand. An attack that lands also deals damage of the spell's element.")]
    public sealed record WeaponAttack : SpellPart
    {
        [Field(4)] [Help("The damage of the spell's element, a share of the weapon's power (0: none).")] [Unit("%")] [Limits(0, 1_000_000)] public double WeaponPercent { get; init; }
    }

    /// <summary>One of several amounts at least.</summary>
    static IEnumerable<(string?, string)> AnAmount(string none, params IReadOnlyList<double?> amounts)
    {
        if (amounts.All(amount => amount is null))
            yield return (null, none);
    }

    /// <summary>Exactly one of two amounts.</summary>
    static IEnumerable<(string?, string)> OneAmount(string none, (string Field, double? Value) one, (string Field, double? Value) other)
    {
        if (one.Value is null && other.Value is null)
            yield return (null, none);
        if (one.Value is not null && other.Value is not null)
            yield return (other.Field, "it has two amounts: leave one out");
    }
}
