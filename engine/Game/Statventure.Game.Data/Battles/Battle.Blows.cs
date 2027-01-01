using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

/// <summary>Why something asked of a battle can't be done.</summary>
public enum Refusal
{
    /// <summary>It isn't this fighter's turn, or the battle hasn't begun or is over.</summary>
    NotItsTurn,

    /// <summary>A hero's answer to damage is waited for first (<see cref="Battle.Waiting"/>).</summary>
    AnswerFirst,

    /// <summary>Nobody it can be done to was chosen: for an attack or a poison a living enemy, for a potion one of the fighter's side.</summary>
    NoTarget,

    /// <summary>Fewer Action Points left than it costs.</summary>
    TooFewActionPoints,

    /// <summary>The fighter doesn't carry the item.</summary>
    NotCarried,

    /// <summary>The item isn't one for a battle (camping supplies, an ingredient, a weapon).</summary>
    NotForBattle,

    /// <summary>The fighter's side has as many traps laid as it may (<see cref="Battle.TrapsOf"/>, <see cref="Battle.TrapLimitOf"/>).</summary>
    TooManyTraps,

    /// <summary>Something holds the fighter where it is, so it can't flee (<see cref="Battle.HeldBy"/>).</summary>
    HeldFast,

    /// <summary>A class or a running skill of the fighter's forbids such an action (<see cref="ActionRestriction"/>).</summary>
    Forbidden,

    /// <summary>The fighter has no such skill.</summary>
    NotItsSkill,

    /// <summary>The skill runs already.</summary>
    SkillRuns,

    /// <summary>The skill doesn't run, so there is nothing to stop.</summary>
    SkillRunsNot,

    /// <summary>The skill was used as often as it can be in this battle or this turn, or it rests for the day.</summary>
    SkillUsedUp,

    /// <summary>What the skill needs doesn't hold now (<see cref="Classes.ClassSkill.While"/>).</summary>
    SkillNotNow,

    /// <summary>The skill foretells what its target will do, and nothing was said (<see cref="Battle.Foretellable"/>).</summary>
    NothingForetold,

    /// <summary>The skill or the spell costs HP, and only the last one is left.</summary>
    TooFewHp,

    /// <summary>Less Mana than the skill or the spell costs.</summary>
    TooLittleMana,

    /// <summary>Less Ki than the skill costs.</summary>
    TooLittleKi,

    /// <summary>Fewer Blood Supplies than the skill needs.</summary>
    TooFewBloodSupplies,

    /// <summary>Less money than the skill costs.</summary>
    TooLittleMoney,

    /// <summary>The fighter's race casts no spells (an Undead's).</summary>
    RaceCannotCast,

    /// <summary>The fighter knows no such spell.</summary>
    NotItsSpell,

    /// <summary>The spell is only for others to cast (<see cref="Magic.Spell.Casters"/>).</summary>
    OthersSpell,

    /// <summary>The second target can't be one: nothing the fighter holds carries the spell on, or there is no other whom it can be cast on.</summary>
    NoSecondTarget,

    /// <summary>The spell uses up fallen enemies, and too few lie there.</summary>
    NoFallenEnemy,

    /// <summary>The game has no file for the creature the spell calls (GM7-10: until GM9).</summary>
    NoSuchCreature,

    /// <summary>As many of the spell's creature stand on the fighter's side as may.</summary>
    TooManySummons,

    /// <summary>The spell does something that has no rule yet (<see cref="Magic.LaterSteps"/>).</summary>
    SpellUnfinished,
}

/// <summary>
/// What a strike would do to a target as both are now (GM5-P5): the chances in percent, and its damage before barriers and
/// what saves a life; for a Golden Apex's split light, on average.
/// </summary>
public sealed record StrikeOutlook(Weapon Weapon, bool OffHand, double HitPercent, double CriticalPercent, double Damage, double CriticalDamage);

// Attacks (GM5 step A4; the old attack, strike, applyArmorHitEffects, applyArtifactWeaponHit and applyUniqueWeaponHitEffects,
// combat.js 2443–2785; Docs/Game/Survey/combat-rules-a.md, 4). The draws come in the old order: the hit (none for a weapon
// that never misses), the critical hit, then what strikes by chance; the traps come last. What classes do to a blow is in
// Battle.ClassHits.cs, guards who step between in Battle.Guards.cs, strikes that are part of a skill in Battle.Skills.cs.
public sealed partial class Battle
{
    /// <summary>The share of its power an off hand's strike has.</summary>
    public const double OffHandShare = 0.25;

