using System.Numerics;
using Statventure.Game.Screens.Shops;
using Statventure.Packs;
using Statventure.UI.Dom;

namespace Statventure.Game.Figures;

/// <summary>
/// The cauldron (GM6 step C3; GM6-86, GM6-87): what lies in it floats half sunk in a brew of its colour (<see cref="BrewColours"/>) over
/// a fire, and simmers all the time (GM6-122); with nothing in it, water over a low one. Brewed, it is stirred, what is in it melts, and what was made comes up out of the middle;
/// the flask's own model, so what a mod makes without one isn't seen.
/// </summary>
sealed class PotView(ItemPictures pictures, VirtualFileSystem data, UiDocument document, Func<bool>? moves = null)
    : FixtureView(pictures, data, document, ThingLooks.Cauldron, Frame, margin: 0.045f, moves)
{
    /// <summary>The height of the brew in the pot.</summary>
    const float Level = 1.56f;

    /// <summary>The moment that is shown for all of the brewing where nothing may move: what was made has come up.</summary>
    const double Made = 1;

    /// <summary>What the picture holds: the hearth, and room over the pot for what comes up.</summary>
    static readonly Vector3[] Frame = [.. Enumerable.Range(0, 16).Select(k => new Vector3(1.76f * MathF.Cos(k * MathF.PI / 8), 0, 1.58f * MathF.Sin(k * MathF.PI / 8))), new(0, 2.90f, 0)];

    /// <summary>Where the three things float, and how they are turned.</summary>
    static readonly (float X, float Z, float Turn)[] Floating = [(-0.46f, 0.06f, 24), (0.30f, -0.34f, -20), (0.36f, 0.42f, -40)];

    /// <summary>Where bubbles come up, how large they get, and when; simmering only the first three, over water two.</summary>
    static readonly (float X, float Z, float Size, float Phase)[] Bubbles =
    [
        (-0.10f, 0.62f, 0.62f, 0.10f), (0.66f, 0.10f, 0.50f, 0.45f), (-0.62f, -0.36f, 0.56f, 0.62f), (0.10f, 0.30f, 0.80f, 0.30f), (-0.40f, 0.46f, 0.66f, 0.78f),
        (0.44f, -0.48f, 0.60f, 0.92f), (-0.16f, -0.40f, 0.74f, 0.18f), (0.56f, 0.52f, 0.52f, 0.55f), (-0.74f, 0.14f, 0.44f, 0.36f), (0.16f, -0.72f, 0.46f, 0.70f),
    ];

    static readonly (float X, float Roll)[] Wisps = [(-0.52f, 6), (0.12f, -4), (0.62f, -14)];
    static readonly (float X, float Y, float Size)[] Sparks = [(-0.72f, 0.95f, 0.34f), (0.74f, 0.66f, 0.26f), (0.58f, 1.24f, 0.20f), (-0.60f, 0.42f, 0.18f)];

    PotContents _holds = PotContents.Empty, _brewed = PotContents.Empty;

    /// <summary>How long the pot bubbles (the old one's, <c>old-game/scripts/apothecary.js</c> 262).</summary>
    protected override double Lasts => 1.2;

    protected override bool Simmers => true;

    /// <summary>What is in it; while it brews, what will be once it is done.</summary>
    public void Show(PotContents contents)
    {
        if (contents.Makes == _holds.Makes && contents.In.SequenceEqual(_holds.In))
            return;
        _holds = contents;
        if (At is null)
            Changed();
    }

    public void Brew(PotContents contents)
    {
        _brewed = contents;
        Play();
    }

    string? BrewOf(string id) => Parts.LookOf(id)?.Brew;

    protected override void Fill(Scene scene)
    {
        var (pot, still) = (At is null ? _holds : _brewed, At is not null && Unmoved);
        var t = still ? Made : At;
        // What simmers begins as it stands where nothing may move.
        var (cooks, simmers) = (pot.In.Count > 0 || t is not null, (float)Simmered);
        var works = t is { } now ? Smooth(0, 0.12, now) * (1 - Smooth(Lasts - 0.15, Lasts, now)) : 0;
        var colour = BrewColours.Of([.. pot.In.Select(BrewOf)], pot.Makes is { } makes ? BrewOf(makes) : null);
        var brew = BrewColours.PaletteOf(colour, 0.10f + (pot.In.Count >= Data.Items.AlchemyRecipe.Boxes || t is not null ? 0.10f : 0) + 0.45f * works);
        scene.Add(ThingLooks.Cauldron, Matrix4x4.Identity);
        // It turns as it is stirred, twice round, and heaves.
        var turned = t is { } s ? 2 * 360 * Smooth(0.02, 1.05, s) : 0;
        scene.Add(ThingLooks.Brew, Place(0, t is null ? 0.010f * MathF.Sin(simmers * 2.3f) : 0.045f * works * MathF.Sin((float)t * 26), 0, turn: -turned), brew);
        scene.Add(ThingLooks.Ladle, Place(0, 0, 0, turn: -turned));
        // The fire is high while it works.
        var flickers = t is { } b ? 0.10f * MathF.Sin((float)b * 41) : 0.07f * MathF.Sin(simmers * 8.3f) + 0.05f * MathF.Sin(simmers * 13.7f);
        scene.Add(ThingLooks.Fire, Matrix4x4.CreateScale(1, ((cooks ? 0.62f : 0.40f) + 0.45f * works) * (1 + flickers), 1));
        // Stirred, what is in it goes round and melts away.
        var melts = t is { } m ? Smooth(0.05, 0.55, m) : 0;
        foreach (var (id, (x, z, turn), i) in pot.In.Zip(Floating, Enumerable.Range(0, Floating.Length)))
        {
            var (sin, cos) = MathF.SinCos(-Radians(turned));
            var bobs = t is null ? MathF.Sin(simmers * 1.6f + i * 2.1f) - MathF.Sin(i * 2.1f) : 0;
            if (melts < 1 && Parts.Of(id) is { } thing)
            {
                float middle = (thing.Low.Y + thing.High.Y) / 2, side = new[] { -thing.Low.X, thing.High.X, thing.High.Y - middle }.Max() / Unit;
                scene.Add(id, Matrix4x4.CreateTranslation(0, -(thing.Low.Y + 0.30f * (thing.High.Y - thing.Low.Y)), 0)
                    * Place(x * cos + z * sin, Level + 0.02f * bobs - 0.75f * melts, z * cos - x * sin, 0.40f / side, turn + 2.5f * bobs - turned, tilt: 8));
            }
            if (works < 0.5f)
                scene.Add(ThingLooks.Ripple, Place(x, Level + 0.003f * i, z, 0.98f), brew);
        }
        foreach (var (x, z, size, phase) in t is null ? Bubbles.Take(cooks ? 3 : 2) : Bubbles)
        {
            // It swells, bursts, and leaves a ring.
            var age = (float)(((t ?? 0.21) / 0.34 + phase + simmers / 2.4) % 1);
            if (age < 0.8f)
                scene.Add(ThingLooks.Bubble, Place(x, Level, z, size * (0.35f + 0.65f * MathF.Sqrt(age / 0.8f))), brew);
            else
                scene.Add(ThingLooks.Ripple, Place(x, Level + 0.01f, z, size * (0.7f + 2.4f * (age - 0.8f))), brew);
        }
        foreach (var ((x, roll), k) in Wisps.Take(t is null ? 1 : Wisps.Length).Select((wisp, k) => (wisp, k)))
        {
            // How far it is from where it begins to where it is gone.
            var gone = t is { } v ? 0.15f + 0.8f * (float)((v * 0.9 + k * 0.36) % 1) : (0.402f + simmers * 0.2f) % 1;
            scene.AddFacing(ThingLooks.Steam, new(x, Level + 0.10f + 0.55f * (gone - 0.15f) / 0.8f, -0.62f), ((cooks ? 0.62f : 0.42f) + 0.30f * works) * MathF.Sin(MathF.PI * gone), roll, brew);
        }
        // What was made comes up, turning once, with sparks round it.
        if (t is not { } u || u <= 0.42 || pot.Makes is not { } made)
            return;
        var up = still ? 1 : Smooth(0.42, 0.80, u) + 0.10f * MathF.Sin(MathF.PI * Smooth(0.62, 0.98, u));
        scene.Add(made, Place(0, Level - 0.75f + 1.05f * up, 0.10f, 0.44f, still ? 0 : -80 * (1 - up)));
        var spark = still ? 0.8f : MathF.Sin(MathF.PI * Smooth(0.70, Lasts, u));
        if (spark > 0.02f)
            foreach (var (x, y, size) in Sparks)
                scene.AddFacing(ThingLooks.Spark, new(x, Level + y, 0.1f), size * spark);
    }

    static Matrix4x4 Place(float x, float y, float z, float scale = 1, float turn = 0, float tilt = 0) =>
        Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationX(Radians(tilt)) * Matrix4x4.CreateRotationY(Radians(turn)) * Matrix4x4.CreateTranslation(x * Unit, y * Unit, z * Unit);
}
