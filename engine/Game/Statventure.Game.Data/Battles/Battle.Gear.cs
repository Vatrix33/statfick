using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// An answer to damage that its bearer may pay for (Greater Hellish Rebuke): <paramref name="Power"/> of an element at whoever
/// did it, for Mana. A hero's waits for the player's word (<see cref="Battle.Waiting"/>); the others decide at once.
/// </summary>
[NotAPackKind]
[Record("battle.answer", 1)]
public sealed record Reaction([property: Field(1)] string Fighter, [property: Field(2)] string Attacker, [property: Field(3)] Cause Item, [property: Field(4)] double Damage,
    [property: Field(5)] double Power, [property: Field(6)] string Element, [property: Field(7)] double ManaCost);

// What worn things do when their wearer is hurt, and what they do by themselves (GM5 step A4; the old ringWardensBell,
// triggerDamageTakenEquipment, addAvalancheCounter, equipmentChargeBonuses, the equipment reactions, triggerLowHealthEquipment
// and wearerSeasonTurn, combat.js 773–903, 3861–3886 and 3962–3978).
public sealed partial class Battle
{
    internal const int MostReactions = 32;

    // Damage was taken and the fighter stands.
    void AnswerDamage(Fighter fighter, double lost, IReadOnlyList<string> elements, Fighter? by)
    {
        RingBell(fighter);
        foreach (var (item, trident) in WeaponEffects<AllStatsOnDamage>(fighter).ToList())
        {
            var key = $"equipment:{item.Id}:damage-buff";
            var before = fighter.Effects.FirstOrDefault(timed => timed.Key == key)?.Effect is BattleEffect.AttributePercent now ? JsNumbers.Round(now.Amount / trident.Amount) : 0;
            var stacks = trident.MaxStacks > 1 ? Math.Min(trident.MaxStacks, before + 1) : 1;
            Put(fighter, Lasting(fighter, key, trident.MaxStacks > 1 ? $"{item.Name} ({stacks})" : item.Name, new BattleEffect.AttributePercent(null, trident.Amount * stacks), trident.DurationTurns, fighter));
        }
        foreach (var item in Rules.Items.WornDefenseItems(fighter.Sheet))
            foreach (var effect in item.Effects)
                if (effect is AvalancheCounters avalanche)
                    Pile(fighter, item, avalanche);
                else if (effect is DamageCharge charge)
                    Charge(fighter, item, charge, JsNumbers.ToInt(Math.Min(charge.Maximum, fighter.Tally.ChargesOf(item, charge) + 1)), charge.Maximum);
        CallAid(fighter);
        ClassesAnswerLowHp(fighter);
        if (by is { Alive: true } && by.Side != fighter.Side && !_reacting && _reactions.Count < MostReactions
            && WeaponEffects<ManaRetaliation>(fighter).FirstOrDefault() is { Effect: { } rebuke } held)
            _reactions.Add(new(fighter.Id, by.Id, Of(held.Item), lost, lost * rebuke.Amount / 100, rebuke.Element, rebuke.ManaCost));
        // The strongest of the armour's gifts for damage of its element.
        if (DefenseEffects<RestoreManaOnElementalHitPercent>(fighter).Where(worn => elements.Contains(worn.Effect.Element)).OrderByDescending(worn => worn.Effect.Amount).FirstOrDefault() is { Effect: { } gift } spring)
            RestoreMana(fighter, Share(MaximaOf(fighter).Mana, gift.Amount), Of(spring.Item));
    }

    // Warden's Bell: the first time each other hero is below a share of their HP, a barrier, unless theirs is bigger.
    void RingBell(Fighter fighter)
    {
        if (!fighter.IsHero || fighter.Tally.Once.Contains(FighterTally.BellRung))
            return;
        var maximum = MaximaOf(fighter).Hp;
        foreach (var wearer in _fighters.Where(other => other.Alive && other.IsHero && other != fighter))
            if (ArtifactEffects<AllyLowHpBarrier>(wearer).FirstOrDefault(worn => fighter.Sheet.Hp < maximum * worn.Effect.ThresholdPercent / 100) is { Effect: { } bell } worn)
            {
                fighter.Tally = fighter.Tally.Mark(FighterTally.BellRung);
                fighter.Barrier = Math.Max(fighter.Barrier, Math.Floor(maximum * bell.Amount / 100));
                Tell(new BarrierRaised(fighter.Id, fighter.Barrier, Of(worn.Item)));
                return;
            }
    }

