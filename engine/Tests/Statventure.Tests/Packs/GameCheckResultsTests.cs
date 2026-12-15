using Statventure.Audio;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Scene;
using Statventure.Tests.Records;
using Statventure.Tests.Records.Variants;

namespace Statventure.Tests.Packs;

/// <summary>
/// The mod check's game side shipped with the game's packs (the user's Q196, 2026-12-14; <see cref="GameCheckResults"/>):
/// its record and its problems' form, the hash that ties it to the packs it was made over, what making it refuses, and the
/// checker falling back to reading and checking every game record, with the plain check's answers, whenever it is missing,
/// doesn't read or was made over other packs. (Its answers against the plain check over the mod sets: ModCheckerTests; the
/// editor's: EntryChecksGameSideTests; the committed packs': the game's GameCheckResultsTests.)
/// </summary>
public class GameCheckResultsTests
{
    static GameCheckResults Sample() => new()
    {
        Data = "58d0a8f5d5e9118428ddbc32f2fe9d927853c8cc70e2af55fadda11baa425e13",
        Kinds = new() { ["audio/theme-order"] = "audio.theme-order", ["audio/themes/alder-vale"] = "audio.theme", [GameCheckResults.Path] = "mod.game-results" },
        Checked =
        [
            new GameRecordResult
            {
                Path = "audio/theme-order",
                Own = [new GameProblem { At = [".themes", "#2"], Message = "named twice" }],
                Added = [new GameProblem { At = [".drums", "=kick \"low\""], Message = "no theme \"x\" (audio/themes/x)" }, new GameProblem { Message = "at the root" }],
                Reads = new GameReads { Paths = ["audio/themes/alder-vale"], Folders = ["", "audio/themes"], Everything = true },
            },
        ],
        Music = new GameReads { Paths = ["audio/theme-order"], Folders = ["audio/rooms"] },
    };

    [Fact]
    public void TheFixturesAreRecorded()
    {
        RecordFixtures.Ensure("every-field", Sample());
        RecordFixtures.Ensure("empty", new GameCheckResults());
    }

    [Fact]
    public void ItIsAnEngineKindAtItsPathThatNoModHolds()
    {
        Assert.Equal("data/mods/game-results", GameCheckResults.Path);
        Assert.True(PackPath.IsValid(GameCheckResults.Path));
        Assert.Equal(typeof(GameCheckResults), RecordTypes.Engine.Find("mod.game-results"));
        Assert.False(RecordShape.Of<GameCheckResults>().IsPackKind);
    }

    /// <summary>A problem's place, step by step (a field, an element, a map's key with any text), reads back to the same problem and words.</summary>
    [Fact]
    public void AProblemReadsBackAsTheCheckGaveIt()
    {
        var places = new[]
        {
            RecordPath.Root,
            RecordPath.Root.Field("Layers").Index(12).Field("maxVoices"),
            RecordPath.Root.Field("drums").Key("kick \"low\" [1].x").Key("").Index(0),
            RecordPath.Root.Key("#=.").Field("a"),
        };
        foreach (var place in places)
        {
            var problem = new RecordProblem(place, "a problem: \"quoted\"");
            var shipped = GameProblem.Of(problem);
            Assert.Equal(problem, shipped.Problem());
            Assert.Equal(problem.ToString(), shipped.Problem().ToString());
            var read = RecordSerializer.FromBinary<GameProblem>(RecordSerializer.ToBinary(shipped));
            Assert.Equal(problem, read.Problem());
        }
        Assert.Equal([".layers", "#12", ".maxVoices"], GameProblem.Of(new(places[1], "x")).At);
        foreach (var step in new[] { "", "layers", "#", "#-1", "#x", "# 1", "?a" })
            Assert.ThrowsAny<Exception>(() => new GameProblem { At = [step] }.Problem());
    }

