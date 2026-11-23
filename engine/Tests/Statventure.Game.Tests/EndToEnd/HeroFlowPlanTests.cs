using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Looks;
using Statventure.Game.Data.Saves;
using Statventure.Game.Screens.Maker;
using Statventure.Game.Screens.Races;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// What the shipped data offers the new hero's flow and what the game's rules make of it (GM2 step 13; Docs/Game/Hero.md,
/// "How it works", step 13): the plan <c>end-to-end.sh</c> drives the packaged game by and holds its log to. For each
/// playable race with looks in the races' order (the human with each of its presets; the other races alternately a man,
/// with the race's first preset of a man, and a woman, with its last of a woman, the alternation set so the dwarf is a
/// man: both sexes and the beards in the flow without more flows, the manager's word of 2026-12-03), the steps the flow
/// takes in the maker after a random roll (the preset, another build of the preset's sex, each of the race's own
/// categories (those a human of the sex isn't offered) set to its first other option, else the hair, and the beard where
/// the look offers one, the first colour the look then offers set to its first other swatch) and the look the maker logs
/// after each (<see cref="HeroLines.Look"/>,
/// worked out by the maker's own rules, <see cref="LookMaker"/>, which a roll before the preset can't change), and the
/// hero's numbers as the sheet logs them (<see cref="HeroLines.Numbers"/>) once begun, after a level up and after a point
/// spent. Nothing gives EXP in GM2, so the flow levels up in Dev Mode (its "levelling without EXP", Q27). In the suite on
/// the committed packs and a scratch file; <c>end-to-end.sh</c> runs it built with the packages' version on the unpacked
/// game's packs (<see cref="GameVariable"/>), writing the plan where <see cref="PlanVariable"/> says.
/// </summary>
public class HeroFlowPlanTests
{
    /// <summary>The unpacked game's folder whose <c>packs/</c> the plan reads (end-to-end.sh); unset, the committed packs.</summary>
    public const string GameVariable = "STATVENTURE_END_TO_END_GAME";

    /// <summary>Where the plan is written (end-to-end.sh: its run folder); unset, a scratch file.</summary>
    public const string PlanVariable = "STATVENTURE_END_TO_END_PLAN";

    /// <summary>The version the game's program must have (end-to-end.sh: the packages'); unset, the suite's build's.</summary>
    public const string VersionVariable = "STATVENTURE_END_TO_END_VERSION";

    /// <summary>The attribute a point is spent on.</summary>
    public const string Attribute = AttributeKeys.Strength;

