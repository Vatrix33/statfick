using System.Reflection;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Saves;
using Statventure.Game.Session;
using Statventure.Game.Settings;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Storage;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The spells on a sheet (GM7 step A23; Docs/Game/Magic.md, "How it works", step A23): a character written before them opens knowing none; the
/// ranks are held to their limits as it opens (SP10); a spell whose mod is gone stays in the file with its ranks and what was paid, and is passed
/// over until the mod is back (GM7-P14, GM7-P15).
/// </summary>
public class KnownSpellTests
{
    const string Retinue = "summon-imp-retinue-dark-summon", Stonecrust = "stonecrust-earth-unique", Lost = "a-lost-mods-spell-basic-damage";

    static VirtualFileSystem Data(params string[] mods) =>
        new([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), .. mods.Select(mod => Mount.Folder(mod))]);

    static Dictionary<string, int> Ranks(params (string Attribute, int Ranks)[] ranks) => ranks.ToDictionary(one => one.Attribute, one => one.Ranks);

    static ActorSheet Knowing(params KnownSpell[] spells) => new() { Race = "human", Spells = spells };

    // ---------- Versions 1 and 2 of the sheet, and the save around it ----------

    [Fact]
    public void ACharacterWrittenBeforeSpellsOpensKnowingNone()
    {
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Contains(("actor.sheet", 2), LibraryRecords.Table("actor.sheet", "geared", form));
            Assert.Contains(("actor.sheet", 2), LibraryRecords.Table("save.game", "ser-alrik-geared", form));
            Assert.Contains(("actor.sheet", 1), LibraryRecords.Table("save.game", "ser-alrik-played", form));
            // Everything version 2 had, with something in each field, and no spells.
            var sheet = (ActorSheet)LibraryRecords.Load("actor.sheet", "geared", form);
            Assert.Equal(ActorSheetTests.Geared, sheet);
            Assert.Null(sheet.Spells);
            Assert.Empty(sheet.SpellsOrEmpty);
            Assert.Equal(ActorSheetTests.Geared with { Race = "human" }, ((SaveGame)LibraryRecords.Load("save.game", "ser-alrik-geared", form)).Hero);
            Assert.Equal(ActorSheetTests.Played with { Race = "human" }, ((SaveGame)LibraryRecords.Load("save.game", "ser-alrik-played", form)).Hero);
            // Opening it as the game does adds none.
            Assert.Null(((SaveGame)LibraryRecords.Load("save.game", "ser-alrik-geared", form)).Corrected().Hero.Spells);
        }
    }

    /// <summary>Who knows no spell has no key for them, so the save, whose layout holds a new hero, is still its version 2; one who does is written in it too.</summary>
    [Fact]
    public void TheSaveStaysAtItsVersion()
    {
        Assert.DoesNotContain("spells", RecordSerializer.ToJson(new SaveGame { Name = "Mira" }));
        foreach (var form in new[] { ".json", ".rec" })
        {
            var table = LibraryRecords.Table("save.game", "ser-alrik-learned", form);
            Assert.Equal([("save.game", 2), ("actor.sheet", 3), ("actor.known-spell", 1)], table.Where(entry => entry.Name is "save.game" or "actor.sheet" or "actor.known-spell"));
            Assert.Equal(ActorSheetTests.Learned with { Race = "human" }, ((SaveGame)LibraryRecords.Load("save.game", "ser-alrik-learned", form)).Hero);
        }
        Assert.Contains("""
                  {
                    "id": "fire-bolt-fire-damage",
                    "ranks": {
                      "power": 5,
                      "duration": 3,
                      "chance": 2
                    },
                    "paidSilver": 3575
                  },
            """.ReplaceLineEndings("\n"), RecordSerializer.ToJson(new SaveGame { Hero = ActorSheetTests.Learned }));
    }

    /// <summary>The sheet compares its fields itself: a field somebody adds and forgets there is found here.</summary>
    [Fact]
    public void EveryFieldTellsTwoSheetsApart()
    {
        var (sheet, plain) = (ActorSheetTests.Learned, new ActorSheet());
        var fields = typeof(ActorSheet).GetProperties().Where(property => property.IsDefined(typeof(FieldAttribute))).ToList();
        Assert.Equal(13, fields.Count);
        foreach (var field in fields)
        {
            var other = sheet with { };
            Assert.Equal(sheet, other);
            field.SetValue(other, field.GetValue(plain));
            Assert.False(sheet == other, $"{field.Name}: another sheet, but it counts as the same");
        }
        // The same spells in another list are the same; none isn't an empty list.
        var again = sheet with { Spells = [.. sheet.SpellsOrEmpty.Select(spell => spell with { Ranks = new Dictionary<string, int>(spell.Ranks.Reverse()) })] };
        Assert.Equal((sheet, sheet.GetHashCode()), (again, again.GetHashCode()));
        Assert.NotEqual(sheet with { Spells = null }, sheet with { Spells = [] });
        Assert.NotEqual(sheet with { Spells = [] }, sheet with { Spells = null });
        Assert.NotEqual(sheet, again with { Spells = [.. again.SpellsOrEmpty.SkipLast(1), again.SpellsOrEmpty[^1] with { PaidSilver = 1 }] });
        // A spell's own.
        var spell = new KnownSpell { Id = Retinue, Ranks = Ranks(("power", 2), ("mana", 1)), PaidSilver = 90 };
        var turned = spell with { Ranks = Ranks(("mana", 1), ("power", 2)) };
        Assert.Equal((spell, spell.GetHashCode()), (turned, turned.GetHashCode()));
        Assert.All(new[] { spell with { Id = Lost }, spell with { PaidSilver = 91 }, spell with { Ranks = Ranks(("power", 2)) }, spell with { Ranks = Ranks(("power", 1), ("mana", 1)) },
            spell with { Ranks = Ranks(("power", 2), ("might", 1)) } }, other => Assert.False(spell == other || other == spell, $"{other}: another spell, but it counts as the same"));
    }

    // ---------- Ranks above the limits ----------

    [Fact]
    public void RanksAreHeldToTheirLimits()
    {
        KnownSpell Held(params (string, int)[] ranks) => new KnownSpell { Id = Retinue, Ranks = Ranks(ranks) }.Corrected();
        Assert.Equal(["power", "penetration", "strength", "duration", "chance", "mana", "vitality", "might", "speed"], Spell.AllAugments);
        Assert.Equal(typeof(Spell).GetProperty(nameof(Spell.Augments))!.GetCustomAttribute<ChoicesAttribute>()!.Choices, Spell.AllAugments);
        // Five of each, three turns.
        foreach (var attribute in Spell.AllAugments)
        {
            var most = attribute == "duration" ? 3 : 5;
            Assert.Equal(most, KnownSpell.MostIn(attribute));
            Assert.Equal(Ranks((attribute, most)), Held((attribute, most)).Ranks);
            Assert.Equal(Ranks((attribute, most)), Held((attribute, most + 1)).Ranks);
            Assert.Equal(Ranks((attribute, most)), Held((attribute, int.MaxValue)).Ranks);
        }
        // Ten together: those at the end of the list go first, however the file has them.
        Assert.Equal(Ranks(("power", 5), ("duration", 3), ("chance", 2)), Held(("chance", 2), ("power", 5), ("duration", 3)).Ranks);
        Assert.Equal(Ranks(("power", 5), ("duration", 3), ("chance", 2)), Held(("speed", 5), ("chance", 5), ("power", 9), ("duration", 9)).Ranks);
        Assert.Equal(Ranks(("vitality", 4), ("might", 4), ("speed", 2)), Held(("speed", 4), ("might", 4), ("vitality", 4)).Ranks);
        // None below 1, and none in what nobody can raise.
        Assert.Equal(Ranks(("mana", 1)), Held(("power", 0), ("chance", -3), ("mana", 1), ("luck", 4), ("Power", 4)).Ranks);
        // What was paid isn't less than nothing, and is otherwise as it was, whatever became of the ranks: more than an int holds too.
        KnownSpell Paid(long silver) => new KnownSpell { Id = Retinue, Ranks = Ranks(("mana", 6)), PaidSilver = silver }.Corrected();
        Assert.Equal((0, 0, 5_500_000_000), (Paid(-1).PaidSilver, Paid(0).PaidSilver, Paid(5_500_000_000).PaidSilver));
        // The very same when nothing was wrong.
        Assert.All(ActorSheetTests.Learned.SpellsOrEmpty, spell => Assert.Same(spell, spell.Corrected()));
        Assert.Equal((5, 3, 0), (ActorSheetTests.Learned.Spells![0].RanksIn("power"), ActorSheetTests.Learned.Spells[0].RanksIn("duration"), ActorSheetTests.Learned.Spells[0].RanksIn("mana")));
    }

    [Fact]
    public void EachSpellIsThereOnceInTheOrderLearned()
    {
        var first = new KnownSpell { Id = Stonecrust, Ranks = Ranks(("mana", 2)), PaidSilver = 30 };
        var sheet = Knowing(first, new() { Id = "" }, new() { Id = Lost, Ranks = Ranks(("power", 8)) }, first with { Ranks = Ranks(("mana", 5)), PaidSilver = 1 }, new() { Id = Retinue });
        Assert.Equal(Knowing(first, new() { Id = Lost, Ranks = Ranks(("power", 5)) }, new() { Id = Retinue }), SheetCorrection.Correct(sheet));
        // For an enemy's above Level 100 as well, and nothing else is touched.
        Assert.Equal(ActorSheetTests.Learned with { Level = 150 }, SheetCorrection.Correct(ActorSheetTests.Learned with { Level = 150 }, limitless: true));
        Assert.Null(SheetCorrection.Correct(new ActorSheet()).Spells);
    }

    // ---------- Ranks in what a spell no longer offers (GM7-45) ----------

    /// <summary>They go, with the same part of what was paid as they were of the ranks: every rank stands for as much, since which was bought when and for how much isn't kept.</summary>
    [Fact]
    public void RanksASpellNoLongerOffersGoWithTheirPartOfTheMoney()
    {
        static Spell Offering(params string[] augments) => new() { Augments = augments };
        static (string Ranks, long Paid) Left(KnownSpell spell) => (string.Join(' ', spell.Ranks.OrderBy(rank => rank.Key).Select(rank => $"{rank.Key} {rank.Value}")), spell.PaidSilver);
        var known = new KnownSpell { Id = Retinue, Ranks = Ranks(("power", 2), ("mana", 1), ("might", 2)), PaidSilver = 975 };
        Assert.Same(known, known.OnlyOffered(Offering("might", "power", "mana", "speed")));
        Assert.Equal(("mana 1 power 2", 585), Left(known.OnlyOffered(Offering("power", "mana"))));
        Assert.Equal(("might 2", 390), Left(known.OnlyOffered(Offering("might"))));
        // None is left: nothing is, and nothing comes back later.
        Assert.Equal(("", 0), Left(known.OnlyOffered(Offering("speed"))));
        Assert.Equal((0, 292, 487), (known.OnlyOffered(Offering()).PaidBack, known.OnlyOffered(Offering("power", "mana")).PaidBack, known.PaidBack));
        // A part of a Silver goes with them; a sum beyond an int's is shared as well.
        Assert.Equal(("mana 1", 33), Left((known with { Ranks = Ranks(("mana", 1), ("power", 2)), PaidSilver = 100 }).OnlyOffered(Offering("mana"))));
        Assert.Equal(("power 2", 3_600_000_000_000_000_000), Left((known with { PaidSilver = 9_000_000_000_000_000_000 }).OnlyOffered(Offering("power"))));
        // A spell without ranks, and money without ranks, which only a changed file has: it comes back to nobody.
        Assert.Equal(("", 0), Left(new KnownSpell { Id = Retinue }.OnlyOffered(Offering())));
        Assert.Equal((0, 0), (new KnownSpell { Id = Retinue, PaidSilver = 500 }.PaidBack, (known with { PaidSilver = -500 }).PaidBack));
    }

    /// <summary>As the character opens, with the spells' data: after the limits, for each spell the game has. One whose mod is gone keeps its ranks (GM7-P14), and without the data all do.</summary>
    [Fact]
    public void TheyGoAsTheCharacterOpensAndNothingIsLostWithoutTheData()
    {
        var spells = new SpellCatalogue(new Dictionary<string, Spell> { [Stonecrust] = new() { Augments = ["mana"] }, [Retinue] = new() { Augments = ["power", "might"] } });
        KnownSpell stone = new() { Id = Stonecrust, Ranks = Ranks(("mana", 2)), PaidSilver = 30 }, lost = new() { Id = Lost, Ranks = Ranks(("power", 4), ("speed", 1)), PaidSilver = 4321 },
            retinue = new() { Id = Retinue, Ranks = Ranks(("power", 9), ("might", 5)), PaidSilver = 1000 };
        var hero = Knowing(stone, lost, retinue);
        // Nine ranks of power are five first, so the ten that are left stay: nothing of the money goes with ranks nobody can have.
        Assert.Equal(Knowing(stone, lost, retinue with { Ranks = Ranks(("power", 5), ("might", 5)) }), SheetCorrection.Correct(hero, spells: spells));
        spells = new(new Dictionary<string, Spell> { [Stonecrust] = new() { Augments = [] }, [Retinue] = new() { Augments = ["might"] } });
        var corrected = Knowing(stone with { Ranks = Ranks(), PaidSilver = 0 }, lost, retinue with { Ranks = Ranks(("might", 5)), PaidSilver = 500 });
        Assert.Equal(corrected, SheetCorrection.Correct(hero, spells: spells));
        Assert.Equal(corrected, new SaveGame { Hero = hero }.Corrected(spells: spells).Hero);
        // Once is enough.
        Assert.Equal(corrected, SheetCorrection.Correct(corrected, spells: spells));
        foreach (var none in new[] { null, SpellCatalogue.None })
            Assert.Equal(Knowing(stone, lost, retinue with { Ranks = Ranks(("power", 5), ("might", 5)) }), SheetCorrection.Correct(hero, spells: none));
    }

    /// <summary>The game with a mod that takes a spell's Might away: the ranks are gone as the slot opens, also once the mod is off again; a game without its data takes nothing.</summary>
    [Fact]
    public void AModThatTakesAnAttributeAwayTakesItsRanks()
    {
        using var mod = new ScratchFolder();
        Directory.CreateDirectory(mod["data/spells"]);
        var offered = SpellDataTests.Committed().Spells[Retinue].Augments;
        File.WriteAllText(mod[$"data/spells/{Retinue}.json"], RecordSerializer.ToJson(SpellDataTests.Committed().Spells[Retinue] with { Augments = ["power"] }));
        File.WriteAllText(mod["data/spells/another-spell.json"], RecordSerializer.ToJson(SpellDataTests.Committed().Spells[Retinue] with { Augments = ["power", "might"] }));
        var hero = Knowing(new KnownSpell { Id = "another-spell", Ranks = Ranks(("power", 2), ("might", 3)), PaidSilver = 1000 }, new() { Id = Retinue, Ranks = Ranks(("power", 1), ("might", 1)), PaidSilver = 300 });
        using var scratch = new ScratchFolder();
        CharacterFile.Export(scratch["wren.json"], new SaveGame { Name = "Wren", Hero = hero });
        IReadOnlyList<KnownSpell>? Opened(VirtualFileSystem? data, string player)
        {
            using var storage = new GameStorage(scratch[player]);
            var session = new GameSession(storage, GameSettings.Load(storage), data);
            Assert.Equal(new ImportResult("wren", null), session.Import(scratch["wren.json"]));
            var known = session.Current!.Hero.Spells;
            // The slot too: written, left and opened.
            session.Change(save => save with { Hero = save.Hero with { FreePoints = 1 } });
            session.Leave();
            storage.Flush();
            Assert.True(session.Open("wren").Opened);
            Assert.Equal(known, session.Current!.Hero.Spells);
            return known;
        }
        using var with = Data(mod[""]);
        Assert.Equal([hero.Spells![0], new() { Id = Retinue, Ranks = Ranks(("power", 1)), PaidSilver = 150 }], Opened(with, "modded"));
        Assert.Equal(hero.Spells, Opened(null, "without data"));
        using var without = Data();
        // The game's own Imp Retinue, whatever it offers; the mod's other spell isn't there.
        Assert.Equal([hero.Spells[0], hero.Spells[1].OnlyOffered(new() { Augments = offered })], Opened(without, "without the mod"));
    }

    // ---------- A spell whose mod is gone; the file and the slot ----------

    [Fact]
    public void ASpellWhoseModIsGoneStaysAndIsPassedOver()
    {
        using var mod = new ScratchFolder();
        Directory.CreateDirectory(mod["data/spells"]);
        File.WriteAllText(mod[$"data/spells/{Lost}.json"], RecordSerializer.ToJson(SpellDataTests.Committed().Spells[Retinue] with { Name = "A Lost Mod's Spell", Augments = ["power", "speed"] }));
        KnownSpell lost = new() { Id = Lost, Ranks = Ranks(("power", 4), ("speed", 1)), PaidSilver = 4321 }, retinue = new() { Id = Retinue };
        var hero = Knowing(new() { Id = Stonecrust }, lost, retinue);

        using var scratch = new ScratchFolder();
        CharacterFile.Export(scratch["wren.json"], new SaveGame { Name = "Wren", Hero = hero with { Spells = [.. hero.SpellsOrEmpty.Select(spell => spell.Id == Lost ? spell with { Ranks = Ranks(("power", 4), ("speed", 1), ("luck", 2)) } : spell)] } });
        // The game played with these mods: what the hero knows and can use, and what the file holds.
        IReadOnlyList<string> Played(Action<GameSession> open, params string[] mods)
        {
            using var data = Data(mods);
            using var storage = new GameStorage(scratch["player"]);
            var session = new GameSession(storage, GameSettings.Load(storage), data);
            open(session);
            Assert.Equal(hero.Spells, session.Current!.Hero.Spells);
            var known = SpellCatalogue.Load(data).KnownBy(session.Current.Hero).ToList();
            Assert.All(known, one => Assert.Contains(one.Known, hero.SpellsOrEmpty));
            // Something else changes, so that it is written again.
            session.Change(save => save with { Hero = save.Hero with { FreePoints = save.Hero.FreePoints + 1 } });
            session.Leave();
            storage.Flush();
            Assert.Equal(hero.Spells, SaveFile.Read<SaveGame>(Path.Combine(storage.Saves.Folder, "wren.dat")).Value.Hero.Spells);
            return [.. known.Select(one => one.Spell.Name)];
        }
        // A character file isn't refused for it, a slot opens, and the ranks are the same once the mod is back.
        Assert.Equal(["Stonecrust", "Summon - Imp Retinue"], Played(session => Assert.Equal(new ImportResult("wren", null), session.Import(scratch["wren.json"]))));
        Assert.Equal(["Stonecrust", "Summon - Imp Retinue"], Played(session => Assert.True(session.Open("wren").Opened)));
        Assert.Equal(["Stonecrust", "A Lost Mod's Spell", "Summon - Imp Retinue"], Played(session => Assert.True(session.Open("wren").Opened), mod[""]));
        Assert.Empty(SpellCatalogue.None.KnownBy(hero));
        Assert.Empty(SpellDataTests.Committed().KnownBy(new ActorSheet()));
    }
}