    /// <summary>
    /// The hash of the game's data: the same for the same packs; another for a pack renamed, an entry's content, an entry
    /// more, a record where a file was, the packs in another order; the same when only the game side's own entry differs;
    /// none for a loose folder or a pack that isn't there.
    /// </summary>
    [Fact]
    public void TheDataHashIsThePacksNamesAndIndexesBesidesItsOwnEntry()
    {
        using var folder = new TempFolder();
        string Pack(string name, Action<PackWriter> fill) => ModCheckTesting.Mod(folder, name, fill);
        var a = Pack("a/one.pak", w => { w.AddRecord("audio/effects/chime", ModCheckTesting.Chime); w.Add("notes/x.txt", "x"u8); });
        var b = Pack("a/two.pak", w => w.Add("notes/y.txt", "y"u8));
        var hash = GameCheckResults.DataOf([Mount.Pack(a), Mount.Pack(b)]);
        Assert.Matches("^[0-9a-f]{64}$", hash);
        Assert.Equal(hash, GameCheckResults.DataOf([Mount.Pack(a), Mount.Pack(b)]));
        var differs = new Dictionary<string, IReadOnlyList<Mount>>
        {
            ["renamed"] = [Mount.Pack(a), Mount.Pack(Pack("b/three.pak", w => w.Add("notes/y.txt", "y"u8)))],
            ["content"] = [Mount.Pack(a), Mount.Pack(Pack("c/two.pak", w => w.Add("notes/y.txt", "z"u8)))],
            ["entry more"] = [Mount.Pack(a), Mount.Pack(Pack("d/two.pak", w => { w.Add("notes/y.txt", "y"u8); w.Add("notes/z.txt", "z"u8); }))],
            ["path"] = [Mount.Pack(a), Mount.Pack(Pack("e/two.pak", w => w.Add("notes/w.txt", "y"u8)))],
            ["record"] = [Mount.Pack(a), Mount.Pack(Pack("f/two.pak", w => w.AddRecordBinary("notes/y.txt", "y"u8)))],
            ["order"] = [Mount.Pack(b), Mount.Pack(a)],
            ["fewer"] = [Mount.Pack(a)],
        };
        foreach (var (how, mounts) in differs)
            Assert.True(GameCheckResults.DataOf(mounts) != hash, how);
        // Its own entry, whatever it holds, isn't in it.
        var withOwn = Pack("g/two.pak", w => { w.Add("notes/y.txt", "y"u8); w.AddRecord(GameCheckResults.Path, Sample()); });
        var withOther = Pack("h/two.pak", w => { w.Add("notes/y.txt", "y"u8); w.Add(GameCheckResults.Path, "anything"u8); });
        Assert.Equal(hash, GameCheckResults.DataOf([Mount.Pack(a), Mount.Pack(withOwn)]));
        Assert.Equal(hash, GameCheckResults.DataOf([Mount.Pack(a), Mount.Pack(withOther)]));
        Assert.Null(GameCheckResults.DataOf([Mount.Pack(a), Mount.Folder(folder["a"])]));
        Assert.Null(GameCheckResults.DataOf([Mount.Pack(a), Mount.Pack(folder["a/gone.pak"])]));
    }

