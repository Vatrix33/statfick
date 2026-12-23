using Statventure.Imaging;
using Statventure.Graphics;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

[Collection("GPU")]
public class ZzShots(GpuFixture gpu)
{
    static readonly string Out = "/tmp/claude-0/s/554588943032/scratchpad/work-anvil-ui/shots/";

    [Fact]
    public void Take()
    {
        Directory.CreateDirectory(Out);
        foreach (var line in File.ReadAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-anvil-ui/shots.txt"))
        {
            var part = line.Split(' ');
            var scale = float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture);
            using var w = ShopReferenceTests.Show(scale, part[0], likeTheOld: part.Contains("old"));
            foreach (var act in part.Skip(2))
                if (act.StartsWith("press:")) w.Press(act[6..].Replace('_', ' '));
                else if (act.StartsWith("focus:")) { w.Q(act[6..]).Focus(); w.H.Frame(); }
                else if (act.StartsWith("hover:")) w.H.Move(w.H.Middle(w.Q(act[6..])));
                else if (act.StartsWith("hall:")) { w.Q("#shop-modal .shop-hall").ScrollTop = float.Parse(act[5..]); w.H.Frame(); }
                else if (act.StartsWith("detail:")) { w.Q("#shop-detail").ScrollTop = float.Parse(act[7..]); w.H.Frame(); }
            var size = w.Document.ViewportSize;
            var image = GameScreenTests.Render(gpu.Device, w.H, (int)size.X, (int)size.Y);
            ImageFile.SavePng(Out + line.Replace(' ', '_').Replace(':', '-').Replace('"', '\'').Replace('/', '-') + ".png", image);
        }
    }
}

[Collection("GPU")]
public class ZzInstitute(GpuFixture gpu)
{
    [Theory]
    [InlineData(1440, 950, false)]
    [InlineData(820, 600, true)]
    public void Take(int width, int height, bool dark)
    {
        var staff = "weapon-forged-staff-20-abhem1-ctbir-elblk";
        using var w = new ShopWindow(width, height, 1, dark ? Statventure.Game.Settings.GameTheme.Dark : Statventure.Game.Settings.GameTheme.Light, ShopWindow.Hero([staff]));
        var frame = new Statventure.Game.Screens.Shops.ShopFrame(w.S.Parts.Ui, "institute", "Close", "Tabs", [new("reforge", "Reforge")]);
        var tab = new Statventure.Game.Screens.Shops.AnvilTab(w.S.Parts.Ui, frame, w.Towns, (_, _) => { }) { Kind = Statventure.Game.Data.Forge.ForgeAnvil.Institute };
        frame.Open(() => tab.Render());
        Press("[data-reforge-slot]");
        Press($"[data-reforge-piece=\"player|{staff}|spare\"]");
        Press("[data-reforge-part=\"2\"]");
        Press("#institute-stock-list .reforge-option:not(.is-previewed) button");
        Press("[data-reforge-part=\"1\"]");
        w.H.Wait(1);
        var image = GameScreenTests.Render(gpu.Device, w.H, width, height);
        ImageFile.SavePng($"/tmp/claude-0/s/554588943032/scratchpad/work-anvil-ui/shots/institute-{width}.png", image);
        void Press(string selector) { frame.Layer.Descendants().First(e => e.Matches(selector)).Click(); w.H.Frame(); }
    }
}
