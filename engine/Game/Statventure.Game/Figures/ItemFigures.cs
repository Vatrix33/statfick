using Statventure.Animation;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Figures;

/// <summary>
/// The part models' table (step 18's, "the parts' table"): the model, a path in the game's data, of a part shape by a maker
/// at an item's rarity (O3: one design per shape and maker, each rarity adding finish), or null when it has none.
/// </summary>
public delegate string? PartModels(string shape, string maker, string rarity);

/// <summary>
/// The models a forged item's figure is made of besides its parts (step 18's and 19's): a rune's glyph by the rune's id, and
/// the arrow a drawn bow holds (none: a bow drawn without one).
/// </summary>
public sealed record ItemModels(PartModels Parts, Func<string, string?> Glyph)
{
    public string? Arrow { get; init; }
}

/// <summary>
/// A forged weapon's figure (GM3 step 11; GM3-P11, GM3-P13, Q4, O3; Docs/Game/Arms.md, "The items' model families"): its main
/// part's model on the socket, each other part's model joined at the main part's point named after the part's role
/// (<c>join.guard</c>, <c>join.handle</c>, <c>join.string</c> …), each part's model the one for its shape and maker at the
/// item's rarity, in a palette of its own material's and maker's tones (<see cref="ItemPalettes.Part"/>: a legendary blade
/// with an iron guard has the legendary guard, in iron); each rune's glyph on the main part's slot <c>rune.&lt;n&gt;</c>,
/// glowing in its rune's colour (<see cref="ItemPalettes.Glyph"/>); a bow's string's nock following the drawing hand while
/// it holds the bow drawn (<see cref="Drawn"/>) and its arrow on the nock, aimed at the <c>rest</c> on its grip (the part of
/// the guard's role; Q83), drawn while the nock follows.
/// </summary>
public static class ItemFigures
{
    /// <summary>The clips a bow is drawn in, each until its marker (null: throughout; GM3-P13): <c>hold-bow</c>, and <c>bow</c> until <c>shoot</c>.</summary>
    public static readonly IReadOnlyDictionary<string, string?> Drawn = new Dictionary<string, string?>(StringComparer.Ordinal)
    {
        ["hold-bow"] = null, ["bow"] = "shoot",
    };

    /// <summary>A bow string's node that follows the drawing hand, where the arrow sits (GM3-P13).</summary>
    public const string Nock = "nock";

    /// <summary>The node of a bow's grip the arrow is aimed at (Q83).</summary>
    public const string Rest = "rest";

    /// <summary>The point of the main part a part of <paramref name="role"/> joins at.</summary>
    public static string JoinOf(string role) => "join." + role;

    /// <summary>The main part's slot of the item's <paramref name="index"/>th rune (from 0): <c>rune.1</c> … <c>rune.4</c>.</summary>
    public static string RuneSlot(int index) => "rune." + (index + 1);

    /// <summary>
    /// The figure of the forged weapon <paramref name="item"/> on <paramref name="socket"/> from <paramref name="tables"/>
    /// and <paramref name="models"/>; an <see cref="ArgumentException"/> naming each part, glyph or table entry it can't
    /// find. A bow in one hand draws with the other.
    /// </summary>
    public static FigureItem Weapon(ForgeTables tables, ForgeWeaponItem item, string socket, ItemModels models)
    {
        var spec = item.Forged?.Spec ?? throw new ArgumentException($"{item.Id}: not a forged weapon (a template has no parts)", nameof(item));
        var problems = new List<string>();
        tables.Materials.TryGetValue(ItemPalettes.Iron, out var iron);
        var made = new List<(string Model, string Role, Render3D.Palette Palette)>();
        foreach (var part in spec.Parts)
        {
            if (part is null)
                continue;
            if (!tables.Shapes.TryGetValue(part.Shape, out var shape))
            {
                problems.Add($"no shape \"{part.Shape}\"");
                continue;
            }
            tables.Makers.TryGetValue(part.Maker, out var maker);
            if (maker is null)
                problems.Add($"no maker \"{part.Maker}\"");
            tables.Materials.TryGetValue(part.Material, out var material);
            if (models.Parts(part.Shape, part.Maker, item.Rarity) is not { } model)
            {
                problems.Add($"no model of the {part.Shape} by {part.Maker} at {item.Rarity}");
                continue;
            }
            made.Add((model, shape.Role, ItemPalettes.Part(material, maker, iron, item.Rarity)));
        }
        if (made.Count == 0 && problems.Count == 0)
            problems.Add("no parts");
        var parts = new List<FigureItemPart>();
        foreach (var (model, role, palette) in made.Skip(1))
            parts.Add(new FigureItemPart(model, JoinOf(role)) { Palette = palette });
        for (var r = 0; r < spec.Runes.Count; r++)
        {
            var id = spec.Runes[r];
            if (!tables.Runes.TryGetValue(id, out var rune))
                problems.Add($"no rune \"{id}\"");
            else if (models.Glyph(id) is not { } glyph)
                problems.Add($"no glyph of the rune \"{id}\"");
            else
                parts.Add(new FigureItemPart(glyph, RuneSlot(r)) { Palette = ItemPalettes.Glyph(rune) });
        }
        var follows = new List<FigureItemFollow>();
        if (item.IsBow && problems.Count == 0)
        {
            // The string's nock follows the drawing hand (the other hand's socket) while the bow is drawn; the arrow on it,
            // aimed at the grip's rest, drawn as long.
            var stringPart = made.FindIndex(1, p => p.Role == "string");
            var grip = made.FindIndex(1, p => p.Role == "guard");
            if (stringPart < 0)
                problems.Add("a bow without a string");
            else
            {
                follows.Add(new FigureItemFollow(stringPart, Nock, OtherHand(socket), Drawn));
                if (models.Arrow is { } arrow)
                    parts.Add(new FigureItemPart(arrow, Nock, stringPart) { Aim = new ItemAim(Math.Max(grip, 0), Rest, ItemAim.Along), WhileFollowed = true });
            }
        }
        if (problems.Count > 0)
            throw new ArgumentException($"{item.Id}: the item's figure can't be made: {string.Join("; ", problems)}", nameof(item));
        return new FigureItem(made[0].Model, socket) { Palette = made[0].Palette, Parts = parts, Follows = follows };
    }

    /// <summary>The socket of the other hand (<c>socket.hand.L</c> for <c>socket.hand.R</c>): a bow's drawing hand; the right hand's for any other socket.</summary>
    public static string OtherHand(string socket) => socket switch
    {
        "socket.hand.R" => "socket.hand.L",
        _ => "socket.hand.R",
    };
}
