// The packer (Docs/Assets.md, "Packs" and "The packer"; update: "Packs for the editor"): the engine's pack
// functions from the command line. Record types and importers are the engine's and the game data library's
// (Statventure.Game.Data, M12-9: the packer references its project, so the repo's packs and their dumps know the game's
// kinds with no option; Docs/Packaging.md, "How it works", step 6).
using System.Reflection;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tools.Packer;

const string Usage = """
    Usage:
      packer pack <folder> <file.pak>      every file under <folder> into <file.pak>: files an importer takes (by the
                                           ending of their names) through it, <path>.json files holding a record's JSON
                                           form as the record <path>, the rest as they are; an existing <file.pak>'s
                                           unchanged entries keep their stored bytes
      packer update <folder> <file.pak>    the existing <file.pak> with <folder>'s entries (packed as pack packs them)
                                           added or replacing its entries at their paths; its other entries kept as
                                           they are, stored bytes and all; a stylesheet's urls may name its entries
      packer list <file.pak>               the entries: path, record or file, content and stored length, raw or
                                           compressed, SHA-256
      packer verify <file.pak>             reads every entry and checks its hash; exit code 1 when one is damaged
      packer extract <file.pak> <folder>   every entry in its loose form under <folder> (made if missing; it must be
                                           empty): files as they are, records as <path>.json in their JSON form
      packer dump <file.pak>               the pack as JSON text for review (what git's diff driver for packs shows)
      packer game-results <packs> <file.json>
                                           the mod check's game side (the user's Q196; Docs/Assets.md, "The mod check's
                                           game side, shipped") made over the game's packs in the folder <packs>, mounted
                                           as the game mounts them, written as its JSON form (data.pak's
                                           data/mods/game-results)
      packer game-results --check <packs>  whether the game's packs in <packs> hold it as it is made over them now;
                                           exit code 1, and why, when they don't
      packer land <packs> <land.json> <region> <seed>
                                           land for a region of the game's packs in <packs> that lies in the sea: grows the
                                           continent's picture named by its description <land.json>, whose points that are
                                           land stay as they are, and writes the region and the seed beside it; refuses to
                                           cover a boat's way, a harbour, a pier or a river's mouth; tells the lost shores
      packer land --mod <mod.pak> <packs> <region> <seed> <folder>
                                           the same for a region of a mod, over the game: its land as a description and a
                                           picture of its own, <folder>/<region>.land.json and .png, to be imported into
                                           the mod and named by the region
      packer bake <packs> <ground> <file.pak>
                                           the map's ground baked into its tiles, anew into <file.pak>: by the world of the
                                           game's packs in <packs> and the regions' ground in the folder <ground>
                                           (Assets/Ground); the places no region's picture has ground for are told
      packer bake --check <packs> <ground> whether the packs' tiles are the ones it makes now; exit code 1 when not
      packer bake --mod <mod.pak> <mod's ground> <packs> <ground>
                                           a mod's map baked over the game's: the tiles that come out otherwise than the
                                           game's are put into <mod.pak>, whose regions' ground is looked for in the
                                           folder <mod's ground> first
      packer strew <packs> <file.pak>      where the trees, rocks and ruins of the map stand, anew into <file.pak>: by the
                                           regions' rules and the baked ground in the game's packs in <packs>. (A mod needs
                                           none: the game works a changed region out while it loads.)
      packer strew --check <packs>         whether the packs' places are the ones the rules give now; exit code 1 when not
    """;

var gameData = Assembly.Load("Statventure.Game.Data");
var types = RecordTypes.Of(typeof(RecordTypes).Assembly, gameData);
var importers = Importers.Find(typeof(RecordTypes).Assembly, gameData);

