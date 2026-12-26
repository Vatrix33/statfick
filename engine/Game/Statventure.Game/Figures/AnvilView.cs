using System.Numerics;
using Statventure.Core;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.UI.Dom;

namespace Statventure.Game.Figures;

/// <summary>
/// The anvil (GM6 step C3; GM6-88 to GM6-91) with the weapon or the shield on it that is being reforged, as the pack shows it: put
/// together of its own parts. Armour stands beside it, worn by the plain mannequin the pack's details have, on a low stand (GM6-125).
/// Reforged, the hammer strikes twice, and sparks fly. At the Tailor's her table stands there instead, with nothing of the hero's on it.
/// </summary>
sealed class AnvilView(ItemPictures pictures, VirtualFileSystem data, UiDocument document, bool table, Func<bool>? moves = null)
    : FixtureView(pictures, data, document, table ? ThingLooks.Table : ThingLooks.Anvil, Frame, margin: 0.02f, moves)
{
    /// <summary>What the picture holds; the block the anvil stands on goes down out of it.</summary>
    static readonly Vector3[] Frame = [new(-2.2f, 1.5f, 0), new(2.6f, 1.5f, 0), new(0, 2.75f, 0), new(0, 0.45f, 1.0f)];

    /// <summary>The height of the anvil's face, and where on it the hammer strikes.</summary>
    const float Face = 1.62f, Struck = 0.33f;

    /// <summary>Where the armour's stand is, its top's middle; and how large the armour is on it: whole in the picture, however tall its helmet.</summary>
    static readonly Vector3 Stands = new(3.05f, 0.78f, 0.35f);
    const float WornAt = 1.36f;

    /// <summary>When the hammer strikes, and how long each blow's sparks fly, in seconds.</summary>
    static readonly double[] Blows = [0.22, 0.54];
    const double Sparks = 0.34;

    GameItem? _piece;
    IReadOnlyList<DrawItem> _laid = [];
    ItemScene? _scene;
    bool _stands;

    /// <summary>Whether it is the Tailor's table.</summary>
    public bool Table => table;

    /// <summary>What was laid on it (armour: put beside it), and what of it can be shown.</summary>
    internal GameItem? Piece => _piece;
    internal IReadOnlyList<DrawItem> Laid => _laid;

    protected override double Lasts => 0.9;

    /// <summary>What lies on it, or stands beside it.</summary>
    /// <param name="hero">The hero's look: armour is worn by the mannequin of that sex and build (none: the average man's).</param>
    public void Show(GameItem? piece, ForgeTables tables, LookHero? hero = null)
    {
        if (piece?.Id == _piece?.Id)
            return;
        _piece = piece;
        _scene?.Dispose();
        (_scene, _laid) = (null, []);
        Changed();
        if (piece is null || PictureOf(piece, tables, hero) is not { } picture)
            return;
        try
        {
            _stands = picture.Kind == ItemPictureKind.Armour;
            _scene = Pictures.LiveScene(Files, picture, ItemPictureSize.Large);
            _laid = _stands ? Standing(_scene.ItemsAt(0)) : Lying(_scene.ItemsAt(0), shield: picture.Kind == ItemPictureKind.Shield);
        }
        catch (Exception problem) when (ItemPictures.CantBeMade(problem))
        {
            Log.Warning("Items", $"{piece.Name} can't be shown on the anvil ({problem.Message})");
        }
    }

    ItemPicture? PictureOf(GameItem piece, ForgeTables tables, LookHero? hero)
    {
        const string hand = "socket.hand.R", arm = "socket.shield.L"; // Neither is used: it is in nobody's hand.
        try
        {
            return piece.Forge switch
            {
                ForgeWeaponItem weapon => new(ItemPictureKind.Weapon) { Item = ItemFigures.Weapon(tables, weapon, hand, ItemModels.Of(Files)) },
                ForgeArmorItem shield when piece.Type == "shield" => new(ItemPictureKind.Shield) { Item = ItemFigures.Shield(tables, shield, arm, ItemModels.Of(Files)) },
                ForgeArmorItem armour => Worn(armour),
                _ => null,
            };

            ItemPicture Worn(ForgeArmorItem armour)
            {
                var mannequin = ItemPictures.MannequinOf(Files, hero);
                return new(ItemPictureKind.Armour)
                {
                    Mannequin = mannequin,
                    Garments = [.. ItemFigures.Armour(tables, armour, mannequin[(mannequin.LastIndexOf('/') + 1)..], ItemModels.Of(Files)).Select(one => (one.Model, (Palette?)one.Palette))],
                };
            }
        }
        catch (ArgumentException problem)
        {
            Log.Warning("Items", $"{piece.Name} can't be shown on the anvil ({problem.Message})");
            return null;
        }
    }

    /// <summary>Armour on its stand, facing the viewer, turned a little toward the anvil.</summary>
    List<DrawItem> Standing(List<DrawItem> worn)
    {
        const float turned = -14;
        var place = Matrix4x4.CreateScale(WornAt * Unit) * Matrix4x4.CreateRotationY(Radians(turned) - Turned) * Matrix4x4.CreateTranslation(Stands * Unit);
        return [.. worn.Select(one => one with { Model = one.Model * place })];
    }

    /// <summary>
    /// A piece as it lies there: a weapon on its flat along the anvil, its grip past the heel and the longest reaching over the horn; a
    /// shield on its back, its face a little toward the viewer. Large or small, it is about as large beside the anvil as a smith's.
    /// </summary>
    /// <param name="made">The piece's picture, facing the viewer.</param>
    static List<DrawItem> Lying(List<DrawItem> made, bool shield)
    {
        const float askew = -7, tilt = 16;
        var (up, fore) = (MathF.Cos(Radians(tilt)), MathF.Sin(Radians(tilt)));
        // A shield's face looks along the picture's X, its point against Z.
        var turn = (shield ? new Matrix4x4(0, up, fore, 0, 0, -fore, up, 0, 1, 0, 0, 0, 0, 0, 0, 1) : Matrix4x4.CreateRotationY(MathF.PI) * Matrix4x4.CreateRotationX(Radians(-91)))
            * Matrix4x4.CreateRotationY(Radians(askew));
        Vector3 low = new(float.MaxValue), high = new(float.MinValue);
        foreach (var one in made)
            for (var corner = 0; corner < 8; corner++)
            {
                var (min, max) = one.PosedBounds ?? (one.Mesh.BoundsMin, one.Mesh.BoundsMax);
                var p = Vector3.Transform(new((corner & 1) == 0 ? min.X : max.X, (corner & 2) == 0 ? min.Y : max.Y, (corner & 4) == 0 ? min.Z : max.Z), one.Model * turn);
                (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p));
            }
        var size = high - low;
        var scale = Math.Clamp(size.X * 4.3f, 2.4f, shield ? 3.0f : 4.7f) * Unit / size.X;
        var (length, thickness) = (size.X * scale / Unit, size.Y * scale / Unit);
        // A blade lies on its flat, however thick its guard is.
        var place = turn * Matrix4x4.CreateTranslation(-(low + high) / 2) * Matrix4x4.CreateScale(scale)
            * Matrix4x4.CreateTranslation(new Vector3(shield ? 0.10f : Math.Min(0.50f, 2.55f - length / 2), Face + (shield ? thickness / 2 : Math.Min(thickness / 2, 0.09f)), 0) * Unit);
        return [.. made.Select(one => one with { Model = one.Model * place })];
    }

    public void Strike()
    {
        if (!table && !Unmoved)
            Play();
    }

    protected override void Fill(Scene scene)
    {
        scene.Add(table ? ThingLooks.Table : ThingLooks.Anvil, Matrix4x4.Identity);
        if (_stands && _laid.Count > 0)
            scene.Add(ThingLooks.Stand, Matrix4x4.CreateTranslation(Stands * Unit));
        scene.Add(_laid);
        if (At is not { } t || Unmoved)
            return;
        // The hammer comes from above on the right, turning about its grip, strikes twice and is gone.
        var height = t < Blows[0] ? 1 - MathF.Pow((float)(t / Blows[0]), 2.2f)
            : t < Blows[1] ? 0.62f * MathF.Sin(MathF.PI * (float)((t - Blows[0]) / (Blows[1] - Blows[0])))
            : Smooth(Blows[1], Lasts, t);
        scene.Add(ThingLooks.Hammer, Matrix4x4.CreateTranslation(-1.55f * Unit, -0.30f * Unit, 0) * Matrix4x4.CreateRotationZ(Radians(-66 * height)) * Matrix4x4.CreateRotationY(Radians(-24))
            * Matrix4x4.CreateTranslation(new Vector3(1.75f, Face + 0.42f + 0.5f * height, 0.66f) * Unit));
        foreach (var blow in Blows)
        {
            var age = (float)((t - blow) / Sparks);
            if (age is < 0 or >= 1)
                continue;
            // They fly up and to both sides, before the hammer's face, and fall.
            const int count = 11;
            for (var k = 0; k < count; k++)
            {
                var (sin, cos) = MathF.SinCos(MathF.PI * (0.06f + 0.088f * k));
                var speed = 1.0f + 0.55f * ((k * 7 + 3) % 5) / 4f;
                scene.AddFacing(ThingLooks.Spark, new(Struck + cos * speed * (0.25f + 1.15f * age), Face + 0.30f + sin * speed * (0.2f + 0.95f * age) - 0.55f * age * age, 0.35f),
                    (0.34f - 0.02f * (k % 4)) * (1 - age), roll: k * 20);
            }
            // The flash of the blow itself.
            if (age < 0.4f)
                scene.AddFacing(ThingLooks.Spark, new(Struck, Face + 0.40f, 0.45f), 1.5f * (1 - age / 0.4f), roll: 22);
        }
    }

    public override void Dispose()
    {
        _scene?.Dispose();
        base.Dispose();
    }
}
