using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// A number as the old game's texts write it (GM3 step 8; <see cref="JsValues"/>): JavaScript's <c>String(number)</c>, the
/// old <c>formatValue</c> and <c>toFixed(1)</c>, on the edges ECMAScript fixes (the labels' and descriptions' cases are the
/// oracle's, <c>ArtifactRulesTests</c>).
/// </summary>
public class JsNumberTextTests
{
    [Theory]
    [InlineData(0.0, "0")]
    [InlineData(-0.0, "0")]
    [InlineData(-2.5, "-2.5")]
    [InlineData(0.30000000000000004, "0.30000000000000004")]
    [InlineData(1e20, "100000000000000000000")]
    [InlineData(1e21, "1e+21")]
    [InlineData(-1.5e21, "-1.5e+21")]
    [InlineData(0.000001, "0.000001")]
    [InlineData(1.23e-5, "0.0000123")]
    [InlineData(1e-7, "1e-7")]
    [InlineData(1.5e-7, "1.5e-7")]
    [InlineData(9007199254740992.0, "9007199254740992")]
    [InlineData(123456789012345680000.0, "123456789012345680000")]
    [InlineData(double.NaN, "NaN")]
    [InlineData(double.PositiveInfinity, "Infinity")]
    [InlineData(double.NegativeInfinity, "-Infinity")]
    public void StringOfANumberIsJavaScripts(double value, string text) => Assert.Equal(text, JsValues.ToJsString(value));

    [Theory]
    [InlineData(0.0, "0.0")]
    [InlineData(0.25, "0.3")]
    [InlineData(-1.25, "-1.3")]
    [InlineData(1.45, "1.4")]
    [InlineData(8.95, "8.9")]
    [InlineData(0.05, "0.1")]
    [InlineData(1.005, "1.0")]
    [InlineData(-0.04, "-0.0")]
    [InlineData(123.456, "123.5")]
    [InlineData(1e21, "1e+21")]
    [InlineData(double.NaN, "NaN")]
    public void ToFixed1IsJavaScripts(double value, string text) => Assert.Equal(text, JsValues.ToFixed1(value));

    [Theory]
    [InlineData(12.0, "12")]
    [InlineData(7.25, "7.3")]
    [InlineData(-7.25, "-7.2")]
    [InlineData(0.155, "0.2")]
    [InlineData(-0.04, "0")]
    [InlineData(2.35, "2.4")]
    [InlineData(0.95, "1")]
    [InlineData(1e21, "1e+21")]
    [InlineData(double.NaN, "NaN")]
    public void FormatValueIsTheOldOne(double value, string text) => Assert.Equal(text, JsValues.FormatValue(value));
}
