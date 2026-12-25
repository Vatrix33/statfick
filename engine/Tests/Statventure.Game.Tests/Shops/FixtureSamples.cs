using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Figures;
using Statventure.Game.Settings;
using Statventure.Graphics;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.UI;
using Statventure.UI.Dom;
using Statventure.UI.Style;
using System.Numerics;
using System.Text.RegularExpressions;

namespace Statventure.Game.Tests;

/// <summary>
/// The cauldron and the anvil (GM6 step C3) and the horse carriage, the samples: put together from their models
/// (Tools/Models/things/fixtures.py) as a panel would draw them at a moment, alone and in the shops' real windows. For looking
/// at, not a check, and nothing of the game shows them: <see cref="ThingSamples"/>' settings, and its files' folder.
/// </summary>
public partial class ThingSamples
{
    // ---------- What the pot looks like at a moment ----------

    /// <summary>
    /// The pot: what floats in it, its brew's colour, how far the brewing is (seconds; null: it rests), what comes out of it.
    /// </summary>
    sealed record Brewing(string[] In, string Colour)
    {
        public double? At { get; init; }
        public string? Makes { get; init; }
        /// <summary>Whether the brewing is shown without its movement.</summary>
        public bool Still { get; init; }
    }

    /// <summary>How long the pot bubbles (CauldronPanel).</summary>
    const double Bubbling = 1.2;

    /// <summary>The height of the brew in the pot, and metres to the models' unit (fixtures.py).</summary>
    const float Level = 1.56f, Unit = 0.05f;

    /// <summary>The colour a thing gives the water it lies in: its own.</summary>
    static readonly Dictionary<string, string> Tints = new()
    {
        // What grows.
        ["meadowmint"] = "#5fc27c", ["redcap-berry"] = "#e2343c", ["riverreed"] = "#8aa84a", ["grubroot"] = "#c08a5c", ["oakbark"] = "#8a5a42",
        ["mire-bulb"] = "#b4cc3c", ["dune-thistle"] = "#c46ac0", ["spirit-dew"] = "#a8d8f0", ["satyrs-laurel"] = "#3f8f52", ["nightshade"] = "#4a2f6e",
        ["treant-heartwood"] = "#7a9a48", ["dryad-sap"] = "#f0b03a", ["bogbean"] = "#7a4a5a", ["old-growth-amber"] = "#ffa62a",
        // What blooms or creeps.
        ["frostpine-needle"] = "#6aa8cc", ["glowcap"] = "#8ff0cc", ["stormcap"] = "#5a6cb0", ["sunfruit"] = "#ffc02e", ["jungle-orchid"] = "#ff5fa8",
        ["rime-lotus"] = "#d0e6fa", ["cloudbreak-edelweiss"] = "#f4ecd0", ["moonshade-lily"] = "#6a68c4", ["clearwater-moss"] = "#4a9a8a",
        ["stonebloom-lichen"] = "#a8aca0", ["ember-moss"] = "#d9603a", ["gravecrown-moss"] = "#bcdcb0", ["abyssal-thorn"] = "#8a3cc0", ["heartseed"] = "#c8503c",
        // What comes from beasts and the dead.
        ["griffon-down"] = "#ecd6a8", ["harpy-feather"] = "#a06e4a", ["stormfeather"] = "#7aa4dc", ["wolf-fang"] = "#e4d8c0", ["bear-fat"] = "#f0e0b0",
        ["merfolk-scale"] = "#5cc4c8", ["wyrm-scale"] = "#9a3440", ["siren-pearl"] = "#e0c8ea", ["giant-marrow"] = "#d8485a", ["imp-horn"] = "#8a2c34",
        ["troll-blood"] = "#338054", ["dragon-blood"] = "#ff4a26", ["lamia-venom"] = "#c8e83c", ["bone-dust"] = "#cfc2a8", ["vampire-ash"] = "#4c4456",
        ["phoenix-ash"] = "#ff8a3a",
        // Stone, salt, glass, fire and light.
        ["saltcrust"] = "#f0dcdc", ["warpaint-clay"] = "#b84434", ["glass-sand"] = "#e8c07c", ["thunderglass"] = "#9ad4ff", ["blood-glass"] = "#c02440",
        ["obsidian-flake"] = "#3a3650", ["soulglass-shard"] = "#9ae8f0", ["brimstone-heart"] = "#d4b030", ["sunheart-ember"] = "#ffb43a", ["tomb-myrrh"] = "#a4562c",
        ["elemental-essence"] = "#c8d8ff", ["starfall-dust"] = "#7a86e0",
    };

    const string Water = "#7db9c4";

    static float Smooth(double from, double to, double at)
    {
        var u = (float)Math.Clamp((at - from) / (to - from), 0, 1);
        return u * u * (3 - 2 * u);
    }

