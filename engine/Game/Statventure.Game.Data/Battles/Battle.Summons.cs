using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// Who is called into a battle (GM5 step A4; the old summonFriendly, summonLimitReached and summonEquipmentBonuses, combat.js 2880–2956), and what a spell gives those it
// calls (GM7 step A14; Docs/Game/Magic.md, "Summons"): they grow with its power, some hold something for others as long as they stand, and some do something as they strike or fall.
public sealed partial class Battle
{
    internal const int MostFighters = 100;

    static string IdOfSummon(int number) => $"summon-{number}";

    /// <summary>The number in the id of one that was called in; 0: it wasn't.</summary>
    internal static int NumberOfSummon(string id) => int.TryParse(id.AsSpan(id.LastIndexOf('-') + 1), out var number) && id == IdOfSummon(number) ? Math.Max(0, number) : 0;

    // ---------- Who comes ----------

    /// <summary>
    /// Calls a creature to a fighter's side for the rest of the battle, at a share of its HP and damage, armed as an enemy of its level is. It comes last in the
    /// order, its turn meter empty. Gives whether it came: not one nobody knows, and not into a crowd of a hundred.
    /// </summary>
    /// <param name="attributesPercent">How much higher its attributes are, with what the summoner's classes add.</param>
    /// <param name="spell">The spell that calls it, and which of its parts does; none: something else.</param>
    bool Summon(Fighter summoner, string creature, double strengthPercent, Cause cause, double attributesPercent = 0, (Casting Cast, int At)? spell = null)
    {
        if (_fighters.Count >= MostFighters || Rules.Creature(creature) is not { } called)
            return false;
        var summon = new Fighter(IdOfSummon(++_summoned), called.Name, summoner.Side,
            Trained(Rules.Items.Armed(called.Sheet, Draw), attributesPercent + ClassTotal<SummonBaseStatsPercent>(summoner, effect => effect.Amount)))
        {
            Traits = called.Traits, SummonedBy = summoner.Id, CalledAs = called.Id, CalledWith = spell?.Cast.Cause.Id,
        };
        summon.Classes = ClassState.Of(Rules.Classes(summon.Sheet));
        Join(summon);
        GrowHide(summon);
        FixMaxima(summon);
        // The Staff of the Guild: whoever holds it calls stronger ones, whatever they call them with.
        var staffs = WeaponEffects<SummonEmpowerment>(summoner).ToList();
        var (strength, more, vitality) = (Math.Max(1, strengthPercent) / 100, 0.0, 0.0);
        IEnumerable<TimedEffect> held = [];
        List<TimedEffect> gifts = [.. staffs.Where(staff => staff.Effect.DamagePercent != 0).Select(staff => Lifelong($"equipment:{staff.Item.Id}:summons", staff.Item.Name, new BattleEffect.DamagePercent(staff.Effect.DamagePercent)))];
        if (strength != 1)
            gifts.Add(Lifelong($"{cause.Id}:summon-strength", cause.Name, new BattleEffect.DamagePercent(JsNumbers.Round((strength - 1) * 1000) / 10)));
        if (spell is var (cast, at))
        {
            var part = (SpellPart.Summon)cast.Parts[at];
            (more, vitality) = (PowerOf(cast, part.MaxHpOfPower), cast.Numbers.SummonHpPercent);
            gifts.AddRange(GrowthOf(cast, part));
            held = HeldBy(summon, cast, part, at);
        }
        // What a cast adds to its HP grows with its Vitality, then all of it with the staff (GM7-25: the creature's own are in its sheet).
        summon.MaxHp = Math.Max(1, SpellNumbers.Down((summon.MaxHp!.Value + more) * (1 + vitality / 100) * (1 + staffs.Sum(staff => staff.Effect.Amount) / 100) * strength));
        summon.MaxMana = Math.Max(0, SpellNumbers.Down(summon.MaxMana!.Value * (1 + staffs.Sum(staff => staff.Effect.ManaPercent) / 100)));
        summon.Effects = gifts;
        // What its spell says of it is made last, one by one: a barrier of its own is a share of the maximum it has by then.
        foreach (var one in held)
            summon.Effects = [.. summon.Effects, one];
        Fill(summon);
        Tell(new Summoned(summon.Id, summoner.Id, cause));
        foreach (var field in _fields)
            ComeUnder(field, summon);
        return true;

        TimedEffect Lifelong(string key, string name, BattleEffect effect) => new(key, name, effect) { By = summoner.Id, Incurable = true };
    }

    static ActorSheet Trained(ActorSheet sheet, double percent) =>
        percent == 0 ? sheet : sheet with { Attributes = AttributeSet.From(key => JsNumbers.ToInt(Math.Max(0, Math.Floor(sheet.Attributes[key] * (1 + percent / 100))))) };

    // Those whom the cast that is going on has called, and the fields it has laid: that spell isn't one they answer.
    readonly HashSet<string> _arrived = [];

