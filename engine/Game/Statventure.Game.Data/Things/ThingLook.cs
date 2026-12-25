using Statventure.Records;
using Statventure.Render3D;

namespace Statventure.Game.Data.Things;

// How the things a town sells and works with look (GM6 steps C3 to C6; Docs/Game/Towns.md, "How it works"): the flasks, the
// ingredients, the traps, Camping Supplies, the horse carriage, the cauldron, the anvil and the Tailor's table. The things
// family's build (Tools/Models/things/build.py) writes a record beside each model, both in models-things.pak:
// models/things/<name>/look and models/things/<name>/model, the name an item's id. A mod shows its own item by a look at that
// path, whose model may be any (Game/Statventure.Game/Figures/ThingLooks.cs).

/// <summary>A colour of a thing (record <c>thing.tone</c>): lit and in shadow, its hard highlight, its glow.</summary>
[Record("thing.tone", 1)]
[Help("A colour of a thing: lit, in shadow, its hard highlight and its glow.")]
public sealed record ThingTone
{
    [Field(1)] [Help("The colour where the light falls (#rrggbb).")] [Colour] public string Lit { get; init; } = "#808080";
    [Field(2)] [Help("The colour in shadow (#rrggbb).")] [Colour] public string Shadow { get; init; } = "#404040";
    [Field(3)] [Help("How much light a face needs to be lit: at 0 only what is turned away from the light is in shadow, higher more.")] [Limits(0, 1)] public double Band { get; init; } = 0.3;
    [Field(4)] [Help("The hard highlight's colour (#rrggbb; not set: no highlight).")] [Colour] public string? Shine { get; init; }
    [Field(5)] [Help("How rough what shines is: a rougher one has a wider highlight.")] [Limits(0, 1)] public double ShineRoughness { get; init; } = 0.3;
    [Field(6)] [Help("How strong the light's reflection must be to show as the highlight.")] [Limits(0, 10)] public double ShineThreshold { get; init; } = 0.9;
    [Field(7)] [Help("The colour it glows in (#rrggbb; not set: it doesn't glow).")] [Colour] public string? Glow { get; init; }
    [Field(8)] [Help("How strongly it glows (with a glow colour).")] [Limits(0, 10)] public double GlowStrength { get; init; } = 1;
    [Field(9)] [Help("What has this colour casts no shadow, as glass (what is in it stands in the light) and steam.")] public bool CastsNoShadow { get; init; }

    /// <summary>Each colour "#rrggbb".</summary>
    [Check]
    static void Colours(ThingTone tone, CheckContext check)
    {
        foreach (var (name, colour) in new[] { (nameof(Lit), tone.Lit), (nameof(Shadow), tone.Shadow), (nameof(Shine), tone.Shine), (nameof(Glow), tone.Glow) })
            if (colour is not null && !Races.Race.IsColour(colour))
                check.Report(RecordPath.Root.Field(name), $"\"{colour}\" isn't a colour (#rrggbb)");
    }
}

/// <summary>
/// How a thing looks in the game's pictures (record <c>thing.look</c>): its model, how it stands, its colours, and, of what goes into
/// the cauldron or comes out of it, the colour of its brew.
/// </summary>
[Record("thing.look", 1)]
[Help("How a consumable, an ingredient or a thing of a town looks: its model, how it stands and its colours. An item's is at models/things/<its id>/look.")]
public sealed record ThingLook
{
    [Field(1)] [Help("Its model (models/things/…), standing upright, its front toward +Z.")]
    [References(typeof(ModelData), Folder = "models", Rule = typeof(PathNames))]
    public string Model { get; init; } = "";

    [Field(2)] [Help("How far it is turned about its upright, in degrees: its front to the viewer's right (below 0: to the left).")] [Limits(-180, 180)] public double Turn { get; init; }

    [Field(3)] [Help("From how far above it is seen, in degrees.")] [Limits(-90, 90)] public double FromAbove { get; init; }

    [Field(4)] [Help("Its colours by the names of the model's materials (one without: the model's own colour).")]
    public IReadOnlyDictionary<string, ThingTone> Tones { get; init; } = new Dictionary<string, ThingTone>();

    [Field(5)] [Help("The colour an ingredient gives the cauldron's water, or a potion's or poison's brew has (#rrggbb; not set: an ingredient leaves the water as it is, and a potion's recipe shows as an unknown one).")]
    [Colour] public string? Brew { get; init; }

    [Check]
    static void BrewIsAColour(ThingLook look, CheckContext check)
    {
        if (look.Brew is { } colour && !Races.Race.IsColour(colour))
            check.Report(RecordPath.Root.Field(nameof(Brew)), $"\"{colour}\" isn't a colour (#rrggbb)");
    }
}
