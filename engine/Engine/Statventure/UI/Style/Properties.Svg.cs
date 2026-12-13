using System.Globalization;
using Statventure.Core;
using Statventure.UI.Css;

namespace Statventure.UI.Style;

/// <summary>
/// The SVG painting properties an element's own style rules and style attribute give it (GM3 step 24): each the cascade's
/// winner among the author's rules, the style attribute and their <c>!important</c> declarations, as the SVG painter reads
/// it (<c>UiPainter.Svg.cs</c>, "Presentation attributes"), or a CSS-wide keyword (<c>inherit</c>, <c>initial</c>,
/// <c>unset</c>); null where nothing declares it. The painter takes it before the element's presentation attribute, as
/// Blink cascades them (the attribute is a presentational hint, below the author's rules: <c>SVGElement::
/// CollectStyleForPresentationAttribute</c>). The properties are inherited in CSS; the painter inherits them itself
/// along the SVG tree (and from the HTML elements around an inline svg), as it does the attributes, so here each holds
/// only what the element itself declares.
/// </summary>
/// <remarks>
/// Lengths are kept in user units, unzoomed (Blink's <c>ConvertUnzoomedLength</c> for stroke-width, stroke-dashoffset and
/// stroke-dasharray), as plain numbers; a percentage (of the viewport's diagonal) isn't read: such a declaration is
/// dropped, as one the engine can't parse.
/// </remarks>
public sealed record SvgDeclarations
{
    public string? Fill { get; init; }
    public string? Stroke { get; init; }
    public string? FillOpacity { get; init; }
    public string? StrokeOpacity { get; init; }
    public string? StrokeWidth { get; init; }
    public string? StrokeDasharray { get; init; }
    public string? StrokeDashoffset { get; init; }
    public string? FillRule { get; init; }
    public string? StrokeLinecap { get; init; }
    public string? StrokeLinejoin { get; init; }

    /// <summary>The properties, by their CSS names (the presentation attributes' names).</summary>
    public static readonly string[] Names =
    [
        "fill", "stroke", "fill-opacity", "stroke-opacity", "stroke-width", "stroke-dasharray", "stroke-dashoffset", "fill-rule",
        "stroke-linecap", "stroke-linejoin",
    ];

    public string? Get(string name) => name switch
    {
        "fill" => Fill,
        "stroke" => Stroke,
        "fill-opacity" => FillOpacity,
        "stroke-opacity" => StrokeOpacity,
        "stroke-width" => StrokeWidth,
        "stroke-dasharray" => StrokeDasharray,
        "stroke-dashoffset" => StrokeDashoffset,
        "fill-rule" => FillRule,
        "stroke-linecap" => StrokeLinecap,
        "stroke-linejoin" => StrokeLinejoin,
        _ => null,
    };

    /// <summary>A style's declarations with one property's value replaced (null when none is left).</summary>
    public static SvgDeclarations? With(SvgDeclarations? declarations, string name, string? value)
    {
        if (declarations?.Get(name) == value)
            return declarations;
        var d = declarations ?? new SvgDeclarations();
        d = name switch
        {
            "fill" => d with { Fill = value },
            "stroke" => d with { Stroke = value },
            "fill-opacity" => d with { FillOpacity = value },
            "stroke-opacity" => d with { StrokeOpacity = value },
            "stroke-width" => d with { StrokeWidth = value },
            "stroke-dasharray" => d with { StrokeDasharray = value },
            "stroke-dashoffset" => d with { StrokeDashoffset = value },
            "fill-rule" => d with { FillRule = value },
            "stroke-linecap" => d with { StrokeLinecap = value },
            _ => d with { StrokeLinejoin = value },
        };
        return d == Empty ? null : d;
    }

    static readonly SvgDeclarations Empty = new();
}

