using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

/// <summary>What kind of hit it is: which bonuses and which defences count for it.</summary>
public enum HitKind
{
    Melee,
    Ranged,
    Spell,

    /// <summary>A spell a worn thing answers damage with (Greater Hellish Rebuke). It never causes another.</summary>
    Reaction,

    /// <summary>What a weapon does beside its blow (a splash, the Anvil Hammer's Armor).</summary>
    Extra,
}

/// <summary>
/// A hit about to land, all its size depends on but the one it lands on (GM5 step A4; the old <c>hurt</c>'s arguments).
/// </summary>
/// <param name="Power">Its power, the striker's own bonuses not in it yet.</param>
/// <param name="Elements">Its elements, in small letters: one, or a weapon's own and its rune's (<see cref="SecondShare"/>).</param>
/// <param name="By">Whose it is.</param>
sealed record Hit(double Power, IReadOnlyList<string> Elements, HitKind Kind, Fighter By, Cause Cause)
{
    public bool Critical { get; init; }

    /// <summary>What the weapon adds to a critical hit's damage, in points.</summary>
    public double CriticalPercent { get; init; }

    public double ArmorPierce { get; init; }

    /// <summary>The points of a resistance it doesn't meet, down to 0 (a spell's, and the ranks bought for it).</summary>
    public double Penetration { get; init; }

    /// <summary>No barrier of the one it lands on soaks it (a spell's); what else softens damage does.</summary>
    public bool PastBarriers { get; init; }

    /// <summary>The second element's percentage of the damage, a weapon with an elemental rune; 0: no share is told.</summary>
    public double SecondShare { get; init; }

    /// <summary>The factor of the charges released for this action (the Seventh Cycle's).</summary>
    public double Charge { get; init; } = 1;

    /// <summary>It is only looked at what it would do (<see cref="Battle.OutlookOf(Fighter, Fighter)"/>).</summary>
    public bool Foreseen { get; init; }

    /// <summary>The weapon it is struck with, a blow's; none: no weapon's.</summary>
    public Weapon? Weapon { get; init; }

    /// <summary>The percentage luck has added to it (<see cref="RandomDamagePercent"/>).</summary>
    public double LuckPercent { get; init; }

    /// <summary>A share of a hit that has landed: the striker's bonuses are in it, and aren't counted again (GM5-9).</summary>
    public bool Settled { get; init; }

    /// <summary>Those struck by the hit it is a share of, if it can strike them too: what the striker does less to one of them alone is in it already.</summary>
    public IReadOnlyCollection<Fighter> Struck { get; init; } = [];

    /// <summary>The weather's factor is in it already: a spell a coat sends back.</summary>
    public bool Weathered { get; init; }

    /// <summary>Reckoned as if the one it lands on took no stance: what its guard keeps off is the difference.</summary>
    public bool PastStance { get; init; }

    /// <summary>What a spell adds to a blow (<see cref="BattleEffect.Charge"/>): a blow's in all else, but Armor doesn't stop it and resistances to spells do. It is no hit of its own: what is meant for one hit is the blow's alone.</summary>
    public bool Charged { get; init; }

    /// <summary>What a spell takes at its target's own moments (<see cref="BattleEffect.Trigger"/>): as large as its hits, but a loss like Burning's, and no strike.</summary>
    public bool Toll { get; init; }

    /// <summary>Armor doesn't stop it, resistances to spells do.</summary>
    public bool Magic => Charged || Kind is HitKind.Spell or HitKind.Reaction;

    public bool OfWeapon => Kind is HitKind.Melee or HitKind.Ranged;
}

// How large a hit is (GM5 step A4; the old hurt, incomingDamageFactor and directDamage, combat.js 1867–1909, 1979–1999 and
// 2110–2275; Docs/Game/Survey/combat-rules-a.md, 4.5). Everything up to Hurt draws nothing and changes nothing (GM5-P5), so
// a blow, the numbers shown before it and the AI's judgement are the same. The classes' part is in Battle.ClassHits.cs, what only
// spells have comes with GM7.
public sealed partial class Battle
{
    static readonly string[] BasicLight = ["basic"];

