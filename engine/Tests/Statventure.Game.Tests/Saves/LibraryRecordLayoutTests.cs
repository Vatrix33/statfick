using System.Reflection;
using Statventure.Game.Data.Saves;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The layout guard for the game data library's records (Docs/Assets.md, "Guarding layouts"; as the engine's
/// <c>RecordLayoutTests</c>): every record type of the library has each version's layout signature recorded in
/// Data/Records/Layouts, a changed layout without a new version fails, every version has a fixture in both forms, and a
/// fixture of the current versions is written back to the same bytes. GM1 has one such type, the save (<c>save.game</c>
/// version 1, GM1-P5; version 4 since GM6-202); each later milestone's part comes as a new version of it with a fixture of each past one.
/// </summary>
public class LibraryRecordLayoutTests
{
    static List<string> Blocks(string text) =>
        [.. text.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries).Select(b => b.TrimEnd('\n'))];

    static IEnumerable<string> LastingEffects => typeof(Data.Battles.BattleEffect).GetCustomAttributes<SubtypeAttribute>()
        .Select(subtype => subtype.Type.GetCustomAttribute<RecordAttribute>()!.Name).Order(StringComparer.Ordinal);

    static IEnumerable<string> SpellParts => typeof(Data.Magic.SpellPart).GetCustomAttributes<SubtypeAttribute>()
        .Select(subtype => subtype.Type.GetCustomAttribute<RecordAttribute>()!.Name);

    static int CurrentVersion(Type type) => type.GetCustomAttribute<RecordAttribute>()!.Version;

    /// <summary>
    /// The library's record types: the save, since GM2 step 1 the race with its parts and the effect union with its 23
    /// subtypes, since step 2 the actor record and its parts, since step 6 the maker's records (the look, the body, the
    /// part and its model, the preset); since GM3 step 3 the forge's eleven kinds with their parts and helpers (21 types);
    /// since GM3 step 8 the union's 103 new subtypes (126) with Turning Seasons' two helpers, the artifact with its ramp and
    /// shop offer, and the key item; since GM3 step 11 the forge's tones (GM3-P68: the tone and a material's tones); since
    /// GM3 step 18 a stone's tones (its cut and colours), since its batch 2a the garment (an armour's pieces on a body) and
    /// since its batch 2b the garment's piece; since GM6 step A3 the shops' goods, since its step A8 what a save keeps of the towns;
    /// since GM6 step A2 the union's 27 kinds of the consumables (153), the applied effect with its aftermath, the consumable,
    /// the ingredient and the recipe;
    /// since GM5 step A6 the elements' statuses, with the respite one leaves, and their reactions;
    /// since GM5 step A8 the union's 89 kinds of the classes (242) with the power of a skill, and what a class is made of: the
    /// passive, the skill (its version 2 says what ends with its user, GM5-61), the effect that stands, the trigger and the condition;
    /// since GM5 step A10 the union's two kinds for how others choose (244), still of its version 4;
    /// since GM5 step D1 what is seen on the battle's stage: the effect with its parts and icon, and the drawing;
    /// since GM5 step A11 a battle as it stands: its state with the page, the fighters and their parts, and the kinds of what lasts on one, 60 since GM7 step A13, which also brings the fields that lie over a battle;
    /// since GM5 step A7 what a kind of weather does in a battle, and which one a battle is in;
    /// since GM6 step C4 the look of a thing a town sells or works with, with its colours;
    /// since GM7 step A3 the spell with its 40 kinds of parts, a part's condition and what is added to it, a season's spell, and the union's 15 kinds
    /// that only spells have (259);
    /// since GM7 step A23 a spell somebody knows, and since its step A19 what the Institute of Magic has, and since its step A10 three kinds more of what lasts on
    /// a fighter (49) with the numbers of the cast that left them;
    /// since GM4 step A5 the world's 48 (the region, the link, the land, the continent, the climate, the weather, the season and their parts),
    /// and since its step B4 the ground's cover, and 10 more since its step C7 (the map's looks and models with their parts),
    /// and since its step B3 the save's own two (a hero's world and carriage), since its step C8 a region's guide with the places it keeps free,
    /// and since its step D4 how a thing stands and where a region's stand (3).
    /// since GM7 step D2 the light a strong spell throws on the stage (the parts' union is of version 2 with it).
    /// </summary>
    [Fact]
    public void TheGuardCoversEveryRecordTypeOfTheLibrary()
    {
        Assert.Equal(
            ["actor.attributes", "actor.bonuses", "actor.equipment", "actor.gear", "actor.known-spell", "actor.purse", "actor.sheet", "alchemy.recipe",
             "battle.aftermath", "battle.answer", "battle.banner", "battle.bounty", "battle.bounty.drop", "battle.bounty.ingredient", "battle.cast", "battle.cause",
             "battle.class-state", "battle.class-state.skill", "battle.damage-taken", "battle.effect", .. LastingEffects,
             "battle.field", "battle.fighter", "battle.log-line", "battle.loot", "battle.memory", "battle.memory.deed", "battle.page", "battle.plume",
             "battle.reaction", "battle.spoils", "battle.stage-drawing", "battle.stage-effect", "battle.stage-icon", "battle.stage-part", "battle.stage-part.drawn",
             "battle.stage-part.hold", "battle.stage-part.light", "battle.stage-part.shake", "battle.stage-part.sparks", "battle.stage-part.tint", "battle.stage-picture",
             "battle.stage-shape", "battle.state", "battle.status", "battle.status.respite", "battle.tally", "battle.timed-effect", "battle.traits", "battle.waiting-losses", "battle.weather", "battle.weather-state",
             "battle.weather-state.set",
             "class.condition", "class.passive", "class.skill", "class.standing", "class.trigger",
             "effect", .. Data.Effects.Effect.Types.Keys.Select(t => "effect." + t).Concat(["effect.aftermath", "effect.applied", "effect.skill-power", "effect.turning-seasons.season", "effect.turning-seasons.timed"]).Order(StringComparer.Ordinal),
             "forge.armor", "forge.armor-part", "forge.bonus", "forge.caster-effect", "forge.garment", "forge.garment.piece", "forge.ink", "forge.maker", "forge.maker.armor", "forge.maker.caster",
             "forge.masterwork", "forge.masterwork.attacks-as", "forge.masterwork.shop-offer", "forge.material", "forge.material.armor",
             "forge.material.handle", "forge.material.tones", "forge.material.weapon", "forge.natural-weapon", "forge.rune", "forge.scaling", "forge.shape",
             "forge.stone", "forge.stone.tones", "forge.tone", "forge.weapon",
             "item.artifact", "item.artifact.ramp", "item.consumable", "item.ingredient", "item.key-item", "item.shop-offer",
             "look.body", "look.hero", "look.part", "look.part.model", "look.preset",
             "race", "race.modifiers", "race.passive", "race.swatch", "save.game",
             "shop.apothecary", "shop.entry", "shop.institute", "shop.settlement", "shop.stocks",
             "spell", .. SpellParts.Concat(["spell.condition", "spell.more", "spell.part", "spell.season"]).Order(StringComparer.Ordinal),
             "thing.look", "thing.tone",
             "town.state",
             "world.bank", "world.boat", "world.borders", "world.box", "world.carriage", "world.chasm-point", "world.climate", "world.climate-rule", "world.climate-season", "world.climb", "world.continent", "world.cover", "world.ellipse",
             "world.feature", "world.free-place", "world.front", "world.ground", "world.guide", "world.keep", "world.lake", "world.land", "world.lasts", "world.lettering", "world.levels", "world.link",
             "world.link-end", "world.look", "world.look-some", "world.look-tone", "world.model", "world.model-shape", "world.model-tile", "world.near-town", "world.on-river",
             "world.opening", "world.opening-chasm", "world.opening-round", "world.oval", "world.path", "world.path-cubic", "world.path-line", "world.path-piece",
             "world.path-points", "world.path-quadratic", "world.pattern", "world.place", "world.place-access", "world.placed", "world.placed-thing", "world.point", "world.region", "world.scatter",
             "world.season", "world.shape", "world.site", "world.source-place", "world.spell", "world.stance", "world.standing", "world.state", "world.tile", "world.tile-ground", "world.tiling", "world.tone", "world.weather", "world.weather-height", "world.weather-source",
             "world.wind", "world.zone"],
            LibraryRecords.Types.Keys);
        Assert.Equal(259, Data.Effects.Effect.Types.Count);
        Assert.Equal(40, SpellParts.Count());
        Assert.Equal(60, LastingEffects.Count());
        Assert.Equal(typeof(SaveGame), LibraryRecords.Types["save.game"]);
        Assert.Equal(typeof(Data.Races.Race), LibraryRecords.Types["race"]);
        Assert.Equal(typeof(Data.Actors.ActorSheet), LibraryRecords.Types["actor.sheet"]);
        Assert.Equal(typeof(Data.Looks.LookHero), LibraryRecords.Types["look.hero"]);
    }

    [Fact]
    public void EveryVersionsLayoutIsTheRecordedOne()
    {
        var problems = new List<string>();
        foreach (var (name, type) in LibraryRecords.Types)
        {
            var now = RecordSerializer.LayoutText(type);
            var path = Path.Combine(LibraryRecords.LayoutFolder, name + ".txt");
            var recorded = File.Exists(path) ? File.ReadAllText(path) : "";
            if (recorded == now)
                continue;
            List<string> want = Blocks(now), have = Blocks(recorded);
            var changed = Enumerable.Range(0, have.Count).Where(i => i >= want.Count || have[i] != want[i]).Select(i => i + 1).ToList();
            if (changed.Count == 0 && LibraryRecords.Recording)
            {
                // Only versions that have none get their layout recorded; a recorded one never changes.
                Directory.CreateDirectory(LibraryRecords.LayoutFolder);
                File.WriteAllText(path, now);
                continue;
            }
            problems.Add(changed.Count > 0
                ? $"{name}: the layout of version {string.Join(", ", changed)} isn't the recorded one. A changed layout is a new version " +
                  $"(the old type kept as a frozen copy with an upgrade). Now:\n{now}\nRecorded ({path}):\n{recorded}"
                : $"{name}: no recorded layout for version {string.Join(", ", Enumerable.Range(have.Count + 1, want.Count - have.Count))} in {path} " +
                  $"(run the tests with STATVENTURE_RECORD_FIXTURES=1 to record it). Now:\n{now}");
        }
        var stale = Directory.Exists(LibraryRecords.LayoutFolder)
            ? Directory.EnumerateFiles(LibraryRecords.LayoutFolder).Select(Path.GetFileNameWithoutExtension).Where(n => !LibraryRecords.Types.ContainsKey(n!))
            : [];
        problems.AddRange(stale.Select(n => $"{n}: a recorded layout of a record type that no longer exists"));
        Assert.True(problems.Count == 0, string.Join("\n\n", problems));
    }

    /// <summary>
    /// The save's versions: 1 its name (GM1, frozen as <see cref="SaveGame.V1"/>), 2 the hero's sheet and look added after it (GM2-P5,
    /// <see cref="SaveGame.V2"/>), 3 their world (GM4-P1, <see cref="SaveGame.V3"/>), 4 their battle and the towns (GM6-202). A later part is a
    /// version more, with its lines after the last.
    /// </summary>
    [Fact]
    public void TheSavesLayoutsAreItsNameThenTheHerosSheetAndLookThenTheWorldThenTheBattleAndTheTowns()
    {
        var blocks = Blocks(RecordSerializer.LayoutText(typeof(SaveGame)));
        Assert.Equal(4, blocks.Count);
        Assert.Equal("save.game 1\n  1 name: string = \"\"", blocks[0]);
        Assert.Equal(3, blocks[1].Split('\n').Length - 1);
        Assert.StartsWith("save.game 2\n  1 name: string = \"\"\n  2 hero: actor.sheet = {\"level\":1,", blocks[1]);
        Assert.EndsWith("\n  3 look: look.hero? = null", blocks[1]);
        Assert.Equal(blocks[1].Replace("save.game 2", "save.game 3", StringComparison.Ordinal) + "\n  4 world: world.state? = null", blocks[2]);
        Assert.Equal(blocks[2].Replace("save.game 3", "save.game 4", StringComparison.Ordinal) + "\n  5 battle: battle.state? = null\n  6 towns: town.state? = null", blocks[3]);
        Assert.Equal(RecordSerializer.LayoutText(typeof(SaveGame)), File.ReadAllText(Path.Combine(LibraryRecords.LayoutFolder, "save.game.txt")));
    }

    /// <summary>A played hero with a look, GM2's save (the version-2 fixture).</summary>
    internal static SaveGame Played => new()
    {
        Name = "Ser Alrik",
        Hero = ActorSheetTests.Played with { Race = "human" },
        Look = TestLooks.WayfarerLook with { Preset = "human-male-1" },
    };

    /// <summary>GM4's save (the version-3 fixture): a hero with gear on a journey, every field of their world set.</summary>
    internal static SaveGame Travelling => Played with
    {
        Hero = ActorSheetTests.Geared with { Race = "human" },
        World = new()
        {
            Seed = 0xFEDC_BA98_7654_3210, Minute = 43_205.25, TimeSpeed = 1.5, Region = "verdant-reach", Position = new(1300.5, 520), OnContinent = new(-2484 + 1300.5 * 1.4, 1218),
            Destination = new(588, 686), Route = [new(-500, 1100.25), new(588, 686)], Entered = ["alder-vale", "verdant-reach"], Caravans = ["alderkeep", "greenwatch"],
            Carriage = new() { On = true }, Km = 321.5, CaravanTrips = 3, BoatTrips = 2,
        },
    };

    /// <summary>The save of GM5 and GM6 (the version-4 fixture): that hero in the middle of a battle, what they left in the towns, a rest behind them.</summary>
    internal static SaveGame Fighting => Travelling with
    {
        World = Travelling.World! with { LastRestKm = 300.25 },
        Battle = new()
        {
            Fighters =
            [
                new() { Id = "player", Name = "You", Side = Data.Battles.BattleSide.Party, MaxHp = 311, MaxMana = 120, Meter = 40, Turns = 2, DamageSum = 12, DamageHistory = [new("physical", 12)] },
                new()
                {
                    Id = "enemy-1", Name = "Bandit", Number = 1, Side = Data.Battles.BattleSide.Enemies, Sheet = new() { Race = "human", Level = 10, Hp = 55, Mana = 20 }, MaxHp = 90, MaxMana = 20,
                    NaturalArmor = 4, Meter = 700, Turns = 1, Effects = [new("status:burning", "Burning", new Data.Battles.BattleEffect.SavedStatus("burning", 2, 1, 6)) { Ends = 4, By = "player" }],
                },
            ],
            Current = "player", ActionPoints = 3, Spoils = new() { Experience = 15, Silver = 40 },
            Page = new() { Target = "enemy-1", Log = [new(Data.Battles.LineKind.Note, "Combat begins against Bandit."), new(Data.Battles.LineKind.Hit, "Bandit hits You for 12.")] },
        },
        Towns = TownStateTests.Visited,
    };

    [Fact]
    public void EveryVersionOfEveryTypeHasAFixtureInBothForms()
    {
        // The save's version-1 fixture (the design's example character file), and version 2's: a new hero and a played one
        // (each written while its version was the current one).
        LibraryRecords.Ensure("ser-alrik", new SaveGame { Name = "Ser Alrik" });
        LibraryRecords.Ensure("ser-alrik-new-hero", new SaveGame { Name = "Ser Alrik" });
        LibraryRecords.Ensure("ser-alrik-played", Played);
        // And GM3 step 12's: the played hero with gear (save.game 2 holding actor.sheet 2).
        LibraryRecords.Ensure("ser-alrik-geared", Played with { Hero = ActorSheetTests.Geared with { Race = "human" } });
        // And GM7 step A23's: that hero with spells (still save.game 2, holding actor.sheet 3).
        LibraryRecords.Ensure("ser-alrik-learned", Played with { Hero = ActorSheetTests.Learned with { Race = "human" } });
        // GM6 step A3's: a castle city's and a town's goods and an Apothecary's.
        LibraryRecords.Ensure("two-settlements", StockMakerTests.Stocked);
        // GM6 step A8's: those with recipes learned and every count.
        LibraryRecords.Ensure("two-settlements-visited", TownStateTests.Visited);
        // GM5 step A11's: a battle with something in every field, and every kind of what lasts on a fighter.
        LibraryRecords.Ensure("every-part", BattleStateTests.Every);
        // And GM4 step B3's: that hero in the world (save.game 3 holding world.state 1), the carriage driven, and waiting at a port.
        LibraryRecords.Ensure("ser-alrik-travelling", Travelling);
        LibraryRecords.Ensure("ser-alrik-carriage-waiting", Travelling with { World = Travelling.World! with { Carriage = new() { ParkedAt = "seabridge" } } });
        // And GM6-202's: that hero in a battle, with the towns (save.game 4 holding world.state 2).
        LibraryRecords.Ensure("ser-alrik-fighting", Fighting);
        var read = new Dictionary<string, HashSet<(string, int)>> { [".rec"] = [], [".json"] = [] };
        foreach (var (type, label, form) in LibraryRecords.All())
        {
            Assert.True(read.ContainsKey(form), $"{type}/{label}{form}: fixtures are .rec or .json");
            Assert.True(LibraryRecords.Types.ContainsKey(type), $"{type}/{label}{form}: a fixture of a type the library doesn't have");
            var table = LibraryRecords.Table(type, label, form);
            Assert.Equal(type, table[0].Name);
            foreach (var entry in table)
                read[form].Add(entry);
            LibraryRecords.Load(type, label, form);
        }
        var missing = (
            from entry in LibraryRecords.Types
            from version in Enumerable.Range(1, CurrentVersion(entry.Value))
            from form in read.Keys
            where !read[form].Contains((entry.Key, version))
            select $"{entry.Key} version {version} ({form})").ToList();
        Assert.True(missing.Count == 0, "no fixture holds a value of " + string.Join(", ", missing));
    }

    [Fact]
    public void BothFormsOfAFixtureHoldTheSameValue()
    {
        foreach (var fixture in LibraryRecords.All().GroupBy(f => (f.Type, f.Label)))
        {
            Assert.True(fixture.Count() == 2, $"{fixture.Key.Type}/{fixture.Key.Label} needs both forms, .rec and .json");
            Assert.Equal(LibraryRecords.Table(fixture.Key.Type, fixture.Key.Label, ".rec"), LibraryRecords.Table(fixture.Key.Type, fixture.Key.Label, ".json"));
            var type = LibraryRecords.Types[fixture.Key.Type];
            Assert.Equal(LibraryRecords.Json(type, LibraryRecords.Load(fixture.Key.Type, fixture.Key.Label, ".rec")),
                LibraryRecords.Json(type, LibraryRecords.Load(fixture.Key.Type, fixture.Key.Label, ".json")));
        }
    }

    [Fact]
    public void FixturesOfTheCurrentVersionsAreWrittenBackToTheSameBytes()
    {
        var current = 0;
        foreach (var (type, label, form) in LibraryRecords.All())
        {
            if (LibraryRecords.Table(type, label, form).Any(e => LibraryRecords.Types.TryGetValue(e.Name, out var t) && e.Version != CurrentVersion(t)))
                continue;
            current++;
            var root = LibraryRecords.Types[type];
            var value = LibraryRecords.Load(type, label, form);
            var bytes = form == ".rec" ? RecordSerializer.ToBinary(root, value) : RecordSerializer.ToJsonUtf8(root, value);
            Assert.True(LibraryRecords.Read(type, label, form).AsSpan().SequenceEqual(bytes), $"{type}/{label}{form} isn't written back to the same bytes");
        }
        Assert.True(current > 0);
    }

    [Fact]
    public void TheSavesFixtureIsTheDesignsCharacterFile()
    {
        // Docs/Game/Foundation.md, "The character file": GM1's file is { "$types": { "save.game": 1 }, "name": "Ser Alrik" }.
        Assert.Equal("{\n  \"$types\": {\n    \"save.game\": 1\n  },\n  \"name\": \"Ser Alrik\"\n}\n",
            System.Text.Encoding.UTF8.GetString(LibraryRecords.Read("save.game", "ser-alrik", ".json")));
        Assert.Equal(new SaveGame { Name = "Ser Alrik" }, LibraryRecords.Load("save.game", "ser-alrik", ".rec"));
        Assert.Equal(new SaveGame { Name = "Ser Alrik" }, LibraryRecords.Load("save.game", "ser-alrik", ".json"));
    }

    /// <summary>GM1's character file read today is GM2's new hero with no race and no look (version 1's upgrade), the same as version 2's fixture of it; the played one keeps every choice, version 3's the world, and version 4's the battle and the towns.</summary>
    [Fact]
    public void TheVersion1FixtureUpgradesToVersion2s()
    {
        foreach (var form in new[] { ".rec", ".json" })
        {
            Assert.Equal(LibraryRecords.Load("save.game", "ser-alrik-new-hero", form), LibraryRecords.Load("save.game", "ser-alrik", form));
            Assert.Equal(Played, LibraryRecords.Load("save.game", "ser-alrik-played", form));
            Assert.Equal(("save.game", 1), LibraryRecords.Table("save.game", "ser-alrik", form)[0]);
            Assert.Equal(("save.game", 2), LibraryRecords.Table("save.game", "ser-alrik-new-hero", form)[0]);
            Assert.Equal(("save.game", 3), LibraryRecords.Table("save.game", "ser-alrik-travelling", form)[0]);
            Assert.Equal(Travelling, LibraryRecords.Load("save.game", "ser-alrik-travelling", form));
            Assert.Equal(("save.game", 4), LibraryRecords.Table("save.game", "ser-alrik-fighting", form)[0]);
            Assert.Equal(Fighting, LibraryRecords.Load("save.game", "ser-alrik-fighting", form));
        }
        var file = System.Text.Encoding.UTF8.GetString(LibraryRecords.Read("save.game", "ser-alrik-played", ".json"));
        Assert.Contains("\"look.hero\": 1", file);
        Assert.Contains("\"preset\": \"human-male-1\"", file);
    }
}
