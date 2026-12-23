using System.Globalization;
using Statventure.Tests.Infrastructure;
using Statventure.Imaging;
namespace Statventure.Game.Tests;
[Collection("GPU")]
public class ZzDraw(GpuFixture gpu)
{
    [Fact]
    public void Draw()
    {
        foreach (var what in Environment.GetEnvironmentVariable("DRAW")!.Split(','))
        {
            var parts = what.Split('@');
            var scale = float.Parse(parts[1], CultureInfo.InvariantCulture);
            using var w = ApothecaryReferenceTests.Show(scale, parts[0], parts.Length > 2);
            w.H.Frame();
            var at = ShopReferenceTests.Captured(scale, parts[0]).GetProperty("viewport");
            var picture = GameScreenTests.Render(gpu.Device, w.H, (int)MathF.Round(at[0].GetSingle() * scale), (int)MathF.Round(at[1].GetSingle() * scale));
            ImageFile.SavePng($"{Environment.GetEnvironmentVariable("DRAWTO")}/{parts[0]}@{parts[1]}{(parts.Length > 2 ? "-old" : "")}.png", picture);
        }
    }
}