    /// <summary>
    /// The percentage an attacker's artifacts and its side's banner add to its damage against an enemy
    /// (<c>artifactDamagePercent</c>, combat.js 570–579).
    /// </summary>
    internal double ArtifactDamagePercent(Fighter? attacker, Fighter target)
    {
        if (attacker is null || attacker.Side == target.Side)
            return 0;
        double Sum<T>(Func<T, bool> applies, Func<T, double> amount) where T : Effect =>
            ArtifactEffects<T>(attacker).Where(worn => applies(worn.Effect)).Sum(worn => amount(worn.Effect));
        var (own, theirs) = (MaximaOf(attacker).Hp, MaximaOf(target).Hp);
        return _banners.GetValueOrDefault(attacker.Side).Damage
            + Sum<DamagePercentVsRace>(slayer => slayer.RaceIds.Contains(target.Sheet.Race ?? ""), slayer => slayer.Amount)
            + Sum<DamagePercentVsLowHp>(executioner => target.Sheet.Hp < theirs * executioner.ThresholdPercent / 100, executioner => executioner.Amount)
            + Sum<DamagePercentVsLargerMaxHp>(_ => theirs > own, giantsbane => giantsbane.Amount)
            + Sum<LowHpFury>(fury => attacker.Sheet.Hp < own * fury.ThresholdPercent / 100, fury => fury.Amount);
    }

    // First Light Pin: the wearer's first attack or spell that does damage, each hit of that action, in its own turn.
    double FirstStrikePercent(Hit hit) =>
        hit.Kind is HitKind.Melee or HitKind.Ranged or HitKind.Spell && _current == hit.By.Id && (_firstStrike == hit.By.Id || !hit.By.Tally.Once.Contains(FighterTally.FirstStrikeMade))
            ? ArtifactEffects<FirstStrikeDamagePercent>(hit.By).Sum(pin => pin.Effect.Amount) : 0;

    // The hit's power against this one, with everything the striker adds to all it does.
    double PowerAgainst(Hit hit, Fighter target) => hit.Settled ? hit.Power
        : hit.Power * hit.Charge * PreyFactor(hit, target) * (1 + (ClassDamagePercent(hit, target) + ArtifactDamagePercent(hit.By, target) + FirstStrikePercent(hit)) / 100)
            * (1 + (OverloadOf(hit)?.Effect.Amount ?? 0) / 100)
            * (target.Traits.Elite ? 1 + Total<BattleEffect.EliteDamagePercent>(hit.By, effect => effect.Amount) / 100 : 1);

    /// <summary>
    /// What a hit does to one it lands on, before barriers and what saves a life: the power with the striker's bonuses,
    /// through Armor and resistance, times what makes this one's damage larger or smaller. At least 1, if anything gets
    /// through at all (fault 13).
    /// </summary>
    double AmountOf(Hit hit, Fighter target) => AmountOf(hit, target, hit.Elements, PowerAgainst(hit, target));

    double AmountOf(Hit hit, Fighter target, IReadOnlyList<string> elements, double power)
    {
        var pierce = Math.Clamp(hit.ArmorPierce + (hit.OfWeapon ? Total<BattleEffect.ArmorPiercePercent>(hit.By, effect => effect.Amount) : 0) + ClassPierce(hit), 0, 100);
        var armor = hit.Magic ? 0 : (hit.PastStance ? WorkOut(target, Stance.None) : ValuesOf(target)).Armor * (1 - pierce / 100);
        var critical = (hit.OfWeapon ? hit.CriticalPercent + Total<BattleEffect.CritDamagePercent>(hit.By, effect => effect.Amount) : 0)
            + ArtifactEffects<CritDamagePercent>(hit.By).Sum(ember => ember.Effect.Amount) + ClassTotal<CritDamagePercent>(hit.By, effect => effect.Amount);
        if (UnreducibleBy(hit) is not null)
            return Math.Floor(Math.Max(0, power) * CritRules.CriticalMultiplier(hit.Critical, critical) * Math.Max(1, WeatherFactor(hit, elements)));
        var damage = CombatRules.Damage(power, armor, ResistanceTo(hit, target, elements), hit.Critical, critical);
        var factor = TakenFactor(hit, target, elements) * WeatherFactor(hit, elements);
        return damage > 0 && factor > 0 ? Math.Max(1, Math.Floor(damage * factor)) : 0;
    }

