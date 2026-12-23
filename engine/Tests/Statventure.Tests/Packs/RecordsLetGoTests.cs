using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Editor.Checks;
using Statventure.Tests.Editor.Saving;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Records.Variants;

namespace Statventure.Tests.Packs;

/// <summary>
/// The mod check lets go of each record of the game's once it is checked (2026-12-22; Docs/Assets.md, "The mod check and the
/// mods' filter"): counted while it runs (<see cref="HeldRecords"/>), never more than the one being checked and those a mod
/// touches are in memory, plainly and with the checker's shortcuts, over packs and over a loose folder, and when the
/// game's side is made; and its report is the one the check gave when it held every record at once
/// (<see cref="WholeInMemory"/>), to the letter, a game record damaged past its start among them. (The editor's:
/// <see cref="EntriesLetGoTests"/>.)
/// </summary>
public class RecordsLetGoTests
{
    static readonly ModShortcuts[] Ways = [ModShortcuts.None, ModShortcuts.GameOnce, ModShortcuts.Independent, ModShortcuts.OneWalk, ModShortcuts.All];

    /// <summary>A game of ten counted records: two ask the data for a path, two name a record, two have a problem of their own.</summary>
    static void Fill(PackWriter w)
    {
        for (var i = 0; i < 10; i++)
            w.AddRecord($"held/{i}", new Held
            {
                Name = $"game {i}",
                Asks = i is 2 or 7 ? "notes/asked.txt" : "",
                Names = i is 3 or 8 ? "held/5" : "",
                Refused = i is 1 or 9,
            });
    }

    static readonly string[] Everyone = [.. Enumerable.Range(0, 10).Select(i => $"game {i}")];

    static string[] Text(ModReport report) => ModCheckTesting.Problems(report);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NoMoreThanTheRecordBeingCheckedIsHeld(bool loose)
    {
        using var folder = new TempFolder();
        List<Mount> game = [Mount.Pack(ModCheckTesting.Mod(folder, "game/held.pak", Fill))];
        if (loose)
        {
            foreach (var i in Enumerable.Range(0, 10))
                folder.Write($"loose/held/{i}.json", System.Text.Encoding.UTF8.GetBytes(RecordSerializer.ToJson(new Held { Name = $"game {i}", Refused = i is 1 or 9 })));
            game = [Mount.Folder(folder["loose"])];
        }
        var mod = ModCheckTesting.Mod(folder, "mods/none.pak", w => w.Add("notes/x.txt", "x"u8));
        foreach (var way in Ways)
        {
            using var checker = new ModChecker(game, Held.Kinds, way);
            string[] said = [];
            var held = HeldRecords.During(() => said = Text(checker.Check(mod)));
            Assert.Equal(["held/1: refused", "held/9: refused"], said);
            Assert.Equal(Everyone, held.Names);
            Assert.True(held.Most == 1, $"{way}: {held.Most} records held at once");
        }
        if (loose)
            return;
        // The side made to be shipped, the same.
        var made = HeldRecords.During(() => GameCheckResults.Make(game, Held.Kinds));
        Assert.Equal((Everyone.Length, 1), (made.Names.Count, made.Most));
    }

    /// <summary>The kinds are known before any record is checked, from the records' starts: none in a pack is read for them, those of a loose folder one at a time.</summary>
    [Fact]
    public void TheKindsAreKnownWithoutHoldingTheRecords()
    {
        using var folder = new TempFolder();
        foreach (var i in Enumerable.Range(0, 10))
            folder.Write($"loose/held/{i}.json", System.Text.Encoding.UTF8.GetBytes(RecordSerializer.ToJson(new Held { Name = $"game {i}" })));
        (List<Mount> Game, int Read)[] games = [([Mount.Pack(ModCheckTesting.Mod(folder, "game/held.pak", Fill))], 0), ([Mount.Folder(folder["loose"])], 10)];
        foreach (var (game, read) in games)
        {
            using var data = new VirtualFileSystem(game);
            var most = 0;
            var held = HeldRecords.During(count =>
            {
                foreach (var (_, kind) in GameCheckResults.KindsOf(data, game, Held.Kinds, _ => false))
                {
                    Assert.Equal("variant.held", kind);
                    most = Math.Max(most, count.Now.Length);
                }
            });
            Assert.Equal(read, held.Read);
            // (Those left out aren't listed, or read.)
            var some = HeldRecords.During(() => Assert.Equal(["held/4", "held/5"], GameCheckResults.KindsOf(data, game, Held.Kinds, path => path is not ("held/4" or "held/5")).Select(k => k.Path)));
            Assert.Equal(read / 5, some.Read);
            Assert.InRange(most, 0, 1);
        }
        // One of a kind not known here has none, as when it is read.
        List<Mount> other = [Mount.Pack(ModCheckTesting.Mod(folder, "game/other.pak", w => w.AddRecord("held/0", new Held { Name = "game 0" })))];
        using var unknown = new VirtualFileSystem(other);
        (string, string?)[] none = [("held/0", null)];
        Assert.Equal(none, GameCheckResults.KindsOf(unknown, other, RecordTypes.Engine, _ => false));
    }

