using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

// A fighter's numbers (GM5 step A2; the old values, resistance, attackLoadout, weaponAttackValues and actionPointMaximum,
// combat.js 187–278, 319, 391–429, 1808–1836, 2279–2307; Docs/Game/Survey/combat-rules-a.md, 2). Every step rounds as the old
// one did, on doubles in its order (GM5-P8). The classes' part of each is in Battle.Classes.cs.
public sealed partial class Battle
{
    /// <summary>
    /// The fighter's attributes now: the sheet's with the timed percentages, then the classes' auras, then the Lamia's envy (the
    /// first step of <see cref="ValuesOf"/>).
    /// </summary>
    public AttributeValues AttributesOf(Fighter fighter) => _seen is null ? AttributesOf(fighter, ContextOf(fighter)) : ValuesOf(fighter).Attributes;

    AttributeValues AttributesOf(Fighter fighter, SheetContext context) => Envious(fighter, context, Raised(fighter, ActorRules.CurrentAttributes(fighter.Sheet, context)));

    /// <summary>The Action Points a turn starts with, before anything on the fighter.</summary>
    public const double TurnActionPoints = 5;

    /// <summary>
    /// The sheet's context for <paramref name="fighter"/>, with this battle's part (<see cref="IBattleSheet"/>) and what classes
    /// give it now. It holds for the moment: whoever does something asks again afterwards.
    /// </summary>
    public SheetContext ContextOf(Fighter fighter)
    {
        ClassSheetTotals? totals = null;
        return ClassFold.Into(Rules.Sheets with { Battle = new BattleSheet(this, fighter) }, _ => totals ??= ClassTotalsOf(fighter));
    }

    /// <summary>
    /// The numbers <paramref name="fighter"/> fights with now: the sheet's attributes with the timed percentages, then the
    /// Lamia's envy; Armor and Evasion with its gear, its permanent and timed percentages, its stance and flat amounts, held
    /// to the caps; the maxima as the battle fixed them.
    /// </summary>
    public FighterValues ValuesOf(Fighter fighter) => Seen(fighter) ?? WorkOut(fighter);

    // In a stance it may not have, if one is given.
    FighterValues WorkOut(Fighter fighter, Stance? stance = null)
    {
        var context = ContextOf(fighter);
        if (stance is { } other)
            context = context with { Battle = new BattleSheet(this, fighter) { Stance = other } };
        var sheet = fighter.Sheet;
        var attributes = AttributesOf(fighter, context);
        var traits = fighter.Traits;
        var maxHp = fighter.MaxHp ?? Math.Floor(ActorRules.MaxHp(sheet, context, attributes) * (1 + Math.Max(0, traits.MaxHpPercent) / 100) * (traits.Sparkling ? 2 : 1));
        var maxMana = fighter.MaxMana ?? Math.Floor(ActorRules.MaxMana(sheet, context, attributes) * (1 + Math.Max(0, traits.MaxManaPercent) / 100));

        var equipment = context.Equipment(sheet);
        var worn = equipment.DefenseFor(attributes, context);
        var baseArmor = (traits.BaseArmor ?? ActorRules.BaseArmor) + fighter.NaturalArmor + worn.Armor;
        var baseEvasion = Math.Max(0, Math.Floor((Math.Floor(ActorRules.EvasionFormula(attributes)) - worn.EvasionDebuff + worn.EvasionFlat) * (1 + worn.EvasionPercent / 100)));
        var classes = context.Classes(sheet);
        var race = ActorRules.RaceTotalsOf(sheet, context);
        double Defense(string key, double value)
        {
            var percent = JsValues.ToNumber(sheet.Bonuses[key]) + classes.DefensePermanentPercent[key] + race.DefensePermanentPercent[key] + context.Battle.PermanentDefensePercent(key);
            var raw = Math.Floor(value * (1 + percent / 100)) + classes.DefenseFlat[key] + race.DefenseFlat[key];
            return Math.Min(Math.Min(Math.Min(Pressed(fighter, key, context.Battle.Defense(key, raw)), equipment.DefenseCap[key]), classes.DefenseCap[key]), race.DefenseCap[key]);
        }
        return new(attributes, Defense(DefenseKeys.Armor, baseArmor), Defense(DefenseKeys.Evasion, baseEvasion), maxHp, maxMana);
    }

    // The Lamia's Creature of Envy (239–246): while a living foe has more maximum HP, some attributes rise.
    AttributeValues Envious(Fighter fighter, SheetContext context, AttributeValues attributes)
    {
        if (ActorRules.RaceOf(fighter.Sheet, context)?.Passive.Effects.OfType<ConditionalStatsPercentVsHigherMaxHp>().FirstOrDefault() is not { } envy)
            return attributes;
        var own = ActorRules.MaxHp(fighter.Sheet, context, attributes);
        if (!FoesOf(fighter).Any(foe => ActorRules.MaxHp(foe.Sheet, ContextOf(foe)) > own))
            return attributes;
        foreach (var key in envy.Targets.Where(AttributeValues.Has))
            attributes = attributes.With(key, Math.Max(0, Math.Ceiling(attributes[key] * (1 + JsValues.ToNumber(envy.Amount) / 100))));
        return attributes;
    }

