using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Figures;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>What a beat shows its fighter do.</summary>
enum BeatKind
{
    /// <summary>Nobody does anything: what happened by itself (a poison at the start of a turn, a turn lost, an answer to a blow).</summary>
    Loose,
    /// <summary>A turn begins.</summary>
    Turn,
    /// <summary>One or more blows of an attack on one foe, a part for each.</summary>
    Attack,
    /// <summary>An item is used on somebody; drunk.</summary>
    Item, Drink,
    Skill,
    /// <summary>Guard or Evade is taken.</summary>
    Stance,
    Meditate,
    /// <summary>A try to flee that fails, and the flight.</summary>
    Stumble, Flight,
    /// <summary>The battle is over.</summary>
    Finish,
}

/// <summary>What is shown at one moment of a beat: the blow that did it, if one did, and the events in their order.</summary>
sealed class BeatPart(BattleEvent? blow = null)
{
    /// <summary>The blow (<see cref="StrikeLanded"/>, <see cref="StrikeMissed"/>); none: the beat's one part.</summary>
    public BattleEvent? Blow { get; private set; } = blow;

    public List<BattleEvent> Events { get; } = blow is null ? [] : [blow];

    /// <summary>What came before a beat's first blow belongs to it.</summary>
    public bool Struck(BattleEvent blow)
    {
        if (Blow is not null)
            return false;
        Blow = blow;
        Events.Add(blow);
        return true;
    }

    public bool OffHand => Blow is StrikeLanded { OffHand: true } or StrikeMissed { OffHand: true };

    /// <summary>What it is struck with.</summary>
    public Weapon? Weapon => (Blow as StrikeLanded)?.Weapon ?? (Blow as StrikeMissed)?.Weapon;
}

/// <summary>
/// One action as the stage shows it (GM5 step C4; the old stage's <c>beat</c>): who does it, to whom, and what came of it.
/// Beats are only shown, one after another: the battle has gone on long since.
/// </summary>
sealed record BattleBeat(BeatKind Kind, string? Fighter = null, string? Target = null)
{
    /// <summary>What it began with (<see cref="AttackBegan"/>, <see cref="ItemUsed"/>, <see cref="TurnBegan"/> …); none: nobody did anything.</summary>
    public BattleEvent? Opening { get; init; }

    /// <summary>Whether a turn was over after the beat before it: whoever had it has it no more as this one begins.</summary>
    public bool TurnOver { get; init; }

    public List<BeatPart> Parts { get; } = [new()];

    /// <summary>How the fighter strikes with the weapon in its right hand (an attack).</summary>
    public WeaponMoves? Moves { get; init; }

    /// <summary>Whether it strikes from where it stands.</summary>
    public bool Ranged => Moves is { Hold: WeaponHold.Bow or WeaponHold.Crossbow };

    /// <summary>Whether what is used flies to whoever it strikes and breaks there (a poison).</summary>
    public bool Thrown { get; init; }

    /// <summary>Whom something is done to: whoever was chosen, else (a flask for all of them) the middle one of those it strikes.</summary>
    public string? Aim => Target ?? (StruckBy(0) is { Count: > 0 } struck ? struck[struck.Count / 2] : null);

    /// <summary>Everyone but its fighter whom a part's events do some harm or would have, in their order.</summary>
    public List<string> StruckBy(int part) => [.. Parts[part].Events.Select(e => e switch
    {
        HpLost lost => lost.Fighter,
        ManaLost lost => lost.Fighter,
        EffectBegan began => began.Fighter,
        EffectRefused refused => refused.Fighter,
        LossAwaits awaits => awaits.Fighter,
        LossRefused refused => refused.Fighter,
        _ => null,
    }).OfType<string>().Where(id => id != Fighter).Distinct()];

    /// <summary>How <paramref name="fighter"/> holds its weapon now and strikes with it; <paramref name="thrusts"/>: a spear in both hands thrusts.</summary>
    public static WeaponMoves MovesOf(Battle battle, Fighter fighter, bool thrusts = false) =>
        WeaponMoves.Of(battle.LoadoutOf(fighter).Primary, battle.Rules.Items.Worn(fighter.Sheet, EquipmentSlot.OffHand) is null, thrusts);