    [Fact]
    public void TheShippedDataPlansTheNewHerosFlow()
    {
        using var scratch = new ScratchFolder();
        if (Environment.GetEnvironmentVariable(VersionVariable) is { Length: > 0 } version)
            Assert.Equal(version, ProgramInfo.Of(typeof(StatFickGame).Assembly).Version);
        IReadOnlyList<string> packs = Environment.GetEnvironmentVariable(GameVariable) is { Length: > 0 } game
            ? Application.GamePackFiles(Path.Combine(game, "packs"))
            : Application.GamePackFiles(TestPaths.Packs);
        var file = Environment.GetEnvironmentVariable(PlanVariable) is { Length: > 0 } given ? Path.GetFullPath(given) : scratch["plan.json"];
        using var data = new VirtualFileSystem([.. packs.Select(Mount.Pack)]);
        var plan = Plan(data);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, plan.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");

        // The human is in every shipped data with its eight presets (GM2 step 9a), each a flow of its own.
        var flows = plan["flows"]!.AsArray();
        var human = flows.Where(f => f!["race"]!.GetValue<string>() == "human").ToList();
        Assert.Equal(8, human.Count);
        Assert.Equal(human.Select(f => f!["preset"]!.GetValue<string>()).Distinct().Count(), human.Count);
        // The other races once each, alternately a man (the race's first preset of a man) and a woman (its last of a woman)
        // in the races' order, the dwarf a man; the lizardman a man too, so a race without beards is played as a man.
        var others = flows.Where(f => f!["race"]!.GetValue<string>() != "human").ToList();
        for (var i = 1; i < others.Count; i++)
            Assert.NotEqual(others[i - 1]!["sex"]!.GetValue<string>(), others[i]!["sex"]!.GetValue<string>());
        var looksOf = HeroData.Of(data).Looks;
        foreach (var other in others)
        {
            var (race, sex) = (other!["race"]!.GetValue<string>(), other["sex"]!.GetValue<string>());
            var ofSex = looksOf.PresetsOf(race).Where(p => looksOf.Presets[p].Look.Sex == sex).ToList();
            Assert.Equal(sex == Male ? ofSex[0] : ofSex[^1], other["preset"]!.GetValue<string>());
        }
        Assert.Equal(Male, others.Single(f => f!["race"]!.GetValue<string>() == "dwarf")!["sex"]!.GetValue<string>());
        Assert.Equal(Male, others.Single(f => f!["race"]!.GetValue<string>() == "lizardman")!["sex"]!.GetValue<string>());
        // Every race with looks once, and the playable races' count (the carousel's outside Dev Mode) and every race's.
        var hero = HeroData.Of(data);
        Assert.Equal(hero.Races.Where(r => r.Race.Playable && hero.HasLooks(r.Id)).Select(r => r.Id), flows.Select(f => f!["race"]!.GetValue<string>()).Distinct());
        Assert.Equal(hero.Races.Count(r => r.Race.Playable), plan["playable"]!.GetValue<int>());
        Assert.Equal(hero.Races.Count, plan["races"]!.GetValue<int>());
        Assert.False(hero.Race(plan["enemy"]!.GetValue<string>())!.Playable);
        Assert.Equal(hero.Races.Select(r => r.Id), plan["order"]!.AsArray().Select(o => o!["race"]!.GetValue<string>()));
        Assert.Equal(flows.Select(f => f!["race"]!.GetValue<string>()).Distinct(), plan["order"]!.AsArray()
            .Where(o => o!["playable"]!.GetValue<bool>() && o["looks"]!.GetValue<bool>()).Select(o => o!["race"]!.GetValue<string>()));
        Assert.All(plan["order"]!.AsArray(), o =>
        {
            var id = o!["race"]!.GetValue<string>();
            Assert.Equal((hero.Race(id)!.Playable, hero.HasLooks(id)), (o["playable"]!.GetValue<bool>(), o["looks"]!.GetValue<bool>()));
        });
        foreach (var flow in flows)
        {
            // Every look the flow will make is a look the game's checks take (G4), and each step changes it.
            var race = flow!["race"]!.GetValue<string>();
            var final = RecordSerializer.FromJson<LookHero>(flow["final"]!.ToJsonString());
            Assert.Empty(RecordChecks.Check(final, data, TestLooks.Lookup(data)));
            Assert.Equal(final.Body, flow["body"]!.GetValue<string>());
            Assert.Equal(HeroLines.Look(final), flow["look"]!.GetValue<string>());
            Assert.NotEqual(flow["presetLook"]!.GetValue<string>(), flow["buildLook"]!.GetValue<string>());
            // Each part changes the look and stays in the final one; the race's own categories (not the human's) are the
            // parts where the race has any with a choice (the lizardman's crest and tail, the Half-Beast's ears and tail,
            // the Merfolk's crest), else one part (the hair).
            var parts = flow["parts"]!.AsArray();
            Assert.NotEmpty(parts);
            var before = flow["buildLook"]!.GetValue<string>();
            foreach (var part in parts)
            {
                var look = part!["look"]!.GetValue<string>();
                Assert.NotEqual(before, look);
                Assert.Contains($"{part["category"]!.GetValue<string>()} {part["option"]!.GetValue<string>()}", flow["look"]!.GetValue<string>(), StringComparison.Ordinal);
                before = look;
            }
            Assert.Equal(before, flow["partLook"]!.GetValue<string>());
            Assert.NotEqual(flow["partLook"]!.GetValue<string>(), flow["look"]!.GetValue<string>());
            var offered = flow["offered"]!.AsObject();
            var sex = flow["sex"]!.GetValue<string>();
            var choices = offered.Where(c => c.Value!.AsArray().Count > 1).Select(c => c.Key).ToList();
            var changed = parts.Select(p => p!["category"]!.GetValue<string>()).ToList();
            Assert.Equal(PartsOf(hero, race, sex, choices), changed);
            // Every own category changed (the lizardman's crest and tail ...), else the hair where the race has one; the
            // human's rows read from the plan's own human flows of the sex, apart from the planner's reckoning.
            var humanRows = flows.Where(f => f!["race"]!.GetValue<string>() == "human" && f["sex"]!.GetValue<string>() == sex)
                .SelectMany(f => f!["offered"]!.AsObject().Select(c => c.Key)).ToHashSet();
            var own = choices.Where(c => !humanRows.Contains(c)).ToList();
            Assert.All(own, c => Assert.Contains(c, changed));
            if (own.Count == 0 && choices.Contains("hair"))
                Assert.Contains("hair", changed);
            // A man's beard changed wherever a beard is offered: every man's but the lizardman's (Q76: no beards).
            if (sex == Male)
            {
                Assert.Equal(race != "lizardman", offered.ContainsKey(Beard));
                Assert.Equal(offered.ContainsKey(Beard), parts.Any(p => p!["category"]!.GetValue<string>() == Beard));
            }
            else
                Assert.False(offered.ContainsKey(Beard));
            Assert.StartsWith($"{race}, ", flow["look"]!.GetValue<string>(), StringComparison.Ordinal);
            // The numbers: a new hero of the race at level 1 with no point, then level 2 with five, then four.
            Assert.StartsWith("level 1, EXP 0, 0 free points, ", flow["begun"]!.GetValue<string>(), StringComparison.Ordinal);
            Assert.StartsWith("level 2, EXP 0, 5 free points, ", flow["levelled"]!.GetValue<string>(), StringComparison.Ordinal);
            Assert.StartsWith("level 2, EXP 0, 4 free points, ", flow["spent"]!.GetValue<string>(), StringComparison.Ordinal);
        }
    }