    // ---------- Called by a spell ----------

    /// <summary>
    /// What begins the key of all that a spell gives whom it calls: its growth, what waits on it and what it holds. A key of its own, so nothing the same spell puts on somebody takes its
    /// place.
    /// </summary>
    public const string OfSummon = "summon:";

    // As many as there is room for, each by itself: of three imps the one comes that still can.
    void CallIn(Casting cast, SpellPart.Summon call, int at)
    {
        foreach (var caller in RecipientsOf(cast, call))
            for (var one = 0; one < call.Count && HasRoom(caller, cast.Cause.Id, call); one++)
                if ((call.Chance is not { } chance || Roll(chance)) && Summon(caller, call.Creature, 100, cast.Cause, spell: (cast, at)))
                {
                    _arrived.Add(IdOfSummon(_summoned));
                    foreach (var fighter in _fighters.ToList())
                        FillUp(fighter, cast.Caster.Id, cast.Cause);
                }
    }

    // Whether one more would come: into the battle at all, and of this spell's.
    bool HasRoom(Fighter caster, string spell, SpellPart.Summon call) => _fighters.Count < MostFighters && !IsCrowded(caster, spell, call);

    /// <summary>Whether as many of a spell's creature stand on the caster's side as can, whoever of it called them (R 26). Another spell's of the same kind don't count.</summary>
    bool IsCrowded(Fighter caster, string spell, SpellPart.Summon call) => AlliesOf(caster).Count(ally => ally.CalledWith == spell && ally.CalledAs == call.Creature) >= call.MostActive;

    // What the power of the cast and the ranks bought for it give a creature beside its HP. Nothing ends it before it falls.
    static IEnumerable<TimedEffect> GrowthOf(Casting cast, SpellPart.Summon part)
    {
        var numbers = cast.Numbers;
        if (PowerOf(cast, part.HitsOfPower) is > 0 and var each)
            yield return Of(new BattleEffect.EachHitFlat(each));
        if (numbers.SummonDamagePercent != 0)
            yield return Of(new BattleEffect.DamagePercent(numbers.SummonDamagePercent));
        if (numbers.SummonSpeedPercent != 0)
            yield return Of(new BattleEffect.AttributePercent(AttributeKeys.Speed, numbers.SummonSpeedPercent));

        TimedEffect Of(BattleEffect effect) => new(OfSummon + cast.Cause.Id, cast.Cause.Name, effect) { By = cast.Caster.Id, Incurable = true };
    }

    // What the spell says of it "while it stands": its own effects and what waits on it, and what it holds for others.
    IEnumerable<TimedEffect> HeldBy(Fighter summon, Casting cast, SpellPart.Summon call, int at)
    {
        foreach (var (i, part) in (call.While ?? []).Index())
        {
            if (WaitsForAStep(part))
                continue;
            var numbers = new CastNumbers(cast.Numbers.Spell.Element, cast.Numbers.Power, cast.Numbers.Mana, at * 100 + i);
            IEnumerable<BattleEffect> effects = part switch
            {
                SpellPart.Trigger { To: SpellPart.Summoned } waits => [new BattleEffect.Trigger(waits, numbers) { Left = waits.Uses }],
                SpellPart.Lasting { To: SpellPart.Summoned } its => LastingIn(its.Effect, summon, new("", cast.Cause)),
                _ => [new BattleEffect.Stands(part, numbers)],
            };
            foreach (var effect in effects)
                yield return new(OfSummon + cast.Cause.Id, cast.Cause.Name, effect)
                {
                    By = cast.Caster.Id, Incurable = true, Ends = part.ForTurns is { } turns ? EndsAfter(summon, effect, turns) : null,
                };
        }
    }

    /// <summary>What each hit and each healing of a fighter's own is larger by: the part of the power it was called with (SP29).</summary>
    double EachHitMore(Fighter fighter) => _summoned == 0 ? 0 : Total<BattleEffect.EachHitFlat>(fighter, growth => growth.Amount);

    // The power of a hit or a healing with what the one who does it adds to each of its own, also where a spell of its own strikes or heals later, as its turns start (GM7-23). No
    // power stays none, and what else plays at a moment doesn't grow: an answer, a toll, and all that the spell which called it says it does.
    double GrownBy(Casting cast, double power) => power > 0 && (cast.At is not { } at || at.Strikes && at.Owner == cast.Caster) ? power + EachHitMore(cast.Caster) : power;

    // ---------- As long as it stands ----------

    // Whether what those who stand hold counts: not as somebody's maxima are fixed (FixMaxima).
    bool _heldCounts = true;

