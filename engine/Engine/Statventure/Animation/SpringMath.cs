// The vector, quaternion and matrix formulas of this file are three.js's (https://github.com/mrdoob/three.js at r187, the
// npm package three 0.187.0 the springs' reference runs on, Tools/SpringReference/package-lock.json: src/math/Vector3.js,
// Quaternion.js and Matrix4.js), in three.js's order of operations (GM3-P58; Docs/Animation.md, "Spring bones"). three.js's
// licence, as its LICENSE at r187 gives it:
//
// The MIT License
//
// Copyright © 2010-2026 three.js authors
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

using System.Numerics;

namespace Statventure.Animation;

// The springs' numbers (Docs/Animation.md, "Spring bones"): double precision with only + − × ÷ and √, so a step gives the same
// bytes on every machine (no System.Numerics, whose float code may fuse a multiply and an add where the CPU can). The
// formulas are three.js's (Vector3, Quaternion, Matrix4: the reference three-vrm runs on), in its order of operations.

/// <summary>A point or a direction in double precision.</summary>
public readonly record struct DVector3(double X, double Y, double Z)
{
    public static readonly DVector3 Zero = new(0, 0, 0);

    public static DVector3 operator +(DVector3 a, DVector3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static DVector3 operator -(DVector3 a, DVector3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static DVector3 operator -(DVector3 a) => new(-a.X, -a.Y, -a.Z);
    public static DVector3 operator *(DVector3 a, double s) => new(a.X * s, a.Y * s, a.Z * s);

    public double Dot(DVector3 b) => X * b.X + Y * b.Y + Z * b.Z;
    public double LengthSquared => X * X + Y * Y + Z * Z;
    public double Length => Math.Sqrt(LengthSquared);

    /// <summary>Of length 1 (times the reciprocal of its length, as three.js divides); unchanged when it is 0.</summary>
    public DVector3 Normalized()
    {
        var length = Length;
        return this * (1 / (length == 0 ? 1 : length));
    }

    /// <summary>This plus <paramref name="b"/> times <paramref name="t"/> of the way.</summary>
    public DVector3 Lerp(DVector3 b, double t) => new(X + (b.X - X) * t, Y + (b.Y - Y) * t, Z + (b.Z - Z) * t);

    public static DVector3 From(Vector3 v) => new(v.X, v.Y, v.Z);
    public Vector3 ToSingle() => new((float)X, (float)Y, (float)Z);
    public bool IsFinite => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z);
}

/// <summary>A rotation in double precision (x, y, z, w; Hamilton's product as three.js's <c>multiplyQuaternions</c>).</summary>
public readonly record struct DQuaternion(double X, double Y, double Z, double W)
{
    public static readonly DQuaternion Identity = new(0, 0, 0, 1);

    /// <summary>The product a·b: <paramref name="b"/>'s turn first, then <paramref name="a"/>'s.</summary>
    public static DQuaternion operator *(DQuaternion a, DQuaternion b) => new(
        a.X * b.W + a.W * b.X + a.Y * b.Z - a.Z * b.Y,
        a.Y * b.W + a.W * b.Y + a.Z * b.X - a.X * b.Z,
        a.Z * b.W + a.W * b.Z + a.X * b.Y - a.Y * b.X,
        a.W * b.W - a.X * b.X - a.Y * b.Y - a.Z * b.Z);

    public double Dot(DQuaternion b) => X * b.X + Y * b.Y + Z * b.Z + W * b.W;
    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z + W * W);

    /// <summary>Of length 1 (three.js: times the reciprocal of its length; the identity when it is 0).</summary>
    public DQuaternion Normalized()
    {
        var length = Length;
        if (length == 0)
            return Identity;
        length = 1 / length;
        return new(X * length, Y * length, Z * length, W * length);
    }

    /// <summary>
    /// The shortest turn of the unit vector <paramref name="from"/> onto the unit vector <paramref name="to"/> (three.js
    /// 0.187's <c>setFromUnitVectors</c>, then normalised): half-way quaternion by the cross product; vectors opposite to
    /// within its 1e-8 turn about an axis across <paramref name="from"/>.
    /// </summary>
    public static DQuaternion FromTo(DVector3 from, DVector3 to)
    {
        var r = from.Dot(to) + 1;
        DQuaternion q;
        if (r < 1e-8)
            q = Math.Abs(from.X) > Math.Abs(from.Z) ? new(-from.Y, from.X, 0, 0) : new(0, -from.Z, from.Y, 0);
        else
            q = new(from.Y * to.Z - from.Z * to.Y, from.Z * to.X - from.X * to.Z, from.X * to.Y - from.Y * to.X, r);
        return q.Normalized();
    }

    /// <summary>The normalised mix toward <paramref name="b"/> by <paramref name="t"/>, the short way (a turn's blend between two steps).</summary>
    public DQuaternion Nlerp(DQuaternion b, double t)
    {
        if (Dot(b) < 0)
            b = new(-b.X, -b.Y, -b.Z, -b.W);
        return new DQuaternion(X + (b.X - X) * t, Y + (b.Y - Y) * t, Z + (b.Z - Z) * t, W + (b.W - W) * t).Normalized();
    }

    /// <summary>The inverse of a unit quaternion (three.js's <c>invert</c>: the conjugate).</summary>
    public DQuaternion Conjugate => new(-X, -Y, -Z, W);

    /// <summary>
    /// <paramref name="v"/> turned by this unit quaternion (three.js's <c>Vector3.applyQuaternion</c>, in its order: t = 2 q×v,
    /// then v + w·t + q×t).
    /// </summary>
    public DVector3 Rotate(DVector3 v)
    {
        var tx = 2 * (Y * v.Z - Z * v.Y);
        var ty = 2 * (Z * v.X - X * v.Z);
        var tz = 2 * (X * v.Y - Y * v.X);
        return new(v.X + W * tx + Y * tz - Z * ty, v.Y + W * ty + Z * tx - X * tz, v.Z + W * tz + X * ty - Y * tx);
    }

    public static DQuaternion From(Quaternion q) => new(q.X, q.Y, q.Z, q.W);
    public Quaternion ToSingle() => new((float)X, (float)Y, (float)Z, (float)W);
}

