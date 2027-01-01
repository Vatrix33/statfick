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

    /// <summary>
    /// A light that is there now: how far it has come by itself (0 to 1, soft at both ends), how long it has been there, and when it is gone, seconds; and how long ago it let go, below 0
    /// while it comes or stays.
    /// </summary>
    public readonly record struct Shining(StagePart.Light Light, float Come, double Since, double Left, double Going)
    {
        /// <summary><paramref name="light"/> <paramref name="since"/> seconds after it began, in its own course.</summary>
        public static Shining Of(StagePart.Light light, double since)
        {
            // (One that is too short to come all the way turns where its coming and its going meet.)
            var turns = Math.Max(light.Lasts - light.Goes, light.Lasts * light.Comes / (light.Comes + light.Goes));
            return new(light, MathF.Min(Soft(since / light.Comes), Soft((light.Lasts - since) / light.Goes)), since, light.Lasts - since, since - turns);
        }

        /// <summary>The same light cut off <paramref name="ago"/> seconds ago: it goes from where it was, as softly as it would have.</summary>
        public Shining CutOff(double ago) => this with { Come = Come * Soft(1 - ago / Light.Goes), Left = Light.Goes - ago, Going = ago };
    }

    /// <summary>From 0 to 1 as <paramref name="share"/> goes from 0 to 1, slow at both ends.</summary>
    static float Soft(double share)
    {
        var s = (float)Math.Clamp(share, 0, 1);
        return s * s * (3 - 2 * s);
    }

    // How far all the lights together have come, 0 to 1, at an even pace.
    double _come;

    /// <summary>
    /// The light that <paramref name="lights"/> make together, <paramref name="seconds"/> later than it was last asked for. It is one for the whole stage: it comes while any of them is
    /// there and goes when the last one has let go, till that one has gone. So a spell at eight is no brighter than one at one, comes and goes no quicker, and where one light goes while
    /// the next one comes it stays. Each by itself has its colours in it as far as it has come: between two it goes over from one to the other.
    /// </summary>
    public Seen Together(IReadOnlyList<Shining> lights, double seconds)
    {
        if (lights.Count == 0)
        {
            _come = 0;
            return default;
        }
        var (comes, left, going) = (0.0, 0.0, seconds);
        var (come, share, above, horizon) = (0f, 0f, Vector4.Zero, Vector4.Zero);
        foreach (var one in lights)
        {
            if (one.Going < 0)
                comes = Math.Max(comes, Math.Min(seconds, one.Since) / one.Light.Comes);
            (left, going) = (Math.Max(left, one.Left), Math.Min(going, one.Going));
            var strength = one.Come * one.Light.Share;
            come += one.Come;
            share += strength;
            above += strength * Colors.FromHex(one.Light.Colour);
            horizon += strength * Colors.FromHex(one.Light.Horizon ?? one.Light.Colour);
        }
        _come = going < 0 ? Math.Min(1, _come + comes) : _come * left / (left + going);
        return share <= 0 ? default : new(above / share, horizon / share, share / come * Soft(_come));
    }
}
