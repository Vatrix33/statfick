using System.Text.Json;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// The artifacts' and key items' rules as the old game ran them (GM3 step 8, GM3-P56): the oracle module
/// <c>artifact-rules</c>'s committed results (<c>Reference/old-game/artifact-rules.json</c>, made by
/// <c>Tools/Scripts/make-old-game-references.sh artifact-rules</c> in the old game's page), one case a part (the catalogue
/// as loaded with its labels, the masterworks' labels, the crafted effects' labels, the ramp, the fold, the modifiers, the
/// two loaders' refusals), and the module's case file (<c>Tools/OldGameOracle/cases/artifact-cases.json</c>), whose crafted
/// inputs the parts' outputs name.
/// </summary>
static class ArtifactOracle
{
    public const string Module = "artifact-rules";

    static readonly Lazy<IReadOnlyDictionary<string, JsonElement>> Parts = new(() =>
        OldGameReference.Load(Module).Cases.ToDictionary(c => c.Input.GetProperty("part").GetString()!, c => c.Output, StringComparer.Ordinal));

    static readonly Lazy<JsonElement> CaseFile = new(() =>
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(RaceOracle.Engine, "Tools", "OldGameOracle", "cases", "artifact-cases.json")));
        return document.RootElement.Clone();
    });

    /// <summary>The output of the part <paramref name="name"/>.</summary>
    public static JsonElement Part(string name) =>
        Parts.Value.TryGetValue(name, out var part) ? part : throw new KeyNotFoundException($"the artifact-rules results have no part {name}");

    /// <summary>The case file's list <paramref name="name"/>.</summary>
    public static JsonElement Cases(string name) => CaseFile.Value.GetProperty(name);

    /// <summary>The names the old labels used: the 28 races' and the classes' the effects name (an id with no class: none).</summary>
    public static EffectLabelNames Names
    {
        get
        {
            var catalogue = Part("catalogue");
            return new EffectLabelNames
            {
                Races = catalogue.GetProperty("races").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal),
                Classes = catalogue.GetProperty("classes").EnumerateObject().Where(p => p.Value.ValueKind == JsonValueKind.String)
                    .ToDictionary(p => p.Name, p => p.Value.GetString()!, StringComparer.Ordinal),
            };
        }
    }
}