    /// <summary>A record that reads as another kind than its start told (a pack written anew between the two reads) stops the check: the lookup gave the wrong kind.</summary>
    [Fact]
    public void ARecordOfAnotherKindThanItsStartToldIsSaid()
    {
        using var folder = new TempFolder();
        using var data = new VirtualFileSystem([Mount.Pack(ModCheckTesting.Mod(folder, "game/held.pak", Fill))]);
        var kindsAt = new Dictionary<string, string> { ["held/0"] = "audio.room" };
        var said = Assert.Throws<InvalidOperationException>(() => GameCheckResults.CheckOne(data, "held/0", kindsAt, new ModCheck.KindLookup(kindsAt), Held.Kinds, oneWalk: true));
        Assert.Equal("the game's held/0 starts as audio.room but reads as variant.held", said.Message);
    }

    /// <summary>A record's own problems and what the data adds are told apart: the same problem isn't among both.</summary>
    [Fact]
    public void WhatTheDataAddsIsApartFromTheRecordsOwnProblems()
    {
        using var folder = new TempFolder();
        using var data = new VirtualFileSystem([Mount.Pack(ModCheckTesting.Mod(folder, "game/x.pak", w => w.Add("notes/asked.txt", "asked"u8)))]);
        var value = new Held { Name = "mine", Refused = true, Asks = "notes/asked.txt" };
        foreach (var oneWalk in new[] { false, true })
        {
            var result = ModCheck.CheckRecord("a/mine", value, data, null, oneWalk: oneWalk);
            Assert.Equal(["refused"], result.Own.Select(p => p.Message));
            Assert.Equal(["notes/asked.txt is there"], result.Added.Select(p => p.Message));
        }
    }

    /// <summary>
    /// With the checker's game side made here (none shipped), a mod after it reads only the records it touches, which are kept for the mods
    /// after it; the plain check and a checker without the shortcut keep none.
    /// </summary>
    [Fact]
    public void OnlyTheRecordsAModTouchesAreKept()
    {
        using var folder = new TempFolder();
        List<Mount> game = [Mount.Pack(ModCheckTesting.Mod(folder, "game/held.pak", Fill))];
        var none = ModCheckTesting.Mod(folder, "mods/a-none.pak", w => w.Add("notes/x.txt", "x"u8));
        var asked = ModCheckTesting.Mod(folder, "mods/b-asked.pak", w => w.Add("notes/asked.txt", "asked"u8));
        string[] refused = ["held/1: refused", "held/2: notes/asked.txt is there", "held/7: notes/asked.txt is there", "held/9: refused"];
        using var checker = new ModChecker(game, Held.Kinds);
        checker.Check(none);
        Assert.Equal((false, 10, 0), (checker.TookShipped, checker.GameRead, checker.Rechecked));
        string[] said = [];
        var held = HeldRecords.During(() => said = Text(checker.Check(asked)));
        Assert.Equal(refused, said);
        Assert.Equal(["game 2", "game 7"], held.Names);
        Assert.Equal((2, 12, 2), (held.Most, checker.GameRead, checker.Rechecked));
        Assert.Equal(["game 2", "game 7"], held.Now);
        // Again: checked again, not read again; a mod touching nothing checks none.
        Assert.Equal(refused, Text(checker.Check(asked)));
        Assert.Equal((12, 4), (checker.GameRead, checker.Rechecked));
        Assert.Empty(HeldRecords.During(() => checker.Check(none)).Names);
        // Without that shortcut every record is checked with every mod, each let go.
        foreach (var way in new[] { ModShortcuts.None, ModShortcuts.GameOnce, ModShortcuts.OneWalk })
        {
            using var each = new ModChecker(game, Held.Kinds, way);
            each.Check(none);
            var again = HeldRecords.During(() => said = Text(each.Check(asked)));
            Assert.Equal(refused, said);
            Assert.Equal((10, 1), (again.Names.Count, again.Most));
        }
    }

