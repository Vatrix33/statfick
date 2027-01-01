using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The map's gauntlets (GM4-7, GM4-42; GM4 step C2): the three drawings the user approved, <c>Assets/UI/cursors/source/</c>, 256 × 256 px, made smaller to
/// the two sizes a cursor needs as the emblems' pictures are (<see cref="EmblemPicturesTests"/>). <c>STATVENTURE_CURSOR_PICTURES=write</c> writes them, then
/// make-ui-pack.sh packs them.
/// </summary>
public class MapCursorTests
{
    static readonly string Folder = Path.Combine(RaceOracle.Engine, "Assets", "UI", "cursors");
    static readonly string[] Names = ["grab", "open", "point"];
    static readonly int[] Sizes = [32, 48];

    [Fact]
    public void ThePicturesAreTheApprovedDrawingsMadeSmaller()
    {
        using var pack = PackFile.Open(Path.Combine(TestPaths.Packs, "ui.pak"));
        using var data = new VirtualFileSystem([Mount.Pack(Path.Combine(TestPaths.Packs, "ui.pak"))]);
        foreach (var name in Names)
        {
            var drawing = ImageFile.Load(Path.Combine(Folder, "source", name + ".png"));
            var master = new double[drawing.Pixels.Length];
            for (var i = 0; i < master.Length; i++)
                master[i] = drawing.Pixels[i] / 255.0 * (i % 4 == 3 ? 1 : drawing.Pixels[i | 3] / 255.0);
            foreach (var size in Sizes)
            {
                var file = $"{name}-{size}.png";
                var path = Path.Combine(Folder, file);
                var picture = EmblemPicturesTests.Picture(master, drawing.Width, drawing.Height, size);
                if (Environment.GetEnvironmentVariable("STATVENTURE_CURSOR_PICTURES") == "write")
                {
                    ImageFile.SavePng(path, picture);
                    continue;
                }
                Assert.True(ImageFile.Load(path).Pixels.AsSpan().SequenceEqual(picture.Pixels), $"{file} isn't what its drawing makes: run this test with STATVENTURE_CURSOR_PICTURES=write, then make-ui-pack.sh");
                Assert.True(File.ReadAllBytes(path).AsSpan().SequenceEqual(data.ReadAllBytes("ui/cursors/" + file)), $"ui.pak has another {file}: run make-ui-pack.sh");
            }
        }
        Assert.Equal(Names.SelectMany(n => Sizes.Select(s => $"ui/cursors/{n}-{s}.png")), pack.Entries.Select(e => e.Path).Where(p => p.StartsWith("ui/cursors/", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
    }
}
