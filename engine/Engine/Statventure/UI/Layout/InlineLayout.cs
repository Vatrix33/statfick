using System.Globalization;
using System.Numerics;
using System.Text;
using HarfBuzzSharp;
using Statventure.Core;
using Statventure.Text;
using Statventure.UI.Style;
using HbBuffer = HarfBuzzSharp.Buffer;
using TextAlignment = Statventure.UI.Style.TextAlignment;

namespace Statventure.UI.Layout;

/// <summary>
/// Inline formatting contexts (CSS 2 §9.4.2, §10.8; CSS Text 3): white-space collapsing across
/// inline boxes, shaping with HarfBuzz, soft wrap opportunities, greedy line breaking, inline box
/// fragments with their start and end edges, atomic inlines, vertical-align, text-align (with
/// justify), text-overflow: ellipsis and -webkit-line-clamp, and min-content / max-content widths.
/// Font metrics are rounded and the leading split as Blink does.
/// </summary>
internal sealed class InlineLayout
{
    readonly LayoutEngine _engine;

    public InlineLayout(LayoutEngine engine)
    {
        _engine = engine;
    }

    FontLibrary Fonts => _engine.Context.Fonts;

    // ---------- Fonts and metrics ----------

    internal ResolvedFont FontFor(ComputedStyle style) => FontFor(style, Fonts);

    internal static ResolvedFont FontFor(ComputedStyle style, FontLibrary fonts) =>
        fonts.Resolve(style.FontFamilies, style.FontWeight, style.FontItalic)
        ?? fonts.ResolveDefault(style.FontWeight, style.FontItalic)
        ?? throw new InvalidOperationException("no fonts are loaded");

    /// <summary>A box's font metrics (rounded) and its line-height.</summary>
    internal readonly record struct Metrics(float Ascent, float Descent, float LineHeight, float XHeight)
    {
        /// <summary>
        /// Distance from the baseline up to the top of the box's layout bounds: Blink's CalculateLeadingSpace
        /// (<c>inline_box_state.cc</c>) takes the top half-leading as the leading's LayoutUnit half floored to a pixel,
        /// <c>(leading / 2).Floor()</c>.
        /// </summary>
        public float Above => Ascent + MathF.Floor(LayoutUnit.Divide(LineHeight - (Ascent + Descent), 2));
        public float Below => LineHeight - Above;
    }

    internal Metrics MetricsFor(ComputedStyle style) => MetricsFor(style, Fonts);

    /// <summary>A box's font metrics (rounded at its zoomed size) and its line-height as a LayoutUnit (a line box's).</summary>
    internal static Metrics MetricsFor(ComputedStyle style, FontLibrary fonts)
    {
        var font = FontFor(style, fonts);
        var (ascent, descent, gap) = TextLayout.Metrics(font.Face, style.FontSize, style.SubpixelPositioning);
        // ComputedLineHeightAsFixed: a number line-height is its percentage (Blink's, LineHeight) of the font size rounded
        // to a LayoutUnit (ComputedFontSizeAsFixed), the result truncated; a length is rounded.
        var lineHeight = style.LineHeight.Kind switch
        {
            LineHeightKind.Number => style.LineHeight.Resolve(LayoutUnit.Round(style.FontSize)),
            LineHeightKind.Length => LayoutUnit.Round(style.LineHeight.Value),
            _ => ascent + descent + gap,
        };
        return new Metrics(ascent, descent, lineHeight, XHeight(font.Face, style.FontSize));
    }

    /// <summary>The metrics of a fallback font in a <c>line-height: normal</c> line: its own ascent, descent and line gap.</summary>
    static Metrics NormalMetrics(FontFace face, ComputedStyle style)
    {
        var (ascent, descent, gap) = TextLayout.Metrics(face, style.FontSize, style.SubpixelPositioning);
        return new Metrics(ascent, descent, ascent + descent + gap, 0);
    }

    /// <summary>
    /// ch and ex in the style's font at its zoomed size: the advance of "0" in the first font that has it (half the size when
    /// none does) and the font's x-height (<c>SimpleFontData::ZeroInlineSize</c>, <c>PlatformInit</c>).
    /// </summary>
    internal static (float Zero, float XHeight) FontUnits(ComputedStyle style, FontLibrary fonts)
    {
        var font = FontFor(style, fonts);
        var digits = fonts.ResolveFor('0', font) is { } found ? found.Face : font.Face;
        var zero = digits.HbFont.TryGetGlyph('0', out var glyph)
            ? TextLayout.Advance(digits, glyph, digits.HbFont.GetHorizontalGlyphAdvance(glyph), style.FontSize)
            : style.FontSize * 0.5f;
        return (zero, XHeight(font.Face, style.FontSize));
    }

    // At the size as Blink's fonts have it, whole hundredths of a pixel (FontDescription::EffectiveFontSize).
    static float XHeight(FontFace face, float size) => face.XHeight * ((int)(size * 100f) / 100f) / face.UnitsPerEm;

    (float Ascent, float Descent) PrimaryMetrics(ComputedStyle style)
    {
        var (ascent, descent, _) = TextLayout.Metrics(FontFor(style).Face, style.FontSize, style.SubpixelPositioning);
        return (ascent, descent);
    }

    internal static TextStyle TextStyleFor(ComputedStyle style) => new()
    {
        Families = style.FontFamilies,
        Size = style.FontSize,
        SubpixelPositioning = style.SubpixelPositioning,
        Weight = style.FontWeight,
        Italic = style.FontItalic,
        Color = style.Color,
        LetterSpacing = style.LetterSpacing,
    };

    // ---------- Shaping ----------

    /// <summary>One shaped character cluster.</summary>
    internal sealed class ShapedCluster
    {
        public int Start, End;
        public float Width;
        public int GlyphStart, GlyphCount;
        /// <summary>The text before it shapes the same without it, and it without that text (HarfBuzz's unsafe-to-break flag is off).</summary>
        public bool SafeBefore = true;
    }

    internal sealed class ShapedText
    {
        public required string Text;
        public required ResolvedFont Font;
        public required List<PositionedGlyph> Glyphs;
        public required List<ShapedCluster> Clusters;
        public float Ascent, Descent;
    }

    readonly record struct ShapeKey(string Text, int Face, bool Bold, bool Oblique, float Size, float LetterSpacing, float WordSpacing, bool Tabular);
    readonly Dictionary<ShapeKey, ShapedText> _shapeCache = [];
    static readonly Feature[] TabularFeatures = [Feature.Parse("tnum")];
    // Non-zero letter-spacing turns optional ligatures off (as Blink does); kerning stays.
    static readonly Feature[] SpacedFeatures = [Feature.Parse("liga=0"), Feature.Parse("clig=0"), Feature.Parse("dlig=0"), Feature.Parse("hlig=0"), Feature.Parse("calt=0")];
    static readonly Feature[] SpacedTabularFeatures = [.. SpacedFeatures, Feature.Parse("tnum")];

    ShapedText Shape(string text, ResolvedFont font, ComputedStyle style, bool spacing = true)
    {
        var (letterSpacing, wordSpacing) = spacing ? (style.LetterSpacing, style.WordSpacing) : (0, 0);
        var key = new ShapeKey(text, font.Face.Id, font.SyntheticBold, font.SyntheticOblique, style.FontSize, letterSpacing, wordSpacing, style.TabularNumbers);
        if (_shapeCache.TryGetValue(key, out var cached))
            return cached;
        if (_shapeCache.Count > 50000)
            _shapeCache.Clear();
        var face = font.Face;
        var scale = TextLayout.AdvanceScale(face, style.FontSize);
        using var buffer = new HbBuffer();
        buffer.AddUtf16(text);
        buffer.GuessSegmentProperties();
        var spaced = letterSpacing != 0;
        if (spaced || style.TabularNumbers)
            face.HbFont.Shape(buffer, spaced ? (style.TabularNumbers ? SpacedTabularFeatures : SpacedFeatures) : TabularFeatures);
        else
            face.HbFont.Shape(buffer);
        var infos = buffer.GetGlyphInfoSpan();
        var positions = buffer.GetGlyphPositionSpan();
        var glyphs = new List<PositionedGlyph>(infos.Length);
        var clusters = new List<ShapedCluster>();
        var pen = 0f;
        ShapedCluster? current = null;
        for (var i = 0; i < infos.Length; i++)
        {
            var clusterIndex = (int)infos[i].Cluster;
            if (current is null || clusterIndex != current.Start)
            {
                current = new ShapedCluster { Start = clusterIndex, GlyphStart = glyphs.Count, SafeBefore = (infos[i].GlyphFlags & GlyphFlags.UnsafeToBreak) == 0 };
                clusters.Add(current);
            }
            var advance = TextLayout.Advance(face, infos[i].Codepoint, positions[i].XAdvance, style.FontSize);
            glyphs.Add(new PositionedGlyph(infos[i].Codepoint, pen + positions[i].XOffset * scale, -positions[i].YOffset * scale, clusterIndex));
            pen += advance;
            current.Width += advance;
            current.GlyphCount++;
        }
        // Both in whole 1/65536 px, truncated, as a letter's width (ShapeResultSpacing).
        static float Spacing(float spacing) => MathF.Truncate(spacing * 65536) / 65536;
        for (var i = 0; i < clusters.Count; i++)
        {
            var cluster = clusters[i];
            cluster.End = i + 1 < clusters.Count ? clusters[i + 1].Start : text.Length;
            // Letter spacing after every character; word spacing after every space.
            if (letterSpacing != 0)
                cluster.Width += Spacing(letterSpacing) * Math.Max(1, cluster.End - cluster.Start);
            if (wordSpacing != 0 && text[cluster.Start] is ' ' or ' ')
                cluster.Width += Spacing(wordSpacing);
        }
        var (ascent, descent, _) = TextLayout.Metrics(face, style.FontSize, style.SubpixelPositioning);
        var shaped = new ShapedText { Text = text, Font = font, Glyphs = glyphs, Clusters = clusters, Ascent = ascent, Descent = descent };
        _shapeCache[key] = shaped;
        return shaped;
    }

