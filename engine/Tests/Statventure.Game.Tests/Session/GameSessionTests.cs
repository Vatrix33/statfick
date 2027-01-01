using System.Text;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
using Statventure.Game.Data.World.Weather;
using Statventure.Game.Session;
using Statventure.Game.Settings;
using Statventure.Records;
using Statventure.Storage;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The session (Docs/Game/Foundation.md, "The program's flow": New character, Opening a character, Saving, The slot
/// list, The damaged-save question, Save Character and Load Character; Q1, Q2, Q9, Q17, Q21, Q23, Q24, Q25 and M9's
/// Q15–Q17, Q39–Q41) on the engine's storage in scratch folders: slots made from names, opened, damaged in every way
/// Docs/Assets.md's Q17 and Q39 name, answered, deleted, changed and left, character files written and loaded, and
/// <c>lastCharacter</c> kept. (In the "Game log" collection: a test reads the log.)
/// </summary>
[Collection("Game log")]
public class GameSessionTests
{
    /// <summary>A per-user folder of the test's own with the storage, the settings and a session on them, its events recorded.</summary>
    internal sealed class Player : IDisposable
    {
        readonly ScratchFolder _scratch = new();
        Statventure.Packs.VirtualFileSystem? _data;

        /// <summary>A player whose game's data is <paramref name="data"/> (none: the session checks a loaded file without it).</summary>
        public Player(Statventure.Packs.VirtualFileSystem? data = null)
        {
            _data = data;
            Start();
        }

        public GameStorage Storage { get; private set; } = null!;
        public GameSettings Settings { get; private set; } = null!;
        public GameSession Session { get; private set; } = null!;
        public List<string> Events { get; } = [];

        public string this[string relative] => _scratch[relative];

        public string Saves => Storage.Saves.Folder;

        public string SaveFile(string slot, string extension = ".dat") => Path.Combine(Saves, slot + extension);

        /// <summary>The game started again with other data (a mod put in or taken out).</summary>
        public void Start(Statventure.Packs.VirtualFileSystem data)
        {
            _data = data;
            Start();
        }

        /// <summary>The game started (again) on the folder: what is pending written, the settings read, a new session.</summary>
        public void Start()
        {
            Storage?.Dispose();
            Storage = new GameStorage(_scratch["p"]);
            Settings = GameSettings.Load(Storage);
            Session = new GameSession(Storage, Settings, _data);
            Session.Opened += () => Events.Add("opened");
            Session.Closed += () => Events.Add("closed");
            Session.Saved += () => Events.Add("saved");
            Session.SlotsChanged += () => Events.Add("slots");
        }

        /// <summary>
        /// Waits until the saves asked for so far are written. Two saves of a slot asked for before the writer takes the
        /// first are written once, the latest (the engine's rule, M9's Q16), so a test that expects the earlier save on
        /// disk (the backup the next save makes of it) waits for it here first.
        /// </summary>
        public void Written() => Storage.Flush();

        /// <summary>A slot's file written as it is, by hand (the engine's writer flushed first).</summary>
        public void Put(string slot, string extension, byte[] bytes)
        {
            Storage.Flush();
            Directory.CreateDirectory(Saves);
            File.WriteAllBytes(SaveFile(slot, extension), bytes);
        }

        public byte[] Bytes(string slot, string extension = ".dat")
        {
            Storage.Flush();
            return File.ReadAllBytes(SaveFile(slot, extension));
        }

        public SaveReading<SaveGame> Read(string slot, string extension = ".dat")
        {
            Storage.Flush();
            return Statventure.Storage.SaveFile.Read<SaveGame>(SaveFile(slot, extension));
        }

        /// <summary>The files in <c>saves/</c>, by name.</summary>
        public string[] Files()
        {
            Storage.Flush();
            return Directory.Exists(Saves) ? [.. Directory.EnumerateFiles(Saves).Select(Path.GetFileName).Order(StringComparer.Ordinal)!] : [];
        }

        public void Dispose()
        {
            Storage.Dispose();
            _scratch.Dispose();
        }
    }

    /// <summary>The version of <c>save.game</c> this game writes.</summary>
    static readonly int Version = RecordShape.Of<SaveGame>().Version;

    static byte[] Good(string name) => Statventure.Storage.SaveFile.Write(new SaveGame { Name = name });

    /// <summary>A save file whose payload doesn't match its hash (Q38 of M9: damaged).</summary>
    static byte[] Damaged(string name)
    {
        var file = Good(name);
        file[^1] ^= 0x20;
        return file;
    }

    /// <summary>An intact save file this game can't read: its record a newer version of <c>save.game</c> (unreadable).</summary>
    static byte[] Newer(string name)
    {
        var payload = RecordSerializer.ToBinary(new SaveGame { Name = name });
        // The type table: its count, "save.game" (length 9) first, then its version: the one after this game's can't be read.
        Assert.Equal(("save.game", Version), (Encoding.UTF8.GetString(payload, 2, 9), (int)payload[11]));
        payload[11]++;
        return Statventure.Storage.SaveFile.Wrap(payload);
    }

    [Fact]
    public void ANewCharacterGetsASlotNamedFromItsNameSavedAtOnceAndOpened()
    {
        using var player = new Player();
        Assert.Equal("ser-alrik", player.Session.New("Ser Alrik"));
        Assert.Equal(["slots", "opened", "saved"], player.Events);
        Assert.Equal(("ser-alrik", "Ser Alrik", "ser-alrik"), (player.Session.CurrentSlot, player.Session.Current!.Name, player.Settings.LastCharacter));
        Assert.Equal(["ser-alrik.dat"], player.Files());
        Assert.Equal("Ser Alrik", player.Read("ser-alrik").Value.Name);
        // A second one of the same name: a slot of its own; the first left, saved again (its backup now there).
        player.Events.Clear();
        Assert.Equal("ser-alrik-2", player.Session.New("Ser Alrik"));
        Assert.Equal(["slots", "closed", "slots", "opened", "saved"], player.Events);
        Assert.Equal(["ser-alrik-2.dat", "ser-alrik.dat", "ser-alrik.dat.bak"], player.Files());
        Assert.Equal("ser-alrik-2", player.Settings.LastCharacter);
        // The name kept exactly as typed (Q1).
        Assert.Equal("elise-the-ember", player.Session.New("  Élise «the Ember»  "));
        Assert.Equal("  Élise «the Ember»  ", player.Read("elise-the-ember").Value.Name);
    }

    [Theory]
    [InlineData("", "the name is empty")]
    [InlineData("   ", "the name is empty")]
    [InlineData("Ser\tAlrik", "the name holds a control character (U+0009)")]
    public void ANameTheChecksRefuseMakesNothing(string name, string problem)
    {
        using var player = new Player();
        player.Session.New("Ser Alrik");
        player.Events.Clear();
        Assert.Equal(problem, GameSession.NameProblem(name));
        Assert.StartsWith(problem, Assert.Throws<ArgumentException>(() => player.Session.New(name)).Message);
        Assert.Throws<ArgumentException>(() => player.Session.New(new string('a', 81)));
        Assert.Empty(player.Events);
        Assert.Equal("ser-alrik", player.Session.CurrentSlot);
        Assert.Equal(["ser-alrik.dat"], player.Files());
        Assert.Null(GameSession.NameProblem(new string('a', 80)));
    }

    [Fact]
    public void TheNextDefaultNameIsTheNextFreeCharacterN()
    {
        using var player = new Player();
        Assert.Equal("Character 1", player.Session.NextDefaultName());
        player.Session.New(player.Session.NextDefaultName());
        Assert.Equal("Character 2", player.Session.NextDefaultName());
        player.Session.New("Character 3");
        Assert.Equal("Character 2", player.Session.NextDefaultName());
        player.Session.New("Character 2");
        // Neither a name a slot's character has nor a slot that would be taken: "character 4" has another name but
        // character-4's file; a slot of only damaged files is named by its file.
        player.Session.New("character 4");
        player.Put("character-5", ".dat", [1, 2, 3]);
        Assert.Equal("Character 6", player.Session.NextDefaultName());
        // A backup's name counts when the save is damaged.
        player.Session.Leave();
        player.Put("ser-alrik", ".dat", Damaged("x"));
        player.Put("ser-alrik", ".dat.bak", Good("Character 6"));
        Assert.Equal("Character 7", player.Session.NextDefaultName());
        // A character renamed away frees its number for the name, not its slot: "Character 1" lives in character-1.
        player.Session.Open("character-1");
        player.Session.Change(s => s with { Name = "Ser Alrik" });
        Assert.Equal("Character 7", player.Session.NextDefaultName());
    }

    [Fact]
    public void TheSlotsAreListedTheLastPlayedFirstWithTheirNamesAndDamage()
    {
        using var player = new Player();
        player.Session.New("Ser Alrik");
        player.Session.New("Élise");
        player.Session.New("Bram");
        player.Session.Leave();
        player.Put("broken", ".dat", Damaged("Broken"));
        player.Put("broken", ".dat.bak", Good("Broken Bram"));
        player.Put("lost", ".dat", Damaged("Lost"));
        player.Put("lost", ".dat.bak", Newer("Lost"));
        player.Put("only-backup", ".dat.bak", Good("Only Backup"));
        // Not slots: files kept aside, a stale temporary file, a name outside the rule.
        player.Put("gone", ".dat.damaged", Good("Gone"));
        player.Put("gone", ".dat.tmp", Good("Gone"));
        player.Put("Ser Alrik", ".dat", Good("Ser Alrik"));
        var times = new Dictionary<string, DateTime>
        {
            ["ser-alrik"] = new(2026, 11, 13, 14, 3, 0, DateTimeKind.Utc),
            ["elise"] = new(2026, 11, 13, 16, 0, 0, DateTimeKind.Utc),
            ["bram"] = new(2026, 11, 12, 9, 30, 0, DateTimeKind.Utc),
            ["broken"] = new(2026, 11, 13, 14, 3, 0, DateTimeKind.Utc),
            ["lost"] = new(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc),
            ["only-backup"] = new(2026, 11, 14, 8, 0, 0, DateTimeKind.Utc),
        };
        foreach (var (slot, time) in times)
            foreach (var extension in new[] { ".dat", ".dat.bak" })
                if (File.Exists(player.SaveFile(slot, extension)))
                    File.SetLastWriteTimeUtc(player.SaveFile(slot, extension), time);
        var slots = player.Session.Slots();
        Assert.Equal(
        [
            new SlotInfo("only-backup", "Only Backup", times["only-backup"], true, SlotNameSource.Backup),
            new SlotInfo("elise", "Élise", times["elise"], false, SlotNameSource.Save),
            new SlotInfo("broken", "Broken Bram", times["broken"], true, SlotNameSource.Backup),
            new SlotInfo("ser-alrik", "Ser Alrik", times["ser-alrik"], false, SlotNameSource.Save),
            new SlotInfo("bram", "Bram", times["bram"], false, SlotNameSource.Save),
            new SlotInfo("lost", "lost", times["lost"], true, SlotNameSource.File),
        ], slots);
        Assert.All(slots, s => Assert.Equal(TimeSpan.Zero, s.LastPlayed.Offset));
    }

    [Fact]
    public void OpeningAReadableSlotLeavesTheOpenCharacterAndOpensIt()
    {
        using var player = new Player();
        player.Session.New("Ser Alrik");
        player.Session.New("Élise");
        player.Written();
        player.Events.Clear();
        var opened = player.Session.Open("ser-alrik");
        Assert.Equal(new OpenResult("ser-alrik", true, BackupState.Missing, null, "Ser Alrik", SlotNameSource.Save), opened);
        Assert.Equal(["slots", "closed", "opened"], player.Events);
        Assert.Equal(("ser-alrik", "Ser Alrik", "ser-alrik"), (player.Session.CurrentSlot, player.Session.Current!.Name, player.Settings.LastCharacter));
        // The one left was written back.
        Assert.Equal("Élise", player.Read("elise", ".dat.bak").Value.Name);
        // Continue's slot on the next start.
        player.Session.Leave();
        player.Start();
        Assert.Equal(("ser-alrik", "ser-alrik"), (player.Settings.LastCharacter, player.Session.ContinueSlot()));
        Assert.Null(player.Session.Current);
    }

    [Fact]
    public void ADamagedSaveWithAReadableBackupAsksAndUsingTheBackupKeepsTheDamagedFileAside()
    {
        using var player = new Player();
        player.Session.New("Élise");
        player.Put("ser-alrik", ".dat", Damaged("Ser Alrik the Second"));
        player.Put("ser-alrik", ".dat.bak", Good("Ser Alrik"));
        var backupTime = new DateTime(2026, 11, 13, 14, 3, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(player.SaveFile("ser-alrik", ".dat.bak"), backupTime);
        var damaged = player.Bytes("ser-alrik");
        player.Events.Clear();
        // Opening only reports: nothing changes, the open character stays ("Back" is doing nothing more).
        var result = player.Session.Open("ser-alrik");
        Assert.Equal(new OpenResult("ser-alrik", false, BackupState.Readable, backupTime, "Ser Alrik", SlotNameSource.Backup), result);
        Assert.Empty(player.Events);
        Assert.Equal(("elise", "elise"), (player.Session.CurrentSlot, player.Settings.LastCharacter));
        Assert.Equal(["elise.dat", "ser-alrik.dat", "ser-alrik.dat.bak"], player.Files());
        Assert.Equal(damaged, player.Bytes("ser-alrik"));
        // Use the backup: it becomes the save, the damaged save kept aside (Q39), the backup left as it is.
        player.Session.UseBackup("ser-alrik");
        Assert.Equal(["slots", "closed", "slots", "opened", "saved"], player.Events);
        Assert.Equal(("ser-alrik", "Ser Alrik", "ser-alrik"), (player.Session.CurrentSlot, player.Session.Current!.Name, player.Settings.LastCharacter));
        Assert.Equal(["elise.dat", "elise.dat.bak", "ser-alrik.dat", "ser-alrik.dat.bak", "ser-alrik.dat.damaged"], player.Files());
        Assert.Equal("Ser Alrik", player.Read("ser-alrik").Value.Name);
        Assert.Equal("Ser Alrik", player.Read("ser-alrik", ".dat.bak").Value.Name);
        Assert.Equal(damaged, player.Bytes("ser-alrik", ".dat.damaged"));
        Assert.True(player.Session.Open("ser-alrik").Opened);
    }

    [Fact]
    public void ADamagedSaveWithADamagedBackupStartsNewUnderItsFilesName()
    {
        using var player = new Player();
        player.Put("ser-alrik", ".dat", Damaged("Ser Alrik"));
        player.Put("ser-alrik", ".dat.bak", Damaged("Ser Alrik"));
        var (save, backup) = (player.Bytes("ser-alrik"), player.Bytes("ser-alrik", ".dat.bak"));
        var result = player.Session.Open("ser-alrik");
        Assert.Equal((false, BackupState.Damaged, "ser-alrik", SlotNameSource.File), (result.Opened, result.Backup, result.Name, result.NameFrom));
        Assert.NotNull(result.BackupTime);
        Assert.Throws<InvalidOperationException>(() => player.Session.UseBackup("ser-alrik"));
        Assert.Equal(save, player.Bytes("ser-alrik"));
        // Start new (Q21): a new character in this slot; its name the slot's file name, neither file being readable (Q25).
        player.Session.StartNew("ser-alrik");
        Assert.Equal(["slots", "opened", "saved"], player.Events);
        Assert.Equal(("ser-alrik", "ser-alrik", "ser-alrik"), (player.Session.CurrentSlot, player.Session.Current!.Name, player.Settings.LastCharacter));
        Assert.Equal("ser-alrik", player.Read("ser-alrik").Value.Name);
        Assert.Equal(save, player.Bytes("ser-alrik", ".dat.damaged"));
        Assert.Equal(backup, player.Bytes("ser-alrik", ".dat.bak"));
    }

    [Fact]
    public void ADamagedSaveWithNoBackupStartsNew()
    {
        using var player = new Player();
        player.Put("bram", ".dat", [(byte)'S', (byte)'V']);
        player.Session.New("Élise");
        player.Written();
        player.Events.Clear();
        Assert.Equal(new OpenResult("bram", false, BackupState.Missing, null, "bram", SlotNameSource.File), player.Session.Open("bram"));
        // No backup to use: refused before anything changes (the open character stays open, unsaved).
        Assert.Throws<InvalidOperationException>(() => player.Session.UseBackup("bram"));
        Assert.Equal("elise", player.Session.CurrentSlot);
        Assert.Empty(player.Events);
        player.Session.Leave();
        player.Session.StartNew("bram");
        Assert.Equal("bram", player.Read("bram").Value.Name);
        Assert.Equal(["bram.dat", "bram.dat.damaged", "elise.dat", "elise.dat.bak"], player.Files());
        // Damaged again later: kept aside beside the first, never over it.
        player.Session.Leave();
        player.Put("bram", ".dat", Damaged("bram"));
        player.Session.StartNew("bram");
        Assert.Equal(["bram.dat", "bram.dat.bak", "bram.dat.damaged", "bram.dat.damaged-2", "elise.dat", "elise.dat.bak"], player.Files());
    }

    [Fact]
    public void AnUnreadableSaveWithAReadableBackupStartsNewUnderTheBackupsName()
    {
        using var player = new Player();
        player.Put("ser-alrik", ".dat", Newer("Ser Alrik of a newer game"));
        player.Put("ser-alrik", ".dat.bak", Good("Ser Alrik"));
        var newer = player.Bytes("ser-alrik");
        var result = player.Session.Open("ser-alrik");
        Assert.Equal((false, BackupState.Readable, "Ser Alrik", SlotNameSource.Backup), (result.Opened, result.Backup, result.Name, result.NameFrom));
        // Start new keeps the name (Q21): the backup's.
        player.Session.StartNew("ser-alrik");
        Assert.Equal("Ser Alrik", player.Session.Current!.Name);
        Assert.Equal(new SaveGame { Name = "Ser Alrik" }, player.Read("ser-alrik").Value);
        Assert.Equal(newer, player.Bytes("ser-alrik", ".dat.damaged"));
    }

    [Fact]
    public void AnUnreadableBackupIsADamagedOne()
    {
        using var player = new Player();
        player.Put("ser-alrik", ".dat", Damaged("Ser Alrik"));
        var newerFormat = Good("Ser Alrik");
        newerFormat[4] = 2;
        player.Put("ser-alrik", ".dat.bak", newerFormat);
        var result = player.Session.Open("ser-alrik");
        Assert.Equal((BackupState.Damaged, "ser-alrik", SlotNameSource.File), (result.Backup, result.Name, result.NameFrom));
        Assert.Throws<InvalidOperationException>(() => player.Session.UseBackup("ser-alrik"));
    }

    [Fact]
    public void AReadableSaveWithADamagedBackupOpensAndItsNextWriteKeepsTheBackupAside()
    {
        using var player = new Player();
        player.Put("ser-alrik", ".dat", Good("Ser Alrik"));
        player.Put("ser-alrik", ".dat.bak", Damaged("Ser Alrik"));
        var backup = player.Bytes("ser-alrik", ".dat.bak");
        // Only the save is read: the slot isn't damaged and opens.
        Assert.Equal((false, "Ser Alrik"), (player.Session.Slots().Single().Damaged, player.Session.Slots().Single().Name));
        Assert.True(player.Session.Open("ser-alrik").Opened);
        // The next write keeps the damaged backup aside (Q39 of M9) and the save before it becomes the backup.
        player.Session.Change(s => s with { Name = "Ser Alrik the Bold" });
        Assert.Equal(["ser-alrik.dat", "ser-alrik.dat.bak", "ser-alrik.dat.bak.damaged"], player.Files());
        Assert.Equal(backup, player.Bytes("ser-alrik", ".dat.bak.damaged"));
        Assert.Equal("Ser Alrik", player.Read("ser-alrik", ".dat.bak").Value.Name);
        Assert.Equal("Ser Alrik the Bold", player.Read("ser-alrik").Value.Name);
    }

    [Fact]
    public void ASaveTheSystemWontLetBeReadIsUnreadable()
    {
        if (!OperatingSystem.IsLinux())
            return;
        using var player = new Player();
        player.Put("ser-alrik", ".dat", Good("Ser Alrik the Bold"));
        player.Put("ser-alrik", ".dat.bak", Good("Ser Alrik"));
        var save = player.SaveFile("ser-alrik");
        File.SetUnixFileMode(save, UnixFileMode.None);
        try
        {
            // (Root reads any file.)
            if (Environment.UserName == "root")
                return;
            var result = player.Session.Open("ser-alrik");
            Assert.Equal((false, BackupState.Readable, "Ser Alrik", SlotNameSource.Backup), (result.Opened, result.Backup, result.Name, result.NameFrom));
            Assert.Equal((true, "Ser Alrik"), (player.Session.Slots().Single().Damaged, player.Session.Slots().Single().Name));
            Assert.Null(player.Session.Current);
        }
        finally
        {
            File.SetUnixFileMode(save, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    [Fact]
    public void ASaveMissingBesideItsBackupIsDamagedAndItsBackupCanBeUsed()
    {
        using var player = new Player();
        player.Put("ser-alrik", ".dat.bak", Good("Ser Alrik"));
        Assert.Equal(new SlotInfo("ser-alrik", "Ser Alrik", player.Session.Slots()[0].LastPlayed, true, SlotNameSource.Backup), player.Session.Slots().Single());
        var result = player.Session.Open("ser-alrik");
        Assert.Equal((false, BackupState.Readable, "Ser Alrik"), (result.Opened, result.Backup, result.Name));
        player.Session.UseBackup("ser-alrik");
        Assert.Equal(["ser-alrik.dat", "ser-alrik.dat.bak"], player.Files());
        Assert.Equal("Ser Alrik", player.Read("ser-alrik").Value.Name);
    }

    [Fact]
    public void AStaleTemporaryFileIsNeverReadAndTheNextSaveGoesOverIt()
    {
        using var player = new Player();
        player.Session.New("Ser Alrik");
        player.Session.Leave();
        player.Put("ser-alrik", ".dat.tmp", [1, 2, 3]);
        Assert.Equal(new SlotInfo("ser-alrik", "Ser Alrik", player.Session.Slots()[0].LastPlayed, false), player.Session.Slots().Single());
        Assert.True(player.Session.Open("ser-alrik").Opened);
        player.Session.Change(s => s with { Name = "Ser Alrik the Bold" });
        Assert.Equal(["ser-alrik.dat", "ser-alrik.dat.bak"], player.Files());
    }

    [Fact]
    public void TheDamagedSaveQuestionsAnswersNeedASlotThatDoesntRead()
    {
        using var player = new Player();
        player.Session.New("Ser Alrik");
        player.Session.Change(s => s with { Name = "Ser Alrik the Bold" });
        player.Events.Clear();
        Assert.Throws<InvalidOperationException>(() => player.Session.UseBackup("ser-alrik"));
        Assert.Throws<InvalidOperationException>(() => player.Session.StartNew("ser-alrik"));
        Assert.Empty(player.Events);
        Assert.Equal("Ser Alrik the Bold", player.Read("ser-alrik").Value.Name);
    }

    [Fact]
    public void StartingNewUnderALongFilesNameCutsItToANamesLength()
    {
        using var player = new Player();
        var slot = new string('x', 90) + "-y-zzzzzz";
        player.Put(slot, ".dat", Damaged("x"));
        player.Session.StartNew(slot);
        Assert.Equal(new string('x', 80), player.Session.Current!.Name);
        Assert.Null(SaveGame.NameProblem(player.Session.Current.Name));
        var dashed = new string('w', 79) + "-tail";
        player.Put(dashed, ".dat", Damaged("x"));
        player.Session.StartNew(dashed);
        Assert.Equal(new string('w', 79), player.Session.Current!.Name);
    }

    [Fact]
    public void DeletingASlotRemovesItsSaveAndBackupAndClosesItIfOpen()
    {
        using var player = new Player();
        player.Session.New("Élise");
        player.Written();
        player.Session.New("Ser Alrik");
        player.Session.Change(s => s with { Name = "Ser Alrik the Bold" });
        player.Put("ser-alrik", ".dat.damaged", Good("kept aside"));
        player.Put("ser-alrik", ".dat.tmp", [1]);
        player.Events.Clear();
        player.Session.Delete("ser-alrik");
        Assert.Equal(["closed", "slots"], player.Events);
        Assert.Null(player.Session.Current);
        Assert.Null(player.Session.CurrentSlot);
        Assert.Null(player.Settings.LastCharacter);
        Assert.Null(player.Session.ContinueSlot());
        // Its save and backup and a stale temporary file go; files kept aside stay; it isn't written back.
        player.Session.Leave();
        Assert.Equal(["elise.dat", "elise.dat.bak", "ser-alrik.dat.damaged"], player.Files());
        // A slot not open: the open one stays.
        player.Session.Open("elise");
        player.Session.New("Bram");
        player.Events.Clear();
        player.Session.Delete("elise");
        Assert.Equal(["slots"], player.Events);
        Assert.Equal(("bram", "bram"), (player.Session.CurrentSlot, player.Settings.LastCharacter));
        Assert.Equal(["bram.dat", "ser-alrik.dat.damaged"], player.Files());
    }

    [Fact]
    public void ALastCharacterNamingNoSlotIsNoneEvenWhenTheFileKeepsIt()
    {
        using var player = new Player();
        player.Session.New("Ser Alrik");
        player.Session.Delete("ser-alrik");
        // The file keeps the deleted slot's name (nothing written for a cleared key); a later change of another
        // setting writes the file with it still there.
        player.Settings.Theme = GameTheme.Light;
        player.Storage.Flush();
        Assert.Contains("\"lastCharacter\": \"ser-alrik\"", File.ReadAllText(player.Storage.SettingsFile));
        // The next start: the settings read it, the session takes it as none; Continue has nothing.
        player.Start();
        Assert.Null(player.Settings.LastCharacter);
        Assert.Null(player.Session.ContinueSlot());
        Assert.Empty(player.Session.Slots());
        // Harmless when a slot of that name is made again: it is the last character then.
        player.Session.New("Ser Alrik");
        player.Session.Leave();
        player.Start();
        Assert.Equal(("ser-alrik", "ser-alrik"), (player.Settings.LastCharacter, player.Session.ContinueSlot()));
    }

    [Fact]
    public void ContinuesSlotIsTheLastCharactersWhileItIsThere()
    {
        using var player = new Player();
        Assert.Null(player.Session.ContinueSlot());
        player.Session.New("Ser Alrik");
        Assert.Equal("ser-alrik", player.Session.ContinueSlot());
        // Its files taken away by hand while the game runs: nothing to continue.
        player.Session.Leave();
        player.Storage.Flush();
        File.Delete(player.SaveFile("ser-alrik"));
        File.Delete(player.SaveFile("ser-alrik", ".dat.bak"));
        Assert.Null(player.Session.ContinueSlot());
        // Only its backup there: it is still a slot (opening it asks the damaged-save question).
        player.Put("ser-alrik", ".dat.bak", Good("Ser Alrik"));
        Assert.Equal("ser-alrik", player.Session.ContinueSlot());
    }

    [Fact]
    public void AChangeSavesTheOpenCharacter()
    {
        using var player = new Player();
        Assert.Throws<InvalidOperationException>(() => player.Session.Change(s => s));
        player.Session.New("Ser Alrik");
        player.Written();
        player.Events.Clear();
        player.Session.Change(s => s with { Name = "Ser Alrik the Bold" });
        Assert.Equal(["slots", "saved"], player.Events);
        Assert.Equal("Ser Alrik the Bold", player.Session.Current!.Name);
        Assert.Equal("Ser Alrik the Bold", player.Read("ser-alrik").Value.Name);
        Assert.Equal("Ser Alrik", player.Read("ser-alrik", ".dat.bak").Value.Name);
        // A change its checks refuse changes nothing.
        player.Events.Clear();
        Assert.Equal("the name is empty", Assert.Throws<ArgumentException>(() => player.Session.Change(s => s with { Name = " " })).Message.Split(" (Parameter")[0]);
        Assert.Empty(player.Events);
        Assert.Equal("Ser Alrik the Bold", player.Session.Current!.Name);
        Assert.Equal("Ser Alrik the Bold", player.Read("ser-alrik").Value.Name);
    }

    [Fact]
    public void LeavingSavesAndClosesTheOpenCharacter()
    {
        using var player = new Player();
        player.Session.Leave();
        Assert.Empty(player.Events);
        player.Session.New("Ser Alrik");
        player.Written();
        player.Events.Clear();
        player.Session.Leave();
        Assert.Equal(["slots", "closed"], player.Events);
        Assert.Null(player.Session.Current);
        Assert.Equal(["ser-alrik.dat", "ser-alrik.dat.bak"], player.Files());
        player.Events.Clear();
        player.Session.Leave();
        Assert.Empty(player.Events);
        // The last character stays Continue's.
        Assert.Equal("ser-alrik", player.Session.ContinueSlot());
    }

    [Fact]
    public void SaveCharacterWritesTheSavesJsonForm()
    {
        using var player = new Player();
        var file = player["documents/stat-fick-character.json"];
        Directory.CreateDirectory(player["documents"]);
        Assert.False(player.Session.Export(file));
        Assert.False(File.Exists(file));
        player.Session.New("Ser Alrik");
        Assert.True(player.Session.Export(file));
        Assert.Equal(RecordSerializer.ToJson(new SaveGame { Name = "Ser Alrik" }), File.ReadAllText(file));
        Assert.StartsWith($"{{\n  \"$types\": {{\n    \"save.game\": {Version},", File.ReadAllText(file));
        // An existing file replaced.
        player.Session.Change(s => s with { Name = "Ser Alrik the Bold" });
        Assert.True(player.Session.Export(file));
        Assert.Contains("\"Ser Alrik the Bold\"", File.ReadAllText(file));
        // A folder that isn't there: not written (the status line's "Character could not be saved").
        var log = GameTesting.CaptureLog(() => Assert.False(player.Session.Export(player["no-such-folder/x.json"])));
        Assert.Contains(log, l => l.StartsWith("Warning [Session] ser-alrik couldn't be saved to ", StringComparison.Ordinal));
        Assert.Equal(["stat-fick-character.json"], Directory.EnumerateFiles(player["documents"]).Select(Path.GetFileName));
    }

    [Fact]
    public void TheDocumentsFolderIsTheTestRunsOwn()
    {
        // Step 10's Save Character starts in the engine's Documents folder; in the tests it is the run's scratch folder,
        // never the player's real one.
        var documents = DocumentsFolder.ForThisMachine();
        Assert.StartsWith(PerUserFolders.Root + Path.DirectorySeparatorChar, documents);
        using var player = new Player();
        player.Session.New("Ser Alrik");
        var file = Path.Combine(documents, CharacterFile.DefaultName);
        Assert.True(player.Session.Export(file));
        File.Delete(file);
    }

    [Fact]
    public void LoadCharacterMakesANewSlotUnderTheNameItHoldsAndOpensIt()
    {
        using var player = new Player();
        player.Session.New("Ser Alrik");
        var file = player["stat-fick-character.json"];
        Assert.True(player.Session.Export(file));
        player.Session.New("Élise");
        player.Written();
        player.Events.Clear();
        // Q9: a new slot, the name taken so its slot gets a number; the one open before left, saved.
        Assert.Equal(new ImportResult("ser-alrik-2", null), player.Session.Import(file));
        Assert.Equal(["slots", "closed", "slots", "opened", "saved"], player.Events);
        Assert.Equal(("ser-alrik-2", "Ser Alrik", "ser-alrik-2"), (player.Session.CurrentSlot, player.Session.Current!.Name, player.Settings.LastCharacter));
        Assert.Equal(new SaveGame { Name = "Ser Alrik" }, player.Read("ser-alrik-2").Value);
        Assert.Equal("Élise", player.Read("elise", ".dat.bak").Value.Name);
        // A name that isn't taken keeps its stem; the file is read as it is (with a byte order mark too).
        File.WriteAllText(player["bram.json"], "﻿{ \"$types\": { \"save.game\": 1 }, \"name\": \"Bram\" }");
        Assert.Equal(new ImportResult("bram", null), player.Session.Import(player["bram.json"]));
        Assert.Equal(["bram", "elise", "ser-alrik", "ser-alrik-2"], player.Session.Slots().Select(s => s.Slot).Order());
    }

    /// <summary>Files that aren't characters: each gets the old general words (Q23).</summary>
    public static TheoryData<string, byte[]> WrongFiles => new()
    {
        { "not JSON", "Ser Alrik"u8.ToArray() },
        { "empty", [] },
        { "JSON, not a record", "{ \"name\": \"Ser Alrik\" }"u8.ToArray() },
        { "an old game's character file", Encoding.UTF8.GetBytes("""
            {
              "format": "emberfall-stat-block",
              "version": 22,
              "exportedAt": "2026-11-01T12:00:00.000Z",
              "character": { "stats": { "strength": 5 }, "race": "human", "editingEnabled": true, "darkMode": false }
            }
            """) },
        { "another kind", "{ \"$types\": { \"mod.info\": 1 }, \"name\": \"Ser Alrik\", \"author\": \"\", \"version\": \"\", \"description\": \"\" }"u8.ToArray() },
        { "a newer save", Encoding.UTF8.GetBytes($"{{ \"$types\": {{ \"save.game\": {Version + 1} }}, \"name\": \"Ser Alrik\" }}") },
        { "an unknown key", "{ \"$types\": { \"save.game\": 1 }, \"name\": \"Ser Alrik\", \"race\": \"elf\" }"u8.ToArray() },
        { "a wrong type", "{ \"$types\": { \"save.game\": 1 }, \"name\": 7 }"u8.ToArray() },
        { "a slot's binary save", Good("Ser Alrik") },
        { "an array", "[ 1, 2 ]"u8.ToArray() },
    };

    [Theory]
    [MemberData(nameof(WrongFiles))]
    public void AFileThatIsntACharacterGivesTheOldWordsAndChangesNothing(string what, byte[] content)
    {
        using var player = new Player();
        player.Session.New("Élise");
        player.Events.Clear();
        var file = player["file.json"];
        File.WriteAllBytes(file, content);
        Assert.Equal(new ImportResult(null, "That file is not a valid character save"), player.Session.Import(file));
        Assert.Equal(GameSession.NotACharacterSave, player.Session.Import(file).Problem);
        Assert.Empty(player.Events);
        Assert.Equal("elise", player.Session.CurrentSlot);
        Assert.Equal(["elise.dat"], player.Files());
        Assert.NotNull(what);
    }

    [Fact]
    public void AFileThatCantBeReadGivesTheOldWords()
    {
        using var player = new Player();
        Assert.Equal(GameSession.NotACharacterSave, player.Session.Import(player["missing.json"]).Problem);
        Directory.CreateDirectory(player["a-folder.json"]);
        Assert.Equal(GameSession.NotACharacterSave, player.Session.Import(player["a-folder.json"]).Problem);
        // Larger than the old game's 10 MiB.
        using (var big = File.Create(player["big.json"]))
            big.SetLength(CharacterFile.MaxBytes + 1);
        Assert.Equal(GameSession.NotACharacterSave, player.Session.Import(player["big.json"]).Problem);
        Assert.Empty(player.Files());
        Assert.Empty(player.Events);
    }

    [Theory]
    [InlineData("{ \"$types\": { \"save.game\": 1 }, \"name\": \"\" }", "the name is empty")]
    [InlineData("{ \"$types\": { \"save.game\": 1 } }", "the name is empty")]
    [InlineData("{ \"$types\": { \"save.game\": 1 }, \"name\": \"Ser\\u0007Alrik\" }", "the name holds a control character (U+0007)")]
    public void ACharacterFileItsChecksRefuseNamesTheProblem(string json, string problem)
    {
        using var player = new Player();
        File.WriteAllText(player["file.json"], json);
        Assert.Equal(new ImportResult(null, $"That file is not a valid character save: {problem}"), player.Session.Import(player["file.json"]));
        File.WriteAllText(player["long.json"], $"{{ \"$types\": {{ \"save.game\": 1 }}, \"name\": \"{new string('a', 81)}\" }}");
        Assert.Equal("That file is not a valid character save: the name has 81 characters, more than 80", player.Session.Import(player["long.json"]).Problem);
        Assert.Empty(player.Files());
        Assert.Null(player.Session.Current);
    }

    // ---------- GM2 step 6: the save's version 2, its correction on opening (Q45) and its look's checks ----------

    /// <summary>A hero whose numbers are all out of range, and the same hero as the old game corrected it.</summary>
    static readonly Data.Actors.ActorSheet OutOfRange = new()
    {
        Race = " Dark Elf ", Level = 140, Experience = 900, FreePoints = -2, ClassPoints = -1, Hp = -5, Mana = -6,
        SpentPoints = Data.Actors.AttributeSet.All(-1), Purse = new Data.Actors.Purse { Silver = -1, Gold = -2, Platinum = -3 },
        Bonuses = new Data.Actors.ActorBonuses { Armor = double.NaN },
    };

    static readonly Data.Actors.ActorSheet AsCorrected = OutOfRange with
    {
        Race = "dark-elf", Level = 100, Experience = 0, FreePoints = 0, ClassPoints = 0, Hp = 0, Mana = 0,
        SpentPoints = Data.Actors.AttributeSet.All(0), Purse = new Data.Actors.Purse(), Bonuses = new Data.Actors.ActorBonuses(),
    };

    /// <summary>
    /// Q45 (the user, 2026-11-16): a save or a character file whose numbers are out of range opens corrected, silently (no
    /// message, nothing refused), as the old game's normalizeCharacter; written so at the next save; a line in the log.
    /// </summary>
    [Fact]
    public void AnOutOfRangeHeroOpensCorrectedSilently()
    {
        using var player = new Player();
        // A slot's save.
        player.Put("mira", ".dat", Statventure.Storage.SaveFile.Write(new SaveGame { Name = "Mira", Hero = OutOfRange }));
        var log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("mira").Opened));
        Assert.Equal(new SaveGame { Name = "Mira", Hero = AsCorrected }, player.Session.Current);
        Assert.Contains("Info [Session] mira: numbers out of range corrected as the old game did", log);
        // Nothing written on opening; the corrected hero at the next save.
        Assert.Equal(OutOfRange, player.Read("mira").Value.Hero);
        player.Session.Leave();
        Assert.Equal(AsCorrected, player.Read("mira").Value.Hero);
        // A character file: loaded corrected, not refused.
        CharacterFile.Export(player["bram.json"], new SaveGame { Name = "Bram", Hero = OutOfRange });
        log = GameTesting.CaptureLog(() => Assert.Equal(new ImportResult("bram", null), player.Session.Import(player["bram.json"])));
        Assert.Equal(AsCorrected, player.Read("bram").Value.Hero);
        Assert.Contains(log, l => l.StartsWith("Info [Session] ", StringComparison.Ordinal) && l.EndsWith("bram.json: numbers out of range corrected as the old game did", StringComparison.Ordinal));
        // A damaged slot's backup used: corrected too.
        player.Put("wren", ".dat", Damaged("Wren"));
        player.Put("wren", ".dat.bak", Statventure.Storage.SaveFile.Write(new SaveGame { Name = "Wren", Hero = OutOfRange }));
        player.Session.UseBackup("wren");
        Assert.Equal(AsCorrected, player.Session.Current!.Hero);
        // A value the record can't hold at all (a fraction for the level, text for HP) is the record's refusal, as any file it can't read.
        var json = RecordSerializer.ToJson(new SaveGame { Name = "Odo" });
        File.WriteAllText(player["fraction.json"], json.Replace("\"level\": 1,", "\"level\": 1.5,", StringComparison.Ordinal));
        File.WriteAllText(player["text.json"], json.Replace("\"hp\": 31,", "\"hp\": \"31\",", StringComparison.Ordinal));
        Assert.NotEqual(json, File.ReadAllText(player["fraction.json"]));
        Assert.NotEqual(json, File.ReadAllText(player["text.json"]));
        Assert.Equal(new ImportResult(null, GameSession.NotACharacterSave), player.Session.Import(player["fraction.json"]));
        Assert.Equal(new ImportResult(null, GameSession.NotACharacterSave), player.Session.Import(player["text.json"]));
        // A hero in range: opened as it is, no line.
        player.Put("ser-alrik", ".dat", Good("Ser Alrik"));
        log = GameTesting.CaptureLog(() => player.Session.Open("ser-alrik"));
        Assert.Equal(new SaveGame { Name = "Ser Alrik" }, player.Session.Current);
        Assert.DoesNotContain(log, l => l.Contains("corrected", StringComparison.Ordinal));
    }

    /// <summary>
    /// GM3-P31 (GM3 step 12): a slot holding an item the hero's race can't wear is emptied on open, silently (a line in the
    /// log), the item kept in the pack, an unknown id kept (Q11); with the game's data only. A file wearing what the game
    /// can't make is refused with the check's words.
    /// </summary>
    [Fact]
    public void ASlotTheRaceCantWearIsEmptiedOnOpen()
    {
        const string plate = "armor-forged-full-plate-20-abvul-hmsca-hmiro-s0", unknown = "weapon-iron-sword-meele";
        var gear = new Data.Actors.ActorGear { Items = [plate, unknown], Equipment = new() { Armor = plate, PrimaryHand = unknown } };
        var hobbit = new SaveGame { Name = "Pip", Hero = new Data.Actors.ActorSheet { Race = "hobbit", Gear = gear, Hp = 10, Mana = 10 } };
        var takenOff = hobbit with { Hero = hobbit.Hero with { Gear = gear with { Equipment = new() { PrimaryHand = unknown } } } };
        using var data = new Statventure.Packs.VirtualFileSystem([Statventure.Packs.Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        using var player = new Player(data);
        player.Put("pip", ".dat", Statventure.Storage.SaveFile.Write(hobbit));
        var log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("pip").Opened));
        Assert.Equal(takenOff, player.Session.Current);
        Assert.Contains("Info [Session] pip: items the race can't wear taken off as the old game did", log);
        Assert.DoesNotContain(log, l => l.Contains("numbers out of range", StringComparison.Ordinal));
        player.Session.Leave();
        // A character file too; a human keeps the plate, with no line.
        CharacterFile.Export(player["pip.json"], hobbit with { Name = "Pippin" });
        Assert.Equal(new ImportResult("pippin", null), player.Session.Import(player["pip.json"]));
        Assert.Equal(takenOff.Hero, player.Session.Current!.Hero);
        var human = hobbit with { Name = "Hal", Hero = hobbit.Hero with { Race = "human" } };
        CharacterFile.Export(player["hal.json"], human);
        log = GameTesting.CaptureLog(() => Assert.Equal(new ImportResult("hal", null), player.Session.Import(player["hal.json"])));
        Assert.Equal(human, player.Session.Current);
        Assert.DoesNotContain(log, l => l.Contains("taken off", StringComparison.Ordinal));
        // Worn and not carried: refused.
        CharacterFile.Export(player["odo.json"], human with { Name = "Odo", Hero = human.Hero with { Gear = gear with { Items = [unknown] } } });
        Assert.Equal($"That file is not a valid character save: {plate} is worn in 1 slot but not carried", player.Session.Import(player["odo.json"]).Problem);
        // Without the game's data the slot stays.
        using var plain = new Player();
        plain.Put("pip", ".dat", Statventure.Storage.SaveFile.Write(hobbit));
        Assert.True(plain.Session.Open("pip").Opened);
        Assert.Equal(hobbit, plain.Session.Current);
    }

    /// <summary>The game left in the middle of a battle whose maximum is above the sheet's: the hero opened again has no more than the sheet allows; with the game's data only.</summary>
    [Fact]
    public void HpAndManaAboveTheSheetsMaximumAreHeldToItOnOpen()
    {
        var more = new SaveGame { Name = "Vela", Hero = new Data.Actors.ActorSheet { Race = "human", Hp = 5000, Mana = 4000 } };
        using var data = new Statventure.Packs.VirtualFileSystem([Statventure.Packs.Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        using var player = new Player(data);
        player.Put("vela", ".dat", Statventure.Storage.SaveFile.Write(more));
        var log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("vela").Opened));
        var hero = player.Session.Current!.Hero;
        var allowed = Data.Actors.ActorRules.Evaluate(hero, Data.Actors.SheetContext.Plain.WithRaces(SheetCases.ShippedRaces), false);
        Assert.Equal((allowed.MaxHp, allowed.MaxMana), (hero.Hp, hero.Mana));
        Assert.InRange(allowed.MaxHp, 1, 4999);
        Assert.Equal(more with { Hero = more.Hero with { Hp = hero.Hp, Mana = hero.Mana } }, player.Session.Current);
        Assert.Contains("Info [Session] vela: HP or Mana above the sheet's maximum held to it as the old game did", log);
        // Less than the maximum stays, with no line.
        player.Session.Leave();
        var hurt = more with { Name = "Hal", Hero = more.Hero with { Hp = 3, Mana = 0 } };
        player.Put("hal", ".dat", Statventure.Storage.SaveFile.Write(hurt));
        log = GameTesting.CaptureLog(() => player.Session.Open("hal"));
        Assert.Equal(hurt, player.Session.Current);
        Assert.DoesNotContain(log, l => l.Contains("held to it", StringComparison.Ordinal));
        // What is worn counts: a human's most by itself, and all that Titan's Band adds.
        player.Session.Leave();
        const string band = "artifact-titans-band-artifact";
        var items = Data.Items.ItemRules.Read(data)!;
        var worn = more with { Name = "Bram", Hero = more.Hero with { Mana = 0, Gear = new Data.Actors.ActorGear { Items = [band], Equipment = new() { Artifact1 = band } } } };
        var most = Data.Actors.ActorRules.Evaluate(worn.Hero, items.Context(Data.Actors.SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)), false).MaxHp;
        Assert.True(most > allowed.MaxHp, $"{most} of {allowed.MaxHp}");
        player.Put("bram", ".dat", Statventure.Storage.SaveFile.Write(worn));
        player.Session.Open("bram");
        Assert.Equal(most, player.Session.Current!.Hero.Hp);
    }

    /// <summary>GM1's saves and character files (version 1) open as a new hero with no race and no look: on the new hero's flow (Q26).</summary>
    [Fact]
    public void AVersion1SaveOpensAsANewHero()
    {
        using var player = new Player();
        // GM1's save as GM1 wrote it: the version-1 fixture's binary form behind the header.
        player.Put("ser-alrik", ".dat", Statventure.Storage.SaveFile.Wrap(LibraryRecords.Read("save.game", "ser-alrik", ".rec")));
        Assert.True(player.Session.Open("ser-alrik").Opened);
        Assert.Equal(new SaveGame { Name = "Ser Alrik", Hero = new Data.Actors.ActorSheet(), Look = null }, player.Session.Current);
        File.WriteAllText(player["v1.json"], "{ \"$types\": { \"save.game\": 1 }, \"name\": \"Bram\" }");
        Assert.Equal(new ImportResult("bram", null), player.Session.Import(player["v1.json"]));
        Assert.Equal(new SaveGame { Name = "Bram" }, player.Session.Current);
        // Saved again as the version of today.
        player.Session.Leave();
        Assert.Equal(new SaveGame { Name = "Bram" }, player.Read("bram").Value);
        Assert.Equal((byte)Version, player.Bytes("bram")[Statventure.Storage.SaveFile.HeaderLength + 11]);
    }

    /// <summary>
    /// A character file's look is checked against the game's data (G4): a look the maker couldn't make is refused with the
    /// check's words; one it could is loaded. A slot's save opens as it is (its look isn't checked on opening, as GM1's
    /// session checks a slot's save only when it changes).
    /// </summary>
    [Fact]
    public void ACharacterFilesLookIsCheckedAgainstTheData()
    {
        using var looks = new TestLooks();
        using var player = new Player(looks.Data);
        var hero = new Data.Actors.ActorSheet { Race = "human" };
        CharacterFile.Export(player["good.json"], new SaveGame { Name = "Wren", Hero = hero, Look = TestLooks.WayfarerLook });
        Assert.Equal(new ImportResult("wren", null), player.Session.Import(player["good.json"]));
        // The braid on the strong body (no model fitted to it), a part that isn't there, a model the data hasn't.
        CharacterFile.Export(player["strong.json"], new SaveGame { Name = "Bram", Hero = hero, Look = TestLooks.WayfarerLook with { Body = TestLooks.HumanMaleStrong } });
        Assert.Equal(new ImportResult(null, "That file is not a valid character save: \"hair-braid\" has no model for the body \"human-male-strong\""), player.Session.Import(player["strong.json"]));
        CharacterFile.Export(player["missing.json"], new SaveGame { Name = "Bram", Hero = hero,
            Look = TestLooks.WayfarerLook with { Parts = new Dictionary<string, string>(TestLooks.WayfarerLook.Parts) { ["hair"] = "hair-mohawk" } } });
        Assert.Equal(new ImportResult(null, "That file is not a valid character save: no look part \"hair-mohawk\" (data/looks/parts/hair-mohawk)"), player.Session.Import(player["missing.json"]));
        // The race corrected before the check: " Human " is the human.
        CharacterFile.Export(player["spaced.json"], new SaveGame { Name = "Ash", Hero = hero with { Race = " Human " }, Look = TestLooks.WayfarerLook });
        Assert.Equal(new ImportResult("ash", null), player.Session.Import(player["spaced.json"]));
        // A look of another race than the hero's: the save's own check, with or without the data.
        CharacterFile.Export(player["other.json"], new SaveGame { Name = "Odo", Hero = hero with { Race = "dwarf" }, Look = TestLooks.WayfarerLook });
        Assert.Equal(new ImportResult(null, "That file is not a valid character save: the look is a human's, but the hero is a dwarf"), player.Session.Import(player["other.json"]));
        // A slot's save with a look the data doesn't allow still opens.
        player.Put("bram", ".dat", Statventure.Storage.SaveFile.Write(new SaveGame { Name = "Bram", Hero = hero, Look = TestLooks.WayfarerLook with { Body = TestLooks.HumanMaleStrong } }));
        Assert.True(player.Session.Open("bram").Opened);
        // Without the data the look's parts aren't checked (the session of a test, or a check that can't reach them).
        using var plain = new Player();
        CharacterFile.Export(plain["strong.json"], new SaveGame { Name = "Bram", Hero = hero, Look = TestLooks.WayfarerLook with { Body = TestLooks.HumanMaleStrong } });
        Assert.Equal(new ImportResult("bram", null), plain.Session.Import(plain["strong.json"]));
    }

    // ---------- GM4 step B3: the world in the save ----------

    /// <summary>Every way a character comes to be open gives it a world, saved at once: Day 1, 08:00, in Alderkeep, its seed logged.</summary>
    [Fact]
    public void ANewCharacterHasAWorldFromTheStart()
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var seed = 100UL;
        player.Session.WorldSeed = () => ++seed;
        WorldState New(ulong drawn) => WorldState.New(WorldDataTests.Continent, drawn);
        var log = GameTesting.CaptureLog(() => player.Session.New("Ser Alrik"));
        Assert.Equal(["slots", "opened", "saved"], player.Events);
        Assert.Equal(new SaveGame { Name = "Ser Alrik", World = New(101) }, player.Session.Current);
        Assert.Equal(player.Session.Current, player.Read("ser-alrik").Value);
        Assert.Contains("Info [Session] ser-alrik: a new world, its weather's seed 101", log);
        Assert.Equal((480.0, "alder-vale", new WorldPoint(420, 490)), (player.Session.Current!.World!.Minute, player.Session.Current.World.Region, player.Session.Current.World.Position));
        // The two answers to the damaged save's question that write, and an older character's file.
        player.Put("bram", ".dat", Damaged("Bram"));
        player.Session.StartNew("bram");
        Assert.Equal(new SaveGame { Name = "bram", World = New(102) }, player.Read("bram").Value);
        player.Put("wren", ".dat", Damaged("Wren"));
        player.Put("wren", ".dat.bak", Good("Wren"));
        player.Session.UseBackup("wren");
        Assert.Equal(new SaveGame { Name = "Wren", World = New(103) }, player.Read("wren").Value);
        File.WriteAllText(player["odo.json"], "{ \"$types\": { \"save.game\": 1 }, \"name\": \"Odo\" }");
        Assert.Equal(new ImportResult("odo", null), player.Session.Import(player["odo.json"]));
        Assert.Equal(new SaveGame { Name = "Odo", World = New(104) }, player.Read("odo").Value);
        // A character file with a world keeps it, seed and all.
        player.Session.Change(s => s with { World = s.World!.At(player.Session.Continent!, new(588, 700)) with { Minute = 5000.5 } });
        var odo = player.Session.Current;
        Assert.True(player.Session.Export(player["travelled.json"]));
        Assert.Equal(new ImportResult("odo-2", null), player.Session.Import(player["travelled.json"]));
        Assert.Equal(odo, player.Session.Current);
        Assert.Equal(104UL, seed);
    }

    /// <summary>The seed is the system's: two characters' differ.</summary>
    [Fact]
    public void EveryWorldDrawsItsOwnSeed()
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        ulong SeedOf(string name)
        {
            player.Session.New(name);
            return player.Session.Current!.World!.Seed;
        }
        Assert.Equal(3, new[] { SeedOf("Ser Alrik"), SeedOf("Bram"), SeedOf("Wren") }.Distinct().Count());
    }

    /// <summary>The characters GM1 to GM3 saved open as they were, with a world made then and there and written at once: a second opening keeps its seed.</summary>
    [Theory]
    [InlineData("ser-alrik")]
    [InlineData("ser-alrik-new-hero")]
    [InlineData("ser-alrik-played")]
    [InlineData("ser-alrik-geared")]
    public void AnOlderCharacterGetsAWorldOnceAndIsOtherwiseAsItWas(string fixture)
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var older = (SaveGame)LibraryRecords.Load("save.game", fixture, ".rec");
        Assert.Null(older.World);
        var file = Statventure.Storage.SaveFile.Wrap(LibraryRecords.Read("save.game", fixture, ".rec"));
        player.Put("ser-alrik", ".dat", file);
        Assert.True(player.Session.Open("ser-alrik").Opened);
        var opened = player.Session.Current!;
        Assert.Equal(older with { World = opened.World }, opened);
        Assert.Equal(WorldState.New(WorldDataTests.Continent, opened.World!.Seed), opened.World);
        // Written before anything is done with it; no dot for it; the save as it was is the slot's backup.
        Assert.Equal(["slots", "opened"], player.Events);
        Assert.Equal(opened, player.Read("ser-alrik").Value);
        Assert.Equal(file, player.Bytes("ser-alrik", ".dat.bak"));
        // (That backup lasts until the next write; the copy AnOlderCharactersFileIsKeptOnce looks at stays.)
        // The game ends there and then (nothing is left, no more is saved) and is started again.
        var written = player.Bytes("ser-alrik");
        player.Start();
        player.Events.Clear();
        var log = GameTesting.CaptureLog(() => player.Session.Open("ser-alrik"));
        Assert.Equal(opened, player.Session.Current);
        Assert.Equal(["opened"], player.Events);
        Assert.Equal(written, player.Bytes("ser-alrik"));
        Assert.DoesNotContain(log, l => l.Contains("a new world", StringComparison.Ordinal) || l.Contains("corrected", StringComparison.Ordinal));
        player.Session.Leave();
        Assert.Equal(written, player.Bytes("ser-alrik"));
        Assert.Equal(written, player.Bytes("ser-alrik", ".dat.bak"));
    }

    /// <summary>
    /// The user's GM4-90: the file an earlier version of the game wrote is kept once, beside the slot under its own name, however often the
    /// character is written; renamed back by hand it opens as before. Nothing that lists the slots takes it for one.
    /// </summary>
    [Theory]
    [InlineData("ser-alrik", ".dat.version-1")]
    [InlineData("ser-alrik-new-hero", ".dat.version-2")]
    [InlineData("ser-alrik-played", ".dat.version-2")]
    [InlineData("ser-alrik-geared", ".dat.version-2")]
    public void AnOlderCharactersFileIsKeptOnce(string fixture, string extension)
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var file = Statventure.Storage.SaveFile.Wrap(LibraryRecords.Read("save.game", fixture, ".rec"));
        player.Put("ser-alrik", ".dat", file);
        // The list of characters reads it and changes nothing.
        Assert.False(player.Session.Slots().Single().Damaged);
        Assert.Equal(["ser-alrik.dat"], player.Files());
        Assert.True(player.Session.Open("ser-alrik").Opened);
        var opened = player.Session.Current!;
        Assert.Equal(file, player.Bytes("ser-alrik", extension));
        // Played on, left, the game started again: always the first file.
        foreach (var gold in new[] { 11, 12, 13 })
        {
            player.Session.Change(s => s with { Hero = s.Hero with { Purse = s.Hero.Purse with { Gold = gold } } });
            player.Written();
        }
        player.Session.Leave();
        player.Start();
        string[] files = ["ser-alrik.dat", "ser-alrik.dat.bak", "ser-alrik" + extension];
        Assert.Equal(files, player.Files());
        Assert.Equal(file, player.Bytes("ser-alrik", extension));
        Assert.NotEqual(file, player.Bytes("ser-alrik", ".dat.bak"));

        // One character, not a damaged one; a second of the name is the second.
        var slot = Assert.Single(player.Session.Slots());
        Assert.Equal(("ser-alrik", false), (slot.Slot, slot.Damaged));
        player.Session.New("Ser Alrik");
        Assert.Equal("ser-alrik-2", player.Session.CurrentSlot);
        player.Session.Delete("ser-alrik-2");

        // By hand: the kept file renamed to the slot's.
        player.Written();
        File.Move(player.SaveFile("ser-alrik", extension), player.SaveFile("ser-alrik"), overwrite: true);
        player.Start();
        Assert.Equal(file, player.Bytes("ser-alrik"));
        Assert.True(player.Session.Open("ser-alrik").Opened);
        Assert.Equal(opened with { World = player.Session.Current!.World }, player.Session.Current);
        Assert.Equal(file, player.Bytes("ser-alrik", extension));

        // Deleting the character leaves it, as it leaves a damaged file; it takes no name from a new one.
        player.Session.Delete("ser-alrik");
        Assert.Equal(["ser-alrik" + extension], player.Files());
        Assert.Empty(player.Session.Slots());
        player.Session.New("Ser Alrik");
        Assert.Equal("ser-alrik", player.Session.CurrentSlot);
        Assert.Equal(file, player.Bytes("ser-alrik", extension));
    }

    [Fact]
    public void AnOlderBackupThatIsUsedIsKeptToo()
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var file = Statventure.Storage.SaveFile.Wrap(LibraryRecords.Read("save.game", "ser-alrik-played", ".rec"));
        var damaged = Damaged("Ser Alrik");
        player.Put("ser-alrik", ".dat", damaged);
        player.Put("ser-alrik", ".dat.bak", file);
        Assert.Equal(BackupState.Readable, player.Session.Open("ser-alrik").Backup);
        player.Session.UseBackup("ser-alrik");
        player.Session.Leave();
        Assert.Equal(file, player.Bytes("ser-alrik", ".dat.version-2"));
        Assert.Equal(damaged, player.Bytes("ser-alrik", ".dat.damaged"));
    }

    /// <summary>
    /// The copy can't be made (a full disk): the character's file stays as it was and the write is an error in the log, as every write that
    /// fails; the game goes on with the character, and the next change tries again.
    /// </summary>
    [Fact]
    public void AnOlderCharacterThatCantBeKeptIsntWrittenOver()
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var file = Statventure.Storage.SaveFile.Wrap(LibraryRecords.Read("save.game", "ser-alrik-played", ".rec"));
        player.Put("ser-alrik", ".dat", file);
        player.Storage.Saves.BeforeKeeping = _ => throw new IOException("No space left on device");
        var log = GameTesting.CaptureLog(() =>
        {
            Assert.True(player.Session.Open("ser-alrik").Opened);
            player.Written();
        });
        Assert.Contains($"Error [Storage] writing {player.SaveFile("ser-alrik")} failed: No space left on device", log);
        Assert.Equal(["ser-alrik.dat"], player.Files());
        Assert.Equal(file, player.Bytes("ser-alrik"));
        Assert.NotNull(player.Session.Current!.World);
        player.Storage.Saves.BeforeKeeping = null;
        player.Session.Change(s => s with { Hero = s.Hero with { Purse = s.Hero.Purse with { Gold = 77 } } });
        Assert.Equal(77, player.Read("ser-alrik").Value.Hero.Purse.Gold);
        Assert.Equal(file, player.Bytes("ser-alrik", ".dat.version-2"));
    }

    /// <summary>
    /// What a game of an earlier version makes of a character a later one saved: it can't read it and says so, the save as it was before the
    /// later version's first write is the backup it offers, and the later one's file is kept aside. Nothing is lost by looking.
    /// </summary>
    [Fact]
    public void AnEarlierGameOffersTheBackupOfALaterOnesSave()
    {
        using var player = new Player();
        var later = RecordSerializer.ToBinary(new SaveGame { Name = "Ser Alrik" });
        // The version stands behind the record's name in the file's table of types.
        var at = later.AsSpan().IndexOf("save.game"u8) + "save.game".Length;
        Assert.Equal(Version, later[at]);
        later[at]++;
        var file = Statventure.Storage.SaveFile.Wrap(later);
        var before = Good("Ser Alrik");
        player.Put("ser-alrik", ".dat", file);
        player.Put("ser-alrik", ".dat.bak", before);
        var log = GameTesting.CaptureLog(() =>
        {
            var result = player.Session.Open("ser-alrik");
            Assert.Equal((false, BackupState.Readable), (result.Opened, result.Backup));
        });
        Assert.Contains($"save.game version {Version + 1} is newer than this engine reads (version {Version})", Assert.Single(log), StringComparison.Ordinal);
        Assert.True(player.Session.Slots().Single().Damaged);
        Assert.Equal(file, player.Bytes("ser-alrik"));
        Assert.Equal(before, player.Bytes("ser-alrik", ".dat.bak"));
        player.Session.UseBackup("ser-alrik");
        Assert.Equal("Ser Alrik", player.Read("ser-alrik").Value.Name);
        Assert.Equal(file, player.Bytes("ser-alrik", ".dat.damaged"));
    }

    /// <summary>
    /// What the weather follows from, the seed and the minute, is the same after the game was left and started again, and with it the whole world, byte for byte;
    /// and so is the weather itself, asked of rules made anew, for the 24 hours from the saved minute.
    /// </summary>
    [Fact]
    public void AReloadHasTheSameSeedAndMinute()
    {
        static (string, double, WeatherCause)[] Day(WorldState world, Statventure.Packs.VirtualFileSystem data)
        {
            var (rules, at) = (WeatherRecords.Rules(WorldTables.Load(data)), world.Standing());
            return [.. Enumerable.Range(0, 24 * 6 + 1).Select(n => rules.WeatherAt(world.Seed, new(at.X, at.Y), world.Minute + 10 * n)).Select(a => (a.Kind.Id, a.Intensity, a.Cause))];
        }
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        player.Session.New("Ser Alrik");
        player.Session.Change(s => s with { World = LibraryRecordLayoutTests.Travelling.World! with { Seed = s.World!.Seed } });
        var weather = Day(player.Session.Current!.World!, world.Data);
        player.Session.Leave();
        var (saved, bytes) = (player.Read("ser-alrik").Value, player.Bytes("ser-alrik"));
        player.Start();
        Assert.True(player.Session.Open("ser-alrik").Opened);
        Assert.Equal((saved.World!.Seed, 43_205.25), (player.Session.Current!.World!.Seed, player.Session.Current.World.Minute));
        Assert.Equal(weather, Day(player.Session.Current.World, world.Data));
        // Another seed or another minute is another day.
        Assert.NotEqual(weather, Day(player.Session.Current.World with { Seed = saved.World.Seed + 1 }, world.Data));
        Assert.NotEqual(weather, Day(player.Session.Current.World with { Minute = 43_205.25 + 1440 }, world.Data));
        player.Session.Leave();
        Assert.Equal(bytes, player.Bytes("ser-alrik"));
    }

    /// <summary>A character left in a battle has it in the save (GM6-202) with the same world. (That it goes on: <see cref="GameSessionBattleTests"/>; here the data has no items, so it waits.)</summary>
    [Fact]
    public void ACharacterLeftInABattleOpensInTheSameWorldWithIt()
    {
        using var scenes = new BattleScenes();
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        player.Session.New("Ser Alrik");
        player.Session.Change(s => s with { Hero = scenes.Hero(), World = LibraryRecordLayoutTests.Travelling.World! with { Seed = s.World!.Seed } });
        var before = player.Session.Current!;
        player.Session.EnterBattle(new(scenes.Rules, [new(GameSession.HeroInBattle, "You", Data.Battles.BattleSide.Party, before.Hero), BattleScenes.Enemy(1, "Bandit")], () => 0.5));
        player.Session.SaveBattle();
        player.Session.Leave();
        Assert.True(player.Session.Open("ser-alrik").Opened);
        Assert.Null(player.Session.Battle);
        Assert.Equal(before with { Battle = player.Session.Current!.Battle }, player.Session.Current);
        Assert.Equal(["player", "enemy-1"], player.Session.Current.Battle!.Fighters.Select(fighter => fighter.Id));
    }

    /// <summary>GM4's characters (version 3: with a world) open with everything kept, in no battle and never in a town; their file is kept as they are first written.</summary>
    [Fact]
    public void AVersion3CharacterOpensWithEverythingKept()
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var travelling = LibraryRecordLayoutTests.Travelling;
        var file = Statventure.Storage.SaveFile.Wrap(LibraryRecords.Read("save.game", "ser-alrik-travelling", ".rec"));
        player.Put("ser-alrik", ".dat", file);
        Assert.True(player.Session.Open("ser-alrik").Opened);
        Assert.Equal(travelling, player.Session.Current);
        Assert.Equal((null, null, null), (travelling.Battle, travelling.Towns, travelling.World!.LastRestKm));
        Assert.Equal(["ser-alrik.dat"], player.Files());
        player.Session.Change(s => s with { World = s.World!.Rested() });
        player.Session.Leave();
        Assert.Equal(travelling with { World = travelling.World.Rested() }, player.Read("ser-alrik").Value);
        Assert.Equal(file, player.Bytes("ser-alrik", ".dat.version-3"));
    }

    /// <summary>The towns with something wrong open corrected, with a line of their own in the log; a mod's goods that are gone cost nothing else.</summary>
    [Fact]
    public void TheTownsAreCorrectedAsACharacterIsOpened()
    {
        using var data = new Statventure.Packs.VirtualFileSystem([Statventure.Packs.Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        using var player = new Player(data);
        var towns = TownStateTests.Visited;
        var sound = new SaveGame { Name = "Vela", Hero = new Data.Actors.ActorSheet { Race = "human", Hp = 5, Mana = 5 }, Towns = towns };
        player.Put("vela", ".dat", Statventure.Storage.SaveFile.Write(sound));
        var log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("vela").Opened));
        Assert.Equal(sound, player.Session.Current);
        Assert.DoesNotContain(log, line => line.Contains("corrected", StringComparison.Ordinal));
        var (id, shelves) = towns.Stocks.Settlements.First();
        var broken = sound with
        {
            Name = "Hal", Towns = towns with { PotionsBrewed = -3, Stocks = towns.Stocks.With(id, shelves with { General = [new() { Item = "consumable-a-mods-lantern", Quantity = 2 }, .. shelves.General] }) },
        };
        player.Put("hal", ".dat", Statventure.Storage.SaveFile.Write(broken));
        log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("hal").Opened));
        Assert.Equal(broken with { Towns = towns with { PotionsBrewed = 0 } }, player.Session.Current);
        Assert.Equal(["Info [Session] hal: the towns' goods, recipes or counts corrected"], log.Where(line => line.Contains("corrected", StringComparison.Ordinal)));
        // Without the game's data the goods can't be told from a mod's: they stay.
        using var plain = new Player();
        plain.Put("hal", ".dat", Statventure.Storage.SaveFile.Write(broken));
        plain.Session.Open("hal");
        Assert.Equal(broken with { Towns = broken.Towns with { PotionsBrewed = 0 } }, plain.Session.Current);
    }

    /// <summary>One file of the data that can't be read, the staffs' or an armour's, costs no character: theirs stay in the pack, and only the shelves go without them.</summary>
    [Theory]
    [InlineData("weapons/staff", "weapon-forged-staff-", "weapon-forged-staff-")]
    [InlineData("armors/robe", "armor-masterwork-doctors-orders-", "armor-forged-robe-")]
    public void ACharacterOpensWhereATypeOfItemsCantBeRead(string type, string worn, string others)
    {
        using var folder = new ScratchFolder();
        var file = folder[$"data/forge/{type}.json"];
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, RecordSerializer.ToJson(WorldDataTests.Committed.Seasons["spring"]));
        using var data = new Statventure.Packs.VirtualFileSystem([Statventure.Packs.Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Statventure.Packs.Mount.Folder(folder.Root)]);
        using var player = new Player(data);
        var towns = TownStateTests.Visited;
        static IReadOnlyList<string> Shelves(TownState of) =>
        [
            .. of.Stocks.Settlements.Values.SelectMany(stock => stock.Blacksmith.Concat(stock.Tailor).Concat(stock.General).Concat(stock.Tower))
                .Concat(of.Institute!.Casters).Concat(of.Institute.Clothing).Select(ware => ware.Item),
        ];
        bool Gone(string item) => item.StartsWith(worn, StringComparison.Ordinal) || item.StartsWith(others, StringComparison.Ordinal);
        Assert.Contains(Shelves(towns), item => item.StartsWith(others, StringComparison.Ordinal));
        var theirs = Shelves(towns).First(item => item.StartsWith(worn, StringComparison.Ordinal));
        var gear = new Data.Actors.ActorGear { Items = [theirs], Equipment = type.StartsWith('w') ? new() { PrimaryHand = theirs } : new() { Armor = theirs } };
        var save = new SaveGame { Name = "Vela", Hero = new Data.Actors.ActorSheet { Race = "human", Hp = 5, Mana = 5, Gear = gear }, Towns = towns };
        player.Put("vela", ".dat", Statventure.Storage.SaveFile.Write(save));
        Assert.True(player.Session.Open("vela").Opened);
        var now = player.Session.Current!;
        Assert.Equal(save.Hero, now.Hero);
        Assert.Equal(Shelves(towns).Where(item => !Gone(item)), Shelves(now.Towns!));
    }

    /// <summary>A world with something wrong opens corrected, silently, like the hero's numbers (Q45): a line in the log, nothing written until the next save.</summary>
    [Fact]
    public void ABrokenWorldOpensCorrected()
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        var sound = LibraryRecordLayoutTests.Travelling.World!;
        var broken = new SaveGame { Name = "Ser Alrik", World = sound with { Minute = -3, TimeSpeed = 7, Entered = ["no-such-region", .. sound.Entered], Caravans = ["millhaven", .. sound.Caravans], Km = double.NaN } };
        var file = Statventure.Storage.SaveFile.Write(broken);
        player.Put("ser-alrik", ".dat", file);
        var log = GameTesting.CaptureLog(() => Assert.True(player.Session.Open("ser-alrik").Opened));
        Assert.Equal(broken with { World = sound with { Minute = 0, TimeSpeed = 1, Km = 0 } }, player.Session.Current);
        Assert.Contains("Info [Session] ser-alrik: the world corrected as the old game did", log);
        Assert.DoesNotContain(log, l => l.Contains("numbers out of range", StringComparison.Ordinal) || l.Contains("a new world", StringComparison.Ordinal));
        Assert.Equal(file, player.Bytes("ser-alrik"));
        // A character file: corrected before it is checked, so not refused.
        CharacterFile.Export(player["alrik.json"], broken);
        Assert.Equal(new ImportResult("ser-alrik-2", null), player.Session.Import(player["alrik.json"]));
        Assert.Equal(player.Session.Current, player.Read("ser-alrik-2").Value);
        Assert.Equal(0, player.Session.Current!.World!.Minute);
        // Of another kind than the record's: not a character save.
        File.WriteAllText(player["text.json"], RecordSerializer.ToJson(broken).Replace("\"timeSpeed\": 7", "\"timeSpeed\": \"7\"", StringComparison.Ordinal));
        Assert.Equal(new ImportResult(null, GameSession.NotACharacterSave), player.Session.Import(player["text.json"]));
        // What a rule can't have made is refused when it is saved.
        Assert.StartsWith("time can't run at 3", Assert.Throws<ArgumentException>(() => player.Session.Change(s => s with { World = s.World! with { TimeSpeed = 3 } })).Message);
    }

    /// <summary>A hero saved in a mod's region opens without the mod, on the ground nearest to where they were; the save isn't lost, and with the mod back they go on from there.</summary>
    [Fact]
    public void AModTakenOutDoesntCostTheSave()
    {
        using TestWorld modded = new(), plain = new();
        WorldModTests.PutOver(modded);
        using var player = new Player(modded.Data);
        player.Session.New("Ser Alrik");
        var isles = player.Session.Continent!.Region("ember-isles");
        player.Session.Change(s => s with { World = s.World!.At(player.Session.Continent, isles.ToContinent(new(400, 300))) with { Km = 12 } });
        player.Session.Leave();
        player.Start(plain.Data);
        Assert.True(player.Session.Open("ser-alrik").Opened);
        var ashore = player.Session.Current!.World!;
        Assert.Equal(WorldState.New(WorldDataTests.Continent, ashore.Seed) with
        {
            Km = 12, Region = "bloodstone-coast", Position = WorldDataTests.Continent.Region("bloodstone-coast").Record.Start, OnContinent = ashore.OnContinent, Entered = ["alder-vale", "bloodstone-coast"],
        }, ashore);
        Assert.True(player.Session.Continent!.GroundAt(ashore.Standing()).Passable);
        player.Session.Leave();
        player.Start(modded.Data);
        Assert.True(player.Session.Open("ser-alrik").Opened);
        Assert.Equal(ashore, player.Session.Current!.World);
    }

    /// <summary>Without a world in the game's data, or with one that can't be read, a character opens and none is made; one it has stays untouched.</summary>
    [Fact]
    public void WithoutAWorldToReadACharacterStillOpens()
    {
        using var broken = new TestWorld();
        broken.Write("world/regions/alder-vale", WorldDataTests.Committed.Seasons["spring"]);
        using var none = new Statventure.Packs.VirtualFileSystem([Statventure.Packs.Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var travelling = new SaveGame { Name = "Mira", World = LibraryRecordLayoutTests.Travelling.World! with { Region = "ember-isles" } };
        foreach (var data in new[] { broken.Data, none, null })
        {
            using var player = new Player(data);
            var log = GameTesting.CaptureLog(() => player.Session.New("Ser Alrik"));
            Assert.Null(player.Session.Continent);
            Assert.Equal(new SaveGame { Name = "Ser Alrik" }, player.Session.Current);
            Assert.Equal(data == broken.Data, log.Any(l => l.StartsWith("Warning [Session] the world can't be read: ", StringComparison.Ordinal)));
            player.Put("mira", ".dat", Statventure.Storage.SaveFile.Write(travelling));
            Assert.True(player.Session.Open("mira").Opened);
            Assert.Equal(travelling, player.Session.Current);
        }
    }

    /// <summary>The continent is made once, also when it is asked for while another thread still makes it.</summary>
    [Fact]
    public void TheContinentIsMadeOnce()
    {
        using var world = new TestWorld();
        using var player = new Player(world.Data);
        player.Session.PrepareWorld();
        var continent = player.Session.Continent;
        Assert.NotNull(continent);
        Assert.Same(continent, player.Session.Continent);
    }
}
