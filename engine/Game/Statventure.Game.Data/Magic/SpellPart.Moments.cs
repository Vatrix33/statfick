using Statventure.Game.Data.Battles;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

// The parts of a spell that wait for something, and those that guard (GM7 step A3): spell.part's kinds 18 and 21 to 31.
public abstract partial record SpellPart
{
    /// <summary>
    /// What waits on somebody for a moment, then does its parts, each time until its turns or its uses are over. Inside another part it
    /// lasts as long as that. Among its parts <see cref="Bearer"/> is the one it waits on and <see cref="Other"/> the other one of the
    /// moment.
    /// </summary>
    [Record("spell.trigger", 1)]
    [Kind("Waits for a moment")]
    [Help("Waits on somebody for a moment, then does its parts: at the start of its turns, as it is struck, as it falls …")]
    public sealed record Trigger : SpellPart
    {
        /// <summary>The bearer's turn starts.</summary>
        public const string TurnStart = "turn-start";
        /// <summary>An attack or a spell of an enemy's strikes the bearer (<see cref="Other"/>: the enemy).</summary>
        public const string Struck = "struck";
        /// <summary>An enemy's attack misses the bearer (<see cref="Other"/>: the enemy).</summary>
        public const string Missed = "missed";
        /// <summary>The bearer loses HP to damage of any kind.</summary>
        public const string Hurt = "hurt";
        /// <summary>The bearer makes a weapon attack, whether it hits or not.</summary>
        public const string Attacks = "attacks";
        /// <summary>An attack or a spell of the bearer's strikes an enemy (<see cref="Other"/>: the one struck).</summary>
        public const string Hits = "hits";
        /// <summary>The bearer has cast a spell.</summary>
        public const string Casts = "casts";
        /// <summary>The bearer heals somebody (<see cref="Other"/>: the one healed).</summary>
        public const string Heals = "heals";
        /// <summary>The bearer puts <see cref="Status"/> on somebody (<see cref="Other"/>).</summary>
        public const string PutsStatus = "puts-status";
        /// <summary>The bearer or an ally of its, whoever that is by then, puts <see cref="Status"/> on somebody (<see cref="Other"/>).</summary>
        public const string SidePutsStatus = "side-puts-status";
        /// <summary>The bearer falls.</summary>
        public const string Falls = "falls";
        /// <summary>An enemy of the bearer's falls, whoever did it (<see cref="Other"/>: the fallen).</summary>
        public const string EnemyFalls = "enemy-falls";
        /// <summary>The part this one is inside of ends on the bearer: its turns are over, or it is broken or cured.</summary>
        public const string Ends = "ends";

