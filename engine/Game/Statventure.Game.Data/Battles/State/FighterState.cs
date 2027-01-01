using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>One of a saved battle's fighters (<c>battle.fighter</c>; <see cref="BattleState"/>): what a <see cref="Battles.Fighter"/> holds.</summary>
[NotAPackKind]
[Help("One of those who fight.")]
[Record("battle.fighter", 1)]
public sealed record FighterState
{
    [Field(1)] [Help("Its id in the battle, nobody else's.")]
    public string Id { get; init; } = "";

    /// <summary>Its name without its number (<see cref="Fighter.PlainName"/>).</summary>
    [Field(2)] [Help("What it is called, without its number.")]
    public string Name { get; init; } = "";

    /// <summary>Its number beside others of its name, kept as it was given (GM5-133).</summary>
    [Field(3)] [Help("Its number among those of its name (none: it has the name alone).")]
    public int? Number { get; init; }

    [Field(4)] [Help("The side it fights on.")]
    public BattleSide Side { get; init; }

    [Field(5)] [Help("What it is beside its sheet.")]
    public FighterTraits Traits { get; init; } = FighterTraits.None;

    [Field(6)] [Help("The id of who called it into the battle (none: it came by itself).")]
    public string? SummonedBy { get; init; }

    [Field(7)] [Help("The file it is made from: the creature it was called as, or the enemy it is.")]
    public string? CalledAs { get; init; }

    /// <summary>Its sheet as it is now; none: the save has it elsewhere (the hero's), and it is handed in as the battle is opened.</summary>
    [Field(8)] [Help("Its sheet as it is now (none: the save has it elsewhere, as the hero's).")]
    public ActorSheet? Sheet { get; init; }

    /// <summary>The battle's fixed maximum of HP, without what lasts on it and raises it (<see cref="Fighter.FixedMaxHp"/>); none: worked out as the battle is opened.</summary>
    [Field(9)] [Help("Its maximum HP, fixed for the battle.")]
    public double? MaxHp { get; init; }

    /// <summary>The battle's fixed maximum of Mana, as <see cref="MaxHp"/>.</summary>
    [Field(10)] [Help("Its maximum Mana, fixed for the battle.")]
    public double? MaxMana { get; init; }

    [Field(11)] [Help("The Armor of its hide.")]
    public double NaturalArmor { get; init; }

    [Field(12)] [Help("Its turn meter: at 1000 the turn is its.")]
    public double Meter { get; init; }

    [Field(13)] [Help("How many turns of its own have started.")]
    public int Turns { get; init; }

    [Field(14)] [Help("The number of the last turn it lost to a stun (0: none).")]
    public int LastLostTurn { get; init; }

    /// <summary>What lasts on it, in the order it came; a status as <see cref="BattleEffect.SavedStatus"/>.</summary>
    [Field(15)] [Help("What lasts on it, in the order it came.")]
    public IReadOnlyList<TimedEffect> Effects { get; init; } = [];

    [Field(16)] [Help("Its barrier that lasts until it is used up.")]
    public double Barrier { get; init; }

    [Field(17)] [Help("The Action Points its next turn starts without.")]
    public WaitingLosses Waiting { get; init; } = WaitingLosses.None;

    [Field(18)] [Help("What the battle has made of what its classes give.")]
    public ClassState Classes { get; init; } = ClassState.None;

    /// <summary>What it gives by itself (a Battle Standard, which has no classes to ask); empty for all others.</summary>
    [Field(19)] [Help("What it gives by itself: a Battle Standard's.")]
    public IReadOnlyList<ClassPassive> Passives { get; init; } = [];

    [Field(20)] [Help("What it keeps count of from one blow to the next.")]
    public FighterTally Tally { get; init; } = FighterTally.None;

    [Field(21)] [Help("What it remembers of its own actions.")]
    public MindMemory Memory { get; init; } = MindMemory.None;