    // Why the one whose turn it is can't do something (ActionRestriction's names) that costs so much and needs nothing else; none:
    // it can. What a spell forbids comes here too: casting (SilencersOf), attacks and casting too (FearsOf). That somebody can't flee is asked in WhyNotRun (HeldBy).
    Refusal? WhyNotAct(double cost, string action) =>
        Waiting is not null ? Refusal.AnswerFirst
        : Current is not { Alive: true } fighter ? Refusal.NotItsTurn
        : IsForbidden(fighter, action) ? Refusal.Forbidden
        : ActionPoints < cost ? Refusal.TooFewActionPoints
        : null;

    // Each of those that forbid must leave it.
    bool IsForbidden(Fighter fighter, string action) => ForbidderOf(fighter, action) is not null;

    Cause? ForbidderOf(Fighter fighter, string action) =>
        ClassEffects<ActionRestriction>(fighter).Where(restriction => !restriction.Effect.AllowedActions.Contains(action)).Select(restriction => restriction.Cause)
            .Concat(action == ActionRestriction.Spell ? SilencersOf(fighter) : []).Concat(FearsOf(fighter, action)).FirstOrDefault();

    /// <summary>
    /// The passive, skill or effect that forbids the one whose turn it is an action (<see cref="ActionRestriction"/>'s names), for the
    /// words of <see cref="Refusal.Forbidden"/>; none: nothing does. Of several the first (<see cref="ClassEffects"/>): its own
    /// passives, its own running skills, then others', then what was put on it.
    /// </summary>
    public Cause? ForbiddenBy(string action) => Current is { } fighter ? ForbidderOf(fighter, action) : null;

    /// <summary>The one whose turn it is pays for something. What can't be done throws, and has drawn and changed nothing.</summary>
    internal Fighter Pay(double cost, Refusal? why, string what)
    {
        if (why is { } reason)
            throw new InvalidOperationException($"{what} can't be done: {reason}");
        ActionPoints -= cost;
        return Current!;
    }

    /// <summary>Why the one whose turn it is can't attack <paramref name="target"/>; none: it can.</summary>
    public Refusal? WhyNotAttack(Fighter target) =>
        Waiting is not null ? Refusal.AnswerFirst
        : Current is not { Alive: true } attacker ? Refusal.NotItsTurn
        : IsForbidden(attacker, ActionRestriction.Attack) ? Refusal.Forbidden
        : !OpponentsOf(attacker).Contains(target) ? Refusal.NoTarget
        : ActionPoints < LoadoutOf(attacker).Cost ? Refusal.TooFewActionPoints
        : null;

    /// <summary>
    /// The one whose turn it is attacks: a strike with the first weapon, then one with the off hand's if both stand, on
    /// <paramref name="target"/> or whoever steps in (<see cref="Redirected"/>). One that can't be done
    /// (<see cref="WhyNotAttack"/>) throws, and has drawn and changed nothing.
    /// </summary>
    public IReadOnlyList<BattleEvent> Attack(Fighter target) => Happened(() =>
    {
        if (WhyNotAttack(target) is { } why)
            throw new InvalidOperationException($"no attack on {target.Id}: {why}");
        var attacker = Current!;
        var loadout = LoadoutOf(attacker);
        ActionPoints -= loadout.Cost;
        target = Redirected(attacker, target, KindOf(loadout.Primary));
        Tell(new AttackBegan(attacker.Id, target.Id, ActionPoints));
        Acted(attacker, ActionRestriction.Attack);
        var ranForIt = AttackersOf(attacker, loadout.Primary);
        Began(attacker);
        var charge = LetGo(attacker);
        // A Phantom Step Pin's bonus goes with this attack, hit or miss.
        var factor = FocusOf(attacker) * (1 + attacker.Tally.EvadedPercent / 100);
        attacker.Tally = attacker.Tally with { EvadedPercent = 0 };
        // One that strikes an image strikes nobody, with either hand.
        var image = IsCaught(attacker, target, loadout.Primary, CauseOf(attacker, loadout.Primary));
        var landed = !image && Strike(attacker, target, loadout.Primary, false, factor, charge, out _);
        SpendAttack(attacker, loadout.Primary);
        if (!image && loadout.OffHand is { } second && target.Alive && attacker.Alive)
            landed |= Strike(attacker, target, second, true, OffHandShare * factor, charge, out _);
        // Nobody answers one that struck an image.
        if (!landed && !image)
            Missed(attacker, target, loadout.Primary);
        AttackMade(attacker);
        if (!landed)
            Consoled(attacker);
        attacker.Classes = attacker.Classes.Strike(target.Id);
        Aftermath(attacker, ranForIt);
    });

