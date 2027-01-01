using Statventure.Records;

namespace Statventure.Game.Data.Magic;

// The parts of a spell that bring somebody or change who somebody is, and what only one battle knows (GM7 step A3): spell.part's kinds 32
// to 37, 39 and 40.
public abstract partial record SpellPart
{
    /// <summary>The caster picks a weather for the battle or the map (Control Weather, as the old game's).</summary>
    [Record("spell.weather", 1)]
    [Kind("Weather")]
    [Help("The caster picks a weather, in battle or on the map. It stays until its turns are over or another takes its place.")]
    public sealed record Weather : SpellPart
    {
        [Field(4)] [Help("How many turns it lasts.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }

        internal override bool IsTheCasters => true;
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>
    /// Creatures that fight for the caster. What the spell's power gives them comes on top of their own numbers; how else they grow is the
    /// caster's Augmentation. What it holds is so while such a creature stands: <see cref="Summoned"/> is the creature.
    /// </summary>
    [Record("spell.summon", 1)]
    [Kind("Summons")]
    [Help("Calls creatures that fight for the caster.")]
    public sealed record Summon : SpellPart
    {
        [Field(4)] [Help("The creature, by its id.")] public string Creature { get; init; } = "";
        [Field(5)] [Help("How many come at once.")] [Limits(1, 100)] public int Count { get; init; } = 1;
        [Field(6)] [Help("How many that this spell called can stand on the caster's side at once, whoever of it cast it.")] [Limits(1, 100)] public int MostActive { get; init; } = 1;
        [Field(7)] [Help("Each comes out of a fallen enemy, which is used up: as many come as lie there, the number above at most. A spell that does nothing else can't be cast without one.")] public bool FromFallen { get; init; }
        [Field(8)] [Help("What its maximum HP rise by, a share of the spell's power (not set: none).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? MaxHpOfPower { get; init; }
        [Field(9)] [Help("What each hit and each healing of its rises by, a share of the spell's power (not set: none).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? HitsOfPower { get; init; }
        [Field(10)] [Help("What holds as long as it stands, and what happens with its hits or as it falls (a trigger on the summon).")] public IReadOnlyList<SpellPart>? While { get; init; }

        internal override bool IsTheCasters => true;
        internal override string? ShareOfPower => MaxHpOfPower is not null ? "maxHpOfPower" : HitsOfPower is not null ? "hitsOfPower" : null;
        internal override IReadOnlyList<SpellPart> Parts => While ?? [];

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Creature.Length == 0)
                yield return ("creature", "which creature? Name it");
            if (Count > MostActive)
                yield return ("mostActive", $"{Count} come at once, but only {MostActive} can stand");
        }
    }

    /// <summary>An enemy fights for the caster's side (Dominate). Neither a boss nor a unique enemy.</summary>
    [Record("spell.dominate", 1)]
    [Kind("Dominates")]
    [Help("An enemy fights for the caster's side for some of its turns, until that side damages it. Not a boss and no unique enemy.")]
    public sealed record Dominate : SpellPart
    {
        [Field(4)] [Help("How many of its turns.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>An enemy attacks one of its own side instead of acting (Puppet Strings). Neither a boss nor a unique enemy (GM7-20).</summary>
    [Record("spell.puppet", 1)]
    [Kind("Pulls strings")]
    [Help("On its next turn an enemy only attacks one of its own side. Not a boss and no unique enemy.")]
    public sealed record Puppet : SpellPart;

    /// <summary>A shadow of the caster that fights beside it (Shadow Clone): it attacks with the caster's weapon after the caster's turns and casts nothing.</summary>
    [Record("spell.clone", 1)]
    [Kind("Shadow of the caster")]
    [Help("A shadow of the caster attacks with its weapon after each of its turns.")]
    public sealed record ShadowClone : SpellPart
    {
        [Field(4)] [Help("How many of the caster's turns it stands.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("Its attributes, a share of the caster's.")] [Unit("%")] [Limits(0, 1000, MinExclusive = true)] public double AttributesPercent { get; init; } = 100;
        [Field(6)] [Help("A hit of this share of the caster's maximum HP or more ends it.")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double EndsAtMaxHpPercent { get; init; } = 100;

        internal override bool IsTheCasters => true;
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>The caster takes another shape (Bear's Form). It can end it early on its own turn, for nothing.</summary>
    [Record("spell.shape", 1)]
    [Kind("Another shape")]
    [Help("The caster takes another shape for some of its turns. It can end that early on its own turn, for nothing.")]
    public sealed record Shape : SpellPart
    {
        [Field(4)] [Help("The shape: a race's id (bear).")] [References(typeof(Races.Race))] public string Form { get; init; } = "";
        [Field(5)] [Help("How many of its turns it lasts.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(6)] [Help("What holds as long as it has that shape.")] public IReadOnlyList<SpellPart>? While { get; init; }

        internal override bool IsTheCasters => true;
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
        internal override IReadOnlyList<SpellPart> Parts => While ?? [];
    }

    /// <summary>One of the caster's open old wounds is sealed (Stonecrust, Nygheir's; combat.js 4081–4089): <c>seal-wound</c>. With no wound open it does nothing.</summary>
    [Record("spell.seal-wound", 1)]
    [Kind("Seals a wound")]
    [Help("Seals one of the caster's open old wounds and heals it. Without one it does nothing. For the boss who has such wounds.")]
    public sealed record SealWound : SpellPart
    {
        [Field(4)] [Help("What it heals, a share of its maximum HP.")] [Unit("%")] [Limits(0, 100)] public double MaxHpPercent { get; init; }

        internal override bool IsTheCasters => true;
    }

    /// <summary>A gathering storm darkens more than by any other Lightning spell (Call the Storm; combat.js 4393): <c>storm-surge</c>.</summary>
    [Record("spell.storm-surge", 1)]
    [Kind("Feeds the storm")]
    [Help("Darkens a gathering storm by more steps than the one every Lightning spell does. For the battle that has such a storm.")]
    public sealed record StormSurge : SpellPart
    {
        [Field(4)] [Help("How many steps more.")] [Limits(1, 100)] public int Amount { get; init; } = 1;

        internal override bool IsTheCasters => true;
    }
}