        [Field(4)]
        [Help("When: its bearer's turn starts (turn-start), an enemy's attack or spell strikes it (struck) or misses it (missed), it loses HP (hurt), it makes a weapon attack (attacks), its attack or spell strikes (hits), it has cast a spell (casts), it heals somebody (heals), it (puts-status) or anybody on its side (side-puts-status) puts a status on somebody, it falls (falls), an enemy of its falls (enemy-falls), the part this one is inside of ends (ends).")]
        [Choices(TurnStart, Struck, Missed, Hurt, Attacks, Hits, Casts, Heals, PutsStatus, SidePutsStatus, Falls, EnemyFalls, Ends)]
        public string At { get; init; } = TurnStart;
        [Field(5)] [Help("Only attacks of these kinds (not set: any). For struck, missed and hits.")] [Choices("melee", "ranged", "spell")] public IReadOnlyList<string>? AttackKinds { get; init; }
        [Field(6)] [Help("Only spells of this element (not set: any). For casts.")]
        [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
        public string? Element { get; init; }
        [Field(7)] [Help("Which status, by id. For puts-status and side-puts-status.")] [References(typeof(BattleStatus))] public string? Status { get; init; }
        [Field(8)] [Help("How many of its bearer's turns it waits; at turn-start, how many turns' starts (not set only inside a part that holds).")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(9)] [Help("How many times it happens at most (not set: every time).")] [Limits(1, 1000)] public int? Uses { get; init; }
        [Field(10)] [Help("How many times in one of its bearer's turns at most (not set: every time).")] [Limits(1, 1000)] public int? UsesEachTurn { get; init; }
        [Field(11)] [Help("What happens then, in order.")] public IReadOnlyList<SpellPart> Then { get; init; } = [];

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
        internal override IReadOnlyList<SpellPart> Parts => Then;
        internal override bool HoldsWhileItStands => false;

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Then.Count == 0)
                yield return ("then", "nothing happens then: give it a part");
            if ((At is PutsStatus or SidePutsStatus) != (Status is not null))
                yield return ("status", Status is null ? $"{At}: which status? Name it" : $"{At} has to do with no status");
            if (AttackKinds is not null && At is not (Struck or Missed or Hits))
                yield return ("attackKinds", $"{At} has to do with no kind of attack");
            if (Element is not null && At != Casts)
                yield return ("element", $"{At} has to do with no spell's element");
        }
    }

    /// <summary>An enemy's next spell aimed at its bearer does nothing to it (Spellstop), and may come back on its caster (Arcane Reversal).</summary>
    [Record("spell.spell-guard", 1)]
    [Kind("Guard against a spell")]
    [Help("The next enemy spell aimed at its bearer does nothing to it.")]
    public sealed record SpellGuard : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns it waits.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("The spell strikes its own caster with this share of its power (not set: it is gone).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? ReflectPercent { get; init; }
        [Field(6)] [Help("Its bearer gains Mana, this share of the spell's cost (not set: none).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? ManaPercent { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>The next great hit does nothing (Aegis of Faith).</summary>
    [Record("spell.hit-guard", 1)]
    [Kind("Guard against a great hit")]
    [Help("The next hit that would deal its bearer a lot of damage does nothing to it: no damage, and nothing that comes with the hit.")]
    public sealed record HitGuard : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns it waits.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("Only a hit of more than this share of its bearer's maximum HP (0: any hit).")] [Unit("%")] [Limits(0, 100)] public double OverMaxHpPercent { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>The next harmful effect is gone at once (Tide Ward).</summary>
    [Record("spell.debuff-guard", 1)]
    [Kind("Guard against a debuff")]
    [Help("The next harmful effect put on its bearer ends at once.")]
    public sealed record DebuffGuard : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns it waits.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>What would defeat its bearer leaves it at 1 HP and heals it, once (Dawn Shelter). Never below 1 HP for some turns is <see cref="Effects.Undying"/>.</summary>
    [Record("spell.death-guard", 1)]
    [Kind("Guard against defeat")]
    [Help("The first blow that would defeat its bearer leaves it at 1 HP instead, and heals it.")]
    public sealed record DeathGuard : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns it waits.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("What it heals then, a share of the spell's power (not set: none).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }

        internal override string? ShareOfPower => Percent is null ? null : "percent";
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>Images that may be struck in its bearer's place (Ice Mirror).</summary>
    [Record("spell.images", 1)]
    [Kind("Images")]
    [Help("Attacks and spells aimed at its bearer alone may strike an image instead.")]
    public sealed record Images : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns they stand.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("How many attacks or spells they stand for, struck or not.")] [Limits(1, 1000)] public int Uses { get; init; } = 1;
        [Field(6)] [Help("How likely each strikes an image.")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double CatchPercent { get; init; } = 50;

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>Enemy spells of some elements aimed at one of its bearer's side strike its bearer instead (Lightning Rod).</summary>
    [Record("spell.draw-spells", 1)]
    [Kind("Draws spells")]
    [Help("Enemy spells of some elements aimed at its side strike its bearer instead.")]
    public sealed record DrawSpells : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns it lasts.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("Only spells of these elements (not set: every spell).")]
        [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
        public IReadOnlyList<string>? Elements { get; init; }
        [Field(6)] [Help("The percentage added to the damage they do (below 0: less).")] [Unit("%")] [Limits(-100, 1_000_000)] public double Percent { get; init; }
        [Field(7)] [Help("Its bearer regains Mana, this share of the damage (not set: none).")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? ManaPercent { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>
    /// Damage one takes goes to others too (Sunfire Brand, Superconductor, Blood Link), or to them instead (Sanguine Bond).
    /// </summary>
    [Record("spell.link", 1)]
    [Kind("Links damage")]
    [Help("A share of the damage its bearer takes goes to others as well, or to them instead.")]
    public sealed record Link : SpellPart
    {
        [Field(4)] [Help("Who takes the share: the caster (self), the enemy the caster picked (target), or every other enemy that is linked, or if it is on one alone every other enemy (other-enemies).")]
        [Choices("", Self, Target, OtherEnemies)]
        public string Onto { get; init; } = "";
        [Field(5)] [Help("How many of its bearer's turns it lasts.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(6)] [Help("The share of the damage.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double Percent { get; init; }
        [Field(7)] [Help("Only damage of these elements (not set: every damage).")]
        [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
        public IReadOnlyList<string>? Elements { get; init; }
        [Field(8)] [Help("Its bearer doesn't take that share itself.")] public bool Moves { get; init; }

        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Onto.Length == 0)
                yield return ("onto", "who takes the share? Say self, target or other-enemies");
        }
    }

    /// <summary>Whoever falls meanwhile rises again at once, once (Flame Rebirth).</summary>
    [Record("spell.rise-again", 1)]
    [Kind("Rises again")]
    [Help("If its bearer falls it rises again at once, once.")]
    public sealed record RiseAgain : SpellPart
    {
        [Field(4)] [Help("How many of its bearer's turns it waits.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("The HP it rises with, a share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double Percent { get; init; } = 100;

        internal override string? ShareOfPower => "percent";
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
    }

    /// <summary>The fallen rise.</summary>
    [Record("spell.revive", 1)]
    [Kind("Revives")]
    [Help("A fallen ally rises. What is set below is added up.")]
    public sealed record Revive : SpellPart
    {
        [Field(4)] [Help("The HP it rises with, a share of the spell's power.")] [Unit("%")] [Limits(0, 1_000_000, MinExclusive = true)] public double? Percent { get; init; }
        [Field(5)] [Help("The HP it rises with, a share of its maximum HP.")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? MaxHpPercent { get; init; }

        internal override string? ShareOfPower => Percent is null ? null : "percent";

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (To is not (null or FallenAlly or AllFallenAllies))
                yield return ("to", $"only the fallen rise: {FallenAlly} or {AllFallenAllies}");
            foreach (var problem in AnAmount("it rises with no HP: say how many", Percent, MaxHpPercent))
                yield return problem;
        }
    }

    /// <summary>
    /// An enemy is defeated outright, whatever HP it has: by a chance in 1000, as the texts say it, or whoever has few HP left now, after the
    /// parts before this one. Never a boss (SP46).
    /// </summary>
    [Record("spell.defeat", 1)]
    [Kind("Defeats outright")]
    [Help("Defeats an enemy outright, whatever HP it has: by a chance in 1000, or if it has few HP left. Never a boss.")]
    public sealed record Defeat : SpellPart
    {
        [Field(4)] [Help("The chance in 1000 (20: 2 %; not set: it is sure, if the rest holds).")] [Limits(0, 1000)] public double? PerThousand { get; init; }
        [Field(5)] [Help("Added to the chance in 1000: a share of the caster's Luck (10: a tenth of it; not set: none).")] [Unit("%")] [Limits(0, 1000, MinExclusive = true)] public double? LuckPercent { get; init; }
        [Field(6)] [Help("Only if its HP are now, after the parts before, below this share of its maximum (not set: whatever they are).")] [Unit("%")] [Limits(0, 100, MinExclusive = true)] public double? HpBelowPercent { get; init; }

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (Chance is not null)
                yield return ("chance", "its chance is one in 1000: perThousand");
            if (PerThousand is null && LuckPercent is not null)
                yield return ("perThousand", "the share of Luck is added to a chance in 1000: set it, to 0 if that share is all of it");
            if (PerThousand is 0 && LuckPercent is null)
                yield return ("perThousand", "it never happens: give it a chance");
        }
    }

    /// <summary>The whole field for some of the caster's turns: it lies on nobody, so nobody can lift it, and whoever comes later has it too.</summary>
    [Record("spell.field", 1)]
    [Kind("Field")]
    [Help("The field changes for some of the caster's turns: what it holds is so for everybody there meanwhile, whoever comes later too.")]
    public sealed record SpellField : SpellPart
    {
        [Field(4)] [Help("How many of the caster's turns it lasts.")] [Unit("turns")] [Limits(1, 1000)] public int? Turns { get; init; }
        [Field(5)] [Help("What holds meanwhile (an effect, a status, a trigger at a moment).")] public IReadOnlyList<SpellPart> While { get; init; } = [];

        internal override bool IsTheCasters => true;
        internal override bool Lasts => true;
        internal override int? ForTurns => Turns;
        internal override IReadOnlyList<SpellPart> Parts => While;

        internal override IEnumerable<(string?, string)> Problems()
        {
            if (While.Count == 0)
                yield return ("while", "the field does nothing: give it a part");
        }
    }
}