    /// <summary>The plan for the game's data <paramref name="data"/> (the shape end_to_end.py reads).</summary>
    static JsonObject Plan(VirtualFileSystem data)
    {
        var hero = HeroData.Of(data);
        var flows = new JsonArray();
        var men = Men(hero);
        foreach (var (id, race) in hero.Races.Where(r => r.Race.Playable && hero.HasLooks(r.Id)))
        {
            var presets = hero.Looks.PresetsOf(id);
            if (id == "human")
            {
                foreach (var preset in presets)
                    flows.Add(Flow(hero, id, race, preset));
                continue;
            }
            // A man with the race's first preset of a man, a woman with its last of a woman.
            var man = men.Contains(id);
            var ofSex = presets.Where(p => hero.Looks.Presets[p].Look.Sex == (man ? Male : Female)).ToList();
            Assert.NotEmpty(ofSex);
            flows.Add(Flow(hero, id, race, man ? ofSex[0] : ofSex[^1]));
        }
        return new JsonObject
        {
            ["playable"] = hero.Races.Count(r => r.Race.Playable),
            ["races"] = hero.Races.Count,
            ["first"] = hero.Races.First(r => r.Race.Playable).Id,
            ["enemy"] = hero.Races.First(r => !r.Race.Playable).Id,
            // Dev Mode's carousel: every race in the races' order (Q43), each with a figure when it has looks.
            ["order"] = new JsonArray([.. hero.Races.Select(r => (JsonNode)new JsonObject
            {
                ["race"] = r.Id,
                ["playable"] = r.Race.Playable,
                ["looks"] = hero.HasLooks(r.Id),
            })]),
            ["attribute"] = Attribute,
            ["flows"] = flows,
        };
    }

