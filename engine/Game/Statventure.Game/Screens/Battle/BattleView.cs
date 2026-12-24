using System.Numerics;
using Statventure.Render3D;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// The stage's camera (GM5 step C4; decided long ago: a fixed orthographic view from the side, Docs/Renderer-3D.md): it never
/// moves, as the old stage never did. It looks a little down, so that the old stage's ground, seen from its back to its
/// front, is a real one, and a place on the stage in px (<see cref="BattlePlaces"/>) is a place on that ground in metres
/// and back. The ground's middle line lies at the stage's half height; +X is the stage's right, +Z toward the viewer.
/// </summary>
static class BattleView
{
    /// <summary>How far it looks down, in degrees.</summary>
    public const float Elevation = 16;

    /// <summary>A metre upright at scale 1, in px: the average man (<see cref="Man"/>) is as high as the old drawn human (110.6).</summary>
    public const float Metre = 60;

    /// <summary>The average man's height, metres, with his hair.</summary>
    public const float Man = 1.84f;

    /// <summary>The height of the average man's body, metres, without the head: a fighter's size (<see cref="BattlePlaces.Of"/>) is its body's beside it.</summary>
    public const float ManBody = 1.629f;

    /// <summary>The camera's distance from the middle of the ground, metres: any that holds everything (an orthographic view is the same from all).</summary>
    const float Distance = 40;

    static readonly float Down = MathF.Sin(Elevation * MathF.PI / 180), Up = MathF.Cos(Elevation * MathF.PI / 180);

    /// <summary>The height of the world in view, metres: the same for every size of the stage; a wider one shows more at its sides.</summary>
    public static float Height => BattlePlaces.StageHeight / Metre * Up;

    /// <summary>The camera, for a stage of any size.</summary>
    public static Camera Camera() => new()
    {
        Projection = Projection.Orthographic,
        Position = new Vector3(0, Down, Up) * Distance,
        Target = Vector3.Zero,
        OrthographicHeight = Height,
        Near = 1,
        Far = Distance * 2,
    };

    /// <summary>Puts <paramref name="camera"/> <paramref name="aside"/> of its place, px of a stage <paramref name="height"/> px high; zero: at its place.</summary>
    public static void Look(Camera camera, Vector2 aside, float height)
    {
        var away = height <= 0 ? Vector3.Zero : new Vector3(-aside.X, aside.Y * Up, -aside.Y * Down) * (Height / height);
        (camera.Position, camera.Target) = (new Vector3(0, Down, Up) * Distance + away, away);
    }

    /// <summary>The point of the ground seen at <paramref name="at"/> on a stage <paramref name="width"/> × <paramref name="height"/> (px).</summary>
    public static Vector3 GroundAt(Vector2 at, float width, float height)
    {
        var px = height / Height;
        return new((at.X - width / 2) / px, 0, (at.Y - height / 2) / px / Down);
    }

    /// <summary>Where a point of the world is seen on a stage <paramref name="width"/> × <paramref name="height"/> (px).</summary>
    public static Vector2 SeenAt(Vector3 point, float width, float height)
    {
        var px = height / Height;
        return new(width / 2 + point.X * px, height / 2 + (point.Z * Down - point.Y * Up) * px);
    }

    /// <summary>The scale of a figure whose place has <paramref name="scale"/> on a stage <paramref name="height"/> px high: 1 is its true size.</summary>
    public static float FigureScale(float scale, float height) => scale * BattlePlaces.StageHeight / height;
}
