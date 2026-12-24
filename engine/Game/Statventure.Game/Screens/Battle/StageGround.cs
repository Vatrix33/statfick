using System.Numerics;
using Statventure.Render3D;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// What the stage has of its own besides the figures (GM5 step C4), made in code: the plain ground they stand on until the
/// regions' stages come (GM10), and the rings under the one whose turn it is and under the target. The old page drew the
/// rings as elements behind its sprites; here elements would lie over the figures' feet.
/// </summary>
static class StageGround
{
    /// <summary>The palette slot of a ring's colour.</summary>
    public const string RingSlot = "ring";

    /// <summary>The old plains' green, between its lightest and its darkest.</summary>
    const string Grass = "#84ab5f";

    /// <summary>How far the ground goes to each side and to the front, metres: past every stage's edges.</summary>
    const float Aside = 40, Front = 20;

    /// <summary>Above the ground, so that a ring isn't in it, metres.</summary>
    const float Lift = .015f;

    const int Segments = 64;

    /// <summary>The ground, as far back as the old stage's (<see cref="BattlePlaces.GroundBack"/>).</summary>
    public static ModelData Plain()
    {
        var back = BattleView.GroundAt(new(0, BattlePlaces.GroundBack), 1, 1).Z;
        return Of("ground", new("grass", Colour(Grass), false) { Hatch = false },
            [new(-Aside, 0, back), new(-Aside, 0, Front), new(Aside, 0, Front), new(Aside, 0, back)], [0, 1, 2, 0, 2, 3]);
    }

    /// <summary>A flat ring on the ground around its origin, between two radii in metres, in one even colour (<see cref="RingSlot"/>).</summary>
    public static ModelData Ring(float inner, float outer)
    {
        var points = new Vector3[Segments * 2];
        var indices = new uint[Segments * 6];
        for (var i = 0; i < Segments; i++)
        {
            var (sin, cos) = MathF.SinCos(i * MathF.Tau / Segments);
            points[i * 2] = new(cos * inner, Lift, sin * inner);
            points[i * 2 + 1] = new(cos * outer, Lift, sin * outer);
            uint a = (uint)i * 2, b = (uint)((i + 1) % Segments) * 2;
            new uint[] { a, b, a + 1, a + 1, b, b + 1 }.CopyTo(indices, i * 6);
        }
        return Of("ring", new(RingSlot, Vector4.One, true) { Unlit = true, Hatch = false }, points, indices);
    }

    static Vector4 Colour(string hex) => Statventure.Render3D.Colors.LinearFromHex(hex);

    static ModelData Of(string name, ModelMaterial material, Vector3[] points, uint[] indices) => new()
    {
        Nodes = [new(name, -1, [], Matrix4x4.Identity, Vector3.Zero, Quaternion.Identity, Vector3.One, 0, -1) { Ink = false }],
        Meshes = [new(name, [new() { Positions = points, Normals = [.. points.Select(_ => Vector3.UnitY)], Indices = indices, Material = 0 }])],
        Materials = [material],
        Skins = [],
        Roots = [0],
    };
}
