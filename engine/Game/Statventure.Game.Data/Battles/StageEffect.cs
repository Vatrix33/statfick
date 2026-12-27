using System.Numerics;
using Statventure.Records;
using Statventure.Render3D;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// What is seen on the battle's stage at one moment (record <c>battle.stage-effect</c>; GM5 step D1): a blow that lands, a status
/// on a figure, a reaction, a fall. Its parts begin one after another, each at its own time. The stage's player
/// (<c>StageEffects</c>) knows which entry belongs to which moment by the entry's name, so a status or a reaction more is a
/// file more.
/// <para>
/// <b>Where:</b> metres of an average man from the feet of whoever it happens to: X toward whoever did it (without one, the way
/// the figure looks), Y up, Z toward the viewer. A larger body's are larger.
/// </para>
/// <para>
/// <b>Without movement</b> (the setting, the system's reduced motion) the moment <see cref="StillAt"/> is shown for
/// <see cref="StillFor"/> seconds; one that repeats, for as long as what it shows lasts.
/// </para>
/// </summary>
[Kind("Stage effect", Folder)]
[Record("battle.stage-effect", 1)]
[Help("What is seen on the battle's stage at one moment: drawings, particles, a figure's colours, a light on the stage, the stage shaken or held.")]
public sealed record StageEffect
{
    /// <summary>Where they lie in the data.</summary>
    public const string Folder = "data/battle/stage-effects";

    [Field(1)] [Help("Its parts. Each begins at its own time.")] public IReadOnlyList<StagePart> Parts { get; init; } = [];
    [Field(2)] [Help("It begins anew after this time for as long as what it shows lasts (0: it is seen once).")] [Unit("s")] [Limits(0, 60)] public double Repeats { get; init; }
    [Field(3)] [Help("The moment that is shown when nothing may move.")] [Unit("s")] [Limits(0, 60)] public double StillAt { get; init; }
    [Field(4)] [Help("How long that moment is shown (one that repeats: as long as what it shows lasts).")] [Unit("s")] [Limits(0, 60)] public double StillFor { get; init; }
    [Field(5)] [Help("What repeats goes on from here each time: what comes before is its beginning, seen once.")] [Unit("s")] [Limits(0, 60)] public double RepeatsFrom { get; init; }
    [Field(6)] [Help("A status's icon over the fighter (not set: the plain one).")] public StageIcon? Icon { get; init; }

    /// <summary>Every part and the icon can be shown, and the still moment has a time.</summary>
    [Check]
    static void Rules(StageEffect effect, CheckContext check)
    {
        for (var i = 0; i < effect.Parts.Count; i++)
            foreach (var problem in effect.Parts[i].Problems())
                check.Report(RecordPath.Root.Field("parts").Index(i), problem);
        if (effect.StillAt > 0 && effect.StillFor <= 0 && effect.Repeats <= 0)
            check.Report(RecordPath.Root.Field("stillFor"), "the moment without movement is shown for no time");
        if (effect.RepeatsFrom > 0 && effect.RepeatsFrom >= effect.Repeats)
            check.Report(RecordPath.Root.Field("repeatsFrom"), "it would go on from a moment that never comes: it must be before the time it repeats after");
        if (effect.Icon is not { } icon)
            return;
        if (StageDrawing.NameProblem(icon.Drawing) is { } unnamed)
            check.Report(RecordPath.Root.Field("icon"), "the icon names no drawing" + unnamed);
        foreach (var (name, colour) in icon.Colours)
            if (!StageColour.Is(colour))
                check.Report(RecordPath.Root.Field("icon"), $"the icon's colour of \"{name}\" isn't a colour: \"{colour}\"");
    }
}

/// <summary>A small picture on the page (record <c>battle.stage-icon</c>): the first of a drawing's, in these colours.</summary>
[Record("battle.stage-icon", 1)]
[Help("A small picture on the page: a drawing's first picture in colours of its own.")]
public sealed record StageIcon(
    [property: Field(1), Help("The drawing's name.")] string Drawing,
    [property: Field(2), Help("The colours of its strokes by the names the drawing gives them (\"#rrggbb\").")] IReadOnlyDictionary<string, string> Colours);

/// <summary>A part of a <see cref="StageEffect"/> (record union <c>battle.stage-part</c>; version 2 since GM7 step D2: the light).</summary>
[Record("battle.stage-part", 2)]
[Help("One thing of what is seen.")]
[Subtype(1, typeof(Drawn))]
[Subtype(2, typeof(Sparks))]
[Subtype(3, typeof(Tint))]
[Subtype(4, typeof(Shake))]
[Subtype(5, typeof(Hold))]
[Subtype(6, typeof(Light))]
public abstract record StagePart
{
    StagePart() { }