    /// <summary>What each strike of an attack by <paramref name="attacker"/> on <paramref name="target"/> would do, as both are now.</summary>
    public IReadOnlyList<StrikeOutlook> OutlookOf(Fighter attacker, Fighter target)
    {
        var loadout = LoadoutOf(attacker);
        var charge = ChargeFactor(attacker);
        var factor = FocusOf(attacker) * (1 + attacker.Tally.EvadedPercent / 100);
        StrikeOutlook Of(Weapon weapon, bool offHand)
        {
            var numbers = NumbersOf(attacker, weapon);
            var chance = CritChance(attacker, target, weapon, numbers);
            double Damage(bool critical)
            {
                var hit = BlowOf(attacker, target, weapon, numbers, offHand, offHand ? OffHandShare * factor : factor, charge, critical, attacker.Tally.CountedAttacks + 1);
                // What charges the weapon strikes with it.
                return Landing(hit with { Foreseen = true }, target) + ForeseenCharges(attacker, target, weapon, offHand, charge);
            }
            return new(weapon, offHand, NeverMisses(target, numbers) ? 100 : HitChance(attacker, target, weapon, numbers) * (1 - CombatRules.Chance(MissChance(target, KindOf(weapon))) / 100),
                numbers.AlwaysCrits ? 100 : CombatRules.CritChanceAfterMisses(chance, attacker.Tally.HitsWithoutCrit), Damage(false), Damage(true));
        }
        return loadout.OffHand is { } second ? [Of(loadout.Primary, false), Of(second, true)] : [Of(loadout.Primary, false)];
    }

    static bool IsRanged(Weapon weapon) => ArtifactFold.NormalizeWeaponType(weapon.Type) == "ranged";

    static HitKind KindOf(Weapon weapon) => IsRanged(weapon) ? HitKind.Ranged : HitKind.Melee;

    bool NeverMisses(Fighter target, WeaponNumbers numbers) => numbers.AlwaysHits || ClassEffects<IncomingWeaponHitAlways>(target).Any();

    // Evasion counts in full against melee, by half against ranged weapons. What the target's classes make of Accuracy against it
    // multiplies what the attacker has.
    double HitChance(Fighter attacker, Fighter target, Weapon weapon, WeaponNumbers numbers, double bySkill = 0)
    {
        var ranged = IsRanged(weapon);
        var percent = Total<BattleEffect.AccuracyPercent>(attacker, effect => effect.Ranged is { } only && only != ranged ? 0 : effect.Amount) + MarksOn(target, attacker).Sum(mark => mark.MoreAccuracy) + bySkill;
        var against = ClassTotal<IncomingWeaponHitPercent>(target, effect => WeaponFit.Fits(effect.WeaponType, weapon.Item) ? effect.Amount : 0);
        return CombatRules.HitChance(numbers.Accuracy * (1 + percent / 100) * (1 + against / 100), Math.Max(0, ValuesOf(target).Evasion) * (ranged ? 0.5 : 1));
    }

    // The target's Crit Defense comes off the rating; what the weapon and what lasts on the attacker add counts only for a
    // weapon that can strike critically at all (weaponCritChanceAgainst, 2596–2603).
    double CritChance(Fighter attacker, Fighter target, Weapon weapon, WeaponNumbers numbers)
    {
        var chance = numbers.CritChance;
        if (chance <= 0)
            return 0;
        var defense = Rules.Items.WornDefenseItems(target.Sheet).Sum(item => item.CritDefense);
        if (defense > 0)
            chance = CritRules.CritChanceFromRating(numbers.CritRating - defense);
        var able = chance > 0;
        chance = Math.Floor(chance * (1 + EffectsOf<WeaponCritPercentVsClass>(weapon).Where(effect => IsOfClass(target, effect.ClassIds)).Sum(effect => effect.Amount) / 100));
        if (able)
            chance += Quarry(weapon, target).Sum(effect => effect.Chance);
        return Math.Min(100, Math.Clamp(chance, 0, 100) + Total<BattleEffect.CritChancePoints>(attacker, effect => effect.Amount));
    }

    static IEnumerable<T> EffectsOf<T>(Weapon weapon) where T : Effect => weapon.Item?.Effects.OfType<T>() ?? [];

    bool IsOfClass(Fighter fighter, IReadOnlyList<string> classes) => classes.Any(fighter.Classes.Kit.Has);

