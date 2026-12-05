using System.Globalization;
using System.Numerics;
using System.Text;

namespace Statventure.Game.Data.Effects;

/// <summary>
/// The old game's small value helpers as JavaScript computes them (Docs/Game/Hero.md, "How it works", step 1): its
/// <c>toNumber</c> and <c>toInteger</c> (<c>old-game/scripts/app.js</c> 1618–1625), <c>String.prototype.trim</c> and
/// <c>toLowerCase</c>, so the rules that use them give the old game's results; since GM3 step 8 also a number as a text
/// (<c>String(number)</c>, <c>formatValue</c>, <c>toFixed(1)</c>), for the effects' labels and the masterwork artifacts'
/// descriptions.
/// </summary>
public static class JsValues
{
    /// <summary><c>toNumber(value, fallback)</c> for a number: the value when it is finite, else the fallback.</summary>
    public static double ToNumber(double value, double fallback = 0) => double.IsFinite(value) ? value : fallback;

    /// <summary><c>toInteger(value, fallback)</c> for a number: <c>Math.floor(toNumber(value, fallback))</c>.</summary>
    public static double ToInteger(double value, double fallback = 0) => Math.Floor(ToNumber(value, fallback));

    /// <summary>
    /// Whether <paramref name="c"/> is what JavaScript's <c>trim</c> takes away (ECMAScript's WhiteSpace and
    /// LineTerminator): tab, vertical tab, form feed, U+FEFF, every space separator (Zs), line feed, carriage return,
    /// U+2028 and U+2029. Not U+0085 (NEL), which .NET's <see cref="string.Trim()"/> takes and JavaScript keeps.
    /// </summary>
    public static bool IsWhiteSpace(char c) =>
        c is '\t' or '\v' or '\f' or '\xFEFF' or '\n' or '\r' or '\x2028' or '\x2029' ||
        CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.SpaceSeparator;

    /// <summary><c>text.trim()</c>: <see cref="IsWhiteSpace"/> characters taken off both ends.</summary>
    public static string Trim(string text)
    {
        var start = 0;
        var end = text.Length;
        while (start < end && IsWhiteSpace(text[start]))
            start++;
        while (end > start && IsWhiteSpace(text[end - 1]))
            end--;
        return text[start..end];
    }

    /// <summary>
    /// The old game's <c>slugify(value)</c> (<c>app.js</c> 2218–2220): <see cref="ToLowerCase"/>, <see cref="Trim"/>, every run
    /// of UTF-16 units other than a–z and 0–9 one "-" (the regular expression has no <c>u</c> flag), then one "-" taken off
    /// each end. An id made of nothing it keeps is "" (not null).
    /// </summary>
    public static string Slugify(string value)
    {
        var lower = Trim(ToLowerCase(value));
        var slug = new StringBuilder(lower.Length);
        var run = false;
        foreach (var c in lower)
        {
            if (c is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                slug.Append(c);
                run = false;
            }
            else if (!run)
            {
                slug.Append('-');
                run = true;
            }
        }
        var text = slug.ToString();
        if (text.StartsWith('-'))
            text = text[1..];
        if (text.EndsWith('-'))
            text = text[..^1];
        return text;
    }

