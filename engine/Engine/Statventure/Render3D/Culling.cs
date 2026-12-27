using System.Numerics;
using Statventure.Graphics;

namespace Statventure.Render3D;

/// <summary>How much of something lies in a view or a shadow map.</summary>
enum Within
{
    None,
    Part,
    All,
}

/// <summary>
/// What a camera sees (Docs/Renderer-3D.md, "What a view leaves out"): the six planes round it, a few pixels out from the
/// picture's edges, as a feature edge is drawn a pixel and a half wider than its mesh, and a thousandth of the depth buffer's range
/// before and behind. A box wholly beyond one of them can't show in the picture.
/// </summary>
readonly struct ViewVolume
{
    /// <summary>How far past the picture's edges something still counts as seen, in pixels.</summary>
    const float Pixels = 4;

    const float Depth = 1e-3f;

    /// <summary>The planes: a point (x, y, z, 1) is on the seen side where its product with one isn't negative.</summary>
    readonly Vector4 _left, _right, _top, _bottom, _near, _far;

    ViewVolume(Vector4 left, Vector4 right, Vector4 top, Vector4 bottom, Vector4 near, Vector4 far) =>
        (_left, _right, _top, _bottom, _near, _far) = (left, right, top, bottom, near, far);

    /// <summary>What <paramref name="viewProjection"/> (world to clip space, reversed depth) shows in a picture of this size.</summary>
    public static ViewVolume Of(in Matrix4x4 viewProjection, int width, int height)
    {
        var across = Matrix4x4.Transpose(viewProjection);
        Vector4 x = across[0], y = across[1], z = across[2], w = across[3];
        // On the picture −w ≤ x ≤ w, −w ≤ y ≤ w and 0 ≤ z ≤ w, whatever the projection.
        Vector4 sides = w * (1 + 2 * Pixels / width), ends = w * (1 + 2 * Pixels / height);
        return new ViewVolume(sides + x, sides - x, ends + y, ends - y, w * (1 + Depth) - z, z + w * Depth);
    }

    /// <summary>The same as something moved by <paramref name="model"/> has it in its own space.</summary>
    public ViewVolume Through(in Matrix4x4 model)
    {
        var back = Matrix4x4.Transpose(model);
        return new ViewVolume(Vector4.Transform(_left, back), Vector4.Transform(_right, back), Vector4.Transform(_top, back),
            Vector4.Transform(_bottom, back), Vector4.Transform(_near, back), Vector4.Transform(_far, back));
    }

    /// <summary>How much of a box it holds. All: wholly inside every plane; none: wholly beyond one (a box past a corner may still count as part).</summary>
    public Within Holds(in Box box)
    {
        var centre = new Vector4((box.Min + box.Max) / 2, 1);
        var half = new Vector4((box.Max - box.Min) / 2, 0);
        var all = true;
        // Written so that a box without a size to speak of (a bound that is no number) counts as seen.
        return Beyond(_left) || Beyond(_right) || Beyond(_top) || Beyond(_bottom) || Beyond(_near) || Beyond(_far) ? Within.None : all ? Within.All : Within.Part;

        bool Beyond(Vector4 plane)
        {
            float middle = Vector4.Dot(plane, centre), reach = Vector4.Dot(Vector4.Abs(plane), half);
            all &= middle - reach >= 0;
            return middle + reach < 0;
        }
    }
}

/// <summary>
/// What the sun's 16 shadow maps cover, for the buckets of the instances that cast (Docs/Renderer-3D.md, "What a view leaves
/// out"): the area in the light's view, <paramref name="Low"/> to <paramref name="High"/>, and how far a map's shear moves a
/// point across it at most for each unit of its distance from the light's plane.
/// </summary>
readonly record struct ShadowArea(Vector2 Low, Vector2 High, float Shear)
{
    /// <summary>All: a caster in this box can fall into each map; none: into none of them; part: each map has to be asked.</summary>
    public Within Reached(in Box box)
    {
        var shift = new Vector2(Shear * MathF.Max(MathF.Abs(box.Min.Z), MathF.Abs(box.Max.Z)));
        Vector2 min = new(box.Min.X, box.Min.Y), max = new(box.Max.X, box.Max.Y);
        return !Meets(min - shift, max + shift) ? Within.None : Meets(min + shift, max - shift) ? Within.All : Within.Part;
    }

    /// <summary>Whether a box lies in the area whatever map it is seen in, and so everything within it.</summary>
    public bool Holds(in Box box)
    {
        var shift = new Vector2(Shear * MathF.Max(MathF.Abs(box.Min.Z), MathF.Abs(box.Max.Z)));
        Vector2 min = new Vector2(box.Min.X, box.Min.Y) - shift, max = new Vector2(box.Max.X, box.Max.Y) + shift;
        return min.X >= Low.X && min.Y >= Low.Y && max.X <= High.X && max.Y <= High.Y;
    }

    bool Meets(Vector2 min, Vector2 max) => min.X <= High.X && max.X >= Low.X && min.Y <= High.Y && max.Y >= Low.Y;
}
