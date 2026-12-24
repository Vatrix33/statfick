using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Game.Figures;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// The faces in the turn list's and the cards' portraits (GM5 step C4): a still of each fighter's own figure, its head as
/// the sheet's portrait frames it (<see cref="Portraits"/>). They look as they stand on the stage (GM5-124): the enemies to the left,
/// in the game's sun, as the sheet's own portrait does; the heroes and whoever fights for them to the right: turned there, not
/// mirrored, so their scars and the like stay on their side, with the sun from there too, or their faces would lie in the shade
/// (<see cref="PortraitLight.SunMirrored"/>). A portrait is an element with
/// <c>data-face</c>, its fighter's id; whoever has no figure keeps its initials.
/// </summary>
sealed class StageFaces(GpuDevice device, SurfaceViews surfaces) : IDisposable
{
    /// <summary>Where a head begins, of the body's height without it; how much more than the head is in the picture, and how much lower than its middle that looks.</summary>
    const float Neck = .97f, Around = 1.05f, Lower = .04f;

    /// <summary>Where a mannequin's head begins, of its height with it.</summary>
    const float MannequinNeck = .87f;

    readonly StillPictures _stills = new(device);
    readonly Dictionary<UiElement, StillPicture> _shown = new(ReferenceEqualityComparer.Instance);

    /// <summary>The surfaces with a face (the tests').</summary>
    internal IReadOnlyDictionary<UiElement, StillPicture> Shown => _shown;

    internal StillPictures Stills => _stills;

    /// <summary>
    /// The faces of <paramref name="portraits"/>, all there are: one written anew gets its fighter's, one that is gone lets it
    /// go. <paramref name="figure"/>: a fighter's figure, if it has one; <paramref name="style"/>: the stage's look and light.
    /// </summary>
    public void Show(IEnumerable<UiElement> portraits, Func<string, StageFigure?> figure, View3D style)
    {
        var gone = _shown.Keys.ToHashSet(ReferenceEqualityComparer.Instance);
        foreach (var portrait in portraits)
        {
            if (portrait.ElementChildren.FirstOrDefault() is { } first && gone.Remove(first))
                continue;
            if (figure(portrait.GetAttribute("data-face") ?? "") is not { } whose)
                continue;
            Markup.SetInnerHtml(portrait, "<surface></surface>");
            var surface = portrait.ElementChildren.First();
            var id = whose.Fighter.Id;
            var built = whose.Built;
            // (Drawn later, if ever: by then its fighter may be gone, and its models.)
            var still = _stills.Show(built, (width, height, _) => figure(id)?.Built == built ? Head(whose, width, height, style) : null);
            _shown.Add(surface, still);
            surfaces.Show(surface, still);
        }
        foreach (var surface in gone.Cast<UiElement>())
            Hide(surface);
    }

    internal static PortraitLight LightOf(Fighter fighter) => fighter.Side == BattleSide.Party ? PortraitLight.SunMirrored : Portraits.Light;

    View3D Head(StageFigure figure, int width, int height, View3D style)
    {
        var built = figure.Built;
        var light = LightOf(figure.Fighter);
        var turn = Portraits.TurnOf(light);
        var neck = Portraits.HeightOf(built.Actor.Model.Data.RestPoints(Matrix4x4.Identity)) * (figure.IsMannequin ? MannequinNeck : Neck);
        var points = Portraits.RestPoints(built.Actor, items: false);
        var head = points.Where(point => point.Y > neck).ToList();
        var camera = Portraits.CameraFor(head.Count > 0 ? head : points, turn, width, height);
        var lower = new Vector3(0, camera.OrthographicHeight * Lower, 0);
        camera.Target -= lower;
        camera.Position -= lower;
        camera.OrthographicHeight *= Around;
        var view = new View3D(device)
        {
            // The lines of the other small stills (Q145): the stage's would cover a face this small.
            Style = style.Style with { OutlineWidth = ItemPictureRules.SmallOutline, InnerWidth = ItemPictureRules.SmallInner },
            Sun = Portraits.SunOf(style.Sun, light),
            Camera = camera,
        };
        var scene = new SceneView(view);
        var node = scene.Root.Add("face");
        node.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn * MathF.PI / 180);
        node.Attach(built.Actor);
        scene.Advance(0);
        node.Detach(built.Actor);
        return view;
    }

    void Hide(UiElement surface)
    {
        surfaces.Hide(surface);
        _shown.Remove(surface, out var still);
        still!.Dispose();
    }

    /// <summary>No face is shown any more.</summary>
    public void Clear()
    {
        foreach (var surface in _shown.Keys.ToList())
            Hide(surface);
    }

    public void Dispose()
    {
        Clear();
        _stills.Dispose();
    }
}