    [Field(22)] [Help("The HP it has lost to damage in this battle.")]
    public double DamageSum { get; init; }

    [Field(23)] [Help("The last damage it took, the latest last.")]
    public IReadOnlyList<DamageTaken> DamageHistory { get; init; } = [];

    [Field(44)] [Help("The id of the spell that called it (none: something else did, or it came by itself).")]
    public string? CalledWith { get; init; }

    /// <summary>
    /// With every number in its range, its sheet's too, and without effects that are broken or that the data no longer has
    /// (<see cref="BattleState.Corrected(BattleRules, IReadOnlyDictionary{string, ActorSheet})"/>).
    /// </summary>
    internal FighterState Corrected(BattleRules rules)
    {
        var turns = BattleState.Turns(Turns);
        // Without one the battle fixes it anew.
        double? maxHp = MaxHp >= 1 ? Math.Floor(MaxHp.Value) : null, maxMana = MaxMana >= 0 ? Math.Floor(MaxMana.Value) : null;
        List<TimedEffect> effects = [.. Effects.Where(timed => IsWhole(timed, rules) && IsAllowed(timed)).Select(timed => Corrected(timed, turns, rules))];
        return this with
        {
            Number = Number is > 0 ? Number : null,
            Traits = Traits with { Bounty = BattleState.Corrected(Traits.Bounty) },
            Sheet = Sheet is { } sheet ? Corrected(sheet, maxHp is { } hp ? Fighter.MaxHpWith(hp, TimedTotals.Of(effects).MaxHpPercent) : null, maxMana, rules) : null,
            MaxHp = maxHp,
            MaxMana = maxMana,
            NaturalArmor = Math.Max(0, NaturalArmor),
            // A meter that is all but full may be a hair over it.
            Meter = Math.Clamp(Meter, 0, TurnMeter.Full + 1),
            Turns = turns,
            LastLostTurn = Math.Clamp(LastLostTurn, 0, turns),
            Effects = effects,
            Barrier = Math.Max(0, Barrier),
            Waiting = new(Math.Max(0, Waiting.Roots), Math.Max(0, Waiting.Stagger), Math.Max(0, Waiting.Traps), Math.Max(0, Waiting.Spells)),
            Classes = Classes with
            {
                Skills = new Dictionary<string, SkillState>(Classes.Skills.Select(used => KeyValuePair.Create(used.Key,
                    used.Value with { Ends = used.Value.Ends is { } ends ? BattleState.Turn(ends, turns) : null, Uses = Math.Max(0, used.Value.Uses) }))),
                Ki = Math.Max(0, Classes.Ki),
                BloodSupplies = Math.Max(0, Classes.BloodSupplies),
            },
            Passives = CalledAs == Battle.StandardId ? [.. Passives.Where(IsAllowed)] : [],
            Tally = Tally with
            {
                // One more than the largest number there is would be the least.
                HitsWithoutCrit = BattleState.Turns(Tally.HitsWithoutCrit), CritsInARow = BattleState.Turns(Tally.CritsInARow), CountedAttacks = BattleState.Turns(Tally.CountedAttacks),
                EvadedPercent = Math.Max(0, Tally.EvadedPercent), Kills = BattleState.Turns(Tally.Kills),
                Charges = Above0(Tally.Charges),
                CastsInARow = Tally.LastSpell is null ? 0 : BattleState.Turns(Tally.CastsInARow), CastsByElement = Above0(Tally.CastsByElement),
            },
            Memory = Memory with { History = [.. Memory.History.TakeLast(MindMemory.Remembered)] },
            DamageSum = Math.Max(0, DamageSum),
            DamageHistory = [.. DamageHistory.TakeLast(Battle.DamageRemembered)],
        };
    }

    static Dictionary<string, int> Above0(IReadOnlyDictionary<string, int> counts) =>
        new(counts.Where(count => count.Value > 0).Select(count => KeyValuePair.Create(count.Key, BattleState.Turns(count.Value))));