    // Avalanche: at the last counter every enemy is slowed and the counting starts anew.
    void Pile(Fighter fighter, GameItem item, AvalancheCounters avalanche)
    {
        var counters = fighter.Tally.ChargesOf(item, avalanche) + 1;
        Charge(fighter, item, avalanche, counters >= avalanche.Maximum ? 0 : counters, avalanche.Maximum);
        if (counters < avalanche.Maximum)
            return;
        foreach (var foe in FoesOf(fighter).ToList())
            Put(foe, Lasting(foe, $"equipment:{item.Id}:avalanche", item.Name, new BattleEffect.AttributePercent(AttributeKeys.Speed, -avalanche.Amount), avalanche.DurationTurns, fighter));
    }

    void Charge(Fighter fighter, GameItem item, Effect effect, int charges, double most)
    {
        fighter.Tally = fighter.Tally.WithCharges(item, effect, charges);
        Tell(new Charged(fighter.Id, charges, most, Of(item)));
    }

    // The charges of the armour that gathers them for an attack, each with what it adds.
    IEnumerable<(GameItem Item, DamageCharge Effect, int Charges, double Percent)> ChargesOf(Fighter fighter) =>
        from worn in DefenseEffects<DamageCharge>(fighter)
        let charges = fighter.Tally.ChargesOf(worn.Item, worn.Effect)
        where charges > 0
        select (worn.Item, worn.Effect, charges, charges >= worn.Effect.Maximum ? worn.Effect.FullBonusPercent : charges * worn.Effect.Amount);

    double ChargeFactor(Fighter fighter) => 1 + ChargesOf(fighter).Sum(charge => charge.Percent) / 100;

    /// <summary>An action that does damage lets all charges go: their factor, for everything it does. New ones wait for the next.</summary>
    double Release(Fighter fighter)
    {
        var factor = ChargeFactor(fighter);
        foreach (var (item, effect, _, percent) in ChargesOf(fighter).ToList())
        {
            fighter.Tally = fighter.Tally.WithCharges(item, effect, 0);
            Tell(new PowerReleased(fighter.Id, percent, Of(item)));
        }
        return factor;
    }

    // Whose attack or skill is being done, and the factor of the charges let go for it, once something of it does damage.
    string? _acting;
    double? _letGo;

    // An attack or a skill begins; none: the action is over, whatever it was, and with it the first blow that all of it was.
    void Began(Fighter? fighter)
    {
        (_acting, _letGo) = (fighter?.Id, null);
        if (fighter is null)
        {
            _firstStrike = null;
            _discharged.Clear();
        }
    }

    // The factor of the action a fighter's damage is part of; damage that is part of none lets nothing go.
    double LetGo(Fighter fighter) => _acting == fighter.Id ? _letGo ??= Release(fighter) : 1;

    // Titanfall: once a battle, below a share of its wearer's HP. If nobody can come it isn't used up.
    void CallAid(Fighter fighter)
    {
        foreach (var (item, titan) in ArtifactEffects<LowHpSummon>(fighter).ToList())
        {
            if (fighter.Tally.Once.Contains(FighterTally.Summoned(item)) || fighter.Sheet.Hp >= MaximaOf(fighter).Hp * titan.ThresholdPercent / 100)
                continue;
            var came = false;
            for (var one = 0; one < titan.Amount; one++)
                came |= Summon(fighter, titan.EnemyId, titan.StrengthPercent ?? 100, Of(item));
            if (came)
                fighter.Tally = fighter.Tally.Mark(FighterTally.Summoned(item));
        }
    }

    /// <summary>The answer to damage that waits for the player's word (<see cref="Answer"/>), or none. Until then nobody can act.</summary>
    public Reaction? Waiting => _reactions.FirstOrDefault();

    /// <summary>The player's word on <see cref="Waiting"/>: use it, or let it pass.</summary>
    public IReadOnlyList<BattleEvent> Answer(bool use) => Happened(() =>
    {
        var reaction = Waiting ?? throw new InvalidOperationException("no reaction waits for an answer");
        _reactions.RemoveAt(0);
        if (use)
            React(reaction);
        else
            Tell(new ReactionDeclined(reaction));
    }, answering: true);

    // Whether both still stand and the Mana is there.
    bool Possible(Reaction reaction) => Find(reaction.Fighter) is { Alive: true } fighter && Find(reaction.Attacker) is { Alive: true } && fighter.Sheet.Mana >= reaction.ManaCost;

