using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// How enemies, summons and whoever else no player leads choose what to do (GM5 step A10, GM5-12; the old <c>enemyAction</c>
/// and its candidates, combat.js 5131–5156, 5742–5826 and 6008–6077; Docs/Game/Combat.md, "How it works", step A10). One action
/// at a time: everything it could do is tried on copies (<see cref="Judgement"/>), put in order (<see cref="Ranking"/>), and the
/// best is asked of the battle as a player's would be. It never runs, never ends a turn while something is worth doing, and
/// never saves Action Points for later, as in the old game.
/// </summary>
public static class Mind
{
    /// <summary>Items are few: what one does counts a little less than the same done otherwise.</summary>
    const double ItemShare = 0.85;

    /// <summary>
    /// What an attack costs the one who strikes (thorns, traps) lowers its worth to this share of what it does at the most: whoever
    /// has nothing better still strikes, so a battle can't stand still.
    /// </summary>
    const double LeastShare = 0.25;

    /// <summary>What isn't worth more than this isn't worth a stance or an item.</summary>
    const double Least = 1;

    /// <summary>What everybody does best without spells and classes; GM7 and GM8 bring the other roles (<see cref="Situation.Role"/>).</summary>
    const string Role = "fighter";

    /// <summary>Whether a fighter chooses for itself: everybody but the hero and companions, whom the player leads.</summary>
    public static bool Leads(Fighter fighter) => !fighter.IsHero;

    /// <summary>
    /// The one whose turn it is does what it holds best, or ends its turn if nothing is worth doing. Gives what happened. Not while
    /// a hero's answer is waited for (<see cref="Battle.Waiting"/>).
    /// </summary>
    public static IReadOnlyList<BattleEvent> Act(Battle battle) => Act(battle, Choices(battle).FirstOrDefault());

    /// <summary>The one whose turn it is does what was chosen and remembers it; none: it ends its turn.</summary>
    internal static IReadOnlyList<BattleEvent> Act(Battle battle, Choice? choice)
    {
        if (choice is null)
            return battle.EndTurn();
        var actor = battle.Current!;
        var before = battle.FoesOf(actor).Select(foe => (Foe: foe, foe.Sheet.Hp)).ToList();
        var turn = actor.Turns;
        var happened = Do(battle, choice);
        actor.Memory = actor.Memory.Remember(choice, turn, 0, before.Sum(one => Math.Max(0, one.Hp - one.Foe.Sheet.Hp)));
        return happened;
    }

    // The one place where a choice becomes an action: tried on a copy, and done.
    static IReadOnlyList<BattleEvent> Do(Battle battle, Choice choice)
    {
        var target = choice.Target is { } id ? battle.Find(id) : null;
        return choice.Kind switch
        {
            ChoiceKind.Attack => battle.Attack(target!),
            ChoiceKind.Item => battle.Use(choice.Name!, target),
            ChoiceKind.Stance => choice.Name == nameof(Stance.Guard) ? battle.Guard() : battle.Evade(),
            ChoiceKind.Meditate => battle.Meditate(),
            _ => throw new InvalidOperationException($"nobody can do {choice.Kind} yet"),
        };
    }

    /// <summary>
    /// All that is worth doing for the one whose turn it is, the best first, each with its worth and the reason. The battle isn't
    /// changed and no number is drawn.
    /// </summary>
    public static IReadOnlyList<Choice> Choices(Battle battle)
    {
        if (battle.Current is not { } actor || battle.Waiting is not null || battle.Outcome is not null)
            return [];
        var judgement = new Judgement(battle, actor);
        return Ranking.Order(Candidates(judgement), SituationOf(judgement));
    }

    /// <summary>
    /// What it could do, each with its worth for each Action Point. A new kind of action (GM7's spells, GM8's skills) is one more
    /// list here, its effects looked at the same way; Meditate comes with the spells it is for. A boss's own rules (GM9) come
    /// between this list and the ranking.
    /// </summary>
    static List<Choice> Candidates(Judgement judgement)
    {
        var attacks = Attacks(judgement).ToList();
        return [.. attacks, .. Items(judgement), .. Stances(judgement, attacks)];
    }

    internal static IEnumerable<Choice> Attacks(Judgement judgement)
    {
        var (battle, cost) = (judgement.Battle, judgement.Battle.LoadoutOf(judgement.Actor).Cost);
        foreach (var target in battle.OpponentsOf(judgement.Actor).Where(foe => battle.WhyNotAttack(foe) is null))
        {
            var choice = new Choice(ChoiceKind.Attack, null, target.Id, 0, new(cost));
            var outcome = judgement.Try(trying => Do(trying, choice), target.Id);
            var gain = outcome.Harm * Judgement.Now / cost + judgement.Priority(target, outcome.KillChance);
            yield return choice with
            {
                Score = Math.Max(gain * LeastShare, gain + outcome.Rest / cost),
                Tactics = AtEnemy(target, new(cost) { Damage = outcome.Harm, KillChance = outcome.KillChance }),
            };
        }
    }

    // GM7 says who heals.
    static Tactics AtEnemy(Fighter target, Tactics tactics) => tactics with { AtEnemy = true, TargetActsSoon = target.Meter > 750 };