    // Bloody Mary's: more against some classes and races.
    IEnumerable<CritVsTargets> Quarry(Weapon weapon, Fighter target) =>
        EffectsOf<CritVsTargets>(weapon).Where(effect => IsOfClass(target, effect.ClassIds) || effect.RaceIds.Contains(target.Sheet.Race ?? ""));

    static bool IsBoosted(FifthAttackBoost boost, int attack) => attack % Math.Max(1, JsNumbers.ToInt(JsValues.ToInteger(boost.Every, 5))) == 0;

    /// <summary>
    /// A strike's hit as it would land now (<c>strike</c>, 2604–2670): the weapon's power, times the factor of the attack, times
    /// one sum of the percentages the weapon and the target bring, times what makes this strike special.
    /// </summary>
    /// <param name="attack">The number this attack has with a weapon that counts them.</param>
    Hit BlowOf(Fighter attacker, Fighter target, Weapon weapon, WeaponNumbers numbers, bool offHand, double factor, double charge, bool critical, int attack)
    {
        var (own, theirs) = (ValuesOf(attacker), ValuesOf(target));
        var race = target.Sheet.Race ?? "";
        var taken = Total<BattleEffect.WeaponPowerTakenPercent>(target, effect => effect.Amount);
        var percent = taken
            + (own.Attributes.Speed > theirs.Attributes.Speed ? EffectsOf<DamagePercentVsSlower>(weapon).Sum(effect => effect.Amount) : 0)
            + EffectsOf<DamagePercentVsRace>(weapon).Where(effect => effect.RaceIds.Contains(race)).Sum(effect => effect.Amount)
            + EffectsOf<DamagePercentVsWounded>(weapon).Where(effect => target.Sheet.Hp <= theirs.MaxHp * effect.HpPercent / 100)
                .Sum(effect => effect.RaceBonus.TryGetValue(race, out var special) ? special : effect.Amount)
            + EffectsOf<DamagePerEvasion>(weapon).Sum(effect => Math.Floor(Math.Max(0, own.Evasion) / Math.Max(1, effect.Evasion)) * effect.Amount)
            + Gathered(attacker, weapon) + StrikePercent(attacker, target, offHand);
        var pierce = weapon.Item?.ArmorPierce ?? 0;
        var larger = Math.Max(0, (theirs.MaxHp / Math.Max(1, own.MaxHp) - 1) * 100);
        foreach (var slayer in EffectsOf<DamageAndPierceVsLargerMaxHp>(weapon))
        {
            // Growing by steps up to a most (Giantslayer), or one amount from a threshold on.
            var steps = slayer.StepPercent > 0 ? Math.Floor(larger / slayer.StepPercent + 1e-9) : larger + 1e-9 >= slayer.ThresholdPercent ? 1 : 0;
            if (steps < 1)
                continue;
            percent += slayer.StepPercent > 0 ? Math.Min(slayer.MaxAmount ?? double.PositiveInfinity, steps * slayer.Amount) : slayer.Amount;
            pierce += slayer.ArmorPiercePercent;
        }
        pierce += EffectsOf<BonusBasicAttackPercent>(weapon).FirstOrDefault()?.ArmorPiercePercent ?? 0;
        if (offHand)
            pierce += EffectsOf<OffhandArmorPiercePercent>(weapon).Sum(effect => effect.Amount);
        pierce += PierceOf(ChargesOn(attacker, weapon));
        var boosted = !offHand && EffectsOf<FifthAttackBoost>(weapon).FirstOrDefault() is { } boost && IsBoosted(boost, attack)
            ? 1 + (critical ? boost.CriticalAmount : boost.Amount) / 100 : 1;
        var twice = !offHand && EffectsOf<SecondStrike>(weapon).FirstOrDefault() is { } second ? 1 - second.Amount / 100 : 1;
        var share = weapon.Item?.ElementShare;
        var element = attacker.Traits.AttackElement ?? weapon.Item?.Element ?? Physical;
        return new(numbers.Power * factor * (1 + percent / 100) * (boosted * twice) + EachHitMore(attacker) * Math.Max(0, 1 + taken / 100), share is null ? [element] : [element, share.Element],
            KindOf(weapon), attacker, CauseOf(attacker, weapon))
        {
            Critical = critical, CriticalPercent = (weapon.Item?.CritDamage ?? 0) + Quarry(weapon, target).Sum(effect => effect.Damage),
            ArmorPierce = pierce, SecondShare = share?.Percent ?? 0, Charge = charge, Weapon = weapon,
        };
    }