    // As the old game: an enemy's level may be above a hero's (Limitless). A race the data doesn't have is none, as it is for every rule.
    static ActorSheet Corrected(ActorSheet sheet, double? maxHp, double? maxMana, BattleRules rules)
    {
        sheet = SheetCorrection.Correct(sheet, limitless: true);
        return sheet with
        {
            Race = sheet.Race is { } race && rules.Sheets.Races.ContainsKey(race) ? race : null,
            Hp = JsNumbers.ToInt(Math.Min(sheet.Hp, maxHp ?? sheet.Hp)),
            Mana = JsNumbers.ToInt(Math.Min(sheet.Mana, maxMana ?? sheet.Mana)),
            Gear = sheet.Gear is { } gear ? Carried(gear, rules.Items) : null,
        };
    }

    // Without the items the data doesn't know (GM5-150). A slot is empty that holds what isn't in the pack (as often), the last such first, and the
    // off hand with a two-handed weapon the other hasn't: a save's checks refuse both (ActorGear).
    static ActorGear Carried(ActorGear gear, ItemRules items)
    {
        foreach (var gone in gear.Items.Where(id => items.Get(id) is null).ToList())
            gear = gear.Without(gone);
        void Empty(EquipmentSlot slot) => gear = gear with { Equipment = gear.Equipment.With(slot, null) };
        if (gear.Equipment.OffHand is { Length: > 0 } second && second != gear.Equipment.PrimaryHand && items.Get(second) is { TwoHanded: true })
            Empty(EquipmentSlot.OffHand);
        foreach (var slot in EquipmentSlots.All.Reverse())
            if (gear.Equipment[slot] is { Length: > 0 } worn && items.RequiredCounts(gear.Equipment).Any(needed => needed.Id == worn && needed.Count > gear.Count(worn)))
                Empty(slot);
        return gear;
    }

    // Whether a save's checks take it, which would refuse the whole character: a class's effect or passive with a word it doesn't know.
    static bool IsAllowed(object part) => RecordChecks.Check(part).Count == 0;

    // Not a status nobody knows, a stun without an end or a status that waits for no turn's Action Points without one (its kind may have changed since:
    // GM5-146), nor what was used up.
    static bool IsWhole(TimedEffect timed, BattleRules rules) => timed.Effect switch
    {
        BattleEffect.SavedStatus status => rules.Elements.Statuses.TryGetValue(status.Id, out var kind) && (timed.Ends is not null || timed.With is not null || kind.ActionPoints > 0),
        BattleEffect.Stun => timed.Ends is not null,
        BattleEffect.TimedBarrier barrier => barrier.Amount > 0,
        BattleEffect.Held held => held.Hits is null or > 0,
        BattleEffect.Trap trap => trap.Left > 0,
        BattleEffect.Trigger waits => waits.Left is null or > 0,
        BattleEffect.Charge charge => charge.Left is null or > 0,
        BattleEffect.Images images => images.Left > 0,
        _ => true,
    };

    static TimedEffect Corrected(TimedEffect timed, int turns, BattleRules rules) => timed with
    {
        Ends = timed.Ends is { } ends ? BattleState.Turn(ends, turns) : null,
        Effect = timed.Effect is BattleEffect.SavedStatus status ? status with
        {
            Stacks = Math.Clamp(status.Stacks, 1, Math.Max(1, rules.Elements.Statuses[status.Id].MostStacks)), Strength = Math.Max(0, status.Strength), Amount = Math.Max(0, status.Amount),
            Turns = Math.Clamp(status.Turns, 0, BattleState.Longest),
        } : timed.Effect,
        Aftermath = [.. timed.Aftermath.Where(after => after.Effect is not BattleEffect.SavedStatus).Select(after => after with { Turns = BattleState.Turn(after.Turns, 0) })],
    };
}