    // ---------- Items ----------

    enum PieceKind { Cluster, Open, Close, Atomic, Break, Placeholder }

    sealed class Piece
    {
        public PieceKind Kind;
        public float Width;
        /// <summary>The box: the text box (clusters), inline box (open/close), atomic, placeholder or br.</summary>
        public LayoutBox Box = null!;
        /// <summary>The inline box the piece sits in (or the IFC root).</summary>
        public LayoutBox Parent = null!;
        public ComputedStyle Style => Box.Style;
        public ShapedText? Shaped;
        public ShapedCluster? Cluster;
        /// <summary>Clusters: the position of the cluster in the text box's processed text.</summary>
        public int TextStart, TextEnd;
        public char Char;
        public bool Space;
        public bool Collapsible;
        public bool BreakAfter;
        /// <summary>A word that doesn't fit may break after this cluster when lines are laid out (break_anywhere_if_overflow_ in Blink's content mode).</summary>
        public bool Anywhere;
        /// <summary>The same for the min-content size (overflow-wrap: break-word doesn't count there).</summary>
        public bool AnywhereMin;
        /// <summary>word-break: break-all (LineBreakType::kBreakAll): opportunities between letters where the line wraps.</summary>
        public bool BreakAll;
        public bool Wraps;
        /// <summary>Removed at a line start or end (collapsible spaces there).</summary>
        public bool Removed;
    }

    sealed class Paragraph
    {
        public readonly List<Piece> Pieces = [];
        public readonly Dictionary<LayoutBox, string> ProcessedText = [];
    }

    /// <summary>The processed (collapsed, transformed) text of each text box in the last layout, for painting and hit testing.</summary>
    internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<LayoutBox, string> TextOf = new();

    /// <summary>For each text box, the offset in its DOM text each processed character comes from (and one past the end), for selections.</summary>
    internal static readonly System.Runtime.CompilerServices.ConditionalWeakTable<LayoutBox, int[]> SourceOffsetsOf = new();

    /// <summary>
    /// The block's inline content as pieces (shaped clusters, inline box edges, atomics ...). Kept on
    /// the box until something in it changes; the parts that depend on the layout (inline box edges,
    /// removed spaces, letters at a line's end; atomics are sized by their users) are set again each time.
    /// </summary>
    Paragraph Collect(LayoutBox root, bool intrinsic)
    {
        if (root.Paragraph is not Paragraph paragraph)
        {
            paragraph = CollectPieces(root);
            root.Paragraph = paragraph;
        }
        foreach (var piece in paragraph.Pieces)
        {
            piece.Removed = false;
            if (piece.Kind == PieceKind.Open)
            {
                ResolveInlineEdges(piece.Box, root);
                piece.Width = piece.Box.Margin.Left + piece.Box.Border.Left + piece.Box.Padding.Left;
            }
            else if (piece.Kind == PieceKind.Close)
                piece.Width = piece.Box.Margin.Right + piece.Box.Border.Right + piece.Box.Padding.Right;
            else if (piece.Cluster is { } cluster)
                piece.Width = cluster.Width;
        }
        return paragraph;
    }

    Paragraph CollectPieces(LayoutBox root)
    {
        var paragraph = new Paragraph();
        var previousSpace = true; // spaces at the start of the paragraph go away
        void Walk(LayoutBox parent)
        {
            foreach (var child in parent.Children)
            {
                switch (child.Type)
                {
                    case BoxType.Text:
                        AddText(paragraph, child, parent, ref previousSpace);
                        break;
                    case BoxType.Inline:
                        paragraph.Pieces.Add(new Piece { Kind = PieceKind.Open, Box = child, Parent = parent });
                        Walk(child);
                        paragraph.Pieces.Add(new Piece { Kind = PieceKind.Close, Box = child, Parent = parent });
                        break;
                    case BoxType.LineBreak:
                        EndText(paragraph.Pieces);
                        paragraph.Pieces.Add(new Piece { Kind = PieceKind.Break, Box = child, Parent = parent });
                        previousSpace = true;
                        break;
                    default:
                        if (child.IsOutOfFlow)
                            paragraph.Pieces.Add(new Piece { Kind = PieceKind.Placeholder, Box = child, Parent = parent });
                        else
                        {
                            paragraph.Pieces.Add(new Piece { Kind = PieceKind.Atomic, Box = child, Parent = parent, Char = '￼', Wraps = Wraps(parent.Style) });
                            previousSpace = false;
                        }
                        break;
                }
            }
        }
        Walk(root);
        EndText(paragraph.Pieces);
        MarkBreaks(paragraph.Pieces);
        return paragraph;
    }

    /// <summary>
    /// The block or, before a forced break, the line ends here: Blink takes a collapsible space there out of the text
    /// before it shapes it (InlineItemsBuilder's RemoveTrailingCollapsibleSpaceIfExists), so the letter before it isn't
    /// kerned with it, whatever the line's end needs (<see cref="EndsWithout"/>). The space's own piece stays, removed as at
    /// any line's end.
    /// </summary>
    void EndText(List<Piece> pieces)
    {
        var i = pieces.Count - 1;
        while (i >= 0 && pieces[i].Kind is PieceKind.Open or PieceKind.Close or PieceKind.Placeholder)
            i--;
        if (i < 1 || pieces[i] is not { Kind: PieceKind.Cluster, Collapsible: true, Shaped: { } shaped } space || pieces[i - 1].Shaped != shaped)
            return;
        var last = pieces[i - 1].Cluster!;
        pieces[i - 1].Cluster = new ShapedCluster
        {
            Start = last.Start, End = last.End, GlyphStart = last.GlyphStart, GlyphCount = last.GlyphCount,
            Width = Shape(shaped.Text[..space.Cluster!.Start], shaped.Font, space.Style).Clusters[^1].Width,
        };
    }

    static bool Wraps(ComputedStyle style) => style.WhiteSpace is Text.WhiteSpace.Normal or Text.WhiteSpace.PreWrap or Text.WhiteSpace.PreLine;

    void ResolveInlineEdges(LayoutBox box, LayoutBox root)
    {
        LayoutEngine.ResolveEdges(box, root.ContentWidth);
        box.Container = root;
        box.InlineRoot = root;
    }