    internal static IEnumerable<Choice> Items(Judgement judgement)
    {
        var (battle, actor) = (judgement.Battle, judgement.Actor);
        foreach (var item in actor.Sheet.GearOrEmpty.Items.Distinct())
        {
            if (battle.Rules.Items.Get(item)?.Consumable is not { Effects: { Count: > 0 } effects })
                continue;
            bool For(string recipient) => effects.Any(applied => applied.Recipient == recipient);
            var targets = For(AppliedEffect.Target) ? battle.OpponentsOf(actor) : For(AppliedEffect.FriendlyTarget) ? battle.Fighters.Where(ally => ally.Side == actor.Side) : new Fighter?[] { null };
            foreach (var target in targets.Where(target => battle.WhyNotUse(item, target) is null))
            {
                var use = new Choice(ChoiceKind.Item, item, target?.Id, 0, new(Battle.ItemCost));
                if (UseOf(judgement, use, target, trying => Do(trying, use)) is { } choice)
                    yield return choice;
            }
        }
    }

    /// <summary>A use of an item with its worth, or none if it isn't worth it.</summary>
    internal static Choice? UseOf(Judgement judgement, Choice choice, Fighter? target, Action<Battle> use)
    {
        var outcome = judgement.Try(use, choice.Target);
        // Not where most of it would be wasted.
        if (outcome.Healing is { } healed && Judgement.Health(healed) > 0.8)
            return null;
        var score = (outcome.Harm * Judgement.Now + outcome.KillChance * Judgement.Fall + outcome.Rest) * ItemShare / Battle.ItemCost;
        if (score <= Least)
            return null;
        var tactics = new Tactics(Battle.ItemCost)
        {
            Damage = outcome.Harm, KillChance = outcome.KillChance, Healing = outcome.Healed, ManaRecovery = outcome.ManaRestored > 0,
            RecipientHealth = outcome.Healing is { } one ? Judgement.Health(one) : 1, RecipientMaxHp = outcome.Healing?.MaxHp, SelfHeal = outcome.Healing == judgement.Actor,
            Support = outcome is { Good: > 0, Trap: false }, Control = outcome.Ill > 0, FreshControl = outcome.Ill > 0,
        };
        return choice with
        {
            Score = score,
            Tactics = target is not null && target.Side != judgement.Actor.Side ? AtEnemy(target, tactics) : tactics,
        };
    }

    // Guard or Evade, whichever keeps more off, where that is needed (defenseCandidate). A stance stands until the next turn, so a
    // second one adds nothing.
    internal static IEnumerable<Choice> Stances(Judgement judgement, IReadOnlyList<Choice> attacks)
    {
        var (battle, actor) = (judgement.Battle, judgement.Actor);
        if (actor.Stance != Stance.None)
            yield break;
        double? Behind(Stance stance)
        {
            if ((stance == Stance.Guard ? battle.WhyNotGuard : battle.WhyNotEvade) is not null)
                return null;
            var copy = battle.Copy();
            Do(copy, new(ChoiceKind.Stance, stance.ToString(), null, 0, new(Battle.StanceCost)));
            return judgement.PressureAfter(copy);
        }
        // Of two as good Evade, the first by name.
        if (new[] { Stance.Evade, Stance.Guard }.Select(stance => (Stance: stance, Pressure: Behind(stance))).Where(one => one.Pressure is not null).ToList() is not { Count: > 0 } open)
            yield break;
        var (best, left) = open.MinBy(one => one.Pressure);
        var (pressure, health) = (judgement.PressureNow, Judgement.Health(actor));
        var kept = pressure - left!.Value;
        var deadly = pressure >= actor.Sheet.Hp;
        var outnumbered = battle.OpponentsOf(actor).Count() > battle.Fighters.Count(ally => ally.Alive && ally.Side == actor.Side);
        if (!(deadly || health < 0.62 || outnumbered || pressure > actor.MaxHp * 0.22) || kept < 0.45)
            yield break;
        var score = kept * 2 + (1 - health) * 12 + (deadly ? 24 : 0);
        // The last two Action Points are better spent on a blow that likely ends somebody.
        if (battle.ActionPoints == Battle.StanceCost && attacks.MaxBy(attack => attack.Score) is { Tactics.KillChance: > 0.5 })
            score -= 24;
        if (score > Least)
            yield return new(ChoiceKind.Stance, best.ToString(), null, score, new(Battle.StanceCost));
    }

    internal static Situation SituationOf(Judgement judgement)
    {
        var (battle, actor) = (judgement.Battle, judgement.Actor);
        var allies = battle.Fighters.Where(ally => ally.Alive && ally.Side == actor.Side).ToList();
        var foes = battle.OpponentsOf(actor).Select(foe => foe.Id).ToList();
        return new()
        {
            Turn = actor.Turns, ActionPoints = battle.ActionPoints, Role = Role, Enemies = foes.Count, Pressure = judgement.PressureNow, Memory = actor.Memory,
            Hp = actor.Sheet.Hp, MaxHp = actor.MaxHp ?? 0, Mana = actor.Sheet.Mana, MaxMana = actor.MaxMana ?? 0,
            AllyInNeed = allies.Any(ally => Judgement.Health(ally) < 0.35 && !battle.CantBeHealed(ally)),
            TeamFocus = allies.Where(ally => ally != actor).Select(ally => ally.Memory.Focus).OfType<string>().Where(foes.Contains)
                .GroupBy(id => id).MaxBy(group => group.Count())?.Key,
        };
    }
}