    /// <summary>The Action Points the fighter's turn starts with, never below 0 (<see cref="EndTurn"/> takes off what roots, staggering and traps do).</summary>
    public double ActionPointsOf(Fighter fighter) => Math.Max(0, TurnActionPoints + Math.Floor(ClassTotal<TurnStartAp>(fighter, effect => effect.Amount)) + Math.Floor(fighter.Timed.ActionPoints));

    /// <summary>
    /// The fighter's resistance to <paramref name="element"/> in percent, not held to any limit (<see cref="CombatRules.Damage"/>
    /// holds it): its own, its worn armour's, its held weapons', its artifacts', its classes' and what lasts on it (a ward potion's); for a
    /// spell also what its race, its classes and what lasts on it make of spells (more damage taken is less resistance).
    /// </summary>
    public double ResistanceOf(Fighter fighter, string element, bool spell)
    {
        var (sheet, items) = (fighter.Sheet, Rules.Items);
        var amount = JsValues.ToNumber(fighter.Traits.Resistances.GetValueOrDefault(element));
        foreach (var item in items.WornDefenseItems(sheet))
            amount += JsValues.ToNumber(item.Resistances.GetValueOrDefault(element));
        // The same weapon in both hands counts once.
        foreach (var item in new[] { items.Worn(sheet, EquipmentSlot.PrimaryHand), items.Worn(sheet, EquipmentSlot.OffHand) }.OfType<GameItem>()
            .Where(item => item.Category == "weapon").DistinctBy(item => item.Id))
            amount += item.Effects.OfType<ElementResistance>().Where(effect => effect.Elements.Contains(element, StringComparer.Ordinal)).Sum(effect => JsValues.ToNumber(effect.Amount));
        amount += items.WornArtifacts(sheet).SelectMany(item => item.Effects).OfType<ElementResistancePercent>()
            .Where(effect => effect.Element == element).Sum(effect => JsValues.ToNumber(effect.Amount));
        amount += ClassResistance(fighter, element, spell);
        amount += Total<BattleEffect.ResistancePercent>(fighter, ward => ward.Elements.Count == 0 || ward.Elements.Contains(element) ? ward.Amount : 0);
        if (spell && ActorRules.RaceOf(sheet, Rules.Sheets) is { } race)
            foreach (var effect in race.Passive.Effects.OfType<IncomingSpellDamagePercent>())
            {
                var protectedElement = JsValues.ToLowerCase(effect.Element);
                if (protectedElement is "" or "all" || protectedElement == element)
                    amount -= JsValues.ToNumber(effect.Amount);
            }
        return spell ? amount - Total<BattleEffect.SpellDamageTakenPercent>(fighter, effect => effect.Element is null || effect.Element == element ? effect.Amount : 0) : amount;
    }

    /// <summary>
    /// What the fighter attacks with (<c>attackLoadout</c>): the primary hand's weapon, else the off hand's, else its natural
    /// one, else a class's, else bare hands; a second blow with the off hand's only when both are one-handed. 2 Action Points, bare hands 1.
    /// </summary>
    public Loadout LoadoutOf(Fighter fighter)
    {
        var (sheet, items) = (fighter.Sheet, Rules.Items);
        Weapon? Held(EquipmentSlot slot) => items.Worn(sheet, slot) is { Category: "weapon" } item ? Armed(item) : null;
        var (first, second) = (Held(EquipmentSlot.PrimaryHand), Held(EquipmentSlot.OffHand));
        var natural = (fighter.Traits.NaturalWeapon ?? ClassEffects<NaturalWeapon>(fighter).Select(claws => claws.Effect.Weapon).FirstOrDefault()) is { } kind && items.NaturalWeapon(kind, sheet.Level) is { } item ? Armed(item) : null;
        var primary = first ?? second ?? natural ?? BareHands(sheet);
        return new(primary, first is { Handed: 1 } && second is { Handed: 1 } ? second : null, primary.Unarmed ? 1 : 2);
    }

    static Weapon Armed(GameItem item) => new(item.Name, item.Type, item.Handed ?? 1, item);

    // A race may name its bare hands, and say what they strike like (the Half-Beast's claws).
    Weapon BareHands(ActorSheet sheet)
    {
        var race = ActorRules.RaceTotalsOf(sheet, Rules.Sheets);
        return new(race.UnarmedName is { Length: > 0 } name ? name : "Unarmed", "melee", 1, null) { Strikes = race.UnarmedStrikes };
    }

    /// <summary>
    /// The numbers <paramref name="weapon"/> has in the fighter's hand, from the numbers it fights with now: every bonus
    /// counts for every weapon (GM5-5; the old game left some out for a held or natural one).
    /// </summary>
    public WeaponNumbers NumbersOf(Fighter fighter, Weapon weapon) => NumbersOf(fighter, weapon, ValuesOf(fighter));

