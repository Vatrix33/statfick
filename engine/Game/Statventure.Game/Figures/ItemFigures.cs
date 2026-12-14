using Statventure.Animation;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Figures;

/// <summary>
/// The models a forged item's figure is made of (GM3 step 18's hook): <see cref="Parts"/> the model, a path in the game's
/// data, of a part by its name in the families (<see cref="PartModelPaths"/>: <c>weapon-parts/longsword/long-blade/elven/rare</c>),
/// or null when there is none; <see cref="Glyph"/> a rune's glyph by the rune's id, or null (step 19's: until then a rune
/// is left out of the figure).
/// </summary>
public sealed record ItemModels(Func<string, string?> Parts, Func<string, string?> Glyph)
{
    /// <summary>The game's: each part's model in its family's pack at <c>models/&lt;name&gt;</c>; no glyphs yet (step 19's).</summary>
    public static ItemModels Game { get; } = new(name => PartModelPaths.Folder + name, _ => null);
}

/// <summary>
/// A forged weapon's figure (GM3 steps 11 and 18; GM3-P11, GM3-P13, Q4, O3; Docs/Game/Arms.md, "The items' model families"):
/// its main part's model on the socket, each other part's model joined at the main part's point named after the part's
/// role (<c>join.guard</c>, <c>join.handle</c>, <c>join.string</c> …), each part's model the one for its shape and maker on
/// the item's weapon type at the item's rarity (<see cref="PartModelPaths.Part"/>; the club's body by its material's
/// kind, Q56), in a palette of its own material's and maker's tones (<see cref="ItemPalettes.Part"/>: a legendary blade
/// with an iron guard has the legendary guard, in iron); each rune's glyph on the main part's slot <c>rune.&lt;n&gt;</c>,
/// glowing in its rune's colour (<see cref="ItemPalettes.Glyph"/>), a rune without a glyph left out (step 19 brings the
/// glyphs and their slots); a bow's string's nock following the drawing hand while it holds the bow drawn
/// (<see cref="Drawn"/>) and its arrow, its limbs' maker's (Q59), on the nock, aimed at the <c>rest</c> on its grip (the
/// part of the guard's role; Q83), drawn while the nock follows; a crossbow's plain bolt at its heft's <c>join.bolt</c>
/// (Q60). A staff or wand is its caster parts' figure (<see cref="Caster"/>).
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

    /// <summary>The point of a crossbow's heft its bolt sits at (Q60).</summary>
    public const string BoltJoin = "join.bolt";

    /// <summary>The point of a staff's or wand's setting its stone sits at.</summary>
    public const string StoneJoin = "join.stone";

    /// <summary>The material and maker of a crossbow's plain bolt (Q60: step 9's, kept as it was): Roundtable's oak, iron-headed.</summary>
    public static readonly (string Material, string Maker) BoltOf = ("oakwood", "roundtable");

    /// <summary>The point of the main part a part of <paramref name="role"/> joins at.</summary>
    public static string JoinOf(string role) => "join." + role;

    /// <summary>The main part's slot of the item's <paramref name="index"/>th rune (from 0): <c>rune.1</c> … <c>rune.4</c>.</summary>
    public static string RuneSlot(int index) => "rune." + (index + 1);

    /// <summary>
    /// The figure of the forged weapon, staff or wand <paramref name="item"/> on <paramref name="socket"/> from
    /// <paramref name="tables"/> and <paramref name="models"/>; an <see cref="ArgumentException"/> naming each part or table
    /// entry it can't find. A bow in one hand draws with the other.
    /// </summary>
    public static FigureItem Weapon(ForgeTables tables, ForgeWeaponItem item, string socket, ItemModels models)
    {
        var spec = item.Forged?.Spec ?? throw new ArgumentException($"{item.Id}: not a forged weapon (a template has no parts)", nameof(item));
        if (tables.Weapons.TryGetValue(spec.Type, out var weapon) && weapon.Caster is not null)
            return Caster(tables, item, socket, models);
        var problems = new List<string>();
        tables.Materials.TryGetValue(ItemPalettes.Iron, out var iron);
        var made = new List<(string Model, string Role, string Maker, Render3D.Palette Palette)>();
        for (var index = 0; index < spec.Parts.Count; index++)
        {
            if (spec.Parts[index] is not { } part)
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
            var kind = index == 0 && PartModelPaths.ByKind.Contains(spec.Type) ? material?.Tones?.Kind ?? "wood" : null;
            var name = PartModelPaths.Part(spec.Type, part.Shape, part.Maker, item.Rarity, kind);
            if (models.Parts(name) is not { } model)
            {
                problems.Add($"no model of the {part.Shape} by {part.Maker} at {item.Rarity} ({name})");
                continue;
            }
            made.Add((model, shape.Role, part.Maker, ItemPalettes.Part(material, maker, iron, item.Rarity)));
        }
        if (made.Count == 0 && problems.Count == 0)
            problems.Add("no parts");
        var parts = new List<FigureItemPart>();
        foreach (var (model, role, _, palette) in made.Skip(1))
            parts.Add(new FigureItemPart(model, JoinOf(role)) { Palette = palette });
        Runes(tables, spec, models, parts, problems);
        var follows = new List<FigureItemFollow>();
        if (PartModelPaths.Crossbows.Contains(spec.Type) && problems.Count == 0)
        {
            // The plain bolt in the stock (Q60), in its own oak and iron.
            var bolt = PartModelPaths.Bolt(spec.Type);
            if (models.Parts(bolt) is not { } boltModel)
                problems.Add($"no model of the bolt ({bolt})");
            else
            {
                tables.Materials.TryGetValue(BoltOf.Material, out var wood);
                tables.Makers.TryGetValue(BoltOf.Maker, out var boltMaker);
                parts.Add(new FigureItemPart(boltModel, BoltJoin) { Palette = ItemPalettes.Part(wood, boltMaker, iron, "common") });
            }
        }
        else if (item.IsBow && problems.Count == 0)
        {
            // The string's nock follows the drawing hand (the other hand's socket) while the bow is drawn; the arrow on it,
            // its limbs' maker's, aimed at the grip's rest, drawn as long.
            var stringPart = made.FindIndex(1, p => p.Role == "string");
            var grip = made.FindIndex(1, p => p.Role == "guard");
            if (stringPart < 0)
                problems.Add("a bow without a string");
            else
            {
                follows.Add(new FigureItemFollow(stringPart, Nock, OtherHand(socket), Drawn));
                var arrowMaker = PartModelPaths.ArrowMaker(made[0].Maker);
                if (models.Parts(PartModelPaths.Arrow(arrowMaker)) is { } arrow)
                {
                    tables.Materials.TryGetValue(PartModelPaths.ArrowWood[arrowMaker], out var wood);
                    tables.Makers.TryGetValue(arrowMaker, out var maker);
                    parts.Add(new FigureItemPart(arrow, Nock, stringPart)
                    {
                        Aim = new ItemAim(Math.Max(grip, 0), Rest, ItemAim.Along), WhileFollowed = true, Palette = ItemPalettes.Part(wood, maker, iron, "common"),
                    });
                }
            }
        }
        if (problems.Count > 0)
            throw new ArgumentException($"{item.Id}: the item's figure can't be made: {string.Join("; ", problems)}", nameof(item));
        return new FigureItem(made[0].Model, socket) { Palette = made[0].Palette, Parts = parts, Follows = follows };
    }

    /// <summary>
    /// A staff's or wand's figure (GM3 step 18; Q45–Q55): its jewel's or gem's setting on the socket, by the setting's maker
    /// for its stone's cut at the stone's tier and the item's rarity (<see cref="PartModelPaths.Setting"/>), in the maker's
    /// palette over iron (<see cref="ItemPalettes.Setting"/>); the stone at the setting's <c>join.stone</c> in its own
    /// colours, glowing by its tier (<see cref="ItemPalettes.Stone"/>); the handle at <c>join.caster-handle</c> in its
    /// material's and maker's (<see cref="ItemPalettes.Handle"/>); the inscription at <c>join.inscription</c>, in its
    /// maker's hand on the handle's surface, in its ink's glow cut into the handle's material
    /// (<see cref="ItemPalettes.Inscription"/>); runes as a weapon's.
    /// </summary>
    public static FigureItem Caster(ForgeTables tables, ForgeWeaponItem item, string socket, ItemModels models)
    {
        var spec = item.Forged?.Spec ?? throw new ArgumentException($"{item.Id}: not a forged staff or wand (a template has no parts)", nameof(item));
        var problems = new List<string>();
        tables.Materials.TryGetValue(ItemPalettes.Iron, out var iron);
        var type = spec.Type;
        ForgePart? Find(Func<ForgeShape?, bool> role) =>
            spec.Parts.FirstOrDefault(p => p is not null && role(tables.Shapes.TryGetValue(p.Shape, out var shape) ? shape : null));
        var jewel = spec.Parts.Count > 0 ? spec.Parts[0] : null;
        var handle = Find(s => s?.Role == "caster-handle");
        var script = Find(s => s?.Role == "inscription");
        string? Model(string name, string what)
        {
            if (models.Parts(name) is { } model)
                return model;
            problems.Add($"no model of the {what} ({name})");
            return null;
        }
        ForgeMaker? Maker(string id)
        {
            if (tables.Makers.TryGetValue(id, out var maker))
                return maker;
            problems.Add($"no maker \"{id}\"");
            return null;
        }
        if (jewel is null || handle is null || script is null)
            throw new ArgumentException($"{item.Id}: the item's figure can't be made: a staff or wand needs its jewel or gem, handle and inscription", nameof(item));
        // The setting and its stone.
        tables.Stones.TryGetValue(jewel.Material, out var stone);
        if (stone is null)
            problems.Add($"no stone \"{jewel.Material}\"");
        else if (stone.Tones is null)
            problems.Add($"the stone \"{jewel.Material}\" has no cut (its tones)");
        var tier = jewel.Tier ?? 0;
        if (tier is < 1 or > 3)
            problems.Add($"the {jewel.Shape}'s tier {tier} isn't 1, 2 or 3");
        string? setting = null, stoneModel = null;
        var settingMaker = Maker(jewel.Maker);
        if (stone?.Tones is { } cut && tier is >= 1 and <= 3)
        {
            setting = Model(PartModelPaths.Setting(type, jewel.Maker, cut.Cut, tier, item.Rarity), $"{jewel.Shape}'s setting by {jewel.Maker}");
            stoneModel = Model(PartModelPaths.Stone(type, jewel.Material, tier), $"stone {jewel.Material}");
        }
        // The handle and the script on it.
        tables.Materials.TryGetValue(handle.Material, out var handleMaterial);
        if (handleMaterial is null)
            problems.Add($"no material \"{handle.Material}\"");
        var handleMaker = Maker(handle.Maker);
        var handleModel = Model(PartModelPaths.Handle(type, handle.Maker, item.Rarity), $"handle by {handle.Maker}");
        tables.Inks.TryGetValue(script.Material, out var ink);
        if (ink is null)
            problems.Add($"no ink \"{script.Material}\"");
        Maker(script.Maker);
        var scriptModel = Model(PartModelPaths.Inscription(type, script.Maker, handle.Maker, item.Rarity), $"inscription by {script.Maker}");
        var parts = new List<FigureItemPart>();
        if (problems.Count == 0)
        {
            parts.Add(new FigureItemPart(stoneModel!, StoneJoin) { Palette = ItemPalettes.Stone(stone, tier) });
            parts.Add(new FigureItemPart(handleModel!, JoinOf("caster-handle")) { Palette = ItemPalettes.Handle(handleMaterial, handleMaker, iron, item.Rarity) });
            parts.Add(new FigureItemPart(scriptModel!, JoinOf("inscription")) { Palette = ItemPalettes.Inscription(ink, handleMaterial, item.Rarity) });
            Runes(tables, spec, models, parts, problems);
        }
        if (problems.Count > 0)
            throw new ArgumentException($"{item.Id}: the item's figure can't be made: {string.Join("; ", problems)}", nameof(item));
        return new FigureItem(setting!, socket) { Palette = ItemPalettes.Setting(settingMaker, iron, item.Rarity), Parts = parts };
    }

    /// <summary>
    /// The runes' glyphs on the main part's slots, each in its rune's colour; a rune the tables haven't is named, a rune
    /// without a glyph left out (the manager's ruling of 2026-12-13, GM3 step 18: the glyphs and their slots are step
    /// 19's).
    /// </summary>
    static void Runes(ForgeTables tables, ForgeSpec spec, ItemModels models, List<FigureItemPart> parts, List<string> problems)
    {
        for (var r = 0; r < spec.Runes.Count; r++)
        {
            var id = spec.Runes[r];
            if (!tables.Runes.TryGetValue(id, out var rune))
                problems.Add($"no rune \"{id}\"");
            else if (models.Glyph(id) is { } glyph)
                parts.Add(new FigureItemPart(glyph, RuneSlot(r)) { Palette = ItemPalettes.Glyph(rune) });
        }
    }

    /// <summary>The socket of the other hand (<c>socket.hand.L</c> for <c>socket.hand.R</c>): a bow's drawing hand; the right hand's for any other socket.</summary>
    public static string OtherHand(string socket) => socket switch
    {
        "socket.hand.R" => "socket.hand.L",
        _ => "socket.hand.R",
    };
}