    // Of a hit's two elements each does its share of the damage, so an immunity to one halves it; of a spell's the one that
    // is resisted least counts.
    double ResistanceTo(Hit hit, Fighter target, IReadOnlyList<string> elements)
    {
        var all = elements.Select(element => ResistanceOf(target, element, hit.Magic)).Select(resistance => Math.Min(resistance, Math.Max(0, resistance - hit.Penetration))).ToArray();
        return all switch
        {
            [] => 0,
            [var first, var second] when hit.SecondShare > 0 => first * (1 - hit.SecondShare / 100) + second * (hit.SecondShare / 100),
            _ => all.Min(),
        };
    }

    /// <summary>What makes a hit larger or smaller after Armor and resistance (<c>incomingDamageFactor</c>).</summary>
    double TakenFactor(Hit hit, Fighter target, IReadOnlyList<string> elements)
    {
        double Worn<T>(Func<T, bool> applies, Func<T, double> amount) where T : Effect =>
            DefenseEffects<T>(target).Where(worn => applies(worn.Effect)).Sum(worn => amount(worn.Effect));
        var percent = Worn<IncomingRaceDamagePercent>(ward => ward.RaceIds.Contains(hit.By.Sheet.Race ?? ""), ward => ward.Amount)
            + Total<BattleEffect.DamageTakenPercent>(target, effect => effect.Amount)
            + Total<BattleEffect.RaceDamageTakenPercent>(target, effect => effect.Races.Contains(hit.By.Sheet.Race ?? "") ? effect.Amount : 0)
            + ClassTakenPercent(hit, target) + ElementTakenPercent(target, elements, hit.SecondShare, hit.Kind) + DealtPercent(hit, target) + RodPercent(hit, target);
        if (hit.OfWeapon)
            percent += Total<BattleEffect.WeaponDamageTakenPercent>(target, effect => effect.Amount);
        if (!hit.Settled)
            percent += Total<BattleEffect.DamagePercent>(hit.By, effect => effect.Amount)
                + (hit.OfWeapon ? Total<BattleEffect.WeaponDamagePercent>(hit.By, effect => effect.Ranged is { } only && only != (hit.Kind == HitKind.Ranged) ? 0 : effect.Amount) : 0)
                + (hit.Kind == HitKind.Spell ? Total<BattleEffect.SpellDamagePercent>(hit.By, effect => effect.Amount) : 0);
        if (hit.Kind != HitKind.Spell)
            return Math.Max(0, 1 + percent / 100);

        // Of the armour's wards against spells only the strongest counts; artifacts' and held weapons' all do.
        bool Wards(IncomingSpellDamagePercent ward) => string.IsNullOrEmpty(ward.Element) || elements.Contains(ward.Element);
        percent += DefenseEffects<IncomingSpellDamagePercent>(target).Where(worn => Wards(worn.Effect)).Select(worn => worn.Effect.Amount).DefaultIfEmpty(0).Min()
            + ArtifactEffects<IncomingSpellDamagePercent>(target).Sum(worn => worn.Effect.Amount)
            + WeaponEffects<IncomingSpellDamagePercent>(target).Where(worn => Wards(worn.Effect)).Sum(worn => worn.Effect.Amount);
        // The Soulbound Barrier: strongest at full HP.
        var missing = Math.Max(0, 1 - target.Sheet.Hp / Math.Max(1, MaximaOf(target).Hp)) * 100;
        var ward = DefenseEffects<MissingHpSpellWard>(target).Select(worn => Math.Max(0, worn.Effect.Amount - missing / worn.Effect.MissingHpPercentPerPoint)).DefaultIfEmpty(0).Max();
        return Math.Max(0, 1 + percent / 100) * Math.Max(0, 1 - ward / 100);
    }

