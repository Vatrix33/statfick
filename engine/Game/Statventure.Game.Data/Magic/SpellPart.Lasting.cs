using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

// The parts of a spell that put something on somebody or take it off (GM7 step A3): spell.part's kinds 8 to 17.
public abstract partial record SpellPart
{
    /// <summary>
    /// A status put on somebody (<see cref="BattleStatus"/>). What it hands in for each turn (Burning's
    /// damage, Blessed's healing) is the sum of the shares named here. What it holds is so as long as the status is on its bearer
    /// (Plague, which spreads while its bearer is Withered): it goes with it, whether its time is over or it was cured, and doesn't
    /// come where the status didn't take hold; a <see cref="Trigger"/> inside may wait for its end (Frozen Tomb).
    /// </summary>
    [Record("spell.status", 1)]
    [Kind("Status")]
    [Help("Puts a status on somebody. After a hit or a healing for the same ones it comes with that.")]
    public sealed record PutStatus : SpellPart
    {
        [Field(4)] [Help("The status, by id (burning, chilled …).")] [References(typeof(BattleStatus))] public string? Status { get; init; }
        [Field(5)] [Help("How many stacks at once (not set: 1).")] [Limits(1, 100)] public int? Stacks { get; init; }
        [Field(6)] [Help("How many of its bearer's turns it lasts (not set only for a status with a time of its own, or inside a part that holds).")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(7)] [Help("What it takes or heals each turn: a share of the hit or the healing it comes with.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? SharePercent { get; init; }
        [Field(8)] [Help("What it takes or heals each turn: a share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }
        [Field(9)] [Help("What it takes or heals each turn: a share of its bearer's maximum HP.")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? MaxHpPercent { get; init; }
        [Field(10)] [Help("The factor on the status's own numbers (2: twice as strong; not set: 1).")] [Limits(0, 100, MinExclusive = true)] public double? Strength { get; init; }
        [Field(11)] [Help("What doesn't help against it: no immunity and no respite keeps it off (immunity), no cure takes it away (cures).")] [Choices(Immunity, Cures)] public IReadOnlyList<string>? Ignores { get; init; }
        [Field(12)] [Help("How likely a boss resists it (not set: as anybody).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? BossResistsPercent { get; init; }
        [Field(13)] [Help("What is added to what it takes or heals each turn, in percent of it.")] public IReadOnlyList<SpellMore>? More { get; init; }
        [Field(14)] [Help("Instead of a named one the status of the element that the hit before it had: Exposed for Basic, Burning for Fire … (Exposed for Holy too, whose own would heal the one struck; for a hit of the element its target resists least). What it takes each turn is then only Burning's.")] public bool? OfElement { get; init; }
        [Field(15)] [Help("What holds as long as the status is on its bearer, and what happens as it ends (a trigger at \"ends\").")] public IReadOnlyList<SpellPart>? While { get; init; }

        /// <summary>The status that <see cref="OfElement"/> means, by the element of the hit. Holy's own, Blessed, would heal the one struck: a Holy hit leaves Basic's (GM7-48).</summary>
        public static IReadOnlyDictionary<string, string> StatusOfElement { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["basic"] = "exposed", ["fire"] = "burning", ["water"] = "soaked", ["earth"] = "cracked", ["wind"] = "off-balance", ["lightning"] = "shocked",
            ["ice"] = "chilled", ["holy"] = "exposed", ["dark"] = "hexed", ["nature"] = "rooted", ["death"] = "withered", ["blood"] = "bleeding",
        };

        /// <summary>Whether it says what the status takes or heals each turn.</summary>
        internal bool HasAnAmount => SharePercent is not null || Percent is not null || MaxHpPercent is not null;

        internal override string? ShareOfPower => Percent is null ? null : "percent";
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
        internal override IReadOnlyList<SpellPart> Parts => While ?? [];

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Status is null && OfElement is not true)
                yield return ("status", "which status? Name it");
            if (Status is not null && OfElement is true)
                yield return ("ofElement", "it names a status already: leave one out");
            if (Status is null && OfElement is true && !HasAnAmount)
                yield return (null, "it may be Burning, which takes HP each turn: say how much (sharePercent, percent or maxHpPercent)");
        }
    }

    /// <summary>A status that is there already goes on differently; one who hasn't it is passed over.</summary>
    [Record("spell.change-status", 1)]
    [Kind("Changes a status")]
    [Help("A status somebody has already lasts longer, starts its turns again or gets stronger. Whoever doesn't have it is passed over.")]
    public sealed record ChangeStatus : SpellPart
    {
        [Field(4)] [Help("The status, by id.")] [References(typeof(BattleStatus))] public string Status { get; init; } = "";
        [Field(5)] [Help("How many turns longer it lasts (not set: none).")] [Unit("turns")] [Limits(1, 1000)] public int? MoreTurns { get; init; }
        [Field(6)] [Help("Its turns start again from the first.")] public bool? Renews { get; init; }
        [Field(7)] [Help("The factor on its numbers for the rest of its turns (2: twice as strong; not set: 1).")] [Limits(0, 100, MinExclusive = true)] public double? Strength { get; init; }

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (MoreTurns is null && Renews is not true && Strength is null)
                yield return (null, "it changes nothing: more turns, renewed or stronger?");
        }
    }

    /// <summary>A status that takes HP each turn takes all it has left at once, and is over (Combustion).</summary>
    [Record("spell.spend-status", 1)]
    [Kind("Spends a status")]
    [Help("A status that takes HP each turn deals all it has left at once, and ends.")]
    public sealed record SpendStatus : SpellPart
    {
        [Field(4)] [Help("The status, by id (burning).")] [References(typeof(BattleStatus))] public string Status { get; init; } = "";
        [Field(5)] [Help("What is added to what it has left, in percent of it (50: half as much again; not set: nothing).")] [Unit("%")] [Limits(-100, 1_000_000, MinExclusive = true)] public double? MorePercent { get; init; }
    }

    /// <summary>Some statuses end, whoever put them on; no cure (what counts cures doesn't count it).</summary>
    [Record("spell.end-statuses", 1)]
    [Kind("Ends statuses")]
    [Help("These statuses end, on an ally or on an enemy.")]
    public sealed record EndStatuses : SpellPart
    {
        [Field(4)] [Help("The statuses, by id.")] [References(typeof(BattleStatus))] public IReadOnlyList<string> Statuses { get; init; } = [];

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Statuses.Count == 0)
                yield return ("statuses", "it ends nothing: name a status");
        }
    }

    /// <summary>Harmful effects taken off, as <see cref="Effects.Cure"/>: what can't be cured stays.</summary>
    [Record("spell.cure", 1)]
    [Kind("Removes debuffs")]
    [Help("Takes harmful effects off somebody.")]
    public sealed record Cure : SpellPart
    {
        [Field(4)] [Help("How many it takes off (not set: all of them).")] [Limits(1, 1000)] public int? Amount { get; init; }
        [Field(5)] [Help("The newest first; else they are drawn.")] public bool? Newest { get; init; }
        [Field(6)] [Help("These statuses before any other, by id.")] [References(typeof(BattleStatus))] public IReadOnlyList<string>? First { get; init; }
        [Field(7)] [Help("Only what lowers this attribute (not set: any harmful effect).")]
        [Choices("strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck")]
        public string? Lowers { get; init; }
    }

    /// <summary>Good effects taken off an enemy, the newest first; stolen, the caster has them for their remaining turns.</summary>
    [Record("spell.dispel", 1)]
    [Kind("Removes buffs")]
    [Help("Takes good effects off somebody, the newest first.")]
    public sealed record Dispel : SpellPart
    {
        [Field(4)] [Help("How many it takes off (not set: all of them).")] [Limits(1, 1000)] public int? Amount { get; init; }
        [Field(5)] [Help("The caster gains them for the turns they had left.")] public bool Steals { get; init; }
    }

    /// <summary>
    /// A number, a ban or an immunity of somebody for some turns: an effect as races, items and potions have them. The part around it says
    /// whom, how likely and how long, so it holds the bare effect and not an <see cref="AppliedEffect"/>, which would say them twice.
    /// </summary>
    [Record("spell.lasting", 1)]
    [Kind("Lasting effect")]
    [Help("An effect somebody has for some turns: Armor, Speed, damage taken, an immunity …")]
    public sealed record Lasting : SpellPart
    {
        [Field(4)] [Help("What it does.")] public required Effect Effect { get; init; }
        [Field(5)] [Help("How many of its bearer's turns it lasts (not set only inside a part that holds, or if the effect counts hits).")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(6)] [Help("What is added to the effect's amount: points, not a share of it (25 % and 5 more are 30 %).")] public IReadOnlyList<SpellMore>? More { get; init; }
        [Field(7)] [Help("The weakening of a Dragonbreath: what makes a Dragonkin's breath last longer counts for it.")] public bool? Weakening { get; init; }

        /// <summary>
        /// The kinds that last, beside those an item can put on somebody (<see cref="AppliedEffect.Kinds"/>): the ones only spells
        /// have, and those that until now somebody only had by race, class or what is worn.
        /// </summary>
        public static IReadOnlySet<Type> OfSpells { get; } = new HashSet<Type>
        {
            typeof(FleeDisabled), typeof(StatusImmune), typeof(IncomingElementDamagePercent), typeof(IncomingAttackMissChance), typeof(DamageDealtPercent),
            typeof(SpeedLossImmune), typeof(Untargetable), typeof(DrainHealingPercent), typeof(HealingManaPercent), typeof(DefeatChanceTimes),
            typeof(IncomingDefeatChanceTimes), typeof(DefeatImmune), typeof(StatusFullAt), typeof(DamageImmune), typeof(DebuffsWait),
            typeof(MaxHpPercent), typeof(HealingDisabled), typeof(SpellcastingDisabled), typeof(DamageLifestealPercent), typeof(WeaponLifestealPercent),
            typeof(HealingGivenPercent), typeof(InterceptAllyAttackChance), typeof(LowHpFury), typeof(TurnStartMaxHpLossPercent),
            typeof(IncomingWeaponHitPercent),
        };

        /// <summary>Whether hits or attacks end the effect, so that it needs no turns.</summary>
        bool CountsHits => Effect is IncomingAttackDamagePercent { Hits: > 0 } or DamageDealtPercent { Hits: > 0 };

        internal override bool Lasts => !CountsHits;
        internal override bool CanBeHeld => true;
        internal override int? ForTurns => Turns;

        /// <summary>An effect that lasts, with values as the battle takes them, and one that does something.</summary>
        [Check]
        static void Holds(Lasting part, CheckContext check)
        {
            var at = RecordPath.Root.Field("effect");
            if (part.Effect is StunChance or StunFor)
            {
                check.Report(at, "a lost turn is a part of its own: spell.hold");
                return;
            }
            if (OfSpells.Contains(part.Effect.GetType()))
                AppliedEffect.Finite(part.Effect, at, check);
            else if (AppliedEffect.Values(part.Effect, at, check) is not { } lasts)
                return;
            else if (!lasts)
            {
                check.Report(at, $"{part.Effect.Type} acts at once: it doesn't last");
                return;
            }
            foreach (var (field, problem) in Words(part.Effect))
                check.Report(at.Field(field), problem);
            if (part.More is not { Count: > 0 } && Idle(part.Effect) is { } idle)
                check.Report(idle.Length == 0 ? at : at.Field(idle), "it changes nothing: say how much");
            if (part.Effect is IncomingRaceDamagePercent { RaceIds.Count: 0 })
                check.Report(at.Field("raceIds"), "whose damage? Name a race");
            if (part.Effect is IncomingSpellMissChance { Amount: < 0 or > 100 } or InterceptAllyAttackChance { Amount: < 0 or > 100 } or TauntChance { Amount: < 0 or > 100 })
                check.Report(at.Field("amount"), $"a chance is above 0 and at most 100 (it is {JsValues.ToJsString(ItemChecks.Number(part.Effect, "amount") ?? double.NaN)})");
        }

        // The words of an effect that a race or an artifact may write as it likes: here one that no rule knows would do nothing. (An
        // ElementResistancePercent's one element is an artifact's, which AppliedEffect.Values refuses.)
        static IEnumerable<(string Field, string Problem)> Words(Effect effect)
        {
            foreach (var field in RecordShape.Of(effect.GetType()).Fields)
                if (effect is not ElementResistancePercent && field.Get(effect) is string { Length: > 0 } word)
                {
                    if (field.JsonName is "element" or "excludeElement" or "unlessDamagedByElement" && !ForgeNames.Elements.Contains(word) && !(field.JsonName == "element" && word == "all"))
                        yield return (field.JsonName, $"\"{word}\" isn't an element: {string.Join(", ", ForgeNames.Elements)}");
                    // An Accuracy somebody has for a while asks the battle only whether the weapon is ranged.
                    if (field.JsonName == "weaponType" && (effect is WeaponHitPercent ? ["melee", "ranged"] : WeaponFit.Types) is var types && !types.Contains(word))
                        yield return (field.JsonName, $"\"{word}\" isn't a type of weapon it can ask for: {string.Join(", ", types)}");
                }
        }

        // The field without whose number the effect changes nothing (empty: it has several, and all are nothing), or null for one that does something.
        static string? Idle(Effect effect) => effect switch
        {
            TurnStartRestorePercent { Hp: 0, Mana: 0 } or PoisonDot { Amount: 0, PercentMaxHp: 0 } or ClassPoison { Amount: 0, PercentMaxHp: 0 } => "",
            TurnStartRestorePercent or PoisonDot or ClassPoison => null,
            LowHpFury { ThresholdPercent: <= 0 } => "thresholdPercent",
            LowHpFury { Evasion: not (null or 0) } => null,
            DefeatChanceTimes { Times: 1 } or IncomingDefeatChanceTimes { Times: 1 } => "times",
            _ => ItemChecks.Number(effect, "amount") is 0 ? "amount" : null,
        };
    }

    /// <summary>
    /// Somebody loses its next turns: stunned, held in water, turned to stone or ice, cowering, asleep. What it holds lasts as long, and
    /// a <see cref="Trigger"/> inside may wait for its end.
    /// </summary>
    [Record("spell.hold", 1)]
    [Kind("Hold")]
    [Help("Somebody can't act for some turns: a stun, or being held in another way.")]
    public sealed record Hold : SpellPart
    {
        /// <summary>The ways (<see cref="As"/>).</summary>
        public const string Stunned = "stunned", Held = "held", Stone = "stone", Ice = "ice", Cowering = "cowering", Asleep = "asleep";

        [Field(4)] [Help("How: stunned, held (as by water), stone, ice or asleep lose the whole turn; cowering only can't attack or cast.")]
        [Choices(Stunned, Held, Stone, Ice, Cowering, Asleep)]
        public string As { get; init; } = Stunned;
        [Field(5)] [Help("How many of its bearer's turns it lasts.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(6)] [Help("How likely a boss resists it (not set: as anybody).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? BossResistsPercent { get; init; }
        [Field(7)] [Help("It can't be put on the same one again for so many turns (not set: it can).")] [Unit("turns")] [Limits(1, 1000)] public int? RestTurns { get; init; }
        [Field(8)] [Help("The first hit that lands on its bearer ends it.")] public bool? EndsWhenHit { get; init; }
        [Field(9)] [Help("What holds as long as it lasts, and what happens as it ends (a trigger at \"ends\").")] public IReadOnlyList<SpellPart>? While { get; init; }
        [Field(10)] [Help("The weakening of a Dragonbreath: what makes a Dragonkin's breath last longer counts for it.")] public bool? Weakening { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
        internal override IReadOnlyList<SpellPart> Parts => While ?? [];
    }

    /// <summary>Action Points given at once, or taken off the start of somebody's next turn.</summary>
    [Record("spell.action-points", 1)]
    [Kind("Action Points")]
    [Help("Gives Action Points at once, or takes them off somebody's next turn.")]
    public sealed record ActionPoints : SpellPart
    {
        [Field(4)] [Help("Above 0: so many at once. Below 0: its next turn starts with so many fewer.")] [Unit("AP")] [Limits(-100, 100)] public int Amount { get; init; }

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Amount == 0)
                yield return ("amount", "it changes nothing: how many Action Points?");
        }
    }

    /// <summary>Somebody's next turn comes sooner or later.</summary>
    [Record("spell.turn-meter", 1)]
    [Kind("Turn meter")]
    [Help("Moves somebody's next turn forward or back.")]
    public sealed record TurnMeter : SpellPart
    {
        [Field(4)] [Help("How much of a full turn meter it gains (below 0: loses).")] [Unit("%")] [Limits(-100, 100)] public double Percent { get; init; }

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Percent == 0)
                yield return ("percent", "it moves nothing: give it a percentage");
        }
    }
}
