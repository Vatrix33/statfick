namespace Statventure.Tests.Ui;

/// <summary>
/// The captures of the old towns' windows, the shops with their anvil and the Apothecary (GM6 step B1; Docs/Game/Towns.md,
/// "How it works", "Step B1"; made by Tools/Scripts/make-town-references.sh). They are whole, of the old game as it is now, and
/// the engine lays each state out as the browser did, so that the port's windows can be held to them.
/// </summary>
public class TownReferenceTests
{
    static readonly WindowCaptures Captures = new("town");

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

    [Theory]
    [MemberData(nameof(States))]
    public void TheEngineLaysTheStateOutLikeTheBrowser(float scale, string name) => Captures.TheEngineLaysTheStateOutLikeTheBrowser(scale, name);
}