    /// <summary>
    /// A share of a hit that comes back or spreads without Armor and resistances (thorns, Arrowtip Rain): times what lowers
    /// every damage this one takes and what <paramref name="by"/> does to this one alone, and what that one adds to all it does,
    /// if it isn't in it already (<paramref name="settled"/>).
    /// </summary>
    double ShareOf(double amount, Fighter target, Fighter by, bool settled, params IReadOnlyList<string> elements) =>
        Math.Floor(Math.Max(0, amount) * Math.Max(0, 1 + (Total<BattleEffect.DamageTakenPercent>(target, effect => effect.Amount)
            + ClassTotal<IncomingAttackDamagePercent>(target, effect => effect.AttackKinds.Count == 0 ? effect.Amount : 0) + ElementTakenPercent(target, elements) + DealtToOnePercent(by, target)) / 100)
            * (1 + ArtifactDamagePercent(settled ? null : by, target) / 100));

    /// <summary>
    /// A hit lands: its damage, by what is worn and lasts on both, less what a Spell Rune Trap turns back, then what answers it,
    /// then the fall if it was the last, then the traps a spell sets off. Nothing happens to the fallen (fault 20). Gives the HP
    /// lost.
    /// </summary>
    double Hurt(Hit hit, Fighter target) => Hurt(hit, target, out _);

    /// <summary>The same, and whether a guard has turned the hit aside (<see cref="Unguarded"/>).</summary>
    double Hurt(Hit hit, Fighter target, out bool stopped)
    {
        stopped = false;
        if (!target.Alive)
            return 0;
        Strikes(hit.By, hit.Kind);
        hit = WithLuck(hit);
        var first = FirstStrikePercent(hit) > 0;
        var (saver, ender) = (UnreducibleBy(hit), OverloadOf(hit));
        var amount = !SplitsLight(hit) ? AmountOf(hit, target) : _ways is null && !_foretelling ? SplitLight(hit, target) : ExpectedLight(hit, target);
        if (saver is null)
            amount = Calmed(hit, target, amount);
        // (Whose barriers don't count holds for this hit alone: what answers it meets them. So does which hit it is.)
        var (outer, before) = (_pastBarriersOf, _landing);
        (_pastBarriersOf, _landing) = (hit.PastBarriers ? target : null, hit);
        var lost = Soak(target, Unguarded(hit, target, amount - TurnBack(hit, target, amount), out stopped), hit.Elements, hit.Cause, hit.By);
        (_pastBarriersOf, _landing) = (outer, before);
        if (lost > 0 && first)
        {
            hit.By.Tally = hit.By.Tally.Mark(FighterTally.FirstStrikeMade);
            _firstStrike = hit.By.Id;
        }
        if (lost > 0 && hit.By.Side != target.Side)
            AnswerHit(hit, target, lost);
        if (lost > 0)
            ClassesAnswer(hit, target, lost, saver, ender);
        if (!stopped)
            Wake(target);
        Settle(target, hit.Elements, hit.By);
        if (hit.Kind == HitKind.Spell)
            SpringTraps(hit.By, target);
        return lost;
    }

    // What the worn things of both do as a hit of an enemy's has done damage: Stormcatcher Coil, the Hexbane Coat, the
    // Bloodmoon Chalice.
    void AnswerHit(Hit hit, Fighter target, double lost)
    {
        if (hit.Magic && target.Alive)
        {
            var coils = ArtifactEffects<SpellHitManaPercent>(target).ToList();
            if (coils.Count > 0)
                RestoreMana(target, MaximaOf(target).Mana * coils.Sum(coil => coil.Effect.Amount) / 100, Of(coils[0].Item));
            // A share of the spell goes back, against the caster's own defences; one that goes back never comes again.
            var coat = DefenseEffects<SpellReflectPercent>(target).OrderByDescending(worn => worn.Effect.Amount).FirstOrDefault();
            if (coat.Effect is { Amount: > 0 } reflect && !_reflecting && hit.By.Alive)
            {
                _reflecting = true;
                Hurt(new(lost * reflect.Amount / 100, hit.Elements, HitKind.Spell, target, Of(coat.Item)) { Weathered = true }, hit.By);
                _reflecting = false;
            }
        }
        Drink(hit.By, lost);
    }