    /// <summary>The union as GM5 step D1 had it: without the light.</summary>
    [Record("battle.stage-part", 1)]
    [Subtype(1, typeof(Drawn))]
    [Subtype(2, typeof(Sparks))]
    [Subtype(3, typeof(Tint))]
    [Subtype(4, typeof(Shake))]
    [Subtype(5, typeof(Hold))]
    public abstract record V1;

    /// <summary>Seconds after the effect began.</summary>
    public abstract double At { get; init; }

    /// <summary>How long it runs, seconds.</summary>
    public abstract double Runs { get; }

    internal abstract IEnumerable<string> Problems();

    /// <summary>A drawing, its pictures shown one after another, flat and facing the viewer.</summary>
    [Record("battle.stage-part.drawn", 1)]
    [Help("A drawing: its pictures one after another, facing the viewer or lying on the ground.")]
    public sealed record Drawn : StagePart
    {
        [Field(1)] [Help("When it begins.")] [Unit("s")] [Limits(0, 60)] public override double At { get; init; }
        [Field(2)] [Help("The drawing's name.")] public string Drawing { get; init; } = "";
        [Field(3)] [Help("How long each picture is seen.")] [Unit("s")] [Limits(0, 10, MinExclusive = true)] public double Every { get; init; } = .05;
        [Field(4)] [Help("How many times the pictures are gone through.")] [Limits(1, 1000)] public int Rounds { get; init; } = 1;
        [Field(5)] [Help("Its size: the side of the square it is drawn in.")] [Unit("m")] [Limits(0, 20, MinExclusive = true)] public float Size { get; init; } = 1;
        [Field(6)] [Help("Its size at its end as a share of that at its beginning.")] [Limits(0, 20)] public float Grows { get; init; } = 1;
        [Field(7)] [Help("Where its middle is.")] [Unit("m")] public Vector3 Place { get; init; }
        [Field(8)] [Help("How fast it moves.")] [Unit("m/s")] public Vector3 Moves { get; init; }
        [Field(9)] [Help("How far it is turned.")] [Unit("°")] [Limits(-360, 360)] public float Angle { get; init; }
        [Field(10)] [Help("It lies on the ground.")] public bool Lies { get; init; }
        [Field(11)] [Help("An ink line goes around it, as around the figures.")] public bool Ink { get; init; } = true;
        [Field(12)] [Help("It glows.")] public bool Glows { get; init; }
        [Field(13)] [Help("The colours of its strokes by the names the drawing gives them (\"#rrggbb\").")] public IReadOnlyDictionary<string, string> Colours { get; init; } = new Dictionary<string, string>();

        /// <summary>Set by the drawing's pictures, which the player knows.</summary>
        public override double Runs => Every * Rounds;

        internal override IEnumerable<string> Problems()
        {
            if (StageDrawing.NameProblem(Drawing) is { } unnamed)
                yield return "it names no drawing" + unnamed;
            foreach (var (name, colour) in Colours)
                if (!StageColour.Is(colour))
                    yield return $"the colour of \"{name}\" isn't a colour: \"{colour}\"";
        }
    }

    /// <summary>Particles, as the engine draws them; the names of the effect's colours are colours here ("#rrggbb").</summary>
    [Record("battle.stage-part.sparks", 1)]
    [Help("Particles: a burst of them, a stream, or both.")]
    public sealed record Sparks : StagePart
    {
        [Field(1)] [Help("When they begin.")] [Unit("s")] [Limits(0, 60)] public override double At { get; init; }
        [Field(2)] [Help("What they look like and how they move. Its two colours are written as colours (\"#rrggbb\").")] public ParticleEffect? Effect { get; init; }
        [Field(3)] [Help("How many there are at once at the beginning.")] [Limits(0, 1000)] public int Burst { get; init; }
        [Field(4)] [Help("How many more come each second.")] [Unit("/s")] [Limits(0, 1000)] public float Rate { get; init; }
        [Field(5)] [Help("For how long they come.")] [Unit("s")] [Limits(0, 60)] public float Lasts { get; init; }
        [Field(6)] [Help("Where they come from.")] [Unit("m")] public Vector3 Place { get; init; }

        public override double Runs => Lasts;

        internal override IEnumerable<string> Problems()
        {
            if (Effect is not { } effect)
            {
                yield return "it has no particles";
                yield break;
            }
            foreach (var colour in new[] { effect.StartColor, effect.EndColor })
                if (!StageColour.Is(colour))
                    yield return $"its particles' colour isn't a colour: \"{colour}\"";
        }
    }