    /// <summary>Colours stirred together (their mean in OKLab), and <paramref name="share"/> of the way from the water's.</summary>
    static string Stirred(IReadOnlyList<string> colours, float share = 1)
    {
        var sum = Vector3.Zero;
        foreach (var colour in colours)
            sum += Lab(colour);
        return colours.Count == 0 ? Water : Hex(Vector3.Lerp(Lab(Water), sum / colours.Count, share));
    }

    static Vector3 Lab(string hex)
    {
        var c = Colors.LinearFromHex(hex);
        float l = MathF.Cbrt(0.4122214708f * c.X + 0.5363325363f * c.Y + 0.0514459929f * c.Z), m = MathF.Cbrt(0.2119034982f * c.X + 0.6806995451f * c.Y + 0.1073969566f * c.Z),
            s = MathF.Cbrt(0.0883024619f * c.X + 0.2817188376f * c.Y + 0.6299787005f * c.Z);
        return new(0.2104542553f * l + 0.7936177850f * m - 0.0040720468f * s, 1.9779984951f * l - 2.4285922050f * m + 0.4505937099f * s, 0.0259040371f * l + 0.7827717662f * m - 0.8086757660f * s);
    }

    static string Hex(Vector3 lab)
    {
        float l = lab.X + 0.3963377774f * lab.Y + 0.2158037573f * lab.Z, m = lab.X - 0.1055613458f * lab.Y - 0.0638541728f * lab.Z, s = lab.X - 0.0894841775f * lab.Y - 1.2914855480f * lab.Z;
        (l, m, s) = (l * l * l, m * m * m, s * s * s);
        static int Byte(float v) => (int)MathF.Round(255 * Math.Clamp(v <= 0.0031308f ? 12.92f * v : 1.055f * MathF.Pow(v, 1 / 2.4f) - 0.055f, 0, 1));
        return $"#{Byte(4.0767416621f * l - 3.3077115913f * m + 0.2309699292f * s):x2}{Byte(-1.2684380046f * l + 2.6097574011f * m - 0.3413193965f * s):x2}{Byte(-0.0041960863f * l - 0.7034186147f * m + 1.7076147010f * s):x2}";
    }

    /// <summary>A colour <paramref name="share"/> of the way to another.</summary>
    static string Toward(string from, string to, float share) => Hex(Vector3.Lerp(Lab(from), Lab(to), share));

    /// <summary>The brew's slots in a colour, <paramref name="glow"/> of it as light.</summary>
    static Palette Brew(string colour, float glow)
    {
        PaletteTone Tone(string lit, string shadow, float light)
        {
            var c = Colors.LinearFromHex(colour) * light;
            return new PaletteTone(Colors.LinearFromHex(lit), Colors.LinearFromHex(shadow)) { Band = 0.3f, Glow = light > 0 ? new Vector3(c.X, c.Y, c.Z) : null };
        }
        var (bright, deep) = (Toward(colour, "#fffbe6", 0.5f), Toward(colour, "#2a1c4a", 0.24f));
        var steam = Toward(colour, "#ffffff", 0.80f);
        return new Palette { NewStyle = true }.Set("brew", Tone(colour, Toward(colour, "#2a1c4a", 0.42f), glow)).Set("brew.light", Tone(bright, bright, glow)).Set("brew.deep", Tone(deep, deep, glow / 2))
            .Set("steam", Tone(steam, steam, 0) with { CastsNoShadow = true }).Set("glint", Tone("#ffffff", "#ffffff", 0));
    }

    /// <summary>A model at a place, in its own colours or the brew's.</summary>
    sealed record Part(string Name, Matrix4x4 At, Palette? Palette = null);

    static Matrix4x4 At(float x, float y, float z, float scale = 1, float turn = 0, float tilt = 0, float up = 1) =>
        Matrix4x4.CreateScale(scale, scale * up, scale) * Matrix4x4.CreateRotationX(tilt * MathF.PI / 180) * Matrix4x4.CreateRotationY(turn * MathF.PI / 180) * Matrix4x4.CreateTranslation(x * Unit, y * Unit, z * Unit);

    /// <summary>What faces the viewer of a camera that looks down by <paramref name="pitch"/> degrees.</summary>
    static Matrix4x4 Facing(float x, float y, float z, float scale, float pitch, float roll = 0) =>
        Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationZ(roll * MathF.PI / 180) * Matrix4x4.CreateRotationX(-pitch * MathF.PI / 180) * Matrix4x4.CreateTranslation(x * Unit, y * Unit, z * Unit);

    const float PotPitch = 27;

    /// <summary>Where the three things float: left, right, and in front.</summary>
    static readonly (float X, float Z, float Turn)[] Floating = [(-0.46f, 0.06f, 24), (0.30f, -0.34f, -20), (0.36f, 0.42f, -40)];

