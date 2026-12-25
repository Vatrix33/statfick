using Statventure.Animation;
using Statventure.Game.Figures;
using Statventure.Render3D;

namespace Statventure.Game.Tests;

/// <summary>
/// The clip library as it is once it has the two clips the battle's machine has states for (whoever is raised gets up, GM5-92; a
/// spear in both hands thrusts, GM5-144): the library's own if it has them, else stand-ins as long as they are and with
/// their markers, the fall backwards and the swing in both hands.
/// </summary>
static class NewerClips
{
    static readonly (string Name, string Like, bool Backwards, int Frames, (string Name, int Frame)[] Markers)[] Awaited =
    [
        (BattleFigure.GetsUp, "death", true, 78, [("stands", 64)]),
        (WeaponMoves.BothHandsThrust, "swing-two-handed", false, 46, [("step", 14), ("hit", 16)]),
    ];

    static readonly Lazy<ModelData> Made = new(() =>
    {
        var library = ModelData.Load(Path.Combine(RaceOracle.Engine, "Assets", "Models", "humanoid", "clips.glb"));
        return new()
        {
            Nodes = library.Nodes, Meshes = library.Meshes, Materials = library.Materials, Skins = library.Skins, Roots = library.Roots, Cameras = library.Cameras, Lights = library.Lights,
            Animations = [.. library.Animations, .. Awaited.Where(clip => library.Animations.All(a => a.Name != clip.Name)).Select(clip =>
            {
                var like = library.Animations.Single(a => a.Name == clip.Like);
                var lasts = like.Channels.Max(c => c.Times[^1]);
                return new ModelAnimation(clip.Name, [.. like.Channels.Select(Channel)]) { Events = [.. clip.Markers.Select(m => new ModelAnimationEvent(m.Name, m.Frame / 60.0))], Measure = like.Measure };

                ModelAnimationChannel Channel(ModelAnimationChannel channel)
                {
                    var (keys, size) = (channel.Times.Length, channel.Values.Length / channel.Times.Length);
                    int From(int key) => clip.Backwards ? keys - 1 - key : key;
                    return channel with
                    {
                        Times = [.. Enumerable.Range(0, keys).Select(k => (clip.Backwards ? lasts - channel.Times[From(k)] : channel.Times[k]) / lasts * clip.Frames / 60)],
                        Values = [.. Enumerable.Range(0, keys).SelectMany(k => channel.Values.AsSpan(From(k) * size, size).ToArray())],
                    };
                }
            })],
        };
    });

    /// <summary>The library with both.</summary>
    public static ModelData Library => Made.Value;

    /// <summary>The game's data with it.</summary>
    public static LiveViewData Data() => new(shipped: true, extra: new Dictionary<string, object> { [LiveHeroViews.ClipsPath] = Library });
}