public static partial class Properties
{
    /// <summary>The SVG painting properties (<see cref="SvgDeclarations"/>): each keeps a CSS-wide keyword as its value.</summary>
    static void AddSvgPaint()
    {
        foreach (var name in SvgDeclarations.Names)
        {
            var property = name;
            Parser parse = property switch
            {
                "fill" or "stroke" => (r, c) => SvgPaintValue(r) is { } text && Declare(c.Style, property, text),
                "fill-opacity" or "stroke-opacity" => (r, c) => SvgOpacity(r) is { } text && Declare(c.Style, property, text),
                "stroke-width" => (r, c) => SvgLength(r, c, negative: false) is { } text && Declare(c.Style, property, text),
                "stroke-dashoffset" => (r, c) => SvgLength(r, c, negative: true) is { } text && Declare(c.Style, property, text),
                "stroke-dasharray" => (r, c) => SvgDashes(r, c) is { } text && Declare(c.Style, property, text),
                "fill-rule" => (r, c) => SvgKeyword(r, "nonzero", "evenodd") is { } text && Declare(c.Style, property, text),
                "stroke-linecap" => (r, c) => SvgKeyword(r, "butt", "round", "square") is { } text && Declare(c.Style, property, text),
                _ => (r, c) => SvgKeyword(r, "miter", "round", "bevel") is { } text && Declare(c.Style, property, text),
            };
            Add(property, false, parse, (t, s) => t.SvgDeclared = SvgDeclarations.With(t.SvgDeclared, property, s.SvgDeclared?.Get(property)));
            Longhands[property] = Longhands[property] with { KeepsKeywords = true };
            OrderedLonghands[^1] = Longhands[property];
        }
    }

    /// <summary>Records a declared value (a CSS-wide keyword among them: <see cref="Property.KeepsKeywords"/>).</summary>
    internal static bool Declare(ComputedStyle style, string property, string value)
    {
        style.SvgDeclared = SvgDeclarations.With(style.SvgDeclared, property, value);
        return true;
    }

    static string Number(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>&lt;paint&gt;: none, a colour (currentcolor among them), or a url with an optional none or colour after it.</summary>
    static string? SvgPaintValue(ValueReader r)
    {
        var start = r.Position;
        var all = r.Remaining();
        r.Position = start;
        if (r.TryIdent("none"))
            return r.AtEnd ? "none" : null;
        var token = r.Peek();
        if (token.Type == CssTokenType.Url || token.Type == CssTokenType.Function && token.Value.Equals("url", StringComparison.OrdinalIgnoreCase))
        {
            if (token.Type == CssTokenType.Url)
                r.Next();
            else
            {
                r.Next();
                r.FunctionArguments();
            }
            if (!r.AtEnd && !r.TryIdent("none") && !r.TryColor(Color.Black, false, out _))
                return null;
        }
        else if (!r.TryColor(Color.Black, false, out _))
            return null;
        if (!r.AtEnd)
            return null;
        return string.Concat(all.Select(t => t.ToString()));
    }

    /// <summary>&lt;alpha-value&gt;: a number or a percentage (clamped when painted).</summary>
    static string? SvgOpacity(ValueReader r)
    {
        if (r.TryPercentage(out var percent))
            return r.AtEnd ? Number(percent / 100) : null;
        return r.TryNumber(out var number) && r.AtEnd ? Number(number) : null;
    }

    /// <summary>A length or a number (user units), unzoomed; no percentage.</summary>
    static string? SvgLength(ValueReader r, StyleContext c, bool negative) =>
        SvgLengthValue(r, c, negative) is { } value && r.AtEnd ? Number(value) : null;

    static float? SvgLengthValue(ValueReader r, StyleContext c, bool negative)
    {
        var unitless = r.Peek().Type == CssTokenType.Number;
        if (!r.TryLength(c.Units, out var length, allowUnitlessNumbers: true) || !length.IsValue || length.HasPercent)
            return null;
        // A unitless number is user units as they are; a length is zoomed (CSS px times the zoom): unzoomed again.
        var value = unitless || c.Units.Zoom == 0 ? length.Pixels : length.Pixels / c.Units.Zoom;
        return !negative && value < 0 ? null : value;
    }

    /// <summary>stroke-dasharray: none, or lengths and numbers separated by commas or spaces (none negative).</summary>
    static string? SvgDashes(ValueReader r, StyleContext c)
    {
        if (r.TryIdent("none"))
            return r.AtEnd ? "none" : null;
        var values = new List<string>();
        while (!r.AtEnd)
        {
            if (values.Count > 0)
                r.TryComma();
            if (SvgLengthValue(r, c, negative: false) is not { } value)
                return null;
            values.Add(Number(value));
        }
        return values.Count > 0 ? string.Join(" ", values) : null;
    }

    static string? SvgKeyword(ValueReader r, params string[] keywords)
    {
        foreach (var keyword in keywords)
            if (r.TryIdent(keyword))
                return r.AtEnd ? keyword : null;
        return null;
    }
}