    /// <summary>Over the tests' game of records asking the data: every readable record's kind, only those that asked something or found a problem kept, what the music asked.</summary>
    [Fact]
    public void MadeItHoldsEveryRecordsKindAndWhatTheChecksAsked()
    {
        using var folder = new TempFolder();
        var game = ModCheckTesting.Mod(folder, "game/asks.pak", w =>
        {
            w.Add("data/a.txt", "a"u8);
            w.AddRecord("asks/exists", new AsksData { Way = "exists", At = "data/new.txt" });
            w.AddRecord("asks/list", new AsksData { Way = "list", At = "data" });
            w.AddRecord("asks/mounts", new AsksData { Way = "mounts" });
            w.AddRecord("targets/quiet", new AsksData { Way = "first" });
            w.AddRecord("audio/effects/chime", ModCheckTesting.Chime);
            // A union's record: its kind its value's subtype, as the checker's lookup gives it.
            w.AddRecord<Move>("moves/hop", new Walk { Cue = "hop" });
        });
        var kinds = new RecordTypes(new Dictionary<string, Type>(AsksData.Kinds.ByName) { ["test.move"] = typeof(Move) });
        var results = GameCheckResults.Make([Mount.Pack(game)], kinds);
        Assert.Equal(GameCheckResults.DataOf([Mount.Pack(game)]), results.Data);
        Assert.Equal(
            [("asks/exists", "variant.asks-data"), ("asks/list", "variant.asks-data"), ("asks/mounts", "variant.asks-data"), ("audio/effects/chime", "audio.effect"),
             (GameCheckResults.Path, "mod.game-results"), ("moves/hop", "test.walk"), ("targets/quiet", "variant.asks-data")],
            results.Kinds.Select(p => (p.Key, p.Value)));
        Assert.Equal(["asks/exists", "asks/list", "asks/mounts", "targets/quiet"], results.Checked.Select(r => r.Path));
        var exists = results.Find("asks/exists")!;
        Assert.Equal(["data/new.txt"], exists.Reads.Paths);
        Assert.Empty(exists.Reads.Folders);
        Assert.False(exists.Reads.Everything);
        Assert.Equal(["exists data/new.txt: False"], exists.OwnProblems().Concat(exists.AddedProblems()).Select(p => p.ToString()));
        Assert.Equal(["data"], results.Find("asks/list")!.Reads.Folders);
        Assert.True(results.Find("asks/mounts")!.Reads.Everything);
        // A record that asked nothing and found nothing: kept by its kind alone; one the data hasn't: none.
        Assert.Equal(new GameRecordResult { Path = "audio/effects/chime" }.Reads.Paths, results.Find("audio/effects/chime")!.Reads.Paths);
        Assert.True(results.Find("audio/effects/chime")!.CleanWith(new HashSet<string> { "audio/effects/chime", "anything" }));
        Assert.Null(results.Find("data/a.txt"));
        Assert.Null(results.Find("nowhere"));
        Assert.Equal(["audio/effects", "audio/instruments", "audio/percussion", "audio/rooms", "audio/themes"], results.Music.Folders.Where(f => f.StartsWith("audio/", StringComparison.Ordinal)));
        // CleanWith: no problems, nothing touched.
        Assert.False(exists.CleanWith(new HashSet<string>()));
        var quiet = results.Find("targets/quiet")!;
        Assert.Equal(["first : an unknown way"], quiet.OwnProblems().Concat(quiet.AddedProblems()).Select(p => p.ToString()));
        // Loaded back from a pack on top made over the same packs; the same record.
        var shipping = ModCheckTesting.Mod(folder, "game/results.pak", _ => { });
        List<Mount> mounts = [Mount.Pack(game), Mount.Pack(shipping)];
        var made = GameCheckResults.Make(mounts, kinds);
        ModCheckTesting.Mod(folder, "game/results.pak", w => w.AddRecord(GameCheckResults.Path, made));
        using var data = new VirtualFileSystem(mounts);
        var loaded = GameCheckResults.Load(data, mounts);
        Assert.NotNull(loaded);
        Assert.Equal(RecordSerializer.ToBinary(made), RecordSerializer.ToBinary(loaded));
    }

    /// <summary>Making it refuses a game whose record doesn't read, whose music doesn't load, or whose record's problem names a pack's place on the machine; and loose folders.</summary>
    [Fact]
    public void MakingItRefusesWhatCantBeShipped()
    {
        using var folder = new TempFolder();
        var damaged = ModCheckTesting.Mod(folder, "game/damaged.pak", w => { w.AddRecord("audio/effects/chime", ModCheckTesting.Chime); w.Add("notes/x.txt", "x"u8); });
        DamageEnd(damaged, "audio/effects/chime");
        Assert.Contains("audio/effects/chime doesn't read", Assert.Throws<InvalidOperationException>(() => GameCheckResults.Make([Mount.Pack(damaged)], RecordTypes.Engine)).Message);
        // One whose start reads (its kind known from it) and whose stored bytes are damaged further on.
        var keys = new FCurve([.. Enumerable.Range(0, 4000).Select(i => new FCurveKey(i, Math.Sin(i * 0.37) * i))]);
        var damagedLater = ModCheckTesting.Mod(folder, "game/later.pak", w => w.AddRecord("scene/curves/long", keys));
        DamageEnd(damagedLater, "scene/curves/long");
        Assert.Contains("scene/curves/long doesn't read", Assert.Throws<InvalidOperationException>(() => GameCheckResults.Make([Mount.Pack(damagedLater)], RecordTypes.Engine)).Message);
        var unknown = ModCheckTesting.Mod(folder, "game/unknown.pak", w => w.AddRecord("asks/x", new AsksData()));
        Assert.Contains("asks/x doesn't read", Assert.Throws<InvalidOperationException>(() => GameCheckResults.Make([Mount.Pack(unknown)], RecordTypes.Engine)).Message);
        var music = ModCheckTesting.Mod(folder, "game/music.pak", w => w.AddRecord("audio/rooms/hall", new RoomSpec(1, 0.5, 0.5)));
        Assert.Contains("the game's music doesn't load", Assert.Throws<InvalidOperationException>(() => GameCheckResults.Make([Mount.Pack(music)], RecordTypes.Engine)).Message);
        var placed = ModCheckTesting.Mod(folder, "game/placed.pak", w => { w.Add("data/a.txt", "a"u8); w.AddRecord("asks/place", new AsksData { Way = "place", At = "data/a.txt" }); });
        Assert.Contains("asks/place has a problem naming a pack's place", Assert.Throws<InvalidOperationException>(() => GameCheckResults.Make([Mount.Pack(placed)], AsksData.Kinds)).Message);
        Assert.Throws<ArgumentException>(() => GameCheckResults.Make([Mount.Pack(unknown), Mount.Folder(folder["game"])], RecordTypes.Engine));
    }