    const string Physical = "physical";

    static Cause CauseOf(Fighter attacker, Weapon weapon) => weapon.Item is { } item ? Of(item) : new(CauseKind.Nature, attacker.Id, weapon.Name);

    // The light a Quasar Jet has gathered from the critical hits in a row before this strike.
    static double Gathered(Fighter attacker, Weapon weapon) =>
        EffectsOf<CriticalChainDamagePercent>(weapon).FirstOrDefault() is { } chain ? Math.Min(chain.MaxAmount ?? double.PositiveInfinity, attacker.Tally.CritsInARow * chain.Amount) : 0;

    // Gives whether it landed, and whether a guard has turned it aside then (GM7-103).
    bool Strike(Fighter attacker, Fighter target, Weapon weapon, bool offHand, double factor, double charge, out bool stopped, double hitPercent = 0)
    {
        stopped = false;
        var boost = StrikeMade(attacker, weapon, offHand);
        var numbers = NumbersOf(attacker, weapon);
        var chance = CritChance(attacker, target, weapon, numbers);
        if (!NeverMisses(target, numbers) && (!Roll(HitChance(attacker, target, weapon, numbers, hitPercent)) || Eludes(target, weapon)))
        {
            Tell(new StrikeMissed(attacker.Id, target.Id, weapon, offHand));
            // Phantom Step Pin: the one it missed strikes harder next time.
            if (ArtifactEffects<EvadeNextAttackPercent>(target).FirstOrDefault() is { Effect: { } step } pin)
            {
                target.Tally = target.Tally with { EvadedPercent = Math.Max(target.Tally.EvadedPercent, step.Amount) };
                Tell(new AttackReadied(target.Id, target.Tally.EvadedPercent, Of(pin.Item)));
            }
            Riposted(attacker, target);
            SpringTraps(attacker, target, melee: !IsRanged(weapon));
            return false;
        }
        var critical = numbers.AlwaysCrits || Roll(CombatRules.CritChanceAfterMisses(chance, attacker.Tally.HitsWithoutCrit));
        if (BrawlOf(attacker, weapon) is > 0 and var brawl)
            numbers = numbers with { Power = numbers.Power + brawl };
        var hit = BlowOf(attacker, target, weapon, numbers, offHand, factor, charge, critical, attacker.Tally.CountedAttacks);
        if (chance > 0 && !numbers.AlwaysCrits)
            attacker.Tally = attacker.Tally with { HitsWithoutCrit = critical ? 0 : attacker.Tally.HitsWithoutCrit + 1 };
        if (EffectsOf<CriticalChainDamagePercent>(weapon).FirstOrDefault() is { } chain)
        {
            if (Gathered(attacker, weapon) is > 0 and var light)
                Tell(new PowerReleased(attacker.Id, light, CauseOf(attacker, weapon)));
            attacker.Tally = attacker.Tally with
            {
                CritsInARow = critical ? JsNumbers.ToInt(Math.Min(Math.Ceiling((chain.MaxAmount ?? 300) / Math.Max(1, chain.Amount)), attacker.Tally.CritsInARow + 1)) : 0,
            };
        }
        Tell(new StrikeLanded(attacker.Id, target.Id, weapon, offHand, critical)
        {
            Guarded = target.Stance == Stance.Guard && Landing(hit, target) < Landing(hit with { PastStance = true }, target),
        });
        var dealt = Hurt(hit, target, out stopped);
        if (stopped)
        {
            // Nothing comes by it then, as by one that misses: nothing of what the weapon, its bearer's gear and classes do with a hit, and no charge is used. Whoever was struck at answers.
            Answer(attacker, target, hit.Kind, 0, stopped);
            SpringTraps(attacker, target, hit.Kind == HitKind.Melee);
            return true;
        }
        if (boost is not null && IsBoosted(boost, attacker.Tally.CountedAttacks))
        {
            Tell(new PowerReleased(attacker.Id, critical ? boost.CriticalAmount : boost.Amount, CauseOf(attacker, weapon)));
            if (attacker.Alive)
                Splash(attacker, target, weapon, dealt * boost.EchoPercent / 100);
        }
        Answered(attacker, target, hit, dealt);
        WeaponEffectsOn(attacker, target, weapon, dealt, factor, charge, critical);
        // Starscale: Basic damage on top, a share of the strike's power.
        if (EffectsOf<BonusBasicAttackPercent>(weapon).FirstOrDefault() is { } star && target.Alive && attacker.Alive)
            Hurt(hit with { Power = hit.Power * star.Amount / 100, Elements = BasicLight, Kind = HitKind.Extra, Critical = false, SecondShare = 0 }, target);
        ClassesStrike(attacker, target, hit, offHand, dealt, critical);
        var whole = dealt;
        // Noble Hero: the same amount again, a hit like the first in all but the draws.
        if (!offHand && dealt > 0 && target.Alive && attacker.Alive && EffectsOf<SecondStrike>(weapon).Any())
        {
            Tell(new StruckAgain(attacker.Id, target.Id, weapon));
            var again = Lose(target, dealt, hit.Elements, hit.Cause, attacker);
            if (again > 0)
            {
                Drink(attacker, again);
                Answered(attacker, target, hit, again);
                WeaponEffectsOn(attacker, target, weapon, again, factor, charge, false);
                ClassesStrike(attacker, target, hit, offHand, again, critical: false);
            }
            whole += again;
        }
        Discharge(attacker, target, weapon, offHand, whole, charge);
        Answer(attacker, target, hit.Kind, whole);
        // Rootbark's autumn.
        if (dealt > 0 && hit.Kind == HitKind.Melee && target.Alive)
            foreach (var (turning, _, _, cause, _) in On<BattleEffect.MeleeRetaliation>(target))
                if (attacker.Alive)
                    Hurt(new(Math.Max(1, JsNumbers.Round(dealt * turning.Percent / 100)), [turning.Element], HitKind.Spell, target, cause), attacker);
        SpringTraps(attacker, target, hit.Kind == HitKind.Melee);
        return true;
    }

