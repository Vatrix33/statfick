using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

// The classes' part of a fighter's numbers (GM5 step A8; the old calculateClassEffects as a battle asks for it, passiveEffectsOf and
// the auras in calculateValues, combat.js 187–278). What classes give is data (Classes/ClassKit.cs); here is the one place
// that says which effects of whose classes reach a fighter now, and every rule reads them through it.
public sealed partial class Battle
{
    /// <summary>An effect of somebody's classes as it reaches a fighter: whose it is, and the passive or skill it comes from.</summary>
    readonly record struct Reaching<T>(T Effect, Cause Cause, Fighter By) where T : Effect;

    /// <summary>
    /// The effects of a kind that classes have on <paramref name="fighter"/> now: its own passives' and running skills', then those of
    /// others who stand and whose reach it is in, in the battle's order, then what is held on it
    /// (<see cref="BattleEffect.Held"/>) and what those who were called hold for it. Only what holds now (<see cref="Holds"/>).
    /// </summary>
    IEnumerable<Reaching<T>> ClassEffects<T>(Fighter fighter) where T : Effect
    {
        foreach (var own in From<T>(fighter, fighter))
            yield return own;
        foreach (var other in _fighters)
            if (other != fighter && other.Alive)
                foreach (var aura in From<T>(other, fighter))
                    yield return aura;
        foreach (var timed in fighter.Effects)
            if (timed.Effect is BattleEffect.Held { Effect: T held })
                yield return new(held, Of(timed), timed.By is { } id && Find(id) is { } by ? by : fighter);
        foreach (var (timed, by) in HeldFor(fighter))
            if (timed.Effect is BattleEffect.Held { Effect: T held })
                yield return new(held, Of(timed), by);
    }

    /// <summary>The sum of what the classes' effects of a kind give a fighter.</summary>
    double ClassTotal<T>(Fighter fighter, Func<T, double> amount) where T : Effect => ClassEffects<T>(fighter).Sum(reaching => amount(reaching.Effect));

    // One bearer's effects of a kind that reach the fighter. The kind is asked first: a condition may ask for much. One that would ask
    // for itself never counts, whatever let its data in: there would be no end to it.
    IEnumerable<Reaching<T>> From<T>(Fighter bearer, Fighter fighter) where T : Effect
    {
        var state = bearer.Classes;
        if (ReferenceEquals(state.Kit, ClassKit.None))
            yield break;
        foreach (var passive in state.Kit.Passives)
            foreach (var standing in passive.Effects)
                if (standing.Effect is T effect && Counts(standing, bearer, fighter))
                    yield return new(effect, Of(passive), bearer);
        foreach (var skill in state.Running)
            foreach (var standing in skill.Effects)
                if (standing.Effect is T effect && Counts(standing, bearer, fighter))
                    yield return new(effect, Of(skill), bearer);
    }

    bool Counts(StandingEffect standing, Fighter bearer, Fighter fighter) => Reaches(standing, bearer, fighter) && !standing.AsksForItself && Holds(standing.While, bearer);

    bool Reaches(StandingEffect standing, Fighter bearer, Fighter fighter) => standing.Recipient switch
    {
        StandingEffect.Self => bearer == fighter,
        StandingEffect.AllAllies => bearer.Side == fighter.Side,
        StandingEffect.OtherAllies => bearer.Side == fighter.Side && bearer != fighter,
        StandingEffect.AllEnemies => bearer.Side != fighter.Side,
        StandingEffect.WeakerEnemies => bearer.Side != fighter.Side && bearer.Sheet.Level > fighter.Sheet.Level,
        StandingEffect.Summons => bearer.Side == fighter.Side && fighter.SummonedBy is not null,
        _ => false,
    } && (standing.Races.Count == 0 || IsOfRace(fighter, standing.Races));

    /// <summary>Whether everything a condition names holds for <paramref name="fighter"/> now (none: always).</summary>
    /// <param name="struckWith">The weapon a strike was made with, asked instead of the one in the first hand.</param>
    bool Holds(EffectCondition? condition, Fighter fighter, Weapon? struckWith = null)
    {
        if (condition is null)
            return true;
        var (sheet, items) = (fighter.Sheet, Rules.Items);
        if (condition.ArmorTypes.Count > 0 && !items.WornDefenseItems(sheet).Any(item => condition.ArmorTypes.Contains(item.Type))
            || condition.NotArmorTypes.Count > 0 && items.WornDefenseItems(sheet).Any(item => condition.NotArmorTypes.Contains(item.Type)))
            return false;
        if (condition.WeaponType.Length > 0 && !WeaponFit.Fits(condition.WeaponType, (struckWith ?? LoadoutOf(fighter).Primary).Item))
            return false;
        if (condition.Fencer && !(WeaponFit.IsFencers(items.Worn(sheet, EquipmentSlot.PrimaryHand)) && items.Worn(sheet, EquipmentSlot.OffHand) is null))
            return false;
        if (condition.EnemyRaces.Count > 0 && !FoesOf(fighter).Any(foe => IsOfRace(foe, condition.EnemyRaces)))
            return false;
        // In a duel there is only one to face, however many stand.
        if (condition.EnemiesAtLeast > 0 && FoesOf(fighter).Count() < condition.EnemiesAtLeast || condition.EnemiesAtMost > 0 && WithinReachOf(fighter).Count() > condition.EnemiesAtMost)
            return false;
        if (condition.Alone && AlliesOf(fighter).Any(ally => ally != fighter && ally.SummonedBy is null))
            return false;
        // As the battle fixes the maxima nobody has one yet: nothing that depends on them holds.
        if (condition.HpBelowPercent > 0 && !(fighter.MaxHp is { } maximum && sheet.Hp < maximum * condition.HpBelowPercent / 100))
            return false;
        if (condition.Stance.Length > 0 && !(condition.Stance switch
            {
                EffectCondition.Guard => fighter.Stance == Stance.Guard,
                EffectCondition.Evade => fighter.Stance == Stance.Evade,
                _ => fighter.Stance != Stance.None,
            }))
            return false;
        if (condition.ArtifactsAtLeast > 0 && items.WornArtifacts(sheet).Count() < condition.ArtifactsAtLeast)
            return false;
        return condition.World.Length == 0 || Rules.World(condition.World);
    }