    /// <summary>Everything of the pot at its moment.</summary>
    static IEnumerable<Part> PartsOf(Brewing pot, Things things)
    {
        yield return new("cauldron", Matrix4x4.Identity);
        var t = pot.At;
        var works = t is { } now ? Smooth(0, 0.12, now) * (1 - Smooth(Bubbling - 0.15, Bubbling, now)) : 0;
        var full = pot.In.Length >= 3 || t is not null;
        // The brew: it turns as it is stirred, heaves while it works.
        var turned = t is { } s ? 2 * 360 * Smooth(0.02, 1.05, s) : 0;
        var brew = Brew(pot.Colour, 0.10f + 0.10f * (full ? 1 : 0) + 0.45f * works);
        yield return new("cauldron-brew", At(0, 0.045f * works * MathF.Sin((float)(t ?? 0) * 26), 0, turn: -turned), brew);
        yield return new("cauldron-ladle", At(0, 0, 0, turn: -turned));
        // The fire: as soon as there is something to cook, high while it works.
        var fire = pot.In.Length == 0 && t is null ? 0 : 0.62f + 0.45f * works;
        if (fire > 0)
            yield return new("cauldron-fire", At(0, 0, 0, up: fire * (1 + 0.10f * MathF.Sin((float)(t ?? 0) * 41))));
        // What was put in floats half sunk; stirred, it goes round and melts away.
        var melts = t is { } m ? Smooth(0.05, 0.55, m) : 0;
        foreach (var (name, i) in pot.In.Select((name, i) => (name, i)))
        {
            var (x, z, turn) = Floating[i];
            var round = -turned * MathF.PI / 180;
            var (px, pz) = (x * MathF.Cos(round) + z * MathF.Sin(round), z * MathF.Cos(round) - x * MathF.Sin(round));
            if (melts < 1)
            {
                var thing = things.Read(name);
                float low = thing.Points.Min(p => p.Y) / Unit, high = thing.Points.Max(p => p.Y) / Unit, side = thing.Points.Max(p => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y - (low + high) / 2 * Unit))) / Unit;
                var size = 0.40f / side;
                yield return new(name, Matrix4x4.CreateTranslation(0, -(low + 0.30f * (high - low)) * Unit, 0) * At(px, Level - 0.75f * melts, pz, size, turn - turned, 8));
            }
            if (works < 0.5f)
                yield return new("cauldron-ripple", At(x, Level + 0.003f * i, z, 0.98f), brew);
        }
        // Bubbles: a few at rest over the fire, many while it works.
        if (fire > 0)
            foreach (var (k, (x, z, size, phase)) in Bubbles.Select((bubble, k) => (k, bubble)))
            {
                if (k >= (t is null ? 3 : Bubbles.Length))
                    break;
                var age = (float)(((t ?? 0.21) / 0.34 + phase) % 1);
                if (age < 0.8f)
                    yield return new("cauldron-bubble", At(x, Level, z, size * (0.35f + 0.65f * MathF.Sqrt(age / 0.8f))), brew);
                else
                    yield return new("cauldron-ripple", At(x, Level + 0.01f, z, size * (0.7f + 2.4f * (age - 0.8f))), brew);
            }
        // Steam, from the back edge.
        var wisps = fire > 0 ? t is null ? 1 : 3 : 0;
        for (var k = 0; k < wisps; k++)
        {
            var rises = (float)(((t ?? 0.35) * 0.9 + k * 0.36) % 1);
            yield return new("cauldron-steam", Facing(new[] { -0.52f, 0.12f, 0.62f }[k], Level + 0.10f + 0.55f * rises, -0.62f, (0.62f + 0.30f * works) * MathF.Sin(MathF.PI * (0.15f + 0.8f * rises)), PotPitch, new[] { 6, -4, -14 }[k]), brew);
        }
        // What was made comes up out of the middle, turning once, with sparks round it.
        if (t is { } u && pot.Makes is { } potion && u > 0.42)
        {
            var up = pot.Still ? 1 : Smooth(0.42, 0.80, u) + 0.10f * MathF.Sin(MathF.PI * Smooth(0.62, 0.98, u));
            yield return new(potion, At(0, Level - 0.75f + 1.05f * up, 0.10f, 0.44f, pot.Still ? 0 : -80 * (1 - up)));
            var spark = pot.Still ? 0.8f : MathF.Sin(MathF.PI * Smooth(0.70, 1.2, u));
            if (spark > 0.02f)
                foreach (var (x, y, size) in new[] { (-0.72f, 0.95f, 0.34f), (0.74f, 0.66f, 0.26f), (0.58f, 1.24f, 0.20f), (-0.60f, 0.42f, 0.18f) })
                    yield return new("spark", Facing(x, Level + y, 0.1f, size * spark, PotPitch));
        }
    }

    static readonly (float X, float Z, float Size, float Phase)[] Bubbles =
    [
        (-0.10f, 0.62f, 0.62f, 0.10f), (0.66f, 0.10f, 0.50f, 0.45f), (-0.62f, -0.36f, 0.56f, 0.62f), (0.10f, 0.30f, 0.80f, 0.30f), (-0.40f, 0.46f, 0.66f, 0.78f),
        (0.44f, -0.48f, 0.60f, 0.92f), (-0.16f, -0.40f, 0.74f, 0.18f), (0.56f, 0.52f, 0.52f, 0.55f), (-0.74f, 0.14f, 0.44f, 0.36f), (0.16f, -0.72f, 0.46f, 0.70f),
    ];

    // ---------- What the anvil looks like at a moment ----------

    /// <summary>The anvil: the piece that lies on it, if any, and how far the reforging is (seconds; null: it rests). <c>Tailor</c>: her table instead.</summary>
    sealed record Forging(string? Piece = null, double? At = null, bool Tailor = false);

    /// <summary>How long the hammer's two blows and their sparks take.</summary>
    const double Forged = 0.9;
    const float AnvilPitch = 34, Face = 1.62f;
    static readonly double[] Blows = [0.22, 0.54];

    static IEnumerable<Part> PartsOf(Forging anvil)
    {
        yield return new(anvil.Tailor ? "tailor-table" : "anvil", Matrix4x4.Identity);
        if (anvil.At is not { } t)
            yield break;
        // The hammer comes from above on the right, strikes twice and is gone; it turns about its grip.
        var height = t < Blows[0] ? 1 - MathF.Pow((float)(t / Blows[0]), 2.2f)
            : t < Blows[1] ? 0.62f * MathF.Sin(MathF.PI * (float)((t - Blows[0]) / (Blows[1] - Blows[0])))
            : Smooth(Blows[1], Forged, t);
        yield return new("anvil-hammer", Matrix4x4.CreateTranslation(-1.55f * Unit, -0.30f * Unit, 0) * Matrix4x4.CreateRotationZ(-66 * height * MathF.PI / 180)
            * Matrix4x4.CreateRotationY(-24 * MathF.PI / 180) * Matrix4x4.CreateTranslation((0.30f + 1.45f) * Unit, (Face + 0.42f + 0.5f * height) * Unit, 0.66f * Unit));
        // The sparks fly before the hammer's face, seen from where the camera is.
        foreach (var blow in Blows)
        {
            var age = (float)((t - blow) / 0.34);
            if (age is < 0 or >= 1)
                continue;
            for (var k = 0; k < 11; k++)
            {
                var (angle, speed) = (MathF.PI * (0.06f + 0.088f * k), 1.0f + 0.55f * ((k * 7 + 3) % 5) / 4f);
                yield return new("spark", Facing(0.33f + MathF.Cos(angle) * speed * (0.25f + 1.15f * age), Face + 0.30f + MathF.Sin(angle) * speed * (0.2f + 0.95f * age) - 0.55f * age * age, 0.35f,
                    (0.34f - 0.02f * (k % 4)) * (1 - age), AnvilPitch, k * 20));
            }
            if (age < 0.4f)
                yield return new("spark", Facing(0.33f, Face + 0.40f, 0.45f, 1.5f * (1 - age / 0.4f), AnvilPitch, 22));
        }
    }

    /// <summary>A forged weapon's or shield's picture, as the pack shows it.</summary>
    static ItemPicture WeaponPicture(Things things, string id)
    {
        var item = ItemRulesTests.Rules.GetOrUnavailable(id);
        var models = ItemModels.Of(things.Data);
        var tables = ItemRulesTests.Rules.Forge.Tables;
        var (kind, figure) = item.Forge switch
        {
            ForgeWeaponItem weapon => (item.ForgedSpec!.Type.Contains("bow") ? ItemPictureKind.Bow : ItemPictureKind.Weapon,
                item.ForgedSpec.Type is "staff" or "wand" ? ItemFigures.Caster(tables, weapon, "socket.hand.R", models) : ItemFigures.Weapon(tables, weapon, "socket.hand.R", models)),
            ForgeArmorItem shield => (ItemPictureKind.Shield, ItemFigures.Shield(tables, shield, "socket.shield.L", models)),
            _ => throw new ArgumentException(id),
        };
        return new ItemPicture(kind) { Item = figure };
    }

    /// <summary>
    /// A piece of the hero's as it lies on the anvil: the item pictures' own figure of it, its flat up, a weapon along the anvil with its
    /// grip past the heel, a shield on its back; as large beside the anvil as a smith's is.
    /// </summary>
    static List<DrawItem> Laid(Things things, ItemPictures pictures, string id)
    {
        // Its models stay the pictures' as long as they live.
        var picture = WeaponPicture(things, id);
        var scene = pictures.LiveScene(things.Data, picture, ItemPictureSize.Large);
        var made = scene.ItemsAt(0);
        var shieldLike = picture.Kind == ItemPictureKind.Shield;
        // A shield's face looks along the scene's X, its point against Z.
        var (up, fore) = (MathF.Cos(16 * MathF.PI / 180), MathF.Sin(16 * MathF.PI / 180));
        var turn = shieldLike ? new Matrix4x4(0, up, fore, 0, 0, -fore, up, 0, 1, 0, 0, 0, 0, 0, 0, 1) * Matrix4x4.CreateRotationY(-7 * MathF.PI / 180)
            : Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateRotationX(-91 * MathF.PI / 180) * Matrix4x4.CreateRotationY(-7 * MathF.PI / 180);
        Vector3 low = new(float.MaxValue), high = new(float.MinValue);
        foreach (var one in made)
            for (var corner = 0; corner < 8; corner++)
            {
                var (min, max) = one.PosedBounds ?? (one.Mesh.BoundsMin, one.Mesh.BoundsMax);
                var p = Vector3.Transform(new((corner & 1) == 0 ? min.X : max.X, (corner & 2) == 0 ? min.Y : max.Y, (corner & 4) == 0 ? min.Z : max.Z), one.Model * turn);
                (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p));
            }
        // A blade lies on its flat, whatever its guard is thick; the longest reach over the horn, not out of the picture.
        var size = high - low;
        var scale = Math.Clamp(size.X * 4.3f, 2.4f, shieldLike ? 3.0f : 4.7f) * Unit / size.X;
        var (length, thickness) = (size.X * scale / Unit, size.Y * scale / Unit);
        var place = turn * Matrix4x4.CreateTranslation(-(low + high) / 2) * Matrix4x4.CreateScale(scale)
            * Matrix4x4.CreateTranslation((shieldLike ? 0.10f : Math.Min(0.50f, 2.55f - length / 2)) * Unit, (Face + (shieldLike ? thickness / 2 : Math.Min(thickness / 2, 0.09f))) * Unit, 0);
        return [.. made.Select(one => one with { Model = one.Model * place })];
    }

    /// <summary>What the anvil's picture holds; the block it stands on goes down out of it.</summary>
    static readonly Vector3[] AnvilFrame = [new(-2.2f, 1.5f, 0), new(2.6f, 1.5f, 0), new(0, 2.75f, 0), new(0, 0.45f, 1.0f)];

    static StillPicture AnvilPicture(Things things, ItemPictures pictures, Forging anvil) => things.Stills.Show(("anvil", anvil), (width, height, _) =>
        ViewOf(things, PartsOf(anvil), AnvilFrame, anvil.Tailor ? -14 : -18, AnvilPitch, 0.02f, width, height, fine: height < 130, anvil.Piece is { } piece ? Laid(things, pictures, piece) : null));

    // ---------- Pictures of several models ----------

    /// <summary>
    /// The view of parts put together: one figure (one outline), seen from above by <paramref name="pitch"/> degrees after a turn, framed
    /// for <paramref name="frame"/> (points in units), so that nothing jumps from one moment to the next.
    /// </summary>
    static View3D ViewOf(Things things, IEnumerable<Part> parts, IEnumerable<Vector3> frame, float yaw, float pitch, float margin, int width, int height, bool fine, IEnumerable<DrawItem>? also = null)
    {
        var seen = Matrix4x4.CreateRotationY(yaw * MathF.PI / 180) * Matrix4x4.CreateRotationX(pitch * MathF.PI / 180);
        var style = ItemPictureRules.StyleOf(things.Style, fine ? ItemPictureSize.Small : ItemPictureSize.Large);
        if (!fine)
            style = style with { OutlineWidth = 1.7f, InnerWidth = 0.95f, NewStyleGlow = ItemPictureRules.GlowPerOutline * 1.7f };
        var items = new List<DrawItem>();
        var owner = new object();
        foreach (var part in parts)
        {
            var thing = things.Read(part.Name);
            thing.Model.Draw(items, part.At * seen, part.Palette ?? thing.Palette, style, owner: owner, anchor: Vector3.Zero);
        }
        foreach (var item in also ?? [])
            items.Add(item with { Model = item.Model * seen, Group = owner, Anchor = Vector3.Zero });
        var points = frame.Select(p => Vector3.Transform(p * Unit, seen)).ToList();
        return new View3D(things.Device)
        {
            Items = items, Background = null, Sun = ItemPictureRules.Light, Style = style, Camera = ItemPictureRules.CameraFor(points, width, height, margin),
        };
    }

    /// <summary>What the pot's picture holds: its hearth, its rings, and room over it for what comes up.</summary>
    static readonly Vector3[] PotFrame =
    [
        .. Enumerable.Range(0, 16).Select(k => new Vector3(1.76f * MathF.Cos(k * MathF.PI / 8), 0, 1.58f * MathF.Sin(k * MathF.PI / 8))), new(0, 2.90f, 0),
    ];

    static StillPicture PotPicture(Things things, Brewing pot) => things.Stills.Show(("pot", string.Join(' ', pot.In), pot.Colour, pot.At, pot.Makes, pot.Still), (width, height, _) =>
        ViewOf(things, PartsOf(pot, things), PotFrame, 0, PotPitch, 0.045f, width, height, fine: height < 130));

    /// <summary>A picture alone on the game's dark ground.</summary>
    RgbaImage Alone(Things things, IReadOnlyList<(StillPicture Picture, int Width, int Height, string? Label)> pictures, int columns, float scale, string ground = "#101a13") =>
        Boxes(things.Data, [.. pictures.Select(p => (p.Picture, p.Width, p.Height, p.Label))], columns, scale, ground);

    RgbaImage Boxes(VirtualFileSystem data, IReadOnlyList<(StillPicture Picture, int Width, int Height, string? Label)> boxes, int columns, float scale, string ground)
    {
        var body = string.Concat(boxes.Chunk(columns).Select((line, l) => "<div class=line>" + string.Concat(line.Select((box, i) =>
            $"<div class=box><surface id=b{l * columns + i} style='display:block;width:{box.Width}px;height:{box.Height}px'></surface>{(box.Label is { } label ? $"<small>{label}</small>" : "")}</div>")) + "</div>"));
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(4000 * scale, 8000 * scale);
        document.SetZoom(scale, 1);
        document.AddStylesheet($$"""
            html { overflow: hidden; }
            body { margin: 0; background: {{ground}}; color: #d9cbb2; font: 11px/1.25 Lato, sans-serif; }
            #all { display: inline-block; }
            .line { display: flex; }
            .box { text-align: center; }
            .box > small { display: block; font-size: 11px; height: 18px; }
            """, "samples");
        Markup.SetInnerHtml(document.Body, "<div id=all>" + body + "</div>");
        document.Update(0);
        var all = document.GetElementById("all")!.GetBoundingClientRect();
        var (width, height) = ((int)MathF.Ceiling(all.Width * scale), (int)MathF.Ceiling(all.Height * scale));
        document.SetViewport(width, height);
        document.Update(0);
        var views = new SurfaceViews(document);
        for (var i = 0; i < boxes.Count; i++)
            views.Show(document.GetElementById($"b{i}")!, boxes[i].Picture);
        return Paint(document, views, width, height);
    }

    static readonly string[] Three = ["redcap-berry", "troll-blood", "old-growth-amber"];

    /// <summary>The colour of the brew by the rule on the page: water, tinted by each thing; what they are known to make, that potion's; else their murk.</summary>
    static string BrewOf(Things things, string[] with, string? makes) =>
        makes is not null ? things.Lit(makes, "liquid") : Stirred([.. with.Select(name => Tints[name])], with.Length switch { 0 => 0, 1 => 0.62f, 2 => 0.80f, _ => 0.95f });

    static Brewing PotWith(Things things, int count, string? makes = null, double? brewing = null) =>
        new(Three[..count], BrewOf(things, Three[..count], makes)) { Makes = makes, At = brewing };

    [Fact]
    public void Fixtures()
    {
        if (Setting("SAMPLES") is not { } folder || Setting("MODELS") is not { } models || Setting("LOOK") is not null)
            return;
        Directory.CreateDirectory(folder);
        using var data = new VirtualFileSystem([.. Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)]);
        using var things = new Things(gpu.Device, data, models);
        void Save(string name, Func<RgbaImage> made)
        {
            if (Setting("ONLY") is not { } only || Regex.IsMatch(name, only))
                ImageFile.SavePng(Path.Combine(folder, name + ".png"), made());
        }
        using var pictures = new ItemPictures(gpu.Device, () => data);
        const string health = "potion-of-greater-health";
        (Brewing Pot, string Label)[] states =
        [
            (PotWith(things, 0), "Empty"), (PotWith(things, 1), "One thing"), (PotWith(things, 2), "Two"), (PotWith(things, 3), "Three, nothing you know"),
            (PotWith(things, 3, health), "Three, a known recipe"), (PotWith(things, 3, health, 0.3), "Brewing, 0.3 s"), (PotWith(things, 3, health, 0.6), "0.6 s"), (PotWith(things, 3, health, 1.0), "1.0 s: brewed"),
        ];
        foreach (var height in new[] { 210, 160, 108 })
            Save($"pot-{height}", () => Alone(things, [.. states.Select(state => (PotPicture(things, state.Pot), Math.Min(360, height * 12 / 7), height, (string?)state.Label))], 4, height == 210 ? 1.5f : 2));
        for (var frame = 0; frame < 36; frame++)
        {
            var at = frame / 24.0;
            Save($"brewing-{frame:00}", () => Alone(things, [(PotPicture(things, at < Bubbling ? PotWith(things, 3, health, at) : PotWith(things, 0)), 360, 210, null)], 1, 1.5f));
        }

        // What the brew's colour goes by: the known recipe or else what lies in it; always green; only what lies in it.
        string[] mana = ["spirit-dew", "clearwater-moss", "riverreed"], thorn = ["meadowmint", "imp-horn", "old-growth-amber"];
        const string blue = "potion-of-lesser-mana", green = "#5aa85a";
        foreach (var (name, colours) in new[] { ("a", new[] { BrewOf(things, Three, health), BrewOf(things, mana, blue), BrewOf(things, thorn, null) }), ("b", [green, green, green]),
                     ("c", [BrewOf(things, Three, null), BrewOf(things, mana, null), BrewOf(things, thorn, null)]) })
            Save($"colours-{name}", () => Alone(things, [.. colours.Zip(["Health, known", "Mana, known", "Nothing you know"], (colour, label) => (PotPicture(things, new([], colour) { At = 0.45 }), 210, 160, (string?)label))], 3, 2));
        foreach (var name in new[] { "horse-carriage", "horse-carriage-alone" })
        {
            Save($"small-{name}", () => Sheet(things, data, [Row(name), Pack(name), Pot(name)], 3, 2, gap: 0));
            Save($"turn-{name}", () => Sheet(things, data, [.. Enumerable.Range(0, 31).Select(step => Large(name, 220, 128, 2 * step - 30))], 1, 1.5f, gap: 0));
        }

        string sword = ShopWindow.Forged("longsword", 11), axe = ShopWindow.Forged("greataxe", 2);
        (Forging Anvil, string Label)[] forging =
        [
            (new(), "Empty"), (new(sword), "A longsword"), (new(axe), "A greataxe"), (new(ShopWindow.Forged("kite-shield", 2)), "A shield"), (new(ShopWindow.Bow), "A bow"),
            (new(sword, 0.12), "Reforged, 0.12 s"), (new(sword, 0.22), "0.22 s: the blow"), (new(sword, 0.42), "0.42 s"), (new(sword, 0.54), "0.54 s: the second"), (new(Tailor: true), "At the Tailor's"),
        ];
        foreach (var (width, height) in new[] { (160, 88), (320, 150) })
            Save($"anvil-{width}", () => Alone(things, [.. forging.Select(state => (AnvilPicture(things, pictures, state.Anvil), width, height, (string?)state.Label))], 5, width == 160 ? 2 : 1.4f, "#17110d"));
        for (var frame = 0; frame < 30; frame++)
        {
            var at = frame / 24.0;
            Save($"forging-{frame:00}", () => Alone(things, [(AnvilPicture(things, pictures, new(sword, at < Forged ? at : null)), 320, 150, null)], 1, 1.6f, "#17110d"));
        }
        ShopFixtures(things, pictures, Save, states[5].Pot);
    }

    /// <summary>The cauldron, the anvil and the carriage in the game's own windows.</summary>
    void ShopFixtures(Things things, ItemPictures pictures, Action<string, Func<RgbaImage>> save, Brewing brewing)
    {
        RgbaImage Shop(int width, int height, float scale, Action<ShopWindow> act, Action<ShopWindow, SurfaceViews> show, string? sheet = null)
        {
            var hero = ShopWindow.Hero([.. ShopWindow.Arms, ShopWindow.Robe, .. Three.SelectMany(name => Enumerable.Repeat(Herb(name), 3)), .. Enumerable.Repeat(Herb("meadowmint"), 4)], purse: (75, 40, 60));
            using var w = new ShopWindow(width, height, scale, GameTheme.Dark, hero);
            var surfaces = new SurfaceViews(w.Document);
            var shown = new SampleViews(things, surfaces);
            w.Screen.Views = shown;
            w.Apothecary.Views = shown;
            if (sheet is not null)
                w.Document.AddStylesheet(sheet, "samples");
            act(w);
            show(w, surfaces);
            w.H.Wait(1);
            show(w, surfaces);
            return Paint(w.Document, surfaces, (int)(width * scale), (int)(height * scale), w.H.Image);
        }

        // The pot: a surface in the drawing's place. Its words lie over it as they do now, or beside it.
        const string over = """
            .cauldron-pot { width: 100%; height: 100%; }
            [data-cauldron-brewed] { display: none; }
            """, beside = """
            .cauldron-pot { position: relative; inset: auto; width: 100%; height: 100%; margin: 0; }
            .cauldron-body { grid-template: minmax(0, 1fr) / minmax(0, 1.5fr) minmax(0, 1fr); gap: 10px; width: min(100%, 520px); }
            .cauldron-result { position: static; transform: none; justify-self: start; justify-items: start; text-align: start; background: none; }
            [data-cauldron-brewed] { display: none; }
            """;
        RgbaImage Brew(int width, int height, float scale, string sheet, Func<Things, Brewing> pot, int things_, bool known) => Shop(width, height, scale, w =>
        {
            w.Towns.Learned = known ? [Flask("potion-of-greater-health")] : [];
            w.OpenApothecary("brewing");
            foreach (var herb in Three[..things_])
                w.Press($"[data-cauldron-add=\"{Herb(herb)}\"]");
        }, (w, surfaces) =>
        {
            var body = w.Q(".cauldron-body");
            if (body.ElementChildren.First() is { Tag: "svg" } drawing)
            {
                var surface = body.Append("surface", "cauldron-pot");
                body.InsertBefore(surface, drawing);
                drawing.Remove();
            }
            surfaces.Show(body.ElementChildren.First(), PotPicture(things, pot(things)));
        }, sheet);
        const string health = "potion-of-greater-health";
        foreach (var (name, sheet) in new[] { ("over", over), ("beside", beside) })
        {
            save($"brew-{name}", () => Brew(1440, 900, 1, sheet, t => PotWith(t, 3, health), 3, true));
            save($"brew-{name}-820", () => Brew(820, 600, 1.25f, sheet, t => PotWith(t, 3, health), 3, true));
            save($"brew-{name}-unknown", () => Brew(1000, 720, 1, sheet, t => PotWith(t, 3), 3, false));
            save($"brew-{name}-one", () => Brew(1000, 720, 1, sheet, t => PotWith(t, 1), 1, false));
            save($"brew-{name}-empty", () => Brew(1000, 720, 1, sheet, t => PotWith(t, 0), 0, false));
            save($"brew-{name}-made", () => Brew(1000, 720, 1, sheet, t => PotWith(t, 0) with { At = 1.0, Makes = health, Colour = BrewOf(t, [], health) }, 0, false));
        }

        // The anvil in its box as it is, and a wide one.
        const string wide = ".reforge-anvil-art { width: 100%; max-width: 420px; height: 150px; } @media (max-height: 700px) { .reforge-anvil-art { height: 88px; } }";
        RgbaImage Reforge(int width, int height, float scale, string? sheet, string? piece, string shop = "blacksmith", bool table = false) => Shop(width, height, scale, w =>
        {
            w.Open(shop, "reforge");
            w.Press("[data-reforge-slot]");
            if (piece is not null)
            {
                w.Press($"[data-reforge-piece=\"player|{piece}|spare\"]");
                w.Press("[data-reforge-part=\"1\"]");
            }
        }, (w, surfaces) => surfaces.Show(w.Q(".reforge-anvil-art"), AnvilPicture(things, pictures, new(table ? null : piece, Tailor: table))), sheet);
        var sword = ShopWindow.Forged("longsword", 11);
        foreach (var (name, sheet) in new[] { ("small", (string?)null), ("wide", wide) })
        {
            save($"reforge-{name}", () => Reforge(1440, 900, 1, sheet, sword));
            save($"reforge-{name}-empty", () => Reforge(1440, 900, 1, sheet, null));
            save($"reforge-{name}-820", () => Reforge(820, 600, 1.25f, sheet, sword));
        }
        save("reforge-tailor", () => Reforge(1440, 900, 1, wide, null, "tailor", table: true));
        save("reforge-tailor-anvil", () => Reforge(1440, 900, 1, wide, null, "tailor"));

        // The carriage: its row, with details or without.
        RgbaImage Store(string model, bool owned, bool details, int width = 1200, int height = 900) => Shop(width, height, 1.25f, w =>
        {
            w.Towns.Carriage = new ShopWindow.Horse { Owned = owned };
            w.Stock(ShopKind.General, (Flask("spring-trap"), 3), (Flask("gravity-well"), 1), (Flask("camping-supplies"), 4));
            w.Open("general");
            if (!details)
                w.H.Move(w.H.Middle(w.Q($"[data-shop-entry=\"{Flask("camping-supplies")}\"]")));
        }, (w, surfaces) =>
        {
            surfaces.Show(w.Q(".shop-carriage-row .shop-row-view"), things.Picture(model, ItemPictureSize.Small));
            if (!details)
                return;
            if (w.S.Find("#carriage-view") is null)
            {
                Markup.SetInnerHtml(w.Q("#shop-detail"), $"""
                    <p class="shop-detail-note">{(owned ? "Owned" : "Price 5 Platinum")}</p><div class="forged-art goods-art" aria-hidden="true"><surface class="item-art-view is-goods" id="carriage-view"></surface></div>
                    <div class="spell-detail item-detail"><div class="spell-detail-heading"><div><p class="eyebrow">TRANSPORT</p><h3>Horse Carriage</h3></div></div>
                    <div class="spell-badges"><span>Transport</span><span>Bought once</span></div>
                    <p>Twice as fast on roads, half again as fast on open land</p>
                    <div class="spell-detail-cost"><span>Shop price</span><strong>5 Platinum</strong></div>
                    <div class="spell-description"><p>A covered wagon and the horse that draws it. You switch to it on the map.</p></div></div>
                    """);
                foreach (var row in w.Document.Root.Descendants().Where(e => e.HasClass("shop-row")))
                    row.ToggleClass("is-previewed", row.HasClass("shop-carriage-row"));
                w.H.Frame();
            }
            surfaces.Show(w.Q("#carriage-view"), things.Picture(model, ItemPictureSize.Large));
        });
        save("store-details", () => Store("horse-carriage", owned: false, details: true));
        save("store-owned", () => Store("horse-carriage", owned: true, details: false));
        save("store-alone", () => Store("horse-carriage-alone", owned: false, details: true));
    }
}