    // A strike is made, whatever it hits or misses: what waits for the next one has met it (GM7-97), and a weapon that counts its attacks has one more.
    // Gives what the weapon counts them for.
    FifthAttackBoost? StrikeMade(Fighter attacker, Weapon weapon, bool offHand)
    {
        Strikes(attacker, KindOf(weapon));
        var boost = offHand ? null : EffectsOf<FifthAttackBoost>(weapon).FirstOrDefault();
        if (boost is not null)
            attacker.Tally = attacker.Tally with { CountedAttacks = attacker.Tally.CountedAttacks + 1 };
        return boost;
    }

    /// <summary>
    /// A share of a blow on every other enemy of the attacker's (GM5-9): their Armor and resistances count, the attacker's
    /// bonuses are in the blow already. Gives whom it hurt.
    /// </summary>
    List<Fighter> Splash(Fighter attacker, Fighter struck, Weapon weapon, double amount) =>
        amount > 0 ? [.. WithinReachOf(attacker).Where(foe => foe != struck).ToList()
            .Where(foe => Hurt(new(amount, [weapon.Item?.Element ?? Physical], HitKind.Extra, attacker, CauseOf(attacker, weapon)) { Settled = true }, foe) > 0)] : [];

    /// <summary>
    /// What a weapon's damage sets off on both sides (<c>applyArmorHitEffects</c> and <c>applyArtifactWeaponHit</c>, 2521–2590):
    /// the target's thorns, then what heals the attacker, then what its artifacts put on the target. The fallen answer nothing.
    /// </summary>
    void Answered(Fighter attacker, Fighter target, Hit hit, double dealt)
    {
        if (dealt <= 0)
            return;
        if (hit.Kind == HitKind.Melee && target.Alive)
        {
            // The spikes of armour and shield are one.
            var spikes = Rules.Items.WornDefenseItems(target.Sheet).Where(item => item.Thorns > 0).ToList();
            if (spikes.Count > 0)
                Prick(attacker, target, dealt * spikes.Sum(item => item.Thorns) / 100, spikes[0]);
            foreach (var (item, brooch) in ArtifactEffects<MeleeThornsPercent>(target).ToList())
                Prick(attacker, target, dealt * brooch.Amount / 100, item);
        }
        FeedByGear(attacker, 0, dealt);
        if (!attacker.Alive)
            return;
        foreach (var (item, brand) in ArtifactEffects<OnHitBurn>(attacker).ToList())
            Chance(attacker, target, brand.Chance, item, $"artifact-burn:{attacker.Id}", item.Name, new BattleEffect.Burn(brand.Amount), brand.DurationTurns);
        foreach (var (item, frost) in ArtifactEffects<OnHitSlow>(attacker).ToList())
            Chance(attacker, target, frost.Chance, item, $"artifact-slow:{attacker.Id}", item.Name, new BattleEffect.AttributePercent(AttributeKeys.Speed, -Math.Abs(frost.Amount)), frost.DurationTurns);
        foreach (var (item, stone) in ArtifactEffects<OnHitArmorShred>(attacker).ToList())
        {
            var key = $"artifact-shred:{attacker.Id}";
            var before = target.Effects.FirstOrDefault(timed => timed.Key == key)?.Effect is BattleEffect.DefensePercent now ? JsNumbers.Round(now.Amount / -Math.Abs(stone.Amount)) : 0;
            var stacks = Math.Min(Math.Max(1, JsValues.ToInteger(stone.MaxStacks, 3)), before + 1);
            Put(target, Lasting(target, key, item.Name, new BattleEffect.DefensePercent(DefenseKeys.Armor, -Math.Abs(stone.Amount) * stacks), stone.DurationTurns, attacker));
        }
        foreach (var (item, thunder) in ArtifactEffects<OnHitStunChance>(attacker).ToList())
            Stun(attacker, target, thunder.Amount, Of(item), $"artifact-stun:{attacker.Id}");
        foreach (var (item, venom) in ArtifactEffects<OnHitPoison>(attacker).ToList())
            Put(target, Lasting(target, $"artifact-poison:{attacker.Id}", item.Name, new BattleEffect.Poison(0, venom.Amount), venom.DurationTurns, attacker));
    }