    /// <summary>
    /// The checker falls back to reading and checking every game record (with the plain check's answers) when the game's
    /// side shipped is missing, doesn't read (a file there, another kind, damaged bytes, a newer version, a problem's step
    /// that isn't one, its records out of order or not the game's), or was made over other packs (one more, another order,
    /// renamed, an entry changed), or the game's data has a loose folder.
    /// </summary>
    [Fact]
    public void WhenTheShippedSideIsMissingUnreadableOrStaleEveryGameRecordIsReadAndCheckedAsBefore()
    {
        using var folder = new TempFolder();
        var theme = ModCheckTesting.GameRecord<ThemeSpec>("audio/themes/alder-vale");
        var instrumentPath = MusicNames.PathOf(MusicNames.Instruments, theme.Sections.Values.SelectMany(s => s.Layers ?? []).First(l => l.Type == "pad").Instrument!);
        var instrument = ModCheckTesting.GameRecord<InstrumentSpec>(instrumentPath);
        List<string> mods =
        [
            ModCheckTesting.Mod(folder, "mods/a-untouched.pak", w => w.AddRecord("sounds/chime", ModCheckTesting.Chime)),
            ModCheckTesting.Mod(folder, "mods/b-mute.pak", w => w.AddRecord(instrumentPath, instrument with { Voices = [] })),
        ];
        var notes = ModCheckTesting.Mod(folder, "game/notes.pak", w => w.Add("notes/x.txt", "x"u8));
        List<Mount> game = [.. ModCheckTesting.Game, Mount.Pack(notes)];
        var made = GameCheckResults.Make([.. game, Mount.Pack(ModCheckTesting.Mod(folder, "game/results.pak", _ => { }))], RecordTypes.Engine);
        string Results(string name, Action<PackWriter> fill) => ModCheckTesting.Mod(folder, $"game/{name}/results.pak", fill);
        var good = Results("good", w => w.AddRecord(GameCheckResults.Path, made));
        var damaged = Results("damaged", w => w.AddRecord(GameCheckResults.Path, made with { Checked = [] }));
        DamageEnd(damaged, GameCheckResults.Path);
        var cases = new Dictionary<string, IReadOnlyList<Mount>>
        {
            ["missing"] = [.. game, Mount.Pack(Results("missing", _ => { }))],
            ["a file there"] = [.. game, Mount.Pack(Results("file", w => w.Add(GameCheckResults.Path, RecordSerializer.ToBinary(made))))],
            ["another kind"] = [.. game, Mount.Pack(Results("kind", w => w.AddRecord(GameCheckResults.Path, ModCheckTesting.Chime)))],
            ["damaged"] = [.. game, Mount.Pack(damaged)],
            ["newer"] = [.. game, Mount.Pack(Results("newer", w => w.AddRecordBinary(GameCheckResults.Path, ModCheckTesting.NewerVersion(new GameCheckResults { Data = made.Data }, "mod.game-results"))))],
            ["a step that isn't one"] = [.. game, Mount.Pack(Results("step", w => w.AddRecord(GameCheckResults.Path,
                made with { Checked = [.. made.Checked.Select((r, i) => i == 0 ? r with { Own = [new GameProblem { At = ["?x"], Message = "m" }] } : r)] })))],
            ["out of order"] = [.. game, Mount.Pack(Results("order", w => w.AddRecord(GameCheckResults.Path, made with { Checked = [.. made.Checked.Reverse()] })))],
            ["not the game's"] = [.. game, Mount.Pack(Results("elsewhere", w => w.AddRecord(GameCheckResults.Path, made with { Checked = [.. made.Checked, new GameRecordResult { Path = "zz/nowhere" }] })))],
            ["a pack more"] = [.. game, Mount.Pack(ModCheckTesting.Mod(folder, "game/more.pak", w => w.Add("notes/y.txt", "y"u8))), Mount.Pack(good)],
            ["another order"] = [ModCheckTesting.Game[1], ModCheckTesting.Game[0], Mount.Pack(notes), Mount.Pack(good)],
            ["renamed"] = [.. game, Mount.Pack(CopyAs(good, folder["game/good/other.pak"]))],
            ["an entry changed"] = [.. ModCheckTesting.Game, Mount.Pack(ModCheckTesting.Mod(folder, "game/changed/notes.pak", w => w.Add("notes/x.txt", "changed"u8))), Mount.Pack(good)],
            ["a loose folder"] = [.. game, Mount.Folder(folder["mods"]), Mount.Pack(good)],
        };
        // (Made over the same packs, it is taken.)
        Assert.True(Took([.. game, Mount.Pack(good)], mods));
        foreach (var (how, mounts) in cases)
            Assert.False(Took(mounts, mods), how);
    }