    static JsonObject Flow(HeroData hero, string id, Data.Races.Race race, string preset)
    {
        // The maker as it opens for the race (its first preset), then the flow's steps after a roll.
        var maker = new LookMaker(id, race, hero.Looks, null, hero.SlotsOfBody);
        var start = maker.Look!.Preset!;
        Assert.True(maker.UsePreset(preset) || preset == start);
        var presetLook = maker.Look!;
        var build = maker.BuildsOf(presetLook.Sex).First(b => b != maker.Build);
        Assert.True(maker.SetBuild(build));
        var buildLook = maker.Look!;
        // What the maker offers the look, each category with its options (the flow's facts: a race's rows as it has them).
        var offered = new JsonObject();
        foreach (var (name, options) in maker.Categories)
            offered[name] = new JsonArray([.. options.Select(o => (JsonNode)o)]);
        // The parts: each of the race's own categories (those a human of the sex isn't offered: a crest, ears, a tail) with
        // a choice, else its hair, else the first category with a choice, and the beard where the look offers one; in the
        // maker's order, each its first other option.
        var categories = maker.Categories.Where(c => c.Value.Count > 1).Select(c => c.Key).ToList();
        var chosen = PartsOf(hero, id, presetLook.Sex, categories);
        var parts = new JsonArray();
        foreach (var category in chosen)
        {
            var option = maker.Categories[category].First(o => o != maker.Look!.Parts[category]);
            Assert.True(maker.SetPart(category, option));
            parts.Add(new JsonObject { ["category"] = category, ["option"] = option, ["look"] = HeroLines.Look(maker.Look!) });
        }
        var partLook = maker.Look!;
        var slot = maker.OfferedSlots.First(s => maker.SwatchesOf(s).Count > 1);
        var swatch = maker.SwatchesOf(slot).First(s => s.Name != partLook.Colours[slot]).Name;
        Assert.True(maker.SetColour(slot, swatch));
        var final = maker.Look!;

        // The hero's numbers: a new character (GM1's New) given the race as Begin gives it, then Dev Mode's level up, then a point.
        var context = hero.Context;
        var begun = ActorRules.ChooseRace(new SaveGame { Name = "Hero" }.Hero, context, id, devMode: false).Sheet;
        var levelled = ActorRules.LevelUp(begun, context, devMode: true);
        var spent = ActorRules.Raise(levelled, context, Attribute, devMode: true);
        string Numbers(ActorSheet sheet) => HeroLines.Numbers(sheet, ActorRules.Evaluate(sheet, context, devMode: false));

        return new JsonObject
        {
            ["race"] = id,
            ["name"] = race.Name,
            ["start"] = start,
            ["startBody"] = hero.Looks.Presets[start].Look.Body,
            ["preset"] = preset,
            ["sex"] = presetLook.Sex,
            ["presetLook"] = HeroLines.Look(presetLook),
            ["build"] = build,
            ["buildLook"] = HeroLines.Look(buildLook),
            ["offered"] = offered,
            ["parts"] = parts,
            ["partLook"] = HeroLines.Look(partLook),
            ["slot"] = slot,
            ["swatch"] = swatch,
            ["body"] = final.Body,
            ["look"] = HeroLines.Look(final),
            ["figure"] = HeroLines.Look(final with { Preset = null }),
            ["final"] = JsonNode.Parse(RecordSerializer.ToJson(final)),
            ["begun"] = Numbers(begun),
            ["levelled"] = Numbers(levelled),
            ["spent"] = Numbers(spent),
        };
    }

    const string Male = "male", Female = "female", Beard = "beard";

    /// <summary>
    /// The races other than the human played as men: every second one in the races' order, the alternation set so the
    /// dwarf is among them (the manager, 2026-12-03: both sexes and the beards covered by the 16 flows).
    /// </summary>
    static HashSet<string> Men(HeroData hero)
    {
        var others = hero.Races.Where(r => r.Race.Playable && hero.HasLooks(r.Id) && r.Id != "human").Select(r => r.Id).ToList();
        var parity = others.IndexOf("dwarf") is var dwarf and >= 0 ? dwarf % 2 : 0;
        return [.. others.Where((_, i) => i % 2 == parity)];
    }

    /// <summary>
    /// The categories the flow changes, of <paramref name="categories"/> (those with a choice, in the maker's order): the
    /// race's own (<see cref="OwnCategories"/>), else the hair, else the first; and the beard where it is offered.
    /// </summary>
    static List<string> PartsOf(HeroData hero, string race, string sex, IReadOnlyList<string> categories)
    {
        var own = OwnCategories(hero, race, sex, categories);
        List<string> chosen = own.Count > 0 ? own : [categories.FirstOrDefault(c => c == "hair") ?? categories[0]];
        if (categories.Contains(Beard))
            chosen.Add(Beard);
        return [.. categories.Where(chosen.Contains)];
    }

    /// <summary>
    /// The categories of <paramref name="categories"/> a human of <paramref name="sex"/> isn't offered with any of its
    /// presets of that sex (none for the human).
    /// </summary>
    static List<string> OwnCategories(HeroData hero, string race, string sex, IEnumerable<string> categories)
    {
        if (race == "human")
            return [];
        var human = new LookMaker("human", hero.Race("human")!, hero.Looks, null, hero.SlotsOfBody);
        var humans = new HashSet<string>();
        foreach (var preset in hero.Looks.PresetsOf("human").Where(p => hero.Looks.Presets[p].Look.Sex == sex))
        {
            human.UsePreset(preset);
            humans.UnionWith(human.Categories.Keys);
        }
        Assert.NotEmpty(humans);
        return [.. categories.Where(c => !humans.Contains(c))];
    }
}
