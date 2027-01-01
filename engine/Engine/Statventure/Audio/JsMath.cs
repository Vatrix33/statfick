namespace Statventure.Audio;

/// <summary>
/// The JavaScript number functions the old music scripts call, as Chromium 152's V8 15.2 computes
/// them (Docs/Audio.md, step 6): <c>Math.exp</c> is LLVM libc's correctly rounded exp; <c>**</c> and
/// <c>Math.pow</c> are V8's math::pow (src/numbers/ieee754.cc: NaN exponents, ±∞ exponents of ±1,
/// x² and √x special cases, then std::pow, glibc's pow); <c>Math.round</c> is V8's (ceiling, then
/// one less if that is more than half away); <c>Math.hypot</c> of two numbers is V8's (the larger times
/// the root of the squares' sum over it).
/// </summary>
public static class JsMath
{
    internal static double Exp(double x) => LlvmLibc.Exp(x);

    /// <summary><c>x ** y</c> as V8 computes it, to the last bit, the same on every system (public for the game's rules ported from the old scripts: the world's curves, GM4 step A5).</summary>
    public static double Pow(double x, double y)
    {
        if (double.IsNaN(y))
            return double.NaN;
        if (double.IsInfinity(y) && (x == 1 || x == -1))
            return double.NaN;
        if (double.IsNaN(x))
            x = double.NaN;
        if (y == 2)
            return x * x;
        if (y == 0.5)
            return double.IsInfinity(x) ? double.PositiveInfinity : Math.Sqrt(x + 0);
        return Libm.Pow(x, y);
    }

    /// <summary>
    /// <c>Math.hypot(x, y)</c> as V8 computes it, to the last bit: both over the larger, squared, added and rooted, times the
    /// larger. (V8's sum is compensated, which counts from a third number on.) A plain
    /// root of the squares' sum differs in the last bit in two of five pairs (public for the game's rules ported from the old scripts:
    /// the world's distances, GM4 step B1). Never below the larger of the two.
    /// </summary>
    public static double Hypot(double x, double y)
    {
        x = Math.Abs(x);
        y = Math.Abs(y);
        if (double.IsInfinity(x) || double.IsInfinity(y))
            return double.PositiveInfinity;
        // (NaN on either side comes out as NaN.)
        var (larger, smaller) = x < y ? (y, x) : (x, y);
        if (larger == 0)
            return smaller;
        var share = smaller / larger;
        return Math.Sqrt(1 + share * share) * larger;
    }

    internal static double Round(double x)
    {
        var up = Math.Ceiling(x);
        return up - 0.5 <= x ? up : up - 1;
    }
}