    static bool IsOfRace(Fighter fighter, IReadOnlyList<string> races) => fighter.Sheet.Race is { } race && races.Contains(race, StringComparer.Ordinal);

    // What a fighter's classes add up to on its sheet, now.
    ClassSheetTotals ClassTotalsOf(Fighter fighter) => ClassFold.Of(ClassEffects<Effect>(fighter).Select(reaching => reaching.Effect),
        new(fighter.Classes.Kit.Levels, FoesOf(fighter).Count(), ShopRules.WalletValue(fighter.Sheet.Purse)));

    // The attributes after everybody's classes (calculateValues, 191–233), one step after another, each rounded as it is: the
    // percentages others and its own classes put on one attribute, the enemies' first; what an ally's artifacts lend; the
    // percentages on all of them as one sum; what every turn adds.
    AttributeValues Raised(Fighter fighter, AttributeValues attributes)
    {
        AttributeValues All(AttributeValues values, double percent) => AttributeValues.Of(key => Scaled(values[key], percent));
        foreach (var (effect, _, _) in ClassEffects<StatPercent>(fighter).OrderBy(aura => aura.By.Side == fighter.Side).ToList())
            if (AttributeValues.Has(effect.Target) && !(effect.Amount < 0 && effect.Target == AttributeKeys.Speed && SpeedLocked(fighter)))
                attributes = attributes.With(effect.Target, Scaled(attributes[effect.Target], effect.Amount));
        foreach (var (effect, _, by) in ClassEffects<ShareArtifactStatsPercent>(fighter).Where(share => share.By != fighter).ToList())
        {
            var relics = ContextOf(by).Artifacts(by.Sheet);
            attributes = AttributeValues.Of(key => attributes[key]
                + Math.Floor((relics.StatFlat[key] + attributes[key] * (relics.StatPercent[key] + relics.StatPermanentPercent[key]) / 100) * effect.Amount / 100));
        }
        if (ClassTotal<AllStatsPercent>(fighter, effect => effect.Amount) is not 0 and var auras)
            attributes = All(attributes, auras);
        foreach (var (effect, _, _) in ClassEffects<CombatAllStatsPercentPerTurn>(fighter).ToList())
            attributes = All(attributes, Math.Min(fighter.Turns, Math.Max(0, effect.MaximumTurns)) * effect.Amount);
        return attributes;

        static double Scaled(double value, double percent)
        {
            var scaled = value * (1 + percent / 100);
            return Math.Max(0, percent >= 0 ? Math.Ceiling(scaled) : Math.Floor(scaled));
        }
    }

    // Armor or Evasion after the percentages that stand on it, whoever they come from (269).
    double Pressed(Fighter fighter, string defense, double value) =>
        Math.Max(0, Math.Floor(value * (1 + ClassTotal<DefensePercent>(fighter, effect => effect.Target == defense ? effect.Amount : 0) / 100)));

    // What the classes make of the fighter's resistance to an element: those of its own kind, and for a spell the damage taken from
    // spells as its race's (resistance, 1808–1836).
    double ClassResistance(Fighter fighter, string element, bool spell) =>
        ClassTotal<ElementResistancePercent>(fighter, effect => effect.Elements.Count == 0 ? effect.Element is "" or "all" || effect.Element == element ? effect.Amount : 0
            : effect.Elements.Contains(element, StringComparer.Ordinal) ? effect.Amount : 0)
        - (spell ? ClassTotal<IncomingSpellDamagePercent>(fighter, effect => SpellDamageOf(effect, element)) : 0);

    static double SpellDamageOf(IncomingSpellDamagePercent effect, string element) => effect.Element is "" or "all" || effect.Element == element ? effect.Amount : 0;

    // What of that makes spells of an element hurt the fighter more without being a passive of its own: a skill's, an enemy's.
    double OpenedTo(Fighter fighter, string element) => ClassEffects<IncomingSpellDamagePercent>(fighter)
        .Where(open => open.By != fighter || fighter.Classes.Kit.Passives.All(own => own.Id != open.Cause.Id)).Sum(open => Math.Max(0, SpellDamageOf(open.Effect, element)));

    static Cause Of(ClassPassive passive) => new(CauseKind.Class, passive.Id, passive.Name);
    static Cause Of(ClassSkill skill) => new(CauseKind.Class, skill.Id, skill.Name);
}
