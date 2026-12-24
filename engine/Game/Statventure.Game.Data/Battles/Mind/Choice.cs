namespace Statventure.Game.Data.Battles;

/// <summary>The kinds of things a fighter can choose to do; of two as good the later in this list is taken.</summary>
public enum ChoiceKind
{
    Meditate,

    /// <summary>Guard or Evade.</summary>
    Stance,
    Attack,

    /// <summary>GM7's.</summary>
    Spell,
    Item,

    /// <summary>GM8's.</summary>
    Skill,
}

/// <summary>
/// Something a fighter could do, with what it is worth (GM5 step A10; the old candidates of <c>combat.js</c>, 5131–5826).
/// <see cref="Mind.Choices"/> lists them, <see cref="Ranking"/> puts them in order.
/// </summary>
/// <param name="Name">Which item, spell, skill or stance it is; none for what has only one form (an attack).</param>
/// <param name="Target">The id of the fighter it is aimed at, or none.</param>
/// <param name="Score">What it is worth for each Action Point; in the ranking's answer, after it has weighed the situation.</param>
public sealed record Choice(ChoiceKind Kind, string? Name, string? Target, double Score, Tactics Tactics)
{
    /// <summary>The key of an attack.</summary>
    public const string AttackKey = "attack";

    /// <summary>What a fighter remembers it by: its name, else its kind.</summary>
    public string Key => Name ?? (Kind switch { ChoiceKind.Attack => AttackKey, ChoiceKind.Meditate => "meditate", _ => Kind.ToString().ToLowerInvariant() });

    /// <summary>Why it stands where it does, in the ranking's answer.</summary>
    public string Reason { get; init; } = "";
}

/// <summary>What a choice costs and is expected to do, as far as the ranking looks at it (the old <c>tactics</c>).</summary>
/// <param name="ActionPoints">The Action Points it costs.</param>
public sealed record Tactics(double ActionPoints, double Mana = 0)
{
    /// <summary>The damage it is expected to do to enemies, no more than they can lose.</summary>
    public double Damage { get; init; }

    /// <summary>How likely its target falls by it, 0 to 1.</summary>
    public double KillChance { get; init; }

    /// <summary>It is aimed at one enemy.</summary>
    public bool AtEnemy { get; init; }

    /// <summary>The HP it is expected to give back to the own side.</summary>
    public double Healing { get; init; }

    /// <summary>The share of its HP the most wounded of those it heals has.</summary>
    public double RecipientHealth { get; init; } = 1;

    /// <summary>That one's maximum HP; not set: the healer's.</summary>
    public double? RecipientMaxHp { get; init; }

    /// <summary>That one is the healer.</summary>
    public bool SelfHeal { get; init; }

    /// <summary>It gives Mana back.</summary>
    public bool ManaRecovery { get; init; }

    /// <summary>It does the own side good.</summary>
    public bool Support { get; init; }

    /// <summary>It does an enemy harm that lasts, or binds it.</summary>
    public bool Control { get; init; }

    /// <summary>That harm isn't there already.</summary>
    public bool FreshControl { get; init; }

    /// <summary>Its target is about to have its turn.</summary>
    public bool TargetActsSoon { get; init; }

    /// <summary>Its target knows a spell that heals.</summary>
    public bool TargetHeals { get; init; }

    /// <summary>The key of the action it prepares; none: it prepares nothing.</summary>
    public string? Prepares { get; init; }

    /// <summary>That action as it will be once prepared, or none.</summary>
    public FollowUp? FollowUp { get; init; }

    /// <summary>What comes off the score at the end, for a danger nothing else tells of.</summary>
    public double Risk { get; init; }
}

/// <summary>An action that another prepares, and what it will cost.</summary>
public sealed record FollowUp(string Key, double ActionPoints, double Mana);