    /// <summary>
    /// The effects that the fields and those who were called hold for a fighter now, each with whose it is. As with the weather (GM5-P9) nobody bears them: whoever comes later has them too, nothing keeps them
    /// off, and they are gone the moment the field is over or the one who holds them falls.
    /// </summary>
    internal IEnumerable<(TimedEffect Timed, Fighter By)> HeldFor(Fighter fighter)
    {
        if (!_heldCounts)
            yield break;
        foreach (var held in FieldsFor(fighter))
            yield return held;
        if (_summoned == 0)
            yield break;
        foreach (var (summon, timed, stands) in Standing())
            if (stands.Part is SpellPart.Lasting lasting && IsFor(stands.Part, timed, summon, fighter))
                foreach (var effect in LastingIn(lasting.Effect, fighter, new(timed.Key, Of(timed))))
                    yield return (timed with { Effect = effect }, summon);
    }

    IEnumerable<(Fighter Summon, TimedEffect Timed, BattleEffect.Stands Stands)> Standing()
    {
        foreach (var summon in _fighters)
            if (summon is { CalledWith: not null, Alive: true })
                foreach (var timed in summon.Effects)
                    if (timed.Effect is BattleEffect.Stands stands)
                        yield return (summon, timed, stands);
    }

    /// <summary>
    /// Whether a creature can hold a part of its spell (<see cref="LaterSteps"/>). On itself a moment it waits for, and every effect the battle makes something of for one alone: no duel, no
    /// guard and no class's poison, which somebody lays on somebody (<see cref="GiveOfClass"/>). For others a moment that comes each time, and the
    /// effects that are asked for wherever they count: numbers, and those the classes have too. What lies on somebody, an immunity or a barrier, no rule asks for so.
    /// </summary>
    internal static bool CanHold(SpellPart part) => part is { When: null, Chance: null } && SpellRules.MoreOf(part).Count == 0 && part is not SpellPart.Trigger { At: SpellPart.Trigger.Ends } && part switch
    {
        { To: SpellPart.Summoned } => part is SpellPart.Trigger || part is SpellPart.Lasting its && (its.Effect is BarrierPercent || LastingIn(its.Effect, null, new("", new(CauseKind.Spell, "", ""))).Any()),
        { To: not (SpellPart.AllAllies or SpellPart.OtherAllies or SpellPart.AllEnemies or SpellPart.Self) } => false,
        SpellPart.Trigger waits => waits is { Uses: null, UsesEachTurn: null },
        SpellPart.Lasting { Effect: var effect } => IsAskedFor(effect),
        _ => false,
    };

    // Whether the rules ask for an effect wherever it counts, whoever holds it: numbers, and those the classes have too.
    static bool IsAskedFor(Effect effect) => BattleStatus.Kinds.Contains(effect.GetType()) || effect is StatusFullAt or HealingGivenPercent or InterceptAllyAttackChance or LowHpFury or HealingManaPercent
        or DamageLifestealPercent or WeaponLifestealPercent or DrainHealingPercent or IncomingElementDamagePercent or IncomingAttackMissChance or IncomingWeaponHitPercent or IncomingWeaponHitAlways or TauntChance
        or TargetPriorityFlat or HealingDisabled or SpellcastingDisabled or Untargetable or IncomingAttackDamagePercent { Hits: 0 };

    // Whom it is for: "self" and "other allies" are the caster's words, whether that one still stands or not.
    static bool IsFor(SpellPart part, TimedEffect timed, Fighter summon, Fighter fighter) => part.To switch
    {
        SpellPart.AllAllies => fighter.Side == summon.Side,
        SpellPart.OtherAllies => fighter.Side == summon.Side && fighter.Id != timed.By,
        SpellPart.AllEnemies => fighter.Side != summon.Side,
        SpellPart.Self => fighter.Id == timed.By,
        _ => false,
    };

    // A moment has come for somebody whom one that stands watches: what happens then is that one's doing (the Storm Elemental's bolt), and an answer (GM7-P9).
    void AtMomentOfOthers(Fighter bearer, string moment, Fighter? other, HitKind? kind, double amount, Func<SpellPart.Trigger, bool>? only)
    {
        if (_summoned == 0)
            return;
        foreach (var (summon, timed, stands) in Standing().ToList())
        {
            if (moment is SpellPart.Trigger.Struck or SpellPart.Trigger.Missed && other is not { Alive: true })
                return;
            if (stands.Part is not SpellPart.Trigger waits || waits.At != moment || !IsFor(waits, timed, summon, bearer) || kind is { } its && !Counts(waits.AttackKinds ?? [], its) || only?.Invoke(waits) == false)
                continue;
            // The spell that called it is none of those it answers.
            var name = NameOf(summon, timed);
            if (!summon.Alive || moment == SpellPart.Trigger.Casts && _arrived.Contains(summon.Id) || !_playing.Add(name))
                continue;
            var cast = Played(timed, stands.Cast, waits.Then, summon, other, new(bearer, other, kind, OwnerOf(timed), stands.Cast.Place));
            PlayAt(cast, moment, amount);
            _playing.Remove(name);
        }
    }
}
