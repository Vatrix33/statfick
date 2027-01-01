using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using Statventure.Records;
using Statventure.Editor.Game;
using Statventure.Tests.Infrastructure;

namespace Statventure.Tests.Editor.Game;

/// <summary>
/// Scratch game folders for the editor's lookup of the game (M12 step 6): the repo's packs and the game's data library
/// (with its kinds, the race, <c>race</c>, the first: GM2 step 1) as the repo's build makes it (what <c>--repo</c> loads;
/// the tests build it before they run, never referencing it:
/// the editor's loader is the only way in, the engine keeping one record kind per name), and data libraries of the
/// tests' own (another version, another build, not a library), made with <see cref="PersistedAssemblyBuilder"/> and
/// never loaded.
/// </summary>
static class GameTesting
{
    /// <summary>The game's data library as the repo's build of the tests' configuration makes it.</summary>
    public static string BuiltLibrary => GameLibrary.InRepo(EditorHarness.EngineFolder);

    /// <summary>The game's kind the editor's tests use (the race, GM2 step 1, in place of GM1's development-only stand-in item, GM1-P3).</summary>
    public const string RaceKind = "race";

    /// <summary>
    /// How many record kinds the library brings beside the engine's: the save, the race with its three parts, the effect
    /// union and its 23 effects, the actor record with its three parts (GM2 step 2), the maker's five: the look, the
    /// body, the part and its model, the preset (GM2 step 6), and the forge's 21: its eleven kinds, the maker's armour and
    /// casters' sides, the material's three sides, the masterwork's shop offer and attack, the bonus, the spell effect and
    /// the scaling (GM3 step 3); the union's 103 new effects with Turning Seasons' season and timed effect, the artifact with
    /// its ramp and shop offer, and the key item (GM3 step 8); the gear and its equipment (GM3 step 12); the forge's tone and
    /// a material's tones (GM3 step 11, GM3-P68); a stone's tones (GM3 step 18); the garment, an armour's pieces on a body
    /// (GM3 step 18, batch 2a), and its piece (batch 2b); the shops' stocks with a settlement's, an Apothecary's and a good's
    /// (GM6 step A3);
    /// the consumable, the ingredient, the recipe, an effect as applied, its aftermath and 27 new effects (GM6 step A2);
    /// the elements' status with its respite, and the reaction (GM5 step A6);
    /// the classes' 89 effects with a skill's power, and the passive, the skill, the standing effect, the trigger and the condition
    /// (GM5 step A8); two more effects (GM5 step A10); a moment on the battle's stage with its parts' union, their five kinds and
    /// a status's icon, and a drawing with its pictures and shapes (GM5 step D1); the weather in a battle, and a battle as it stands with
    /// its fighters, their parts and the 46 kinds of what lasts on one (GM5 steps A7 and A11); how a thing of a town looks, with its
    /// colours (GM6 step C4); the spell with its parts' union and their 40 kinds, a condition, what is added to a part and a season's spell, and
    /// 15 more effects (GM7 step A3); a spell somebody knows (GM7 step A23); what the Institute has (GM7 step A19); a light on the battle's
    /// stage (GM7 step D2); the cast a fighter remembers, and a trigger, a charge and the next spell that wait on one (GM7 step A10);
    /// the seven guards, images, rods and links that wait on one (GM7 step A11); a field over the battle, cowering and the turns without a hold (GM7 step A13); what a called creature holds for others, and what each of its hits has more (GM7 step A14);
    /// the world's 48 (GM4 step A5); the ground's cover (its step B4) 10 more (its step C7: the map's looks and models);
    /// the map's tile, its ground and the bake's numbers (its step B5); the world in a save and its carriage (its step B3);
    /// a region's guide and its free place (its step C8); how a thing stands and where they do, 3 (its step D4).
    /// </summary>
    public const int LibraryKinds = 59 + 103 + 2 + 4 + 2 + 2 + 1 + 1 + 1 + 4 + 32 + 3 + 95 + 2 + 11 + 74 + 2 + 60 + 1 + 1 + 1 + 4 + 7 + 48 + 1 + 10 + 3 + 2 + 2 + 3 + 2 + 3;