    /// <summary>
    /// The side made with kinds the checker doesn't all know (the tests' creatures): the game's creature is left out as the
    /// plain side leaves it out, and the dark part naming it, clean over the game's packs with the side's kinds, is read
    /// and checked again; one refused over the game's packs alone keeps its shipped problem: every mod's problems the
    /// plain check's.
    /// </summary>
    [Fact]
    public void AGameRecordOfAKindNotKnownHereIsLeftOutAndWhatAskedAboutItCheckedAgain()
    {
        using var folder = new TempFolder();
        var game = ModCheckTesting.Mod(folder, "game/parts.pak", w =>
        {
            w.AddRecord("parts/arm", new Part { Name = "ogre", Shade = Shade.Dark });
            w.AddRecord("parts/leg", new Part { Name = "arm" });
            w.AddRecord("parts/hand", new Part { Name = "nowhere" });
            w.AddRecord("creatures/ogre", new Creature { Name = "ogre" });
        });
        var both = new RecordTypes(new Dictionary<string, Type>(RecordTypes.Engine.ByName) { ["test.part"] = typeof(Part), ["test.creature"] = typeof(Creature) });
        var parts = new RecordTypes(new Dictionary<string, Type>(RecordTypes.Engine.ByName) { ["test.part"] = typeof(Part) });
        var shipping = ModCheckerTests.Shipping(folder, [Mount.Pack(game)], both);
        List<string> mods =
        [
            ModCheckTesting.Mod(folder, "mods/a-none.pak", w => w.Add("notes/x.txt", "x"u8)),
            ModCheckTesting.Mod(folder, "mods/b-leg.pak", w => w.AddRecord("parts/leg", new Part { Name = "hand" })),
        ];
        using var checker = new ModChecker(shipping, parts);
        foreach (var mod in mods)
            Assert.Equal(ModCheck.Check(mod, shipping, parts).Problems.Select(p => p.ToString()), checker.Check(mod).Problems.Select(p => p.ToString()));
        Assert.True(checker.TookShipped);
        var plain = ModCheck.Check(mods[0], shipping, parts).Problems.Select(p => p.Entry).ToList();
        Assert.Contains("parts/arm", plain);
        Assert.Contains("parts/hand", plain);
        Assert.DoesNotContain("parts/leg", plain);
    }

    /// <summary>The last of the entry's stored bytes flipped (raw or compressed: the pack opens, the entry doesn't read).</summary>
    static void DamageEnd(string file, string path)
    {
        long at;
        using (var pack = PackFile.Open(file))
        {
            var entry = pack.Find(path)!;
            at = entry.Offset + entry.StoredLength - 1;
        }
        ModCheckTesting.Flip(file, at);
    }

    static string CopyAs(string file, string copy)
    {
        File.Copy(file, copy, overwrite: true);
        return copy;
    }

    /// <summary>Each mod checked by the default checker over <paramref name="game"/>, as the plain check gives; whether it took the shipped side (else it read every readable game record).</summary>
    static bool Took(IReadOnlyList<Mount> game, IReadOnlyList<string> mods)
    {
        using var checker = new ModChecker(game, RecordTypes.Engine);
        foreach (var mod in mods)
            Assert.Equal(ModCheck.Check(mod, game, RecordTypes.Engine).Problems.Select(p => p.ToString()), checker.Check(mod).Problems.Select(p => p.ToString()));
        if (checker.TookShipped)
            return true;
        using var data = new VirtualFileSystem(game);
        Assert.Equal(data.List().Count(p => ModCheck.GameRecord(data, p, RecordTypes.Engine) is not null), checker.GameRead);
        return false;
    }
}