    // What armour and artifacts heal their wearer by of its weapon's damage. What a charge adds to a strike is healed as it is done, as much more as the whole attack gives (GM7-100).
    void FeedByGear(Fighter attacker, double before, double after)
    {
        var drinking = Rules.Items.WornDefenseItems(attacker.Sheet).Where(item => item.Lifesteal > 0).ToList();
        if (drinking.Count > 0)
            Heal(attacker, MoreOf(drinking.Sum(item => item.Lifesteal), before, after), Of(drinking[0]), attacker);
        var leeches = ArtifactEffects<WeaponLifestealPercent>(attacker).ToList();
        if (leeches.Count > 0)
            Heal(attacker, Math.Floor(MoreOf(leeches.Sum(leech => leech.Effect.Amount), before, after)), Of(leeches[0].Item), attacker);
    }

    // How much more a share in percent of so much damage is than the whole share of that before it.
    static double MoreOf(double percent, double before, double after) => after * percent / 100 - Math.Floor(before * percent / 100);

    void Prick(Fighter attacker, Fighter target, double amount, GameItem item)
    {
        if (attacker.Alive)
            Lose(attacker, ShareOf(amount, attacker, target, false, Physical), [Physical], Of(item), target);
    }

    // An effect that takes hold by chance: no draw where it couldn't.
    void Chance(Fighter attacker, Fighter target, double percent, GameItem item, string key, string name, BattleEffect effect, double turns)
    {
        if (target.Alive && !RefusesDebuffs(target) && Roll(percent))
            Put(target, Lasting(target, key, name, effect, turns, attacker));
    }

    // A stun by chance: whoever can't be stunned says so.
    void Stun(Fighter attacker, Fighter target, double percent, Cause cause, string key, double turns = 1)
    {
        if (target.Alive && Roll(percent))
            Afflict(target, Lasting(target, key, "Stunned", new BattleEffect.Stun(), turns, attacker), cause);
    }