    /// <summary>The figure's own colours lean toward one.</summary>
    [Record("battle.stage-part.tint", 1)]
    [Help("The figure's colours lean toward one colour.")]
    public sealed record Tint : StagePart
    {
        [Field(1)] [Help("When it begins.")] [Unit("s")] [Limits(0, 60)] public override double At { get; init; }
        [Field(2)] [Help("For how long.")] [Unit("s")] [Limits(0, 60)] public double Lasts { get; init; }
        [Field(3)] [Help("The colour (\"#rrggbb\").")] [Colour] public string Colour { get; init; } = "#ffffff";
        [Field(4)] [Help("How far they lean: 1 is that colour alone, with the ink lines.")] [Limits(0, 1)] public float Share { get; init; } = 1;
        [Field(5)] [Help("It comes and goes: how much of the time it takes to come, and again to go.")] [Limits(0, .5)] public float Eases { get; init; }

        public override double Runs => Lasts;

        internal override IEnumerable<string> Problems()
        {
            if (!StageColour.Is(Colour))
                yield return $"\"{Colour}\" isn't a colour";
        }
    }

    /// <summary>The figures and the ground shake.</summary>
    [Record("battle.stage-part.shake", 1)]
    [Help("The figures and the ground shake.")]
    public sealed record Shake : StagePart
    {
        [Field(1)] [Help("When it begins.")] [Unit("s")] [Limits(0, 60)] public override double At { get; init; }
        [Field(2)] [Help("For how long. It grows weaker until then.")] [Unit("s")] [Limits(0, 5)] public double Lasts { get; init; }
        [Field(3)] [Help("How far at first.")] [Unit("px")] [Limits(0, 40)] public float Far { get; init; }

        public override double Runs => Lasts;

        internal override IEnumerable<string> Problems() => [];
    }

    /// <summary>The whole stage stands still for a moment, as a drawn blow is held.</summary>
    [Record("battle.stage-part.hold", 1)]
    [Help("Everything on the stage stands still for a moment.")]
    public sealed record Hold : StagePart
    {
        [Field(1)] [Help("When it begins.")] [Unit("s")] [Limits(0, 60)] public override double At { get; init; }
        [Field(2)] [Help("For how long.")] [Unit("s")] [Limits(0, 1)] public double Lasts { get; init; }

        // The stage's clock stands meanwhile: on it, a hold takes no time.
        public override double Runs => 0;

        internal override IEnumerable<string> Problems() => [];
    }

    /// <summary>
    /// Sky and ground lean toward a colour, as a strong spell lights them (GM7-56). The figures, the drawings and all that is written keep theirs. It swells and goes softly, and never
    /// quicker than <see cref="Quickest"/>: it can't flash. Several at once are one light, no stronger and no quicker (<c>StageLight</c>).
    /// </summary>
    [Record("battle.stage-part.light", 1)]
    [Help("Sky and ground turn toward a colour and back. The figures and the drawings keep theirs.")]
    public sealed record Light : StagePart
    {
        /// <summary>The least time a light takes to come and to go, seconds: over and over it is still seen to change no more than two and a half times a second.</summary>
        public const double Quickest = .2;

        [Field(1)] [Help("When it begins.")] [Unit("s")] [Limits(0, 60)] public override double At { get; init; }
        [Field(2)] [Help("For how long, its coming and going included.")] [Unit("s")] [Limits(0, 60)] public double Lasts { get; init; }
        [Field(3)] [Help("The colour (\"#rrggbb\"): the sky's high above, and the ground's.")] [Colour] public string Colour { get; init; } = "#ffffff";
        [Field(4)] [Help("The colour of the sky where it meets the ground (\"#rrggbb\"; not set: the same).")] [Colour] public string? Horizon { get; init; }
        [Field(5)] [Help("How far the sky turns: 1 is that colour alone. The ground turns a little less.")] [Limits(0, 1)] public float Share { get; init; } = .6f;
        [Field(6)] [Help("How long it takes to come.")] [Unit("s")] [Limits(Quickest, 60)] public double Comes { get; init; } = .3;
        [Field(7)] [Help("How long it takes to go.")] [Unit("s")] [Limits(Quickest, 60)] public double Goes { get; init; } = .5;

        public override double Runs => Lasts;

        internal override IEnumerable<string> Problems()
        {
            foreach (var colour in new[] { Colour, Horizon ?? Colour }.Distinct())
                if (!StageColour.Is(colour))
                    yield return $"\"{colour}\" isn't a colour";
            // (Cut short it would have to leap.)
            if (Lasts < Comes + Goes - 1e-6)
                yield return FormattableString.Invariant($"it lasts {Lasts} s, and it takes {Comes + Goes} s to come and to go");
        }
    }
}

/// <summary>"#rrggbb", the form every colour of the stage's data has.</summary>
static class StageColour
{
    public static bool Is(string? text) => text is { Length: 7 } && text[0] == '#' && text.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0;
}
