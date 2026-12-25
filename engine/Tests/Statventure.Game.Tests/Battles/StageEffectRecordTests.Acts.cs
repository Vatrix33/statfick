using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Render3D;

namespace Statventure.Game.Tests;

// The entries of what else a battle shows (GM5 step D2): blows by weapon, shots and flasks, stances, a flight, traps, masterworks, a Sparkling enemy.
public partial class StageEffectRecordTests
{
    static readonly string[] Traps = [.. Enum.GetValues<TrapKind>().Select(StageEffects.Moments.Trap)];

    /// <summary>What is seen for as long as it is there.</summary>
    static readonly string[] ActsThatLast = [.. Traps, StageEffects.Moments.Holds(TrapKind.WeightedNet), StageEffects.Moments.Sparkling];

    /// <summary>The masterworks a blow of which has a look of its own, and those that show something else they do.</summary>
    static readonly string[] MasterBlows = ["anvil-hammer", "bloody-mary", "giantslayer", "golden-apex", "heartless-enricher", "jackhammer", "keening", "stunted-sword", "sunder"],
        MasterActs = ["claw-of-beowulf-acts", "godforged-plate-struck", "hellish-rebuke-acts", "royal-trident-acts", "seventh-cycle-gathers", "seventh-cycle-lets-go"];

    static readonly string[] Acts =
    [
        // What isn't a blade's: each its own blow, and a thrust, a fist and a shot also miss in their own way. (An axe's and claws' miss is a blade's.)
        .. new[] { "hit", "critical" }.SelectMany(moment => new[] { "blunt", "claws", "crossbow", "fist", "point", "shot" }.Select(like => $"{moment}-{like}")),
        .. new[] { "crossbow", "fist", "point", "shot" }.Select(like => $"miss-{like}"), "flies-crossbow", "flies-flask", "flies-shot", "breaks", "cleaved",
        "guard", "guarded", "evade", "evaded", "meditates", "flees", "stumbles", .. ActsThatLast, .. Traps.Select(trap => trap + "-springs"),
        // (The net's catch is what it does for as long as it holds.)
        .. Traps.Where(trap => trap != "trap-weighted-net").Select(trap => trap + "-catches"),
        "masterwork", .. MasterBlows.Concat(MasterActs).Select(name => $"masterwork-{name}"),
    ];

    [Fact]
    public void WhatABattleShowsBesidesIsNamedAfterWhatThereIs()
    {
        var (drawings, effects) = (Read<StageDrawing>("stage-drawings"), Read<StageEffect>("stage-effects"));
        Assert.Equal(Acts.Order(StringComparer.Ordinal), Acts.Distinct().Order(StringComparer.Ordinal));
        Assert.Empty(Acts.Except(effects.Keys));
        // A blow's by a weapon kind the forge knows, or by what one strikes like.
        var forge = ItemRulesTests.Rules.Forge.Tables;
        string[] kinds = [.. forge.Weapons.Keys, .. Enum.GetNames<BlowKind>().Select(kind => kind.ToLowerInvariant())];
        foreach (var name in Acts.Select(name => Regex.Match(name, "^(hit|critical|miss|flies)-(.+)$")).Where(match => match.Success && match.Groups[2].Value != "flask"))
            Assert.Contains(name.Groups[2].Value, kinds);
        Assert.All(MasterBlows.Concat(MasterActs), name => Assert.Contains(Regex.Replace(name, "-(acts|struck|gathers|lets-go)$", ""), forge.Masterworks.Keys));
        foreach (var name in Acts)
        {
            var parts = effects[name].Parts;
            var over = parts.Max(part => part.At + (part is StagePart.Drawn drawn ? drawn.Runs * drawings[drawn.Drawing].Pictures.Count : part.Runs));
            // What flies is seen for as long as the longest way takes (BeatTimes.FlightOf); the rest is over before the next moment asks to be seen.
            if (name.StartsWith("flies-", StringComparison.Ordinal))
                Assert.True(parts.OfType<StagePart.Drawn>().Any(drawn => drawn.At == 0 && drawn.Runs * drawings[drawn.Drawing].Pictures.Count > BeatTimes.FlightOf(5000)), name);
            else if (!ActsThatLast.Contains(name))
                Assert.True(over < 1.5, $"{name}: {over}");
            // Nobody who can't tell the colours is without a shape.
            Assert.Contains(parts, part => part is StagePart.Drawn);
        }
    }
}