    /// <summary>As <see cref="NumbersOf(Fighter, Weapon)"/> for given <paramref name="values"/>.</summary>
    public WeaponNumbers NumbersOf(Fighter fighter, Weapon weapon, FighterValues values)
    {
        var (sheet, context, items) = (fighter.Sheet, ContextOf(fighter), Rules.Items);
        var attributes = values.Attributes;
        var classes = context.Classes(sheet);
        if (weapon.Item is { } item)
        {
            var rating = items.CritRatingOf(item, sheet, context, attributes).Total;
            return new(items.HitChance(item, sheet, context, attributes) + fighter.Timed.Accuracy, items.CritChance(item, sheet, context, attributes), rating,
                Math.Floor(items.ItemPower(item, sheet, context, attributes, values.Armor)), item.Effects.Any(effect => effect is AlwaysHit) || ClassFold.AlwaysHits(classes, item)) { AlwaysCrits = ClassFold.AlwaysCritical(classes, item) };
        }
        var unarmedRating = 5 + Math.Max(0, attributes.Luck) * 0.15 + ClassFold.CritRating(classes, null) + context.Artifacts(sheet).WeaponCritFlat;
        var power = (1 + ClassFold.PowerFlat(classes, null, key => attributes[key]) + ActorRules.RaceTotalsOf(sheet, context).UnarmedPowerFlat + 0.3 * attributes.Strength)
            * (1 + ClassFold.PowerPercent(classes, null) / 100) * ClassFold.PowerFactor(classes) * 0.5;
        var (hitFlat, hitPercent) = ClassFold.Accuracy(classes, null);
        var always = ClassFold.AlwaysHits(classes, null);
        return new(always ? 100 : Math.Floor(Math.Max(70, 30 + attributes.Strength + hitFlat + fighter.Timed.Accuracy) * (1 + hitPercent / 100)),
            ClassFold.NeverCritical(classes) ? 0 : CritRules.CritChanceFromRating(unarmedRating), unarmedRating, Math.Max(1, Math.Floor(power)), always) { AlwaysCrits = ClassFold.AlwaysCritical(classes, null) };
    }

    /// <summary>One fighter's part of the sheet's rules in this battle (the old <c>window.Combat</c>'s, combat.js 94–140).</summary>
    sealed class BattleSheet(Battle battle, Fighter fighter) : IBattleSheet
    {
        TimedTotals Timed { get; } = battle.TimedOf(fighter);

        public Stance Stance { get; init; } = fighter.Stance;

        public double? ResourceMaximum(ActorResource resource) => resource == ActorResource.Hp ? fighter.MaxHp : fighter.MaxMana;

        public double PermanentStatPercent(string attribute) => Timed.StatPermanentPercent[attribute];

        public double PermanentDefensePercent(string defense) => Timed.DefensePermanentPercent[defense];

        /// <summary>The attribute with the timed percentage: up rounds up, down rounds down.</summary>
        public double StatValue(string attribute, double value)
        {
            var speedLock = attribute == AttributeKeys.Speed && battle.SpeedLocked(fighter);
            return Changed(value, speedLock ? Timed.SpeedPercentRaised : Timed.StatPercent[attribute], floorAtZero: true);
        }

        /// <summary>
        /// Armor or Evasion with the timed percentage, the stance and the flat amounts, in that order, so a stance doesn't
        /// raise the flat part.
        /// </summary>
        public double Defense(string defense, double value)
        {
            var flat = Timed.DefenseFlat[defense] + (defense == DefenseKeys.Evasion ? FuryEvasion() : 0);
            var banner = defense == DefenseKeys.Armor ? battle._banners.GetValueOrDefault(fighter.Side).Armor : 0;
            var changed = Changed(value, Timed.DefensePercent[defense] + banner, floorAtZero: false);
            return Math.Max(0, Math.Floor(changed * StanceFactor(defense)) + flat);
        }

        static double Changed(double value, double percent, bool floorAtZero)
        {
            if (percent == 0 && floorAtZero)
                return value;
            var changed = value * (1 + percent / 100);
            changed = percent > 0 ? Math.Ceiling(changed) : Math.Floor(changed);
            return floorAtZero ? Math.Max(0, changed) : changed;
        }

        double StanceFactor(string defense) => Stance switch
        {
            Stance.Guard => defense == DefenseKeys.Armor ? Raised : 0.5,
            Stance.Evade => defense == DefenseKeys.Evasion ? Raised : 0.5,
            _ => 1,
        };

        double Raised => 1.5 + battle.ClassTotal<StanceBonusPercent>(fighter, effect => effect.Amount) / 100;

        // Tide-turner Compass (591–594), and what lasts on it that does the same: more Evasion below a share of its HP.
        double FuryEvasion() => fighter is { Alive: true, MaxHp: > 0 and var maximum }
            ? battle.Rules.Items.WornArtifacts(fighter.Sheet).SelectMany(item => item.Effects).OfType<LowHpFury>().Concat(battle.ClassEffects<LowHpFury>(fighter).Select(fury => fury.Effect))
                .Where(effect => fighter.Sheet.Hp < maximum * effect.ThresholdPercent / 100).Sum(effect => JsValues.ToNumber(effect.Evasion ?? 0))
            : 0;

        public int EnemyCount => battle.FoesOf(fighter).Count();
    }
}
