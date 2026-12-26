namespace Statventure.Tests.Ui;

/// <summary>
/// The captures of the old windows of magic, the Magic Tower with its rune circle, the Institute, the spell book, a companion's
/// spells and the twelve Tier 10 scenes (GM7 step C1; Docs/Game/Magic.md, "How it works", "Step C1"; made by
/// Tools/Scripts/make-magic-references.sh). They are whole, of the old game as it is now, and the engine lays each state out as
/// the browser did, so that the port's windows can be held to them.
/// </summary>
public class MagicWindowReferenceTests
{
    static readonly WindowCaptures Captures = new("magic");

    public static TheoryData<float, string> States => Captures.States;

    public static TheoryData<float, string> Pictures => Captures.Pictures;

    [Fact]
    public void BothScalesHaveTheSameStates() => Assert.Equal(Captures.NamesOf(1), Captures.NamesOf(1.65f));

    [Fact]
    public void EveryStateHasAPictureAtScaleOne() => Assert.Equal(Captures.NamesOf(1), Captures.PicturesOf(1));

    [Fact]
    public void ThePicturesAreTheOnesNamed() => Captures.ThePicturesAreTheOnesNamed();

    [Theory]
    [InlineData(1f)]
    [InlineData(1.65f)]
    public void TheCapturesAreOfTheOldGameAsItIsNow(float scale) => Captures.AreOfTheOldGameAsItIsNow(scale);

    [Theory]
    [MemberData(nameof(Pictures))]
    public void TheStateHasItsPicture(float scale, string name) => Captures.TheStateHasItsPicture(scale, name);

    // The symbols of the companion's sheet, in a serif the fallback font is deeper than: a line-height: normal line takes only the
    // ascent of a fallback font (Docs/Engine-Plan.md, the known gaps of 2026-11-14, step 7; waits for the user's go).
    static readonly string[] DeepSymbols = ["▣", "◈", "♟", "✦"];

    [Theory]
    [MemberData(nameof(States))]
    public void TheEngineLaysTheStateOutLikeTheBrowser(float scale, string name) =>
        Captures.TheEngineLaysTheStateOutLikeTheBrowser(scale, name, name == "companion-spells" ? DeepSymbols : []);
}