/// <summary>The springs' functions beyond the four operations and √, in them alone (the same bits on every machine).</summary>
public static class SpringMath
{
    /// <summary>
    /// The cosine of <paramref name="radians"/> from 0 to π (a limit's angle, taken once at load; GM3-P47) by + − × ÷
    /// alone, so it doesn't hang on the C runtime's cosine (glibc's and Windows' may differ in the last bit): up to π/2 by
    /// its series to the 26th power (nested; its terms far under a double's last bit there), past it as −cos(π − x), π − x
    /// taken in two parts (π's double and the rest, 1.2246467991473532e-16: exact for an angle past π/2). Within 4.5e-16
    /// of the true cosine; 1 at 0, −1 at π.
    /// </summary>
    public static double Cos(double radians)
    {
        if (!(radians >= 0 && radians <= Math.PI))
            throw new ArgumentOutOfRangeException(nameof(radians), radians, "from 0 to π");
        var past = radians > Math.PI / 2;
        var x = past ? (Math.PI - radians) + 1.2246467991473532e-16 : radians;
        var square = x * x;
        var cosine = 1.0;
        for (var k = 13; k >= 1; k--)
            cosine = 1 - square / ((2 * k - 1) * (2 * k)) * cosine;
        return past ? -cosine : cosine;
    }
}