    Hit HitOf(Reaction reaction) => new(reaction.Power, [reaction.Element], HitKind.Reaction, Find(reaction.Fighter)!, reaction.Item);

    void React(Reaction reaction)
    {
        var fighter = Find(reaction.Fighter)!;
        Tell(new Reacted(reaction));
        TakeMana(fighter, reaction.ManaCost, reaction.Item, fighter);
        _reacting = true;
        Hurt(HitOf(reaction), Find(reaction.Attacker)!);
        _reacting = false;
    }

    // After every action: what can't be any more is forgotten, the first of a hero's waits, and the others use theirs if it kills
    // or does something for its price and leaves them a tenth of their Mana (performEquipmentReaction's judge, 872–883).
    void DecideReactions()
    {
        while (_reactions.Count > 0)
        {
            var reaction = _reactions[0];
            if (!Possible(reaction))
            {
                _reactions.RemoveAt(0);
                continue;
            }
            var (fighter, attacker) = (Find(reaction.Fighter)!, Find(reaction.Attacker)!);
            if (fighter.IsHero)
            {
                Tell(new ReactionOffered(reaction));
                return;
            }
            _reactions.RemoveAt(0);
            var amount = AmountOf(HitOf(reaction), attacker) - attacker.BarrierTotal;
            if (amount > 0 && (amount >= attacker.Sheet.Hp || amount >= reaction.ManaCost * 0.1 && fighter.Sheet.Mana - reaction.ManaCost >= MaximaOf(fighter).Mana * 0.1))
                React(reaction);
        }
    }

    /// <summary>
    /// Rootbark's seasons, by its wearer's own turns, spring first: each lasts some of them and brings its effects, and some
    /// heal as each of its turns starts. For whoever has fallen none turns (GM5-7): raised, they have the one it is by then as their
    /// next turn starts.
    /// </summary>
    void TurnSeason(Fighter fighter)
    {
        if (!fighter.Alive)
            return;
        void Leave() => fighter.Effects = [.. fighter.Effects.Where(timed => !timed.Key.StartsWith(SeasonKey, StringComparison.Ordinal))];
        if (DefenseEffects<TurningSeasons>(fighter).FirstOrDefault() is not { Effect: { Seasons.Count: > 0 } cycle } worn)
        {
            // Opened again without the mod that brought the armour (GM5-150): its season, which nothing else ends, goes with it.
            if (fighter.Tally.Season is not null)
            {
                fighter.Tally = fighter.Tally with { Season = null };
                Leave();
            }
            return;
        }
        var index = (int)(Math.Floor(Math.Max(0, fighter.Turns - 1) / Math.Max(1, cycle.Turns == 0 ? 2 : cycle.Turns)) % cycle.Seasons.Count);
        var season = cycle.Seasons[index];
        if (fighter.Tally.Season != index)
        {
            fighter.Tally = fighter.Tally with { Season = index };
            Leave();
            Tell(new SeasonTurned(fighter.Id, season.Name, Of(worn.Item)));
            // One that only heals shows all the same.
            foreach (var effect in season.Effects.Select(EffectOf).OfType<BattleEffect>().DefaultIfEmpty(new BattleEffect.Season(season.Id)))
                Put(fighter, new($"{SeasonKey}{season.Id}", $"{worn.Item.Name}: {season.Name}", effect) { By = fighter.Id, Unpreventable = true, Incurable = true });
        }
        if (season.RegenHpPercent > 0)
            Heal(fighter, Share(MaximaOf(fighter).Hp, season.RegenHpPercent), Of(worn.Item), fighter);
    }

    const string SeasonKey = "wearer-season:";

    // A season's effect in the battle's own terms; one it doesn't know does nothing (the mod check names it).
    static BattleEffect? EffectOf(TurningSeasonEffect effect) => effect.Type switch
    {
        "outgoing-attack-damage-percent" => effect.AttackKinds.Count > 0 ? new BattleEffect.WeaponDamagePercent(effect.Amount) : new BattleEffect.DamagePercent(effect.Amount),
        "spell-power-percent" => new BattleEffect.SpellPowerPercent(effect.Amount),
        "melee-retaliation-percent" => new BattleEffect.MeleeRetaliation(effect.Amount, effect.Element.Length > 0 ? effect.Element : "nature"),
        "incoming-weapon-damage-percent" => new BattleEffect.WeaponPowerTakenPercent(effect.Amount),
        "incoming-spell-damage-percent" => new BattleEffect.SpellDamageTakenPercent(effect.Amount),
        _ => null,
    };
}