    /// <summary>
    /// The beats of what the rules reported at once, in its order: each action begins one, and everything until the next
    /// comes of it. An attack goes on while the same fighter strikes the same foe. What happens after a turn's end or a
    /// lost turn is nobody's action. <paramref name="thrusts"/> as for <see cref="MovesOf"/>. <paramref name="rises"/>: whoever
    /// is raised is seen to get up, so whoever fell in the same beat falls first, and what raises them begins one that is nobody's.
    /// </summary>
    public static List<BattleBeat> Of(Battle battle, IReadOnlyList<BattleEvent> events, bool thrusts = false, bool rises = false)
    {
        List<BattleBeat> beats = [];
        BattleBeat? open = null;
        var over = false;
        BattleBeat Begin(BattleBeat beat)
        {
            beats.Add(open = beat with { TurnOver = over });
            over = false;
            return open;
        }
        foreach (var e in events)
        {
            switch (e)
            {
                case StrikeLanded { Fighter: var who, Target: var whom }:
                    Blow(who, whom, e);
                    continue;
                case StrikeMissed { Fighter: var who, Target: var whom }:
                    Blow(who, whom, e);
                    continue;
                case TurnEnded:
                    (open, over) = (null, true);
                    continue;
                case TurnLost lost:
                    (open is { Kind: BeatKind.Loose } ? open : Begin(new(BeatKind.Loose))).Parts[^1].Events.Add(lost);
                    open = null;
                    continue;
                // Whoever has the stance already stands as they stand: it is nobody's action, only the log tells it (GM5-201).
                case StanceTaken { Again: true }:
                    Begin(new(BeatKind.Loose)).Parts[^1].Events.Add(e);
                    continue;
                case RoseAgain rose when rises && open?.Parts.Any(part => part.Events.Any(earlier => earlier is Fell fell && fell.Fighter == rose.Fighter)) == true:
                    open = null;
                    break;
            }
            BattleBeat? next = e switch
            {
                TurnBegan began => new(BeatKind.Turn, began.Fighter),
                AttackBegan attack => Attack(attack.Fighter, attack.Target),
                ItemUsed used => new(Drunk(used) ? BeatKind.Drink : BeatKind.Item, used.Fighter, used.Target) { Thrown = UseOf(used) == ItemConsumable.Poison },
                SkillUsed used => new(BeatKind.Skill, used.Fighter, used.Target),
                // As a skill, until spells have beats of their own (GM7 step C4).
                SpellCast cast => new(BeatKind.Skill, cast.Fighter, cast.Target),
                StanceTaken taken => new(BeatKind.Stance, taken.Fighter),
                Meditated meditated => new(BeatKind.Meditate, meditated.Fighter),
                EscapeTried tried => new(tried.Escaped ? BeatKind.Flight : BeatKind.Stumble, tried.Fighter),
                BattleEnded => new(BeatKind.Finish),
                _ => null,
            };
            if (next is not null)
                Begin(next with { Opening = e });
            else if (open is null)
                Begin(new(BeatKind.Loose));
            open!.Parts[^1].Events.Add(e);
        }
        return beats;

        // A blow of the attack that is open, or of one nobody announced (a skill's, an answer).
        void Blow(string who, string whom, BattleEvent blow)
        {
            var beat = open is { Kind: BeatKind.Attack } && open.Fighter == who && open.Target == whom ? open : Begin(Attack(who, whom));
            if (!beat.Parts[^1].Struck(blow))
                beat.Parts.Add(new(blow));
        }

        BattleBeat Attack(string who, string whom) => new(BeatKind.Attack, who, whom) { Moves = MovesOf(battle, battle.Find(who)!, thrusts) };

        string? UseOf(ItemUsed used) => battle.Rules.Items.Get(used.Item.Id)?.Consumable?.Use;

        bool Drunk(ItemUsed used) => (used.Target is null || used.Target == used.Fighter) && UseOf(used) == ItemConsumable.Potion;
    }
}