    /// <summary>
    /// A game record damaged past its start has a kind until it is read: left out of the kinds and unreported, as when every record
    /// was read first; the records naming it (one checked before it, one after it, the mod's own) have their problem.
    /// </summary>
    [Fact]
    public void ARecordFoundDamagedWhenItsTurnComesIsGoneForThoseCheckedBeforeIt()
    {
        using var folder = new TempFolder();
        var file = ModCheckTesting.Mod(folder, "game/held.pak", Fill);
        ModCheckTesting.DamageEnd(file, "held/5");
        List<Mount> game = [Mount.Pack(file)];
        using (var data = new VirtualFileSystem(game))
        {
            // (Its start still tells its kind.)
            Assert.Contains(("held/5", "variant.held"), GameCheckResults.KindsOf(data, game, Held.Kinds, _ => false));
            Assert.Null(ModCheck.GameRecord(data, "held/5", Held.Kinds));
        }
        List<string> mods =
        [
            ModCheckTesting.Mod(folder, "mods/a-none.pak", w => w.Add("notes/x.txt", "x"u8)),
            ModCheckTesting.Mod(folder, "mods/b-names.pak", w => w.AddRecord("a/mine", new Held { Name = "mine", Names = "held/5" })),
            // The damaged record replaced: named rightly again.
            ModCheckTesting.Mod(folder, "mods/c-replaced.pak", w => w.AddRecord("held/5", new Held { Name = "mine" })),
        ];
        string[] damaged = ["held/1: refused", "held/3: no record at held/5", "held/8: no record at held/5", "held/9: refused"];
        string[][] expected = [damaged, ["a/mine: no record at held/5", .. damaged], ["held/1: refused", "held/9: refused"]];
        foreach (var way in Ways)
        {
            using var checker = new ModChecker(game, Held.Kinds, way);
            for (var i = 0; i < mods.Count; i++)
            {
                Assert.Equal(expected[i], Text(checker.Check(mods[i])));
                Assert.Equal(expected[i], WholeInMemory.Check(mods[i], game, Held.Kinds));
            }
        }
        Assert.Equal("the game's held/5 doesn't read", Assert.Throws<InvalidOperationException>(() => GameCheckResults.Make(game, Held.Kinds)).Message);
    }

    /// <summary>
    /// The same with the game's side shipped (its packs damaged since under indexes that are whole): the damaged record is
    /// found when a mod touches what it asked; the records checked again and the mod's own then have their problem, and one the
    /// mod doesn't touch keeps the result shipped, as before each record was let go.
    /// </summary>
    [Fact]
    public void ADamagedRecordAModTouchesIsGoneForThoseCheckedAgain()
    {
        using var folder = new TempFolder();
        var file = ModCheckTesting.Mod(folder, "game/held.pak", w =>
        {
            w.AddRecord("held/a", new Held { Name = "a", Asks = "notes/asked.txt", Names = "held/m" });
            w.AddRecord("held/b", new Held { Name = "b", Names = "held/m" });
            w.AddRecord("held/m", new Held { Name = "m", Asks = "notes/asked.txt" });
            w.AddRecord("held/z", new Held { Name = "z", Asks = "notes/asked.txt", Names = "held/m" });
        });
        var game = ModCheckerTests.Shipping(folder, [Mount.Pack(file)], Held.Kinds);
        ModCheckTesting.DamageEnd(file, "held/m");
        var none = ModCheckTesting.Mod(folder, "mods/a-none.pak", w => w.Add("notes/x.txt", "x"u8));
        var asked = ModCheckTesting.Mod(folder, "mods/b-asked.pak", w =>
        {
            w.Add("notes/asked.txt", "asked"u8);
            w.AddRecord("a/mine", new Held { Name = "mine", Names = "held/m" });
        });
        using var checker = new ModChecker(game, Held.Kinds);
        Assert.Empty(Text(checker.Check(none)));
        Assert.True(checker.TookShipped);
        foreach (var _ in new[] { 1, 2 })
            Assert.Equal(["a/mine: no record at held/m", "held/a: no record at held/m", "held/z: no record at held/m"], Text(checker.Check(asked)));
        Assert.Empty(Text(checker.Check(none)));
        // A mod's file there: every record naming it is touched.
        var replaced = ModCheckTesting.Mod(folder, "mods/c-file.pak", w => w.Add("held/m", "Not a record."u8));
        Assert.Equal(["held/a: no record at held/m", "held/b: no record at held/m", "held/z: no record at held/m"], Text(checker.Check(replaced)));
    }

    /// <summary>Every way a mod can break (the agreement's mods), over the committed audio.pak and ui.pak: the report as when every record was held, plainly and by one checker for all.</summary>
    [Fact]
    public void EveryKindOfProblemIsReportedAsWhenEveryRecordWasHeld()
    {
        using var scratch = new SavingTesting.Scratch();
        using var checker = new ModChecker(ModCheckTesting.Game, RecordTypes.Engine);
        var broken = 0;
        foreach (var name in ModCheckAgreementTests.Mods())
        {
            var mod = ModCheckAgreementTests.Make(scratch, name);
            var held = WholeInMemory.Check(mod, ModCheckTesting.Game, RecordTypes.Engine);
            Assert.True(held.SequenceEqual(Text(ModCheck.Check(mod, ModCheckTesting.Game, RecordTypes.Engine))), $"{name}, plainly");
            Assert.True(held.SequenceEqual(Text(checker.Check(mod))), $"{name}, by the checker");
            broken += held.Length > 0 ? 1 : 0;
        }
        Assert.Equal(22, broken);
    }
}