    /// <summary>
    /// What the weapon itself, and two artifacts, do with a strike that landed (<c>applyUniqueWeaponHitEffects</c>, 2455–2520), in
    /// the order of the weapon's effects.
    /// </summary>
    void WeaponEffectsOn(Fighter attacker, Fighter target, Weapon weapon, double dealt, double factor, double charge, bool critical)
    {
        var (item, cause) = (weapon.Item, CauseOf(attacker, weapon));
        // Fletcher: each hit takes its own part of the Armor.
        foreach (var fletcher in EffectsOf<ArmorBreakOnHit>(weapon))
            if (attacker.Alive && Math.Abs(critical ? fletcher.CritAmount : fletcher.Amount) is > 0 and var broken)
                Put(target, Lasting(target, $"equipment:{item!.Id}:armor-break:{++_armorBreaks}", item.Name, new BattleEffect.DefensePercent(DefenseKeys.Armor, -broken), Math.Max(1, fletcher.DurationTurns), attacker));
        // Wraithguard: a melee hit guards its wearer until its next turn, the more the rarer the weapon.
        if (!IsRanged(weapon) && ArtifactEffects<MeleeHitGuardPerRarity>(attacker).OrderByDescending(worn => worn.Effect.Amount).FirstOrDefault() is { Effect: { } guard } wraith)
        {
            var rank = Math.Max(0, ItemNames.Rarities.ToList().IndexOf(item?.Rarity ?? ""));
            Put(attacker, new("wraithguard:protection", wraith.Item.Name, new BattleEffect.DamageTakenPercent(-Math.Min(100, guard.Amount * (rank + 1)))) { UntilTurnOf = attacker.Id, By = attacker.Id });
        }
        if (IsRanged(weapon) && dealt > 0 && attacker.Alive)
            foreach (var (rain, share) in ArtifactEffects<RangedSplashPercent>(attacker).ToList())
                foreach (var other in FoesOf(attacker).Where(foe => foe != target).ToList())
                    Drink(attacker, Lose(other, ShareOf(dealt * share.Amount / 100, other, attacker, true, item?.Element ?? Physical), [item?.Element ?? Physical], Of(rain), attacker));
        if (item is null)
            return;
        // Everybody this strike has hurt: a Kugelblitz marks them all.
        var struck = new List<Fighter>();
        if (dealt > 0)
            struck.Add(target);
        foreach (var effect in item.Effects)
        {
            if (!attacker.Alive)
                return;
            switch (effect)
            {
                case MarkOnHit mark when target.Alive && Roll(mark.Chance):
                    Put(target, Lasting(target, $"equipment:{item.Id}:mark", "Beowulf's Mark", new BattleEffect.WeaponDamageTakenPercent(mark.Amount), mark.DurationTurns, attacker));
                    break;
                case BonusDamageFromArmorPercent anvil when dealt > 0 && target.Alive:
                    Hurt(new(ValuesOf(attacker).Armor * anvil.Amount / 100 * factor, [Physical], HitKind.Extra, attacker, cause) { Charge = charge }, target);
                    break;
                case UnreducibleCleavePercent keening when dealt > 0:
                    foreach (var other in FoesOf(attacker).Where(foe => foe != target).ToList())
                        Drink(attacker, Lose(other, dealt * keening.Amount / 100, [Physical], cause, attacker, pastGuards: true));
                    break;
                case CleavePercent cleave when dealt > 0:
                    struck.AddRange(Splash(attacker, target, weapon, dealt * cleave.Amount / 100));
                    break;
                case StunOnHitChance comet when dealt > 0:
                    Stun(attacker, target, comet.Chance, cause, $"equipment:{item.Id}:stun");
                    break;
                case SpellCostMarkOnDamage lightning:
                    foreach (var foe in struck.Where(foe => foe.Alive))
                        Put(foe, Lasting(foe, $"equipment:{item.Id}:spell-cost-mark", $"{item.Name}'s Mark", new BattleEffect.SpellCostPercent(-lightning.Amount), lightning.DurationTurns, attacker));
                    break;
                case PartyManaDrainOnHitPercent sunder:
                    Drain(attacker, target, sunder.Amount, cause);
                    break;
            }
        }
    }

    // Sunder: the target's Mana goes to the attacker's side, summons left out, the odd points to the first.
    void Drain(Fighter attacker, Fighter target, double percent, Cause cause)
    {
        var drained = TakeMana(target, Math.Floor(target.Sheet.Mana * percent / 100), cause, attacker);
        if (drained == 0)
            return;
        var party = _fighters.Where(ally => ally.Alive && ally.Side == attacker.Side && ally.SummonedBy is null).ToList();
        if (party.Count == 0)
            party.Add(attacker);
        for (var i = 0; i < party.Count; i++)
            RestoreMana(party[i], Math.Floor(drained / party.Count) + (i < drained % party.Count ? 1 : 0), cause);
    }

    // Starfall Orb: as its wearer's turn starts a star falls on one of its enemies, its size their Mana's, not their spells'.
    void CallStars(Fighter fighter)
    {
        if (!fighter.Alive)
            return;
        foreach (var (item, orb) in ArtifactEffects<TurnStartStar>(fighter).ToList())
        {
            // Like a spell's bolt at one of them, whichever: it is aimed at nobody, so it takes one in a Shadow Step too (GM7-94).
            var foes = FoesOf(fighter).Where(foe => !foe.Traits.Inert).ToList();
            if (foes.Count == 0 || _foretelling)
                return;
            var struck = foes[(int)Math.Floor(_random() * foes.Count)];
            Hurt(new(Share(MaximaOf(fighter).Mana, orb.Amount), [orb.Element.Length > 0 ? orb.Element : "holy"], HitKind.Spell, fighter, Of(item)), struck);
        }
    }
}