    /// <summary>
    /// A game's folder at <paramref name="folder"/> as its download lays it out: <c>packs/</c> with the repo's packs, the
    /// game's data library beside (each left out when asked); gives the folder.
    /// </summary>
    public static string MakeGame(string folder, bool packs = true, bool library = true)
    {
        Directory.CreateDirectory(folder);
        if (packs)
        {
            Directory.CreateDirectory(Path.Combine(folder, "packs"));
            foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
                File.Copy(pack, Path.Combine(folder, "packs", Path.GetFileName(pack)), overwrite: true);
        }
        if (library)
            File.Copy(BuiltLibrary, Path.Combine(folder, GameLibrary.FileName), overwrite: true);
        return folder;
    }

    /// <summary>The repo's dev setup laid out under <paramref name="engine"/>: <c>Assets/Packs</c> the repo's packs, the library's build where <c>--repo</c> looks.</summary>
    public static string MakeRepo(string engine)
    {
        var packs = Path.Combine(engine, "Assets", "Packs");
        Directory.CreateDirectory(packs);
        foreach (var pack in Directory.GetFiles(TestPaths.Packs, "*.pak"))
            File.Copy(pack, Path.Combine(packs, Path.GetFileName(pack)), overwrite: true);
        var library = GameLibrary.InRepo(engine);
        Directory.CreateDirectory(Path.GetDirectoryName(library)!);
        File.Copy(BuiltLibrary, library, overwrite: true);
        return engine;
    }

    /// <summary>
    /// A library of the tests' own at <paramref name="file"/>: an assembly named <paramref name="name"/> whose informational
    /// version is <paramref name="informational"/> (none: no attribute), one empty type in it; each one another build.
    /// </summary>
    public static string FakeLibrary(string file, string? informational, string name = GameLibrary.AssemblyName)
    {
        var assembly = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);
        if (informational is not null)
            assembly.SetCustomAttribute(new CustomAttributeBuilder(typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!, [informational]));
        assembly.DefineDynamicModule(name).DefineType("Nothing", TypeAttributes.Public).CreateType();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        assembly.Save(file);
        return file;
    }

    /// <summary>
    /// A library of the tests' own at <paramref name="file"/> whose one type derives from a type of an assembly named
    /// <paramref name="missing"/>, which isn't there: its kinds can't be loaded.
    /// </summary>
    public static string FakeLibraryNeeding(string file, string missing)
    {
        var part = new PersistedAssemblyBuilder(new AssemblyName(missing), typeof(object).Assembly);
        var baseType = part.DefineDynamicModule(missing).DefineType("Part", TypeAttributes.Public);
        baseType.CreateType();
        var assembly = new PersistedAssemblyBuilder(new AssemblyName(GameLibrary.AssemblyName), typeof(object).Assembly);
        assembly.SetCustomAttribute(new CustomAttributeBuilder(typeof(AssemblyInformationalVersionAttribute).GetConstructor([typeof(string)])!, ["dev"]));
        assembly.DefineDynamicModule(GameLibrary.AssemblyName).DefineType("Needs", TypeAttributes.Public, baseType).CreateType();
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        assembly.Save(file);
        return file;
    }

    /// <summary>The race kind's type as the editor loads it (the run's one build of the library).</summary>
    public static Type RaceType()
    {
        var library = GameLibrary.Read(BuiltLibrary);
        return GameLibraryLoader.Run.Kinds(library).Types.Find(RaceKind) ?? throw new InvalidOperationException("the game's data library has no " + RaceKind);
    }

    /// <summary>A race named <paramref name="name"/> whose passive raises maximum HP by <paramref name="percent"/> %, read from its JSON form as the library's type.</summary>
    public static object Race(string name, double percent = 5) => RecordSerializer.FromJson(RaceType(), Encoding.UTF8.GetBytes($$"""
        {
          "$types": { "race": 1, "race.passive": 1, "effect": 1, "effect.max-hp-percent": 1 },
          "name": "{{name}}",
          "passive": { "id": "ember-blood", "name": "Ember Blood", "effects": [{ "$type": "effect.max-hp-percent", "amount": {{percent.ToString(System.Globalization.CultureInfo.InvariantCulture)}} }] },
          "accent": "#9a6a3f"
        }
        """));
}
