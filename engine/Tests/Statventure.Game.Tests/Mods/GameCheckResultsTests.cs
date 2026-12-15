using Statventure.Audio;
using Statventure.Core;
using Statventure.Game.Mods;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The mod check's game side shipped in the committed data.pak (the user's Q196, 2026-12-14; <see cref="GameCheckResults"/>,
/// written by <c>Tools/Scripts/make-data-pack.sh</c>): it is what the committed packs give now with the game's kinds (a
/// pack changed or a check asking other things fails here, as <c>make-data-pack.sh --check</c> does), Assets/Data holds it as
/// data.pak does, and over the committed packs the game's checker, taking it, gives every mod of a set exactly the plain
/// check's problems (the full check: every game record read and checked with the mod's data, GM1 step 6b's proof), reading
/// only the game records a mod touches.
/// </summary>
public class GameCheckResultsTests
{
    static List<Mount> Game() => [.. Application.GamePackFiles(TestPaths.Packs).Select(Mount.Pack)];

    [Fact]
    public void TheShippedSideIsWhatTheCommittedPacksGiveNow()
    {
        var game = Game();
        GameCheckResults? shipped;
        using (var data = new VirtualFileSystem(game))
            shipped = GameCheckResults.Load(data, game);
        Assert.True(shipped is not null,
            $"data.pak's {GameCheckResults.Path} is missing, doesn't read, or was made over other packs: run Tools/Scripts/make-data-pack.sh");
        var made = GameCheckResults.Make(game, GameMods.GameKinds);
        Assert.True(RecordSerializer.ToBinary(made).AsSpan().SequenceEqual(RecordSerializer.ToBinary(shipped)),
            $"data.pak's {GameCheckResults.Path} isn't what the packs give now (a check asks other things): run Tools/Scripts/make-data-pack.sh");
        // The JSON form make-data-pack.sh packs.
        var json = Path.Combine(RaceOracle.Engine, "Assets", "Data", "data", "mods", "game-results.json");
        Assert.True(RecordSerializer.ToJsonUtf8(typeof(GameCheckResults), made).AsSpan().SequenceEqual(File.ReadAllBytes(json)), $"{json} isn't data.pak's: run Tools/Scripts/make-data-pack.sh");
        // Every game record of the game's data is there, the shipped ones asking the data or with problems a few.
        Assert.True(made.Kinds.Count > 1000);
        Assert.InRange(made.Checked.Length, 1, made.Kinds.Count / 4);
        Assert.All(made.Checked, r => Assert.Empty(r.Own.Concat(r.Added)));
    }

    [Fact]
    public void OverTheCommittedPacksEveryModGetsThePlainChecksProblemsReadingOnlyWhatItTouches()
    {
        using var folder = new ScratchFolder();
        var game = Game();
        GameCheckResults shipped;
        using (var data = new VirtualFileSystem(game))
            shipped = GameCheckResults.Load(data, game) ?? throw new InvalidOperationException("no game side shipped: run Tools/Scripts/make-data-pack.sh");
        string Garment(Func<string, bool> pick) => shipped.Kinds.Keys.First(p => p.StartsWith("models/garments/", StringComparison.Ordinal) && pick(p));
        var garment = Garment(p => shipped.Kinds[p] == "forge.garment");
        var piece = shipped.Find(garment)!.Reads.Paths.First(p => p.Contains("/pieces/", StringComparison.Ordinal));
        var body = shipped.Checked.SelectMany(r => r.Reads.Paths).First(p => p.StartsWith("data/looks/bodies/", StringComparison.Ordinal));
        var spring = shipped.Checked.Where(r => r.Path.StartsWith("models/weapon-parts/", StringComparison.Ordinal)).SelectMany(r => r.Reads.Paths).First();
        var armourPart = shipped.Find("data/forge/armors/brigandine")!.Reads.Paths[0];
        object Read(string path)
        {
            using var data = new VirtualFileSystem(game);
            return data.Load(GameMods.GameKinds, path);
        }
        string Mod(string name, Action<PackWriter> fill)
        {
            var writer = new PackWriter();
            fill(writer);
            var file = folder[$"mods/{name}.pak"];
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            writer.Write(file);
            return file;
        }
        var chime = new EffectPatch { Layers = [new() { Source = EffectSource.Sine, Frequency = 660, Length = 0.1 }] };
        var bodyValue = Read(body);
        List<string> mods =
        [
            // Touching nothing a game record asks about.
            Mod("a-untouched", w => { w.Add("notes/readme.txt", "notes"u8); w.AddRecord("sounds/chime", chime); }),
            // A part the forge's armours name, made a sound: the armours naming it refused.
            Mod("b-armour-part", w => w.AddRecord(armourPart, chime)),
            // A garment's piece made a file: the garments wearing it refused.
            Mod("c-piece", w => w.Add(piece, "Not a model."u8)),
            // A spring preset a weapon part swings by, made a file.
            Mod("d-spring", w => w.Add(spring, "Not a preset."u8)),
            // A body the looks name, the same again (every record naming it read and checked again; it passes).
            Mod("e-body", w => w.AddRecord(body, bodyValue.GetType(), bodyValue)),
            // A file among the looks' parts (a folder the presets list: they are read and checked again; it passes).
            Mod("f-parts", w => w.Add("data/looks/parts/notes.txt", "Not a part."u8)),
        ];
        using var checker = new ModChecker(game, GameMods.GameKinds);
        var refused = new List<string>();
        foreach (var mod in mods)
        {
            var plain = ModCheck.Check(mod, game, GameMods.GameKinds).Problems.Select(p => p.ToString()).ToList();
            var fast = checker.Check(mod).Problems.Select(p => p.ToString()).ToList();
            Assert.True(plain.SequenceEqual(fast), $"{Path.GetFileName(mod)}: plain [{string.Join(" | ", plain)}] but [{string.Join(" | ", fast)}]");
            if (plain.Count > 0)
                refused.Add(Path.GetFileNameWithoutExtension(mod));
        }
        Assert.True(checker.TookShipped);
        Assert.InRange(checker.GameRead, 1, shipped.Kinds.Count / 10);
        // (The set holds mods that pass and mods refused for what they do to the game's records.)
        Assert.Equal(["b-armour-part", "c-piece", "d-spring"], refused);
    }
}