    // The Bloodmoon Chalice: whatever its bearer's weapons and spells do heals them, a splash and a second strike too (GM5-18). Then what a spell has put on them for a while that does the same (Crimson Fury).
    void Drink(Fighter by, double lost)
    {
        if (ArtifactEffects<DamageLifestealPercent>(by).ToList() is [var first, ..] chalices)
            Heal(by, Math.Floor(lost * chalices.Sum(chalice => chalice.Effect.Amount) / 100), Of(first.Item), by);
        foreach (var (thirst, cause, _) in ClassEffects<DamageLifestealPercent>(by).ToList())
            Heal(by, Math.Floor(lost * thirst.Amount / 100), cause, by);
    }

    /// <summary>Whether the hit is Basic damage alone of one who holds the Golden Apex: it splits into four quarters.</summary>
    bool SplitsLight(Hit hit) => hit.Elements is ["basic"] && UnreducibleBy(hit) is null && WeaponEffects<PrismBasicDamage>(hit.By).Any();

    // A quarter stays Basic, three become other elements, each another, by three draws (GM5-P13; the old shuffle took a number
    // of draws that depended on the browser).
    double SplitLight(Hit hit, Fighter target)
    {
        var left = OtherElements().ToList();
        var elements = new List<string>(BasicLight);
        for (var i = 0; i < 3; i++)
        {
            var next = (int)Math.Floor(_random() * left.Count);
            elements.Add(left[next]);
            left.RemoveAt(next);
        }
        var quarter = PowerAgainst(hit, target) / 4;
        var parts = elements.Select(element => new LightPart(element, AmountOf(hit, target, [element], quarter))).ToList();
        Tell(new LightSplit(hit.By.Id, target.Id, parts));
        return parts.Sum(part => part.Amount);
    }

    static IEnumerable<string> OtherElements() => ItemNames.SpellElements.Except(BasicLight);

    // What such a hit does on average: the Basic quarter and three of the others' mean.
    double ExpectedLight(Hit hit, Fighter target)
    {
        var quarter = PowerAgainst(hit, target) / 4;
        return AmountOf(hit, target, BasicLight, quarter) + 3 * OtherElements().Average(element => AmountOf(hit, target, [element], quarter));
    }

    /// <summary>What the lasting effects of a kind on a fighter add up to, the weather's with them.</summary>
    internal double Total<T>(Fighter fighter, Func<T, double> amount) where T : BattleEffect => Lasting<T>(fighter).Sum(amount);

    /// <summary>The lasting effects of a kind on a fighter, a status's parts among them, then the weather's, then what those who were called hold for it.</summary>
    IEnumerable<T> Lasting<T>(Fighter fighter) where T : BattleEffect => fighter.Effects.SelectMany(timed => timed.Effect.Of<T>())
        .Concat(_air.Parts.SelectMany(part => part.Of<T>())).Concat(HeldFor(fighter).SelectMany(held => held.Timed.Effect.Of<T>()));

    /// <summary>The effects of a kind on the armour and shield the fighter wears, each with its item.</summary>
    IEnumerable<(GameItem Item, T Effect)> DefenseEffects<T>(Fighter fighter) where T : Effect => EffectsOn<T>(Rules.Items.WornDefenseItems(fighter.Sheet));

    /// <summary>The effects of a kind on the weapons the fighter holds, each with its item; the same weapon in both hands counts once.</summary>
    IEnumerable<(GameItem Item, T Effect)> WeaponEffects<T>(Fighter fighter) where T : Effect =>
        EffectsOn<T>(Rules.Items.WornWeapons(fighter.Sheet).DistinctBy(item => item.Id));

    static IEnumerable<(GameItem Item, T Effect)> EffectsOn<T>(IEnumerable<GameItem> items) where T : Effect =>
        items.SelectMany(item => item.Effects.OfType<T>().Select(effect => (item, effect)));
}
