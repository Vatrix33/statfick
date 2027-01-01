using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>A field a spell has laid over the whole battle (Hallowed Ground, Blood Moon). Nobody bears it: nobody can lift it, and whoever comes later has it too.</summary>
/// <param name="Spell">The spell's id.</param>
/// <param name="Name">Its name.</param>
/// <param name="Part">What holds meanwhile, its numbers raised by the ranks bought for it.</param>
/// <param name="Cast">The numbers of the cast that laid it.</param>
/// <param name="Caster">Whose it is, whether they still stand or not.</param>
/// <param name="Side">The side it was laid for: "allies" are these.</param>
/// <param name="By">Whose own turns count it down: who laid it, or another of that side since that one fell (GM5-192).</param>
/// <param name="Ends">The number of that one's turn at whose start it is over.</param>
[NotAPackKind]
[Record("battle.field", 1)]
public sealed record BattleField([property: Field(1)] string Spell, [property: Field(2)] string Name, [property: Field(3)] SpellPart.SpellField Part, [property: Field(4)] CastNumbers Cast, [property: Field(5)] string Caster,
    [property: Field(6)] BattleSide Side, [property: Field(7)] string By, [property: Field(8)] int Ends)
{
    /// <summary>What <see cref="TimedEffect.With"/> calls it on those it has put something on.</summary>
    internal string Tie => Battle.TieOf($"field:{Side}", Spell);
}

// Fields (GM7 step A13; Docs/Game/Magic.md, "Effects"): what a spell makes of the whole battle for so many of its caster's turns. Different ones lie side by side, each side's own too; of the
// same one cast again the longer turns and the greater numbers hold (GM5-8). What is asked for wherever it counts, a number or a moment, is in the air, as a weather and what a creature
// holds are. A status, a guard or an immunity is put on everybody it is for, and is over with the field.
public sealed partial class Battle
{
    IReadOnlyList<BattleField> _fields = [];

    /// <summary>The fields that lie over the battle, in the order they came.</summary>
    public IReadOnlyList<BattleField> Fields => _fields;

    void LayField(Casting cast, SpellPart.SpellField part)
    {
        var caster = cast.Caster;
        var laid = new BattleField(cast.Cause.Id, cast.Cause.Name, part, new(cast.Numbers.Spell.Element, cast.Numbers.Power, cast.Numbers.Mana, PlaceOf(cast, part)) { Penetration = cast.Numbers.ChargePenetration },
            caster.Id, caster.Side, caster.Id, TurnIn(caster, Math.Max(1L, part.Turns ?? 1) + WholeTurns(caster)));
        var there = _fields.FirstOrDefault(field => field.Tie == laid.Tie);
        if (there is not null)
            laid = Joined(there, laid);
        _fields = [.. _fields.Where(field => !ReferenceEquals(field, there)), laid];
        _arrived.Add(laid.Tie);
        Tell(new FieldLaid(caster.Id, laid, TurnsLeft(laid)));
        foreach (var fighter in _fighters.ToList())
            ComeUnder(laid, fighter);
    }

    // The same field twice: the turns of the one that lasts longer, and of each number the greater.
    BattleField Joined(BattleField there, BattleField laid)
    {
        var stronger = laid.Cast.Power >= there.Cast.Power ? laid : there;
        var (old, its) = (there.Part.While, laid.Part.While);
        if (TurnsLeft(there) > TurnsLeft(laid))
            laid = laid with { By = there.By, Ends = there.Ends };
        return laid with { Cast = stronger.Cast, Caster = stronger.Caster, Part = laid.Part with { While = old.Count != its.Count ? its : [.. its.Zip(old).Select(both => IsLess(both.First, both.Second) ? both.Second : both.First)] } };

        static bool IsLess(SpellPart part, SpellPart there)
        {
            var (less, more) = Against(InPart(part).Select(Math.Abs), InPart(there).Select(Math.Abs));
            return less && !more;
        }
    }

    /// <summary>How many whole turns a field still lasts, the one that is now counted, as an effect's are (GM5-16); 0: it is over as the next one begins.</summary>
    public int TurnsLeft(BattleField field) => Find(field.By) is { } counts ? Math.Max(0, field.Ends - counts.Turns - WholeTurns(counts)) : 0;

    // The fields whose turns a fighter counts are over as the one after the last of them begins.
    void EndFieldsOf(Fighter fighter)
    {
        foreach (var field in _fields.Where(field => field.By == fighter.Id && field.Ends <= fighter.Turns).ToList())
            EndField(field);
    }

    void EndField(BattleField over)
    {
        _fields = [.. _fields.Where(field => !ReferenceEquals(field, over))];
        Tell(new FieldOver(over));
        var last = new List<Last>();
        EndTied(over.Tie, last);
        PlayLast(last);
    }

    // Who fell or went home no longer counts the turns of their fields: as with a weather (GM5-153, GM5-192) another of the side does, for those that are left.
    void HandOnFields(Fighter gone)
    {
        EndFieldsOf(gone);
        if (_fields.Any(field => field.By == gone.Id) && _fighters.Where(other => other.Alive && other.Side == gone.Side).MinBy(other => other.Traits.Inert) is { } next)
            _fields = [.. _fields.Select(field => field.By != gone.Id ? field : field with { By = next.Id, Ends = TurnIn(next, (long)TurnsLeft(field) + WholeTurns(next)) })];
    }

    // ---------- Whom it is for ----------