/// <summary>
/// An affine transform in double precision: a point p goes to <see cref="X"/>·p.x + <see cref="Y"/>·p.y + <see cref="Z"/>·p.z
/// + <see cref="T"/> (the columns of three.js's <c>Matrix4</c>, whose last row is 0, 0, 0, 1).
/// </summary>
public readonly record struct DAffine(DVector3 X, DVector3 Y, DVector3 Z, DVector3 T)
{
    public static readonly DAffine Identity = new(new(1, 0, 0), new(0, 1, 0), new(0, 0, 1), DVector3.Zero);

    /// <summary>Where the transform puts the point <paramref name="p"/> (three.js's <c>applyMatrix4</c> on an affine matrix).</summary>
    public DVector3 Point(DVector3 p) => new(
        X.X * p.X + Y.X * p.Y + Z.X * p.Z + T.X,
        X.Y * p.X + Y.Y * p.Y + Z.Y * p.Z + T.Y,
        X.Z * p.X + Y.Z * p.Y + Z.Z * p.Z + T.Z);

    /// <summary>Where the transform turns and scales the direction <paramref name="v"/> (no translation).</summary>
    public DVector3 Linear(DVector3 v) => new(
        X.X * v.X + Y.X * v.Y + Z.X * v.Z,
        X.Y * v.X + Y.Y * v.Y + Z.Y * v.Z,
        X.Z * v.X + Y.Z * v.Y + Z.Z * v.Z);

    /// <summary><paramref name="b"/>, then <paramref name="a"/> (three.js's <c>a.multiply(b)</c>: a parent's world times a child's local).</summary>
    public static DAffine operator *(DAffine a, DAffine b) => new(a.Linear(b.X), a.Linear(b.Y), a.Linear(b.Z), a.Point(b.T));

    /// <summary>A translation, a rotation (as given, unit) and a scale, as three.js's <c>Matrix4.compose</c> makes them: T·R·S.</summary>
    public static DAffine Compose(DVector3 translation, DQuaternion rotation, DVector3 scale)
    {
        double x = rotation.X, y = rotation.Y, z = rotation.Z, w = rotation.W;
        double x2 = x + x, y2 = y + y, z2 = z + z;
        double xx = x * x2, xy = x * y2, xz = x * z2;
        double yy = y * y2, yz = y * z2, zz = z * z2;
        double wx = w * x2, wy = w * y2, wz = w * z2;
        return new(
            new((1 - (yy + zz)) * scale.X, (xy + wz) * scale.X, (xz - wy) * scale.X),
            new((xy - wz) * scale.Y, (1 - (xx + zz)) * scale.Y, (yz + wx) * scale.Y),
            new((xz + wy) * scale.Z, (yz - wx) * scale.Z, (1 - (xx + yy)) * scale.Z),
            translation);
    }

    /// <summary>The 3 × 3 part's determinant.</summary>
    public double Determinant => X.X * (Y.Y * Z.Z - Z.Y * Y.Z) - Y.X * (X.Y * Z.Z - Z.Y * X.Z) + Z.X * (X.Y * Y.Z - Y.Y * X.Z);

    /// <summary>The inverse transform (by cofactors; the transform must not flatten space).</summary>
    public DAffine Inverse()
    {
        var d = 1 / Determinant;
        // Rows of the inverse are the cross products of the columns, over the determinant.
        DVector3 r0 = Cross(Y, Z) * d, r1 = Cross(Z, X) * d, r2 = Cross(X, Y) * d;
        var columns = new DAffine(new(r0.X, r1.X, r2.X), new(r0.Y, r1.Y, r2.Y), new(r0.Z, r1.Z, r2.Z), DVector3.Zero);
        return columns with { T = -columns.Linear(T) };
    }

    /// <summary>The inverse transpose of the 3 × 3 part applied to <paramref name="normal"/>, made unit (three.js's normal matrix).</summary>
    public DVector3 Normal(DVector3 normal)
    {
        var d = 1 / Determinant;
        // The inverse transpose's columns are the rows of the inverse: the columns' cross products over the determinant.
        DVector3 c0 = Cross(Y, Z) * d, c1 = Cross(Z, X) * d, c2 = Cross(X, Y) * d;
        return (c0 * normal.X + c1 * normal.Y + c2 * normal.Z).Normalized();
    }

    static DVector3 Cross(DVector3 a, DVector3 b) => new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    /// <summary>
    /// Its translation, rotation and scale (three.js's <c>decompose</c>: each column's length the scale, the first negated
    /// when the transform mirrors; the rotation from the columns over their lengths, by Shepperd's method). Exact back
    /// through <see cref="Compose"/> only for a transform without shear.
    /// </summary>
    public (DVector3 Translation, DQuaternion Rotation, DVector3 Scale) Decompose()
    {
        double sx = X.Length, sy = Y.Length, sz = Z.Length;
        if (Determinant < 0)
            sx = -sx;
        DVector3 a = X * (1 / sx), b = Y * (1 / sy), c = Z * (1 / sz);
        // m11 = a.X, m21 = a.Y, m31 = a.Z (the first column), and so on.
        double m11 = a.X, m12 = b.X, m13 = c.X, m21 = a.Y, m22 = b.Y, m23 = c.Y, m31 = a.Z, m32 = b.Z, m33 = c.Z;
        var trace = m11 + m22 + m33;
        DQuaternion q;
        if (trace > 0)
        {
            var s = 0.5 / Math.Sqrt(trace + 1.0);
            q = new((m32 - m23) * s, (m13 - m31) * s, (m21 - m12) * s, 0.25 / s);
        }
        else if (m11 > m22 && m11 > m33)
        {
            var s = 2.0 * Math.Sqrt(1.0 + m11 - m22 - m33);
            q = new(0.25 * s, (m12 + m21) / s, (m13 + m31) / s, (m32 - m23) / s);
        }
        else if (m22 > m33)
        {
            var s = 2.0 * Math.Sqrt(1.0 + m22 - m11 - m33);
            q = new((m12 + m21) / s, 0.25 * s, (m23 + m32) / s, (m13 - m31) / s);
        }
        else
        {
            var s = 2.0 * Math.Sqrt(1.0 + m33 - m11 - m22);
            q = new((m13 + m31) / s, (m23 + m32) / s, 0.25 * s, (m21 - m12) / s);
        }
        return (T, q, new(sx, sy, sz));
    }

    /// <summary>A row-vector <see cref="Matrix4x4"/> (System.Numerics': its rows are the images of the axes) in double precision.</summary>
    public static DAffine From(Matrix4x4 m) => new(new(m.M11, m.M12, m.M13), new(m.M21, m.M22, m.M23), new(m.M31, m.M32, m.M33), new(m.M41, m.M42, m.M43));

    public Matrix4x4 ToSingle() => new(
        (float)X.X, (float)X.Y, (float)X.Z, 0,
        (float)Y.X, (float)Y.Y, (float)Y.Z, 0,
        (float)Z.X, (float)Z.Y, (float)Z.Z, 0,
        (float)T.X, (float)T.Y, (float)T.Z, 1);
}