    static string Transform(string text, Text.TextTransform transform)
    {
        switch (transform)
        {
            case Text.TextTransform.Uppercase:
                return text.ToUpperInvariant();
            case Text.TextTransform.Lowercase:
                return text.ToLowerInvariant();
            case Text.TextTransform.Capitalize:
                var chars = text.ToCharArray();
                var startOfWord = true;
                for (var i = 0; i < chars.Length; i++)
                {
                    if (char.IsLetter(chars[i]))
                    {
                        if (startOfWord)
                            chars[i] = char.ToUpperInvariant(chars[i]);
                        startOfWord = false;
                    }
                    else if (char.IsWhiteSpace(chars[i]) || chars[i] is '-' or '(' or '"')
                        startOfWord = true;
                    else if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '\'')
                        startOfWord = true;
                    else
                        startOfWord = false;
                }
                return new string(chars);
            default:
                return text;
        }
    }

    /// <summary>White-space processing (CSS Text 3 §4.1) for one text box, then shaping into cluster pieces.</summary>
    void AddText(Paragraph paragraph, LayoutBox textBox, LayoutBox parent, ref bool previousSpace)
    {
        var style = textBox.Style;
        var whiteSpace = style.WhiteSpace;
        var collapse = whiteSpace is Text.WhiteSpace.Normal or Text.WhiteSpace.NoWrap or Text.WhiteSpace.PreLine;
        var keepNewlines = whiteSpace is Text.WhiteSpace.Pre or Text.WhiteSpace.PreWrap or Text.WhiteSpace.PreLine;
        var source = Transform(textBox.Text, style.TextTransform);
        var processed = new StringBuilder(source.Length);
        // Where each processed character comes from (a transform that changes the length maps proportionally).
        var origins = new List<int>(source.Length + 1);
        var scale = textBox.Text.Length == source.Length || source.Length == 0 ? 1.0 : (double)textBox.Text.Length / source.Length;
        var segmentStart = 0;
        void Flush(bool beforeBreak)
        {
            if (beforeBreak && collapse)
                while (processed.Length > segmentStart && processed[^1] == ' ')
                {
                    processed.Length--;
                    origins.RemoveAt(origins.Count - 1);
                }
            if (processed.Length > segmentStart)
                AddClusters(paragraph, textBox, parent, processed.ToString(segmentStart, processed.Length - segmentStart), segmentStart);
            segmentStart = processed.Length;
        }
        for (var index = 0; index < source.Length; index++)
        {
            var c = source[index];
            var origin = (int)(index * scale);
            if (c == '\r')
                continue;
            if (c == '\n' && keepNewlines)
            {
                Flush(beforeBreak: true);
                EndText(paragraph.Pieces);
                paragraph.Pieces.Add(new Piece { Kind = PieceKind.Break, Box = textBox, Parent = parent, TextStart = processed.Length });
                previousSpace = true;
                continue;
            }
            if (collapse && c is ' ' or '\t' or '\n' or '\f')
            {
                if (previousSpace)
                    continue;
                processed.Append(' ');
                origins.Add(origin);
                previousSpace = true;
                continue;
            }
            if (c == '\t')
            {
                // Tab stops every 8 spaces from the start of the text (an approximation of tab-size).
                var spaces = 8 - (processed.Length - segmentStart) % 8;
                processed.Append(' ', spaces);
                for (var k = 0; k < spaces; k++)
                    origins.Add(origin);
                previousSpace = false;
                continue;
            }
            processed.Append(c);
            origins.Add(origin);
            previousSpace = c == ' ' && collapse;
        }
        Flush(beforeBreak: false);
        origins.Add(textBox.Text.Length);
        paragraph.ProcessedText[textBox] = processed.ToString();
        TextOf.AddOrUpdate(textBox, processed.ToString());
        SourceOffsetsOf.AddOrUpdate(textBox, origins.ToArray());
    }

    void AddClusters(Paragraph paragraph, LayoutBox textBox, LayoutBox parent, string text, int offset)
    {
        var style = textBox.Style;
        var preferred = FontFor(style);
        var collapsible = style.WhiteSpace is Text.WhiteSpace.Normal or Text.WhiteSpace.NoWrap or Text.WhiteSpace.PreLine;
        var wraps = Wraps(style);
        // Blink's LineBreaker::SetCurrentStyleForce (line_breaker.cc): words break only on a line that can wrap
        // (auto_wrap_, white-space normal, pre-wrap, pre-line), so under nowrap or pre a word overflows whole whatever
        // overflow-wrap and word-break say. There, word-break: break-word breaks a word that doesn't fit (also for the
        // min-content size), overflow-wrap: anywhere too, overflow-wrap: break-word only when lines are laid out (its
        // mode_ == kContent), and word-break: break-all adds opportunities between letters (MarkBreaks).
        var anywhere = wraps && (style.WordBreak == WordBreak.BreakWord || style.OverflowWrap is OverflowWrapping.Anywhere or OverflowWrapping.BreakWord);
        var anywhereMin = wraps && (style.WordBreak == WordBreak.BreakWord || style.OverflowWrap == OverflowWrapping.Anywhere);
        // (MarkBreaks gives pieces that don't wrap no opportunity at all, break-all's among them.)
        var breakAll = style.WordBreak == WordBreak.BreakAll;
        // Runs of characters one font can show. A space is the text's own font's, also beside a character of a fallback font: Blink
        // shapes the whole text with it and only what it lacks with the next (harfbuzz_shaper.cc). An icon's run keeps the space after
        // it, which its face takes from the text's font.
        var runStart = 0;
        ResolvedFont? runFont = null;
        for (var i = 0; i <= text.Length; i++)
        {
            ResolvedFont? font = null;
            if (i < text.Length)
            {
                if (char.IsLowSurrogate(text[i]))
                    continue;
                var codepoint = char.IsHighSurrogate(text[i]) && i + 1 < text.Length ? char.ConvertToUtf32(text[i], text[i + 1]) : text[i];
                font = text[i] == ' ' ? (runFont is { Face.IsIconFace: true } ? runFont : preferred) : Fonts.ResolveFor(codepoint, preferred) ?? preferred;
            }
            if (i == text.Length || (runFont is { } current && font is { } next && next.Face != current.Face))
            {
                if (i > runStart)
                {
                    var runText = text[runStart..i];
                    var shaped = Shape(runText, runFont ?? preferred, style);
                    foreach (var cluster in shaped.Clusters)
                    {
                        var ch = runText[cluster.Start];
                        paragraph.Pieces.Add(new Piece
                        {
                            Kind = PieceKind.Cluster,
                            Box = textBox,
                            Parent = parent,
                            Shaped = shaped,
                            Cluster = cluster,
                            TextStart = offset + runStart + cluster.Start,
                            TextEnd = offset + runStart + cluster.End,
                            Width = cluster.Width,
                            Char = ch,
                            Space = ch == ' ',
                            Collapsible = ch == ' ' && collapsible,
                            Wraps = wraps,
                            Anywhere = anywhere,
                            AnywhereMin = anywhereMin,
                            BreakAll = breakAll,
                        });
                    }
                }
                runStart = i;
            }
            if (font is not null)
                runFont = font;
        }
    }

    /// <summary>Soft wrap opportunities (UAX #14 for the scripts the game uses).</summary>
    static void MarkBreaks(List<Piece> pieces)
    {
        Piece? Next(int i, bool skipEdges)
        {
            for (var j = i + 1; j < pieces.Count; j++)
            {
                var p = pieces[j];
                if (skipEdges && p.Kind is PieceKind.Open or PieceKind.Close or PieceKind.Placeholder)
                    continue;
                return p;
            }
            return null;
        }
        Piece? Previous(int i)
        {
            for (var j = i - 1; j >= 0; j--)
                if (pieces[j].Kind is PieceKind.Cluster or PieceKind.Atomic)
                    return pieces[j];
            return null;
        }
        for (var i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            var next = Next(i, skipEdges: true);
            switch (piece.Kind)
            {
                case PieceKind.Cluster:
                    if (!piece.Wraps)
                        break;
                    if (piece.Space)
                        piece.BreakAfter = next is null || !next.Space;
                    else if (piece.Char is '-' or '‐' or '–' or '—' or '​' or '/' && piece.Char is not '/')
                    {
                        var previous = Previous(i);
                        piece.BreakAfter = piece.Char == '​' || piece.Char == '—'
                            || (previous is { Kind: PieceKind.Cluster } && char.IsLetterOrDigit(previous.Char) && next is { Kind: PieceKind.Cluster } && char.IsLetterOrDigit(next.Char));
                    }
                    else if (next is { Kind: PieceKind.Atomic, Wraps: true } && !char.IsPunctuation(piece.Char))
                        piece.BreakAfter = true;
                    if (piece.BreakAll && !piece.BreakAfter && next is { Kind: PieceKind.Cluster, Space: false })
                        piece.BreakAfter = BreakAllAllows(piece.Char, next.Char);
                    break;
                case PieceKind.Atomic:
                    if (piece.Wraps && next is not null && !(next.Kind == PieceKind.Cluster && (next.Space || char.IsPunctuation(next.Char))))
                        piece.BreakAfter = true;
                    break;
            }
        }
    }

    /// <summary>The UAX #14 line-break classes word-break: break-all looks at, for the scripts the game uses.</summary>
    enum BreakClass { None, AL, NU, IS, EX, CL, CP, OP, PR, PO, SY, HY, BA }

    /// <summary>
    /// A character's line-break class as Blink's break-all reads it (LineBreakPropertyValue, <c>text_break_iterator.cc</c>:
    /// ICU's, with '+' made alphabetic): letters AL, digits NU, and the ASCII punctuation's own classes; anything else
    /// (quotation marks, CJK, other scripts' punctuation) adds no opportunity here.
    /// </summary>
    static BreakClass BreakAllClass(char c) => c switch
    {
        ',' or '.' or ':' or ';' => BreakClass.IS,
        '!' or '?' => BreakClass.EX,
        '}' => BreakClass.CL,
        ')' or ']' => BreakClass.CP,
        '(' or '[' or '{' => BreakClass.OP,
        '$' or '\\' => BreakClass.PR,
        '%' => BreakClass.PO,
        '/' => BreakClass.SY,
        '-' => BreakClass.HY,
        '|' => BreakClass.BA,
        '+' or '#' or '&' or '*' or '@' or '^' or '_' or '`' or '~' or '<' or '=' or '>' => BreakClass.AL,
        _ when char.IsDigit(c) && c < 128 => BreakClass.NU,
        _ when char.IsLetter(c) => BreakClass.AL,
        _ => BreakClass.None,
    };

    /// <summary>
    /// word-break: break-all's opportunity between two characters (ShouldBreakAfterBreakAll and
    /// kBreakAllLineBreakClassTable, <c>text_break_iterator.cc</c>; LineBreakType::kBreakAll, which
    /// LineBreaker::SetCurrentStyleForce picks): after a letter, a digit, a solidus or a break-after character before a
    /// letter, a digit, an opening punctuation or a prefix; after closing punctuation, an exclamation, an infix separator
    /// or a postfix before a letter or a digit (and a few prefix and postfix pairs). (Its LB21 check keeps breaks away
    /// from before break-after characters but the vertical line, the one break-after character classed here.)
    /// </summary>
    static bool BreakAllAllows(char last, char current)
    {
        var after = BreakAllClass(current);
        return BreakAllClass(last) switch
        {
            BreakClass.AL or BreakClass.NU or BreakClass.SY or BreakClass.BA => after is BreakClass.AL or BreakClass.BA or BreakClass.NU or BreakClass.OP or BreakClass.PR,
            BreakClass.CL or BreakClass.CP => after is BreakClass.AL or BreakClass.BA or BreakClass.NU or BreakClass.PR,
            BreakClass.EX or BreakClass.PO => after is BreakClass.AL or BreakClass.BA or BreakClass.NU or BreakClass.PO or BreakClass.PR,
            BreakClass.IS => after is BreakClass.AL or BreakClass.BA or BreakClass.NU,
            BreakClass.PR => after is BreakClass.PO,
            BreakClass.HY => after is BreakClass.NU,
            _ => false,
        };
    }

    // ---------- Atomic inlines ----------

    void LayoutAtomics(Paragraph paragraph, LayoutBox root, float availableWidth, float percentHeight)
    {
        foreach (var piece in paragraph.Pieces)
        {
            if (piece.Kind != PieceKind.Atomic)
                continue;
            var box = piece.Box;
            var space = Space.For(availableWidth, percentHeight);
            space.ShrinkToFit = true;
            box.Container = root;
            box.InlineRoot = root;
            _engine.LayoutAtomic(box, space);
            piece.Width = box.MarginBoxWidth;
        }
    }

    // ---------- Line breaking ----------

    readonly record struct LineRange(int Start, int End, bool Forced);

    List<LineRange> BreakLines(List<Piece> pieces, float available, LayoutBox root)
    {
        // One 1/64 more than there is still fits (LineBreaker's AvailableWidthToFit).
        available += LayoutUnit.FromRaw(1);
        var lines = new List<LineRange>();
        var start = 0;
        while (start < pieces.Count)
        {
            // Collapsible spaces at the start of a line are removed.
            var first = start;
            while (first < pieces.Count && (pieces[first].Collapsible || pieces[first].Kind is PieceKind.Open or PieceKind.Close or PieceKind.Placeholder))
            {
                if (pieces[first].Collapsible)
                    pieces[first].Removed = true;
                first++;
            }
            // The text items before the open one, each rounded up as Blink measures them, and the open one's width so far.
            // In an item the line starts inside, both ends are positions in the whole item's shape, each rounded up
            // (ShapingLineBreaker::ShapeLine over ShapeResult's cached positions): the raw one of its start, and what the
            // rounded one takes from the room.
            var started = first < pieces.Count ? StartIn(pieces[first]) : default;
            // Kerned from its start to its end a line is always shaped by itself, and taken whether it fits so or not.
            bool Whole(Piece last) => last.Kind == PieceKind.Cluster && last.Shaped == pieces[first].Shaped && last.Cluster!.End <= started.Safe;
            (int End, bool Forced) Line(double room)
            {
                var (closed, open, end, forced) = (0d, 0d, -1, false);
                var (begin, taken, _) = started;
                Piece? item = null;
                double End(double width) => closed + LayoutUnit.Ceil(begin + width) - taken;
                void Close()
                {
                    closed += LayoutUnit.Ceil(open);
                    (open, begin, taken) = (0, 0, 0);
                }
                var lastBreak = -1;
                var hasContent = false;
                for (var i = start; i < pieces.Count; i++)
                {
                    var piece = pieces[i];
                    if (piece.Kind == PieceKind.Break)
                    {
                        end = i + 1;
                        forced = true;
                        break;
                    }
                    if (piece.Removed)
                        continue;
                    if (piece.Kind != PieceKind.Cluster || piece.Box != item?.Box || piece.Shaped != item.Shaped)
                    {
                        if (item is not null)
                            Close();
                        item = piece.Kind == PieceKind.Cluster ? piece : null;
                    }
                    if (item is null)
                        closed += piece.Width;
                    else
                        open += piece.Width;
                    var content = piece.Kind is PieceKind.Atomic || (piece.Kind == PieceKind.Cluster && !piece.Space);
                    if (content && hasContent && End(open) > room)
                    {
                        if (lastBreak >= start)
                            end = lastBreak + 1;
                        else if (piece.Anywhere && piece.Kind == PieceKind.Cluster)
                            end = i;
                        else
                        {
                            // No opportunity on the line: the content overflows up to the next one.
                            end = pieces.Count;
                            for (var j = i; j < pieces.Count; j++)
                            {
                                if (pieces[j].Kind == PieceKind.Break)
                                {
                                    end = j;
                                    break;
                                }
                                if (pieces[j].BreakAfter)
                                {
                                    end = j + 1;
                                    break;
                                }
                            }
                        }
                        break;
                    }
                    if (content)
                        hasContent = true;
                    // A word whose last letter is wider without the space after it (EndsWithout) must fit so, or the line ends before it.
                    if (piece.BreakAfter && (lastBreak < start || i == start || !piece.Space || piece.Cluster!.SafeBefore || !EndsWithout(pieces[i - 1], piece, root) || Whole(pieces[i - 1])
                        || EndFits(pieces[i - 1], room - closed + taken)))
                        lastBreak = i;
                }
                return (end < 0 ? pieces.Count : end, forced);
            }
            // The width of a line that begins inside a text item and ends in it.
            double? LineIn(int first, int end)
            {
                var last = end - 1;
                while (last > first && (pieces[last].Kind != PieceKind.Cluster || pieces[last].Space))
                    last--;
                if (started.Position == 0 || last < first || pieces[last].Shaped != pieces[first].Shaped)
                    return null;
                var width = 0d;
                for (var i = first; i < last; i++)
                    width += pieces[i].Width;
                return LayoutUnit.Ceil(width + (last + 1 < pieces.Count && EndsWithout(pieces[last], pieces[last + 1], root) || Whole(pieces[last]) ? EndWidth(pieces[last]) : pieces[last].Width));
            }
            var (end, forced) = Line(available);
            // Measured by itself (its own letters' widths, rounded up once) a line can come out wider than by its places in the
            // whole item; then it is broken again, a pixel narrower than it came out (LineBreaker::HandleOverflow).
            if (LineIn(first, end) is { } width && width > available && Line(Math.Min(available, width - 1)) is var shorter && shorter.End < end)
                (end, forced) = shorter;
            if (!forced)
            {
                // The line keeps the ends of inline boxes that close right after the break.
                while (end < pieces.Count && pieces[end].Kind is PieceKind.Close or PieceKind.Placeholder)
                    end++;
                // A forced break right after the content also ends this line.
                if (end < pieces.Count && pieces[end].Kind == PieceKind.Break)
                {
                    end++;
                    forced = true;
                }
            }
            if (end <= start)
                end = start + 1;
            // Collapsible spaces at the end of the line are removed.
            Piece? space = null;
            for (var i = end - 1; i >= start; i--)
            {
                var piece = pieces[i];
                if (piece.Kind is PieceKind.Open or PieceKind.Close or PieceKind.Placeholder or PieceKind.Break)
                    continue;
                if (piece.Collapsible)
                {
                    piece.Removed = true;
                    space = piece;
                    continue;
                }
                if (space is not null && (EndsWithout(piece, space, root) || Whole(piece)))
                    piece.Width = EndWidth(piece);
                break;
            }
            lines.Add(new LineRange(start, end, forced));
            start = end;
        }
        return lines;
    }

    /// <summary>
    /// Whether a letter at the end of a line gets the width it has without the space after it, which is gone and may have been kerned
    /// with it (LineBreaker::TruncateLineEndResult): where the exact end shows (NeedsAccurateEndPosition: the text isn't aligned to
    /// the start, or what holds it has a background, a border or a decoration). A min-content size keeps the kerning
    /// (HandleTextForFastMinContent).
    /// </summary>
    static bool EndsWithout(Piece last, Piece space, LayoutBox root)
    {
        if (last.Kind != PieceKind.Cluster || last.Shaped != space.Shaped)
            return false;
        var holder = last.Parent;
        while (holder is { IsAnonymous: true, Parent: { } above })
            holder = above;
        var s = holder.Style;
        return !(root.Style.TextAlign is TextAlignment.Start or TextAlignment.Left && s.BackgroundColor.A == 0 && s.Backgrounds.Length == 0 && s.BoxShadows.Length == 0
            && s.BorderLeft + s.BorderTop + s.BorderRight + s.BorderBottom == 0 && last.Style.AppliedDecorations.Length == 0);
    }

    /// <summary>
    /// Whether a line may end with this letter when nothing follows: the letters since the last place its text item can be cut,
    /// shaped again, must fit between that place's rounded-up position and <paramref name="end"/> (ShapingLineBreaker::ShapeLine,
    /// reshape_line_end).
    /// </summary>
    bool EndFits(Piece last, double end)
    {
        var (clusters, text) = (last.Shaped!.Clusters, last.Shaped.Text);
        var i = clusters.FindIndex(c => c.Start == last.Cluster!.Start);
        while (i > 0 && !clusters[i].SafeBefore)
            i--;
        var position = 0d;
        for (var j = 0; j < i; j++)
            position += clusters[j].Width;
        return LayoutUnit.Ceil(position) + Shape(text[clusters[i].Start..last.Cluster!.End], last.Shaped.Font, last.Style).Clusters.Sum(c => (double)c.Width) <= end;
    }

    /// <summary>A letter's width at the end of a line, its word shaped without what follows.</summary>
    float EndWidth(Piece last)
    {
        var (text, end) = (last.Shaped!.Text, last.Cluster!.End);
        var start = last.Cluster.Start;
        while (start > 0 && text[start - 1] != ' ')
            start--;
        return Shape(text[start..end], last.Shaped.Font, last.Style).Clusters[^1].Width;
    }

    /// <summary>
    /// Where a line's first letter stands in its text item's shape (0 for anything else), and what its rounded-up position takes
    /// from the room: where the item was shaped across the line's start, the letters up to the next place it can be cut are
    /// shaped again, and the difference in their rounded widths counts too (ShapingLineBreaker::ShapeLine). Last, where in the
    /// text that place is, if the line doesn't start at one.
    /// </summary>
    (double Position, double Taken, int Safe) StartIn(Piece first)
    {
        if (first is not { Kind: PieceKind.Cluster, Cluster: { Start: > 0 } cluster, Shaped: { } shaped })
            return default;
        var clusters = shaped.Clusters;
        var position = 0d;
        var i = 0;
        for (; i < clusters.Count && clusters[i].Start < cluster.Start; i++)
            position += clusters[i].Width;
        var taken = LayoutUnit.Ceil(position);
        if (i == clusters.Count || clusters[i].SafeBefore)
            return (position, taken, 0);
        var safe = position;
        do
            safe += clusters[i++].Width;
        while (i < clusters.Count && !clusters[i].SafeBefore);
        var end = i < clusters.Count ? clusters[i].Start : shaped.Text.Length;
        var again = Shape(shaped.Text[cluster.Start..end], shaped.Font, first.Style).Clusters.Sum(c => (double)c.Width);
        return (position, LayoutUnit.Ceil(safe) - LayoutUnit.Ceil(again), end);
    }

    // ---------- Layout ----------

    sealed class BoxState
    {
        public LayoutBox Box = null!;
        public BoxState? Parent;
        public Metrics Metrics;
        /// <summary>The box's baseline relative to the root's baseline (positive = lower).</summary>
        public float Shift;
        public bool ShiftDone;
        /// <summary>vertical-align: top (true) or bottom (false).</summary>
        public bool? AlignEdge;
        public bool HasContent;
        /// <summary>
        /// The box's layout bounds around its baseline: its own font's and, where line-height is normal, those of every fallback font its
        /// text used, each with its own line gap shared out (Blink's <c>AccumulateUsedFonts</c>).
        /// </summary>
        public float Above => MathF.Max(Metrics.Above, _usedAbove);
        public float Below => MathF.Max(Metrics.Below, _usedBelow);
        public void Unite(Metrics used) => (_usedAbove, _usedBelow) = (MathF.Max(_usedAbove, used.Above), MathF.Max(_usedBelow, used.Below));
        float _usedAbove = float.NegativeInfinity, _usedBelow = float.NegativeInfinity;
        public float FragmentStart, FragmentEnd = float.NaN;
        public bool StartsHere, EndsHere;
        public LineItem? Item;
    }

    readonly record struct Placed(LineItem Item, BoxState Parent, float Ascent);

    /// <summary>Lays out the block's inline content in lines of the given width (its content width).</summary>
    public InlineContent Layout(LayoutBox root, float availableWidth, float percentHeight)
    {
        var paragraph = Collect(root, intrinsic: false);
        LayoutAtomics(paragraph, root, availableWidth, percentHeight);
        var pieces = paragraph.Pieces;
        var content = new InlineContent();
        var s = root.Style;
        foreach (var piece in pieces)
            if (piece.Kind == PieceKind.Open)
                piece.Box.Fragments = [];

        var ranges = BreakLines(pieces, availableWidth, root);
        // -webkit-line-clamp: lines after the clamp are laid out but hidden, and don't count for the height.
        var clamp = s.Display == Display.WebkitBox && s.LineClamp > 0 ? s.LineClamp : int.MaxValue;
        var clamped = ranges.Count > clamp;
        var visibleBottom = float.NaN;
        var ellipsisOverflow = s.TextOverflow == TextOverflow.Ellipsis && s.OverflowX != Overflow.Visible;
        var rootMetrics = MetricsFor(s);
        var top = root.ContentTop;
        var open = new List<LayoutBox>();

        for (var l = 0; l < ranges.Count; l++)
        {
            var range = ranges[l];
            var line = new LineBox { Top = top };

            // What's visible: everything that fits before an ellipsis.
            var fullWidth = LineWidth(pieces, range);
            GlyphRun? ellipsis = null;
            var limit = range.End;
            if ((clamped && l == clamp - 1) || (ellipsisOverflow && fullWidth > availableWidth + LayoutUnit.FromRaw(1)))
            {
                if (availableWidth > 0)
                    ellipsis = EllipsisRun(s);
                limit = EllipsisCut(pieces, range, ellipsis is null ? null : availableWidth - LayoutUnit.Ceil(ellipsis.Width));
            }
            bool Visible(int i) => i < limit || pieces[i].Kind is PieceKind.Close or PieceKind.Placeholder;

            // The line's width, alignment and justification.
            // Spaces right before an ellipsis stay (Chromium keeps them); otherwise end-of-line spaces hang.
            var trailing = ellipsis is not null ? limit : TrailingStart(pieces, range.Start, Math.Min(limit, range.End));
            var lineWidth = SnappedWidth(pieces, range.Start, range.End, i => Visible(i) && !pieces[i].Removed && (i < trailing || pieces[i].Kind != PieceKind.Cluster));
            // The alignment counts the whole line, not what an ellipsis leaves of it: one too long starts at the box's start
            // (Blink's CreateLine aligns before it truncates).
            var free = availableWidth - (limit < range.End ? LineWidth(pieces, range) : lineWidth);
            if (ellipsis is not null)
                lineWidth += ellipsis.Width;
            var lastLine = l == ranges.Count - 1 || range.Forced || (clamped && l == clamp - 1);
            // Lines too long for the box are start-aligned and overflow at the end (CSS Text 3 §6.1).
            var offset = 0f;
            if (!float.IsInfinity(availableWidth) && free > 0)
                offset = s.TextAlign switch
                {
                    TextAlignment.Center => LayoutUnit.Divide(free, 2),
                    TextAlignment.Right or TextAlignment.End => free,
                    _ => 0f,
                };
            var justifyExtra = 0f;
            if (s.TextAlign == TextAlignment.Justify && !lastLine && free > 0 && ellipsis is null)
            {
                var spaces = 0;
                for (var i = range.Start; i < trailing; i++)
                    if (pieces[i].Kind == PieceKind.Cluster && pieces[i].Space && !pieces[i].Removed)
                        spaces++;
                if (spaces > 0)
                    justifyExtra = free / spaces;
            }
            line.Left = root.ContentLeft + offset;
            line.Width = lineWidth;

            // Boxes, text and atomics along the line.
            var states = new Dictionary<LayoutBox, BoxState>();
            var rootState = new BoxState { Box = root, Metrics = rootMetrics, ShiftDone = true };
            states[root] = rootState;
            BoxState StateOf(LayoutBox box)
            {
                if (box == root)
                    return rootState;
                if (states.TryGetValue(box, out var state))
                    return state;
                var parentState = box.Parent is { } parent ? StateOf(parent) : rootState;
                state = new BoxState { Box = box, Parent = parentState, Metrics = MetricsFor(box.Style) };
                states[box] = state;
                return state;
            }
            var items = new List<LineItem>();
            var placed = new List<Placed>();
            var x = line.Left;
            foreach (var box in open)
            {
                var state = StateOf(box);
                state.FragmentStart = x;
                state.Item = new LineItem { Kind = LineItemKind.InlineBox, Box = box };
                items.Add(state.Item);
            }
            LineItem? text = null;
            ShapedText? textShape = null;
            var textWidth = 0d;
            // A text item's advance is its width rounded up to a LayoutUnit (Blink's snapped width).
            void CloseText()
            {
                if (text is not null && !text.Hanging)
                {
                    x = text.X + (float)LayoutUnit.Ceil(textWidth);
                    text.Width = x - text.X;
                    text.Run!.Width = text.Width;
                }
                text = null;
            }
            var placeholders = new List<(LayoutBox Box, float X)>();
            var breaks = new List<(LayoutBox Box, float X, BoxState State)>();
            // What an ellipsis takes the place of still lies on the line, only not seen: the inline boxes around it keep their
            // extent and the line its height (LineTruncator hides text and atomics where they are, after both are found).
            var cut = float.NaN;
            var fullTrailing = limit < range.End ? TrailingStart(pieces, range.Start, range.End) : trailing;
            for (var i = range.Start; i < range.End; i++)
            {
                var hidden = i >= limit;
                if (hidden && float.IsNaN(cut))
                {
                    cut = text is null ? x : text.X + (float)LayoutUnit.Ceil(textWidth);
                    if (text is not null)
                    {
                        text.Width = text.Run!.Width = cut - text.X;
                        text = new LineItem { Kind = LineItemKind.Text, Box = text.Box, X = text.X, Run = new GlyphRun { Font = text.Run.Font, Style = text.Run.Style } };
                    }
                }
                var piece = pieces[i];
                switch (piece.Kind)
                {
                    case PieceKind.Open:
                    {
                        CloseText();
                        var box = piece.Box;
                        var state = StateOf(box);
                        x += box.Margin.Left;
                        state.FragmentStart = x;
                        state.StartsHere = true;
                        x += box.Border.Left + box.Padding.Left;
                        state.Item = new LineItem { Kind = LineItemKind.InlineBox, Box = box };
                        items.Add(state.Item);
                        open.Add(box);
                        if (box.Border.Horizontal + box.Padding.Horizontal + box.Margin.Horizontal != 0)
                            MarkContent(state);
                        break;
                    }
                    case PieceKind.Close:
                    {
                        CloseText();
                        var box = piece.Box;
                        var state = StateOf(box);
                        open.Remove(box);
                        x += box.Padding.Right + box.Border.Right;
                        state.FragmentEnd = x;
                        state.EndsHere = true;
                        x += box.Margin.Right;
                        if (box.Border.Horizontal + box.Padding.Horizontal + box.Margin.Horizontal != 0)
                            MarkContent(state);
                        break;
                    }
                    case PieceKind.Cluster:
                    {
                        var atEnd = piece.Space && i >= (hidden ? fullTrailing : trailing);
                        if (piece.Removed || (atEnd && piece.Collapsible))
                            break;
                        // Preserved spaces at the end of a line hang past it, in a fragment of their own.
                        var hanging = atEnd && !piece.Collapsible;
                        var state = StateOf(piece.Parent);
                        MarkContent(state);
                        var shaped = piece.Shaped!;
                        if (text is null || text.Box != piece.Box || textShape != shaped || text.Hanging != hanging)
                        {
                            CloseText();
                            text = new LineItem
                            {
                                Kind = LineItemKind.Text,
                                Box = piece.Box,
                                Run = new GlyphRun { Font = shaped.Font, Style = TextStyleFor(piece.Style) },
                                X = x,
                                TextStart = piece.TextStart,
                                TextEnd = piece.TextEnd,
                                // A fragment's box uses the primary font's metrics, whatever font draws the glyphs.
                                Ascent = PrimaryMetrics(piece.Style).Ascent,
                                Descent = PrimaryMetrics(piece.Style).Descent,
                                Hanging = hanging,
                            };
                            text.Run.X = x;
                            textWidth = 0;
                            textShape = shaped;
                            if (!hidden)
                            {
                                items.Add(text);
                                placed.Add(new Placed(text, state, 0));
                            }
                            if (shaped.Font.Face != FontFor(piece.Style).Face && piece.Style.LineHeight.Kind == LineHeightKind.Normal)
                                state.Unite(NormalMetrics(shaped.Font.Face, piece.Style));
                        }
                        var cluster = piece.Cluster!;
                        var origin = shaped.Glyphs[cluster.GlyphStart].X;
                        var glyphStart = text.Run!.Glyphs.Count;
                        for (var g = 0; g < cluster.GlyphCount; g++)
                        {
                            var glyph = shaped.Glyphs[cluster.GlyphStart + g];
                            text.Run!.Glyphs.Add(glyph with { X = (float)textWidth + (glyph.X - origin) });
                        }
                        var clusterX = x;
                        textWidth += piece.Width;
                        if (piece.Space && justifyExtra > 0)
                            textWidth += justifyExtra;
                        x = (float)(text.X + textWidth);
                        (text.Clusters ??= []).Add(new ItemCluster(piece.TextStart, piece.TextEnd, clusterX, x - clusterX, glyphStart, cluster.GlyphCount));
                        text.Width = text.Run!.Width = (float)textWidth;
                        text.TextEnd = piece.TextEnd;
                        break;
                    }
                    case PieceKind.Atomic:
                    {
                        CloseText();
                        var box = piece.Box;
                        var state = StateOf(piece.Parent);
                        MarkContent(state);
                        box.X = x + box.Margin.Left;
                        var item = new LineItem { Kind = LineItemKind.Atomic, Box = box, X = x, Width = piece.Width };
                        if (!hidden)
                            items.Add(item);
                        placed.Add(new Placed(item, state, AtomicMetrics(box).Ascent));
                        x += piece.Width;
                        break;
                    }
                    case PieceKind.Break:
                    {
                        CloseText();
                        var state = StateOf(piece.Parent);
                        MarkContent(state);
                        if (piece.Box.Type == BoxType.LineBreak)
                            breaks.Add((piece.Box, x, state));
                        else
                        {
                            // A preserved newline: an empty fragment of its text at the end of the line.
                            var font = FontFor(piece.Style);
                            var (ascent, descent, _) = TextLayout.Metrics(font.Face, piece.Style.FontSize, piece.Style.SubpixelPositioning);
                            var newline = new LineItem
                            {
                                Kind = LineItemKind.Text,
                                Box = piece.Box,
                                Run = new GlyphRun { Font = font, Style = TextStyleFor(piece.Style), X = x },
                                X = x,
                                TextStart = piece.TextStart,
                                TextEnd = piece.TextStart,
                                Ascent = ascent,
                                Descent = descent,
                            };
                            items.Add(newline);
                            placed.Add(new Placed(newline, state, 0));
                        }
                        break;
                    }
                    case PieceKind.Placeholder:
                        placeholders.Add((piece.Box, x));
                        break;
                }
            }
            CloseText();
            if (ellipsis is not null)
            {
                if (float.IsNaN(cut))
                    cut = x;
                ellipsis.X = cut;
                var item = new LineItem { Kind = LineItemKind.Generated, Owner = root, Run = ellipsis, X = cut, Width = ellipsis.Width, Ascent = rootMetrics.Ascent, Descent = rootMetrics.Descent };
                items.Add(item);
                placed.Add(new Placed(item, rootState, 0));
                MarkContent(rootState);
                x = MathF.Max(x, cut + ellipsis.Width);
            }
            foreach (var box in open)
                StateOf(box).FragmentEnd = x;

            // Vertical alignment: the line's extent around the root's baseline.
            var hasContent = rootState.HasContent || states.Values.Any(st => st.HasContent);
            float minTop = -rootState.Above, maxBottom = rootState.Below;
            var edgeAligned = new List<(float Height, bool Top)>();
            foreach (var state in states.Values)
            {
                if (state == rootState || !state.HasContent)
                    continue;
                ComputeShift(state);
                if (state.AlignEdge is { } isTop)
                {
                    edgeAligned.Add((state.Above + state.Below, isTop));
                    continue;
                }
                minTop = MathF.Min(minTop, state.Shift - state.Above);
                maxBottom = MathF.Max(maxBottom, state.Shift + state.Below);
            }
            var atomicShift = new Dictionary<LineItem, float>();
            foreach (var (item, parent, ascent) in placed)
            {
                if (item.Kind != LineItemKind.Atomic)
                    continue;
                ComputeShift(parent);
                var box = item.Box!;
                var descent = box.MarginBoxHeight - ascent;
                var align = box.Style.VerticalAlign;
                var shift = align switch
                {
                    VerticalAlignKind.Middle => parent.Shift + MiddleShift(ascent, descent, parent.Metrics.XHeight),
                    VerticalAlignKind.TextTop => parent.Shift - parent.Metrics.Ascent + ascent,
                    VerticalAlignKind.TextBottom => parent.Shift + parent.Metrics.Descent - descent,
                    VerticalAlignKind.Sub => parent.Shift + SubShift(parent.Box.Style.FontSize),
                    VerticalAlignKind.Super => parent.Shift - SuperShift(parent.Box.Style.FontSize),
                    VerticalAlignKind.Length => parent.Shift - LayoutUnit.Truncate(box.Style.VerticalAlignLength.ResolveOr(MetricsFor(box.Style).LineHeight, 0)),
                    _ => parent.Shift,
                };
                if (align is VerticalAlignKind.Top or VerticalAlignKind.Bottom)
                {
                    edgeAligned.Add((box.MarginBoxHeight, align == VerticalAlignKind.Top));
                    continue;
                }
                atomicShift[item] = shift;
                minTop = MathF.Min(minTop, shift - ascent);
                maxBottom = MathF.Max(maxBottom, shift + descent);
            }
            var lineHeight = maxBottom - minTop;
            foreach (var (height, isTop) in edgeAligned)
            {
                if (height <= lineHeight)
                    continue;
                if (isTop)
                    maxBottom = minTop + height;
                else
                    minTop = maxBottom - height;
                lineHeight = height;
            }
            if (!hasContent)
            {
                // A line with nothing but empty inline boxes and placeholders takes no room.
                lineHeight = 0;
                minTop = 0;
            }
            line.Height = lineHeight;
            line.Baseline = top - minTop;

            // Final positions.
            foreach (var state in states.Values)
            {
                if (state == rootState || state.AlignEdge is not { } isTop)
                    continue;
                state.Shift = (isTop ? top + state.Above : top + lineHeight - state.Below) - line.Baseline;
            }
            foreach (var (item, parent, ascent) in placed)
            {
                switch (item.Kind)
                {
                    case LineItemKind.Text:
                    case LineItemKind.Generated:
                        item.Baseline = line.Baseline + parent.Shift;
                        break;
                    case LineItemKind.Atomic:
                    {
                        var box = item.Box!;
                        float y;
                        if (atomicShift.TryGetValue(item, out var shift))
                            y = line.Baseline + shift - ascent;
                        else
                            y = box.Style.VerticalAlign == VerticalAlignKind.Top ? top : top + lineHeight - box.MarginBoxHeight;
                        box.Y = y + box.Margin.Top;
                        item.Baseline = y + ascent;
                        box.RelativeOffset = LayoutEngine.RelativeOffset(box.Style, availableWidth, percentHeight);
                        break;
                    }
                }
            }
            foreach (var state in states.Values)
            {
                if (state == rootState || state.Item is null)
                    continue;
                var box = state.Box;
                var baseline = line.Baseline + state.Shift;
                var fragmentEnd = MathF.Max(state.FragmentStart, float.IsNaN(state.FragmentEnd) ? x : state.FragmentEnd);
                // On a line with no content the box has no height either.
                var rect = hasContent
                    ? RectF.FromEdges(state.FragmentStart, baseline - state.Metrics.Ascent - box.Padding.Top - box.Border.Top,
                        fragmentEnd, baseline + state.Metrics.Descent + box.Padding.Bottom + box.Border.Bottom)
                    : new RectF(state.FragmentStart, top, fragmentEnd - state.FragmentStart, 0);
                var fragment = new InlineFragment(rect, state.StartsHere, state.EndsHere, content.Lines.Count);
                state.Item.Fragment = fragment;
                (box.Fragments ??= []).Add(fragment);
            }
            foreach (var (box, bx, state) in breaks)
            {
                var m = MetricsFor(box.Style);
                var baseline = line.Baseline + state.Shift;
                box.Container = root;
                box.InlineRoot = root;
                box.Fragments = [new InlineFragment(new RectF(bx, baseline - m.Ascent, 0, m.Ascent + m.Descent), true, true, content.Lines.Count)];
            }
            foreach (var (box, px) in placeholders)
            {
                box.StaticContainer = root;
                box.StaticPosition = new Vector2(px, top);
            }
            if (!hasContent)
                continue;
            line.Hidden = clamped && l >= clamp;
            line.Items.AddRange(items);
            content.Lines.Add(line);
            content.Right = MathF.Max(content.Right, line.Left + MathF.Max(lineWidth, fullWidth));
            top += lineHeight;
            if (clamped && l == clamp - 1)
                visibleBottom = top;
        }
        content.OverflowHeight = top - root.ContentTop;
        content.Height = (float.IsNaN(visibleBottom) ? top : visibleBottom) - root.ContentTop;
        foreach (var piece in pieces)
            if (piece.Kind == PieceKind.Open)
                piece.Box.RelativeOffset = LayoutEngine.RelativeOffset(piece.Box.Style, availableWidth, percentHeight);
        return content;
    }

    /// <summary>Blink's sub/super baseline shifts: a fifth / third of the parent's font size in LayoutUnits (1/64 px, truncated), plus one.</summary>
    /// <summary>
    /// vertical-align: middle as Blink shifts the box (<c>inline_box_state.cc</c>, kMiddle): a LayoutUnit half of its ascent
    /// less its descent, less the parent font's x-height halved and rounded to a LayoutUnit (downward positive here).
    /// </summary>
    static float MiddleShift(float ascent, float descent, float parentXHeight) =>
        LayoutUnit.Round(parentXHeight / 2) * -1 + LayoutUnit.Divide(ascent - descent, 2);

    static float SubShift(float parentFontSize) => MathF.Floor(parentFontSize / 5 * 64) / 64 + 1;
    static float SuperShift(float parentFontSize) => MathF.Floor(parentFontSize / 3 * 64) / 64 + 1;

    static void MarkContent(BoxState state)
    {
        for (var s = state; s is not null && !s.HasContent; s = s.Parent)
            s.HasContent = true;
    }

    static void ComputeShift(BoxState state)
    {
        if (state.ShiftDone || state.Parent is null)
            return;
        var parent = state.Parent;
        ComputeShift(parent);
        var subShift = SubShift(parent.Box.Style.FontSize);
        var superShift = SuperShift(parent.Box.Style.FontSize);
        var p = parent.Metrics;
        var style = state.Box.Style;
        state.ShiftDone = true;
        state.Shift = style.VerticalAlign switch
        {
            VerticalAlignKind.Sub => parent.Shift + subShift,
            VerticalAlignKind.Super => parent.Shift - superShift,
            VerticalAlignKind.TextTop => parent.Shift - p.Ascent + state.Above,
            VerticalAlignKind.TextBottom => parent.Shift + p.Descent - state.Below,
            VerticalAlignKind.Middle => parent.Shift + MiddleShift(state.Above, state.Below, p.XHeight),
            VerticalAlignKind.Length => parent.Shift - LayoutUnit.Truncate(style.VerticalAlignLength.ResolveOr(state.Metrics.LineHeight, 0)),
            _ => parent.Shift,
        };
        if (style.VerticalAlign is VerticalAlignKind.Top or VerticalAlignKind.Bottom)
            state.AlignEdge = style.VerticalAlign == VerticalAlignKind.Top;
    }

    /// <summary>An inline-block's baseline is its last line's, unless it clips its overflow or has no lines (then its bottom margin edge); replaced elements sit on their bottom margin edge.</summary>
    static (float Ascent, float Descent) AtomicMetrics(LayoutBox box)
    {
        var height = box.MarginBoxHeight;
        float? baseline = box.Type switch
        {
            BoxType.Replaced => box.LastBaseline,
            BoxType.Flex or BoxType.Grid => box.FirstBaseline,
            _ => box.Style.IsScrollContainer ? null : box.LastBaseline,
        };
        var ascent = baseline is { } b ? box.Margin.Top + b : height;
        return (ascent, height - ascent);
    }

    /// <summary>
    /// The width of the included pieces, with each text item (consecutive clusters of one text box and
    /// shaping run) rounded up to a LayoutUnit as Blink measures it.
    /// </summary>
    static float SnappedWidth(List<Piece> pieces, int start, int end, Func<int, bool> include)
    {
        double total = 0, group = 0;
        LayoutBox? groupBox = null;
        ShapedText? groupShape = null;
        for (var i = start; i < end; i++)
        {
            if (!include(i))
                continue;
            var piece = pieces[i];
            if (piece.Kind == PieceKind.Cluster)
            {
                if (groupBox != piece.Box || groupShape != piece.Shaped)
                {
                    total += LayoutUnit.Ceil(group);
                    group = 0;
                    groupBox = piece.Box;
                    groupShape = piece.Shaped;
                }
                group += piece.Width;
                continue;
            }
            total += LayoutUnit.Ceil(group) + piece.Width;
            group = 0;
            groupBox = null;
            groupShape = null;
        }
        return (float)(total + LayoutUnit.Ceil(group));
    }

    static float LineWidth(List<Piece> pieces, LineRange range)
    {
        var trailing = TrailingStart(pieces, range.Start, range.End);
        return SnappedWidth(pieces, range.Start, range.End, i => !pieces[i].Removed && (i < trailing || pieces[i].Kind != PieceKind.Cluster));
    }

    /// <summary>Where the spaces that hang at the end of a line begin (they don't count for its width).</summary>
    static int TrailingStart(List<Piece> pieces, int start, int end)
    {
        var trailing = end;
        for (var i = end - 1; i >= start; i--)
        {
            var piece = pieces[i];
            if (piece.Kind is PieceKind.Close or PieceKind.Open or PieceKind.Placeholder or PieceKind.Break || piece.Removed)
                continue;
            if (piece.Kind == PieceKind.Cluster && piece.Space)
            {
                trailing = i;
                continue;
            }
            break;
        }
        return trailing;
    }

    /// <summary>
    /// The first piece that no longer fits before an ellipsis at <paramref name="available"/>. What comes first on the line
    /// always stays, a text's first letter or a whole atomic box, however narrow it is (Blink's LineTruncator, TruncateChild);
    /// in a box of no width (null) there is no ellipsis and the whole first text or box stays (EllipsizeChild).
    /// </summary>
    static int EllipsisCut(List<Piece> pieces, LineRange range, float? available)
    {
        // The text items before the open one, each rounded up, and the open one's width so far (LineTruncator::EllipsizeChild:
        // an item's offset on the line and what of the room is left for it; ShapeResult::OffsetToFit in the item).
        var (closed, open) = (0d, 0d);
        Piece? first = null, item = null;
        for (var i = range.Start; i < range.End; i++)
        {
            var piece = pieces[i];
            if (piece.Removed || piece.Kind is PieceKind.Close or PieceKind.Placeholder or PieceKind.Break)
                continue;
            if (piece.Kind != PieceKind.Cluster || piece.Box != item?.Box || piece.Shaped != item.Shaped)
            {
                closed += LayoutUnit.Ceil(open);
                open = 0;
                item = piece.Kind == PieceKind.Cluster ? piece : null;
            }
            var content = piece.Kind is PieceKind.Cluster or PieceKind.Atomic;
            if (content && first != null && (available is { } space ? closed + open + piece.Width > space : piece.Box != first.Box))
                return i;
            if (content)
                first ??= piece;
            if (item is null)
                closed += piece.Width;
            else
                open += piece.Width;
        }
        return range.End;
    }

    GlyphRun EllipsisRun(ComputedStyle style)
    {
        var font = FontFor(style);
        // Without letter spacing: Blink adds that to a paragraph's own text only (LineTruncator::SetupEllipsis).
        var shaped = Shape("\u2026", Fonts.ResolveFor(0x2026, font) ?? font, style, spacing: false);
        var run = new GlyphRun { Font = shaped.Font, Style = TextStyleFor(style) };
        run.Glyphs.AddRange(shaped.Glyphs);
        run.Width = shaped.Clusters.Sum(c => c.Width);
        return run;
    }

    // ---------- Markers ----------

    /// <summary>Lays out an outside list marker on its own (it is placed by the list item).</summary>
    public (InlineContent Content, float Width, float Height, float Baseline) LayoutMarker(LayoutBox marker)
    {
        LayoutEngine.ResolveEdges(marker, 0);
        var content = Layout(marker, float.PositiveInfinity, float.NaN);
        var width = content.Lines.Count > 0 ? content.Lines.Max(l => l.Width) : 0;
        var baseline = content.Lines.Count > 0 ? content.Lines[0].Baseline : 0;
        return (content, width, content.Height, baseline);
    }

    // ---------- Intrinsic widths ----------

    /// <summary>The min-content or max-content width of the block's inline content (CSS Sizing 3 §5.1).</summary>
    public float IntrinsicWidth(LayoutBox root, bool min)
    {
        var paragraph = Collect(root, intrinsic: true);
        var pieces = paragraph.Pieces;
        foreach (var piece in pieces)
        {
            if (piece.Kind == PieceKind.Atomic)
                piece.Width = _engine.Contribution(piece.Box, min);
            else if (piece.Kind is PieceKind.Open or PieceKind.Close)
            {
                // Percentage padding and margins count as zero here.
                var b = piece.Box;
                var st = b.Style;
                piece.Width = piece.Kind == PieceKind.Open
                    ? Fixed(st.MarginLeft) + st.BorderLeft + Fixed(st.PaddingLeft)
                    : Fixed(st.MarginRight) + st.BorderRight + Fixed(st.PaddingRight);
            }
        }
        var best = 0d;
        var width = 0d;
        var pendingSpaces = 0d;
        var atLineStart = true;
        // Text items round up to LayoutUnits: the open item's raw width is kept apart from the
        // closed width so that rounding it adds no float error (a 1/64 px short sum wraps the line).
        var itemWidth = 0d;
        LayoutBox? itemBox = null;
        ShapedText? itemShape = null;
        // The min-content size of text that wraps goes by each word's positions in the item's shape, both rounded up, so a word
        // inside an item may come out 1/64 px under its own width rounded up (HandleTextForFastMinContent, ShapeResult::CachedWidth).
        var position = 0d;
        var itemStart = 0d;
        // The spaces at the end of the items closed so far: they count once something follows on the line.
        var trailingSpaces = 0d;
        void CloseItem()
        {
            var end = LayoutUnit.Ceil(itemStart + itemWidth);
            width += end - LayoutUnit.Ceil(itemStart);
            trailingSpaces += LayoutUnit.Ceil(itemStart + itemWidth + pendingSpaces) - end;
            itemWidth = itemStart = pendingSpaces = 0;
            itemBox = null;
            itemShape = null;
        }
        foreach (var piece in pieces)
        {
            if (piece.Kind != PieceKind.Cluster || piece.Box != itemBox || piece.Shaped != itemShape)
                CloseItem();
            var from = position;
            if (piece.Kind == PieceKind.Cluster)
            {
                itemBox = piece.Box;
                itemShape = piece.Shaped;
                if (piece.Cluster!.Start == 0)
                    from = 0;
                position = from + piece.Width;
            }
            if (piece.Kind == PieceKind.Break)
            {
                CloseItem();
                best = Math.Max(best, width);
                width = trailingSpaces = 0;
                atLineStart = true;
                continue;
            }
            if (piece.Kind == PieceKind.Placeholder)
                continue;
            if (piece.Kind == PieceKind.Cluster && piece.Space)
            {
                if (atLineStart && piece.Collapsible)
                    continue;
                pendingSpaces += piece.Width;
            }
            else
            {
                if (piece.Kind == PieceKind.Cluster)
                {
                    if (min && piece.Wraps && itemWidth == 0)
                        itemStart = Math.Max(0, from - pendingSpaces);
                    itemWidth += pendingSpaces + piece.Width;
                    pendingSpaces = 0;
                }
                else
                    width += piece.Width;
                if (piece.Kind is PieceKind.Cluster or PieceKind.Atomic)
                {
                    width += trailingSpaces;
                    trailingSpaces = 0;
                    atLineStart = false;
                }
            }
            if (min && (piece.BreakAfter || (piece.AnywhereMin && piece.Kind == PieceKind.Cluster)))
            {
                CloseItem();
                best = Math.Max(best, width);
                width = trailingSpaces = 0;
                atLineStart = true;
            }
        }
        CloseItem();
        return (float)Math.Max(best, width);
    }

    static float Fixed(Length length) => length.IsValue && !length.HasPercent ? LayoutUnit.Truncate(length.Pixels) : 0;
}