    // By the side it was laid for, whoever has changed theirs since.
    static bool IsFor(SpellPart part, BattleField field, Fighter fighter) => part.To switch
    {
        SpellPart.AllAllies => fighter.Side == field.Side,
        SpellPart.OtherAllies => fighter.Side == field.Side && fighter.Id != field.Caster,
        SpellPart.AllEnemies => fighter.Side != field.Side,
        SpellPart.Self => fighter.Id == field.Caster,
        _ => false,
    };

    // What lies on nobody: a moment that comes each time, and what the rules ask for wherever it counts.
    static bool IsInTheAir(SpellPart part) => part switch
    {
        SpellPart.Trigger waits => waits is { Uses: null, UsesEachTurn: null, At: not SpellPart.Trigger.Ends },
        SpellPart.Lasting lasting => lasting is { When: null, Chance: null } && SpellRules.MoreOf(lasting).Count == 0 && IsAskedFor(lasting.Effect),
        _ => false,
    };

    static TimedEffect TimedOf(BattleField field, BattleEffect effect) => new(OfSpell + field.Spell, field.Name, effect) { By = field.Caster };

    // ---------- What it puts on everybody ----------

    // Somebody is under a field: one who was there as it came, or who comes later.
    void ComeUnder(BattleField field, Fighter fighter) => PutOn(field, fighter, _ => true);

    // A turn starts: what nothing can lift is there again if something has lifted it, or its bearer has fallen and risen. What was used up is used up, and a chance was drawn once.
    void RenewFields(Fighter fighter)
    {
        foreach (var field in _fields)
            PutOn(field, fighter, part => part is { Chance: null } and (SpellPart.PutStatus or SpellPart.Lasting) && !Bears(part));

        bool Bears(SpellPart part) => part is SpellPart.Lasting lasting && LastingIn(lasting.Effect, fighter, new("", new(CauseKind.Spell, "", ""))).All(effect => fighter.Effects.Any(timed => timed.With is not null && timed.Effect.Slot.Equals(effect.Slot)));
    }

    void PutOn(BattleField field, Fighter fighter, Func<SpellPart, bool> which)
    {
        if (!fighter.Alive || Find(field.Caster) is not { } caster)
            return;
        var parts = field.Part.While;
        var cast = Played(TimedOf(field, new BattleEffect.Stands(field.Part, field.Cast)), field.Cast, parts, caster, null, new(fighter, null, null, caster, field.Cast.Place) { Toll = true });
        var outer = _with;
        foreach (var part in parts)
            if (!IsInTheAir(part) && !WaitsForAStep(part) && IsFor(part, field, fighter) && which(part) && Holds(part.When, fighter, cast) && (part.Chance is not { } chance || Roll(chance)))
            {
                // What no hit ends lasts as long as the field does; what is used up, for its turns at the most.
                int? turns = part is SpellPart.PutStatus or SpellPart.Lasting ? null : field.Part.Turns;
                _with = (field.Tie, turns);
                LayBeside(cast, part, turns, fighter);
            }
        _with = outer;
    }

    // ---------- What is in the air ----------

    // The effects a field has for a fighter now, each with whose it is.
    IEnumerable<(TimedEffect Timed, Fighter By)> FieldsFor(Fighter fighter)
    {
        foreach (var field in _fields)
            if (Find(field.Caster) is { } caster)
                foreach (var part in field.Part.While)
                    if (part is SpellPart.Lasting lasting && IsInTheAir(part) && IsFor(part, field, fighter))
                        foreach (var effect in LastingIn(lasting.Effect, fighter, new(OfSpell + field.Spell, new(CauseKind.Effect, OfSpell + field.Spell, field.Name))))
                            yield return (TimedOf(field, effect), caster);
    }

    // A moment has come for somebody a field is for. What it does to an enemy of its side is a toll, which goes on when its caster has fallen; what it does for an ally is its
    // caster's, or that ally's own once the caster has fallen.
    void AtMomentOfFields(Fighter bearer, string moment, Fighter? other, HitKind? kind, double amount, Func<SpellPart.Trigger, bool>? only)
    {
        var (answers, falls) = (moment is SpellPart.Trigger.Struck or SpellPart.Trigger.Missed, moment == SpellPart.Trigger.Falls);
        foreach (var field in _fields)
            foreach (var (at, part) in field.Part.While.Index())
            {
                if (!bearer.Alive && !falls || answers && other is not { Alive: true })
                    return;
                if (part is not SpellPart.Trigger waits || waits.At != moment || WaitsForAStep(part) || !IsInTheAir(part) || !IsFor(part, field, bearer) || !_fields.Contains(field)
                    || kind is { } its && !Counts(waits.AttackKinds ?? [], its) || only?.Invoke(waits) == false)
                    continue;
                var (owner, harms) = (Find(field.Caster), bearer.Side != field.Side);
                var caster = harms || owner is { Alive: true } && !answers && moment is not (SpellPart.Trigger.Hits or SpellPart.Trigger.Attacks) ? owner : bearer;
                var timed = TimedOf(field, new BattleEffect.Trigger(waits, field.Cast) { Harms = harms });
                var name = (bearer.Id, field.Tie, (object)at);
                if (caster is null || moment == SpellPart.Trigger.Casts && _arrived.Contains(field.Tie) || !_playing.Add(name))
                    continue;
                var cast = Played(timed, field.Cast with { Place = field.Cast.Place + at }, waits.Then, caster, harms ? bearer : other, new(bearer, other, kind, owner, field.Cast.Place + at) { Toll = harms || falls, Falls = falls });
                if (Holds(waits.When, bearer, cast) && (waits.Chance is not { } chance || Roll(chance)))
                    PlayAt(cast, moment, amount);
                _playing.Remove(name);
            }
    }
}
