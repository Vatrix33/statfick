using Statventure.Game.Data.Actors;

namespace Statventure.Game.Data.Battles;

/// <summary>What a fighter is after for now.</summary>
public enum Intent
{
    /// <summary>Its wounds, or what is about to strike it, come first.</summary>
    Survive,

    /// <summary>An enemy is as good as down.</summary>
    Finish,

    /// <summary>One of its side needs healing.</summary>
    Rescue,

    /// <summary>It has too little Mana for its spells.</summary>
    Recover,

    /// <summary>It is there to help its side.</summary>
    Support,

    /// <summary>Three enemies or more.</summary>
    Pressure,

    /// <summary>One enemy after the other.</summary>
    Focus,
}

/// <summary>The situation a fighter chooses in (the old <c>tacticalContext</c>).</summary>
public sealed record Situation
{
    /// <summary>The number of its own turn, and its phase.</summary>
    public int Turn { get; init; }
    public int Phase { get; init; }

    /// <summary>The Action Points it has left.</summary>
    public double ActionPoints { get; init; }
    public double Hp { get; init; }
    public double MaxHp { get; init; }
    public double Mana { get; init; }
    public double MaxMana { get; init; }

    /// <summary>The HP it is expected to lose before its next turn.</summary>
    public double Pressure { get; init; }

    /// <summary>What it is among its side: <see cref="Supporter"/>, <see cref="Battlemage"/> or anything else, which only the reasons show.</summary>
    public string Role { get; init; } = "";
    public int Enemies { get; init; }
    public int Spells { get; init; }

    /// <summary>One of its side, itself too, is badly wounded and can be healed.</summary>
    public bool AllyInNeed { get; init; }

    /// <summary>The enemy the others of its side are after, or none.</summary>
    public string? TeamFocus { get; init; }
    public MindMemory Memory { get; init; } = MindMemory.None;

    public const string Supporter = "support";
    public const string Battlemage = "battlemage";
}

/// <summary>
/// The order of what a fighter could do (GM5 step A10; the old <c>combat-ai.js</c>, a module of its own there too): numbers in,
/// numbers out, held to the old one's answers in 401 situations (<c>battle-ai-ranking</c>). It knows no rule of the battle; what
/// each choice does is <see cref="Mind"/>'s to say. Of two as good the kind decides, then the name in the characters'
/// order (GM5-P13; the old game compared by the player's language).
/// </summary>
public static class Ranking
{
    const double Lethal = 0.8;

    static double Ratio(double value, double maximum) => Math.Clamp(JsNumbers.OrZero(value / Math.Max(1, maximum)), 0, 1);

    /// <summary>What a fighter with these choices is after.</summary>
    public static Intent IntentOf(Situation now, IReadOnlyList<Choice> choices)
    {
        var health = Ratio(now.Hp, now.MaxHp);
        var heals = choices.Any(choice => choice.Tactics.Healing > 0);
        return health < 0.35 && now.Pressure > now.Hp * 0.5 && heals ? Intent.Survive
            : choices.Any(choice => choice.Tactics is { KillChance: >= Lethal, Damage: > 0 }) ? Intent.Finish
            : now.AllyInNeed && heals ? Intent.Rescue
            : now.Pressure >= now.Hp * 0.85 && health < 0.6 ? Intent.Survive
            : Ratio(now.Mana, now.MaxMana) < 0.25 && now.Spells > 0 ? Intent.Recover
            : now.Role == Situation.Supporter ? Intent.Support
            : now.Enemies >= 3 ? Intent.Pressure
            : Intent.Focus;
    }

    /// <summary>The choices worth something, the best first, each with its score in this situation and why.</summary>
    public static IReadOnlyList<Choice> Order(IReadOnlyList<Choice> choices, Situation now)
    {
        var intent = IntentOf(now, choices);
        var useful = choices.Where(choice => double.IsFinite(choice.Score) && choice.Score > 0).ToList();
        return [.. useful.Select(choice => Weighed(choice, useful, now, intent)).Where(choice => double.IsFinite(choice.Score) && choice.Score > 0)
            .OrderByDescending(choice => choice.Score).ThenByDescending(choice => choice.Kind).ThenBy(choice => choice.Key + choice.Target, StringComparer.Ordinal)];
    }