try
{
    switch (args)
    {
        case ["pack", var folder, var pak]:
        {
            var writer = new PackWriter();
            writer.AddFolder(folder, types, importers);
            var result = writer.Write(pak);
            if (result.OldProblem is not null)
                Console.Error.WriteLine($"Not reusing the old pack: {result.OldProblem}");
            foreach (var damaged in result.DamagedInOld)
                Console.Error.WriteLine($"Not reusing the old pack's damaged entry '{damaged}'");
            Console.WriteLine($"{Path.GetFullPath(pak)}: {result.Entries} entries, {result.Compressed} compressed, {result.Reused} kept from the old pack");
            return 0;
        }
        case ["update", var folder, var pak]:
        {
            var update = PackWriter.Update(pak, folder, types, importers);
            var result = update.Written;
            foreach (var damaged in result.DamagedInOld)
                Console.Error.WriteLine($"Not reusing the old pack's damaged entry '{damaged}'");
            Console.WriteLine($"{Path.GetFullPath(pak)}: {result.Entries} entries, {update.Added.Count} added, {update.Replaced.Count} replaced, " +
                $"{result.Compressed} compressed, {result.Reused} kept from the old pack");
            return 0;
        }
        case ["list", var pak]:
        {
            using var pack = PackFile.Open(pak);
            foreach (var entry in pack.Entries)
                Console.WriteLine($"{entry.Path}\t{(entry.IsRecord ? "record" : "file")}\t{entry.ContentLength}\t{entry.StoredLength}\t{(entry.Compressed ? "brotli" : "raw")}\t{entry.HashHex}");
            return 0;
        }
        case ["verify", var pak]:
        {
            using var pack = PackFile.Open(pak);
            var problems = pack.Verify();
            foreach (var problem in problems)
                Console.Error.WriteLine(problem.Message);
            Console.WriteLine(problems.Count == 0
                ? $"{pack.FilePath}: all {pack.Entries.Count} entries sound"
                : $"{pack.FilePath}: {problems.Count} of {pack.Entries.Count} entries damaged");
            return problems.Count == 0 ? 0 : 1;
        }
        case ["extract", var pak, var folder]:
        {
            using var pack = PackFile.Open(pak);
            pack.ExtractTo(folder, types);
            Console.WriteLine($"{pack.Entries.Count} entries into {Path.GetFullPath(folder)}");
            return 0;
        }
        case ["dump", var pak]:
        {
            using var pack = PackFile.Open(pak);
            using var output = Console.OpenStandardOutput();
            output.Write(PackDump.ToUtf8(pack, types));
            return 0;
        }
        case ["game-results", "--check", var packs]:
        {
            var game = GroundBake.GameMounts(packs);
            var made = RecordSerializer.ToBinary(typeof(GameCheckResults), GameCheckResults.Make(game, types));
            using var data = new VirtualFileSystem(game);
            string? why = null;
            if (!data.Exists(GameCheckResults.Path))
                why = $"the game's packs hold no {GameCheckResults.Path}";
            else if (GameCheckResults.Load(data, game) is not { } shipped)
                why = $"{GameCheckResults.Path} doesn't read, or was made over other packs";
            else if (!RecordSerializer.ToBinary(typeof(GameCheckResults), shipped).AsSpan().SequenceEqual(made))
                why = $"{GameCheckResults.Path} isn't what the packs give now (a check changed)";
            if (why is not null)
            {
                Console.Error.WriteLine($"{why}: run Tools/Scripts/make-data-pack.sh");
                return 1;
            }
            Console.WriteLine($"{GameCheckResults.Path} is current over {game.Count} packs");
            return 0;
        }
        case ["game-results", var packs, var json]:
        {
            var game = GroundBake.GameMounts(packs);
            var results = GameCheckResults.Make(game, types);
            File.WriteAllBytes(json, RecordSerializer.ToJsonUtf8(typeof(GameCheckResults), results));
            Console.WriteLine($"{Path.GetFullPath(json)}: {results.Kinds.Count} records ({results.Checked.Length} asking the data) over {game.Count} packs");
            return 0;
        }
        case ["land", "--mod", var mod, var packs, var region, var seed, var folder]:
            return LandGrow.ForMod(mod, packs, region, seed, folder);
        case ["land", var packs, var description, var region, var seed]:
            return LandGrow.ForGame(packs, description, region, seed);
        case ["bake", "--check", var packs, var ground]:
            return GroundBake.Check(packs, ground);
        case ["bake", "--mod", var mod, var modGround, var packs, var ground]:
            return GroundBake.BakeMod(mod, modGround, packs, ground);
        case ["bake", var packs, var ground, var pak]:
            return GroundBake.Bake(packs, ground, pak);
        case ["strew", "--check", var packs]:
            return Strewing.Check(packs);
        case ["strew", var packs, var pak]:
            return Strewing.Strew(packs, pak);
        default:
            Console.Error.WriteLine(Usage);
            return 2;
    }
}
catch (Exception problem) when (problem is IOException or ArgumentException or UnauthorizedAccessException or InvalidOperationException or InvalidDataException or System.Text.Json.JsonException)
{
    Console.Error.WriteLine(problem.Message);
    return 1;
}