    /// <summary>
    /// <c>text.toLowerCase()</c>: Unicode's lower case, with JavaScript's two special mappings that .NET's simple mapping
    /// lacks: U+0130 (İ) becomes "i" and a combining dot above (U+0307), and a capital sigma ending a word (a letter before
    /// it, none after) becomes the final sigma ς (Unicode's Final_Sigma, read here without its case-ignorable characters
    /// such as apostrophes between the letters).
    /// </summary>
    public static string ToLowerCase(string text)
    {
        var lower = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '\x0130')
                lower.Append("i\x0307");
            else if (c == 'Σ' && i > 0 && char.IsLetter(text[i - 1]) && (i + 1 == text.Length || !char.IsLetter(text[i + 1])))
                lower.Append('ς');
            else if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                lower.Append(text.AsSpan(i, 2).ToString().ToLowerInvariant());
                i++;
            }
            else
                lower.Append(char.ToLowerInvariant(c));
        }
        return lower.ToString();
    }

    /// <summary>
    /// <c>String(number)</c> (ECMAScript's Number::toString): the shortest digits that read back as the number (.NET's round-trip
    /// form gives the same digits), written whole from 10⁻⁶ up to below 10²¹ and with an exponent (<c>1e+21</c>, <c>1.5e-7</c>)
    /// outside; NaN, Infinity and −Infinity by name, −0 as 0.
    /// </summary>
    public static string ToJsString(double value)
    {
        if (double.IsNaN(value))
            return "NaN";
        if (double.IsInfinity(value))
            return value > 0 ? "Infinity" : "-Infinity";
        if (value == 0)
            return "0";
        var sign = value < 0 ? "-" : "";
        // The shortest digits and the exponent: value = 0.d₁d₂…dₖ × 10ⁿ (ECMAScript's s, k and n).
        var round = Math.Abs(value).ToString("R", CultureInfo.InvariantCulture);
        var mantissa = round;
        var exponent = 0;
        var e = round.IndexOfAny(['E', 'e']);
        if (e >= 0)
        {
            mantissa = round[..e];
            exponent = int.Parse(round[(e + 1)..], CultureInfo.InvariantCulture);
        }
        var point = mantissa.IndexOf('.');
        var digits = point >= 0 ? mantissa[..point] + mantissa[(point + 1)..] : mantissa;
        var n = (point >= 0 ? point : mantissa.Length) + exponent;
        var leading = digits.Length - digits.TrimStart('0').Length;
        digits = digits.Trim('0');
        n -= leading;
        if (digits.Length == 0)
            return "0";
        var k = digits.Length;
        if (k <= n && n <= 21)
            return sign + digits + new string('0', n - k);
        if (0 < n && n <= 21)
            return sign + digits[..n] + "." + digits[n..];
        if (-6 < n && n <= 0)
            return sign + "0." + new string('0', -n) + digits;
        var exp = n - 1;
        var expText = (exp >= 0 ? "+" : "-") + Math.Abs(exp).ToString(CultureInfo.InvariantCulture);
        return sign + digits[0] + (k > 1 ? "." + digits[1..] : "") + "e" + expText;
    }

    /// <summary>
    /// The old game's <c>formatValue</c> (<c>app.js</c> 1627–1630): rounded to a tenth (<c>Math.round</c>, halves toward +∞), a
    /// whole number as <see cref="ToJsString"/> writes it, else <c>toFixed(1)</c>. NaN (an absent field's) is "NaN".
    /// </summary>
    public static string FormatValue(double value)
    {
        var rounded = Actors.JsNumbers.Round(value * 10) / 10;
        if (double.IsNaN(rounded) || double.IsInfinity(rounded) || rounded == Math.Floor(rounded))
            return ToJsString(rounded);
        // toFixed(1) of a number already a tenth away from a whole one: its round-trip digits to one place.
        return ToFixed1(rounded);
    }

    /// <summary>
    /// <c>x.toFixed(1)</c> (ECMAScript's Number.prototype.toFixed): the exact value of the double to one decimal, a tie to
    /// the larger magnitude, "-" before a negative one (−0.04 is "-0.0"); from 10²¹ up, and NaN and the infinities, as
    /// <see cref="ToJsString"/> writes them.
    /// </summary>
    public static string ToFixed1(double x)
    {
        if (!double.IsFinite(x) || Math.Abs(x) >= 1e21)
            return ToJsString(x);
        var bits = BitConverter.DoubleToInt64Bits(Math.Abs(x));
        var exponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = bits & 0xFFFFFFFFFFFFFL;
        if (exponent == 0)
            exponent = 1;
        else
            mantissa |= 1L << 52;
        exponent -= 1075;
        // |x| × 10 = mantissa × 10 × 2^exponent, rounded to a whole number, halves up.
        BigInteger tenths;
        if (exponent >= 0)
            tenths = new BigInteger(mantissa) * 10 << exponent;
        else
        {
            var denominator = BigInteger.One << -exponent;
            tenths = BigInteger.DivRem(new BigInteger(mantissa) * 10, denominator, out var remainder);
            if (remainder * 2 >= denominator)
                tenths += 1;
        }
        var digits = tenths.ToString(CultureInfo.InvariantCulture).PadLeft(2, '0');
        return (x < 0 ? "-" : "") + digits[..^1] + "." + digits[^1..];
    }
}
