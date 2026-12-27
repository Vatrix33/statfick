using System.Globalization;
using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Render3D;
using Statventure.Scene;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// The light a strong spell throws on the stage (the user's GM7-56; GM7 step D2): sky and ground lean toward a colour, behind the figures and the drawings, which keep theirs.
/// The sky is the page's own background: a sheet of the light's colours lies over it, under the figures' picture, and is there only while there is a light. The ground is a model
/// and leans itself, its shadows with it (<see cref="ModelInstance.Tint"/>).
/// </summary>
sealed class StageLight(UiDocument document, UiElement scenery)
{
    /// <summary>How far the ground turns beside the sky: a little less, so that whoever stands on it is seen as before.</summary>
    const float OnGround = .8f;

    UiElement? _sky;

    /// <summary>
    /// How bright the stage is without it: 1 by day, less by night. The light's colours are as much darker, so that it doesn't turn the night into day. (The plain stage
    /// is always by day: the regions' own say it, GM10.)
    /// </summary>
    public float Daylight { get; set; } = 1;

    /// <summary>The light as it is now: its colours (sRGB) high above and where the sky meets the ground, and how far everything turns toward them; none: 0.</summary>
    public readonly record struct Seen(Vector4 Above, Vector4 Horizon, float Share);

    public void Show(Seen light, ModelInstance? ground)
    {
        Vector4 Here(Vector4 colour) => new(new Vector3(colour.X, colour.Y, colour.Z) * Daylight, 1);
        if (ground is not null)
            ground.Tint = light.Share > 0 ? (Colors.ToLinear(Here(light.Above)), light.Share * OnGround) : default;
        if (light.Share <= 0)
        {
            _sky?.Remove();
            _sky = null;
            return;
        }
        if (_sky is null)
        {
            _sky = document.CreateElement("div");
            _sky.SetStyle("position", "absolute");
            _sky.SetStyle("inset", "0");
            scenery.InsertBefore(_sky, scenery.ElementChildren.First());
        }
        _sky.SetStyle("background", $"linear-gradient({Css(Here(light.Above))}, {Css(Here(light.Horizon))} 47%)");
        _sky.SetStyle("opacity", light.Share.ToString("0.###", CultureInfo.InvariantCulture));
    }

    static string Css(Vector4 colour)
    {
        static int Of(float part) => (int)MathF.Round(Math.Clamp(part, 0, 1) * 255);
        return $"#{Of(colour.X):x2}{Of(colour.Y):x2}{Of(colour.Z):x2}";
    }

    /// <summary>How far <paramref name="light"/> has come <paramref name="since"/> seconds after it began, or is still there: 0 to 1, soft at both ends.</summary>
    public static float Come(StagePart.Light light, double since) =>
        MathF.Min(Soft(since / light.Comes), Soft((light.Lasts - since) / light.Goes));

    /// <summary>From 0 to 1 as <paramref name="share"/> goes from 0 to 1, slow at both ends.</summary>
    public static float Soft(double share)
    {
        var s = (float)Math.Clamp(share, 0, 1);
        return s * s * (3 - 2 * s);
    }

    /// <summary>
    /// Several at once, each with how far it has come: together they come as far as one alone does, never farther. So a spell at eight is no brighter than one at one, and where a
    /// light goes while the next one comes they make up one that stays. Between two colours it goes over from one to the other.
    /// </summary>
    public static Seen Together(IReadOnlyList<(StagePart.Light Light, float Come)> lights)
    {
        var (come, share, above, horizon) = (0f, 0f, Vector4.Zero, Vector4.Zero);
        foreach (var (light, far) in lights)
        {
            var strength = far * light.Share;
            come += far;
            share += strength;
            above += strength * Colors.FromHex(light.Colour);
            horizon += strength * Colors.FromHex(light.Horizon ?? light.Colour);
        }
        return share <= 0 ? default : new(above / share, horizon / share, share / Math.Max(1, come));
    }
}