    static Choice Weighed(Choice choice, List<Choice> useful, Situation now, Intent intent)
    {
        var (tactics, memory, key) = (choice.Tactics, now.Memory, choice.Key);
        var history = memory.History.Where(deed => deed.Phase == now.Phase).ToList();
        var thisTurn = history.Count(deed => deed.Turn == now.Turn && deed.Key == key);
        var reasons = new List<string>();
        var score = choice.Score;
        var lethal = tactics.KillChance >= Lethal;
        var urgent = tactics.Healing >= Math.Max(5, (tactics.RecipientMaxHp ?? now.MaxHp) * 0.03) && tactics.RecipientHealth < 0.35;
        var committed = key == memory.Plan && intent != Intent.Rescue;
        void Times(double factor, string? reason = null)
        {
            score *= factor;
            if (reason is not null)
                reasons.Add(reason);
        }

        // A spell again and again only where nothing else would do as well.
        if (choice.Kind == ChoiceKind.Spell && !lethal && !urgent && !committed)
        {
            var recent = history.TakeLast(6).Count(deed => deed.Key == key);
            var strongest = useful.Where(other => other.Tactics.Damage > 0).Select(other => other.Score).DefaultIfEmpty(0).Max();
            var others = useful.Where(other => other.Key != key).ToList();
            if ((thisTurn > 0 || recent >= 2)
                && others.Any(other => other.Tactics.Damage > 0 && other.Score >= strongest * 0.3 || other.Tactics.Support && other.Score >= choice.Score * 0.45))
                Times(1 / (1 + thisTurn * 1.9 + Math.Max(0, recent - 1) * 0.45), "alternate useful abilities");
        }
        if (committed)
            Times(1.35, "use the prepared follow-up");
        if (choice.Kind == ChoiceKind.Attack && now.Role == Situation.Battlemage && thisTurn >= 1
            && useful.Any(other => other is { Kind: ChoiceKind.Spell, Tactics.Damage: > 0 } && other.Score >= choice.Score * 0.45))
            Times(0.68, "mix weapon and magic pressure");
        if (tactics.AtEnemy && choice.Target is { } target)
        {
            if (target == memory.Focus || target == now.TeamFocus)
                Times(1.08);
            if (tactics.TargetHeals)
                Times(1.08);
            if (tactics.TargetActsSoon)
                Times(1.06);
            if (lethal)
                Times(1.5, "remove an enemy before it acts");
            if (tactics.Damage <= 0 && !tactics.Control)
                Times(0.05);
        }
        var mana = Ratio(now.Mana, now.MaxMana);
        if (choice.Kind == ChoiceKind.Spell && tactics.Mana > 0 && !lethal && !urgent)
            Times(Math.Max(0.35, 1 - tactics.Mana / Math.Max(1, now.Mana) * (mana < 0.35 ? 0.7 : 0.2)), mana < 0.25 ? "conserve remaining Mana" : null);
        if (choice.Kind == ChoiceKind.Meditate || tactics.ManaRecovery)
            Times(intent == Intent.Recover ? 1.55 : 0.55, "recover useful resources");
        if (tactics.Healing > 0)
            Times(intent == Intent.Rescue ? 1.65 : intent == Intent.Survive ? 1.6 : urgent ? 1.4 : tactics.RecipientHealth > 0.8 ? 0.35 : 1,
                intent != Intent.Rescue && !urgent ? null : tactics.SelfHeal ? "recover from dangerous wounds" : "save a wounded ally");
        if (tactics.Support && intent == Intent.Support)
            Times(1.15);
        if (tactics.Control && tactics.FreshControl)
            Times(1.13, "disrupt a dangerous opponent");
        if (choice.Kind == ChoiceKind.Stance)
            Times(intent == Intent.Finish && now.Enemies == 1 ? 0.1 : intent == Intent.Survive ? 1.25 : 1, "reduce forecast incoming damage");
        bool Affordable(double points, double cost) => points <= now.ActionPoints - tactics.ActionPoints && cost + tactics.Mana <= now.Mana;
        if (tactics.Prepares is { } prepared)
        {
            // Only with enough left for what it prepares.
            if (tactics.FollowUp is { } ready && ready.Key == prepared && Affordable(ready.ActionPoints, ready.Mana)
                || useful.Any(other => other.Key == prepared && Affordable(other.Tactics.ActionPoints, other.Tactics.Mana)))
                Times(1.08, "prepare a usable follow-up");
            else
                score = 0;
        }
        if (tactics.ActionPoints > 0)
        {
            // One step ahead: what could still be done after it.
            var left = now.ActionPoints - tactics.ActionPoints;
            var next = useful.Where(other => !ReferenceEquals(other, choice) && other.Tactics.ActionPoints > 0 && Affordable(other.Tactics.ActionPoints, other.Tactics.Mana)
                && (!tactics.AtEnemy || !lethal || other.Target != choice.Target)).Select(other => other.Score).DefaultIfEmpty(0).Max();
            if (next > 0)
                score += Math.Min(score * 0.2, next * 0.16);
            else if (left is > 0 and < 2 && now.ActionPoints >= 4 && !lethal)
                score *= 0.92;
        }
        if (tactics.Risk > 0)
            score -= tactics.Risk;
        return choice with { Score = score, Reason = reasons.Count > 0 ? string.Join("; ", reasons) : $"{now.Role}: {intent.ToString().ToLowerInvariant()}" };
    }
}
