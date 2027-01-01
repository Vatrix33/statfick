using System.Reflection;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Races;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.World;
using Statventure.Game.Mods;
using Statventure.Game.Random;
using Statventure.Game.Settings;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Storage;

namespace Statventure.Game.Session;

/// <summary>Where a slot's or a damaged slot's name came from.</summary>
public enum SlotNameSource
{
    /// <summary>The slot's save.</summary>
    Save,
    /// <summary>The save can't be read; its backup's.</summary>
    Backup,
    /// <summary>Neither can be read: the slot's file name stands for it (the slot list's "damaged"; Q25: Start new's name).</summary>
    File,
}

/// <summary>A save slot as the slot list shows it.</summary>
/// <param name="Slot">The slot's name, its file <c>saves/&lt;slot&gt;.dat</c> (named from the character's name, Q1).</param>
/// <param name="Name">The character's name: the save's, else the backup's when it reads, else the slot's file name (<paramref name="NameFrom"/> says which).</param>
/// <param name="LastPlayed">When it was last written (UTC).</param>
/// <param name="Damaged">Whether its save can't be read (opening it asks the damaged-save question), whatever its backup is.</param>
/// <param name="NameFrom">Where <paramref name="Name"/> came from.</param>
public sealed record SlotInfo(string Slot, string Name, DateTimeOffset LastPlayed, bool Damaged, SlotNameSource NameFrom = SlotNameSource.Save);

/// <summary>A damaged slot's backup (Q17 of M9, Q21): missing, readable, or not readable (damaged, or unreadable here).</summary>
public enum BackupState
{
    Missing,
    Readable,
    Damaged,
}

/// <summary>What opening a slot gave: opened, or damaged with its backup's state and time (the damaged-save question).</summary>
/// <param name="Slot">The slot.</param>
/// <param name="Opened">Whether it opened (its save read).</param>
/// <param name="Backup">Damaged: its backup's state ("Use the backup" only when <see cref="BackupState.Readable"/>).</param>
/// <param name="BackupTime">Damaged: its backup file's last write time (UTC) when the file is there.</param>
/// <param name="Name">
/// The character's name: opened, the save's; damaged, the one the question names and "Start new" keeps (Q21, Q25): the
/// backup's when it reads, else the slot's file name.
/// </param>
/// <param name="NameFrom">Where <paramref name="Name"/> came from.</param>
public sealed record OpenResult(string Slot, bool Opened, BackupState Backup = BackupState.Missing, DateTimeOffset? BackupTime = null,
    string Name = "", SlotNameSource NameFrom = SlotNameSource.Save);

/// <summary>What loading a character file gave: the new slot it opened in, or the problem's words ("That file is not a valid character save", Q23).</summary>
public sealed record ImportResult(string? Slot, string? Problem);

/// <summary>
/// The save slots and the open character (Docs/Game/Foundation.md, "The program's flow"; step 5), on the engine's
/// <see cref="SaveSlots"/>: the slots listed with their characters' names, a new character made in a slot named from
/// its name (<see cref="SlotNames"/>), a slot opened or, when its save can't be read, the damaged-save question's facts
/// and its two answers that write (<see cref="UseBackup"/>, <see cref="StartNew"/>), every change saved (the engine's
/// background writer, the latest state winning), the character left (saved), character files written and loaded into a
/// new slot (Q9, Q24). An open character always has a world when the game's data has one (GM4 step B3): a new one is made for
/// a character without it and saved at once. <see cref="GameSettings.LastCharacter"/> names the slot last opened (Continue's). Every write of a
/// slot raises <see cref="SlotsChanged"/>; a write that changes the open character also <see cref="Saved"/> (the
/// autosave dot: making and loading a character too, as the old game's <c>saveCharacter</c>), after
/// <see cref="Opened"/> when it opens one. Used on the game's thread.
/// </summary>
public sealed partial class GameSession
{
    /// <summary>The old game's words for a file that isn't a character (Q23: every kind of wrong file, an old game's too).</summary>
    public const string NotACharacterSave = "That file is not a valid character save";

    readonly GameStorage _storage;
    readonly GameSettings _settings;
    readonly VirtualFileSystem? _data;
    readonly Lazy<Continent?> _continent;

    /// <summary>
    /// The session over <paramref name="storage"/>'s slots; a <see cref="GameSettings.LastCharacter"/> that names no slot
    /// there is taken as none. <paramref name="data"/> is the game's data a loaded character file is checked against (its
    /// look's parts, body and colours, and every name it holds there: G4); without it a file's checks that need the data
    /// are passed by.
    /// </summary>
    public GameSession(GameStorage storage, GameSettings settings, VirtualFileSystem? data = null)
    {
        _storage = storage;
        _settings = settings;
        _data = data;
        _continent = new(ReadContinent);
        if (settings.LastCharacter is { } last && !storage.Saves.Exists(last))
        {
            Log.Info("Session", $"the last character's slot {last} isn't there: nothing to continue");
            settings.LastCharacter = null;
        }
    }

    SaveSlots Saves => _storage.Saves;

    /// <summary>The open character's save, or null.</summary>
    public SaveGame? Current { get; private set; }

    /// <summary>The open character's slot, or null.</summary>
    public string? CurrentSlot { get; private set; }

    /// <summary>A character was opened.</summary>
    public event Action? Opened;
    /// <summary>The open character was left.</summary>
    public event Action? Closed;
    /// <summary>A change of the open character was saved to its slot (the autosave dot).</summary>
    public event Action? Saved;
    /// <summary>A slot was made, written or deleted.</summary>
    public event Action? SlotsChanged;

    /// <summary>The world's rules, from the game's data; null without it, or when its world can't be read. Made when first asked for (<see cref="PrepareWorld"/>).</summary>
    public Continent? Continent => _continent.Value;

    /// <summary>Makes the <see cref="Continent"/> on another thread, so the first character opened needn't wait for it.</summary>
    public void PrepareWorld() => _ = Task.Run(() => _continent.Value);

    /// <summary>Where a new world's weather seed comes from: the system's source (a test's own in its place).</summary>
    internal Func<ulong> WorldSeed { get; set; } = () => GameRandom.FromSystem().Seed;

    /// <summary>The slot Continue opens: <see cref="GameSettings.LastCharacter"/> while its slot is there, else null (Continue greyed, Q16b).</summary>
    public string? ContinueSlot() => _settings.LastCharacter is { } last && Saves.Exists(last) ? last : null;

    /// <summary>Every slot, the last played first (ties in their names' order).</summary>
    public IReadOnlyList<SlotInfo> Slots()
    {
        var slots = new List<SlotInfo>();
        foreach (var info in Saves.List())
        {
            var reading = Saves.Load<SaveGame>(info.Name);
            var (name, from) = NameOf(info.Name, reading);
            slots.Add(new SlotInfo(info.Name, name, new DateTimeOffset(DateTime.SpecifyKind(info.LastWrittenUtc, DateTimeKind.Utc)), !reading.Loaded, from));
        }
        return [.. slots.OrderByDescending(s => s.LastPlayed).ThenBy(s => s.Slot, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The name a new character is offered (Q2): "Character &lt;n&gt;" for the smallest n from 1 that no slot's character
    /// has (a damaged slot's by its backup) and whose slot would be free (<c>character-n</c>).
    /// </summary>
    public string NextDefaultName()
    {
        var names = Slots().Select(s => s.Name).ToHashSet(StringComparer.Ordinal);
        for (var n = 1; ; n++)
        {
            var name = $"Character {n}";
            if (!names.Contains(name) && !Saves.Exists(SlotNames.Candidate(SlotNames.Stem(name), 1)))
                return name;
        }
    }

    /// <summary>What is wrong with <paramref name="name"/> as a new character's name (the save's check: empty, longer than 80 characters, a control character), or null.</summary>
    public static string? NameProblem(string name) => SaveGame.NameProblem(name);

    /// <summary>
    /// Makes a new character named <paramref name="name"/> (kept as typed) in a new slot named from it, saves it at once,
    /// leaves the open one (saved) and opens it; gives the slot.
    /// </summary>
    /// <exception cref="ArgumentException">The name is refused (<see cref="NameProblem"/>).</exception>
    public string New(string name)
    {
        if (NameProblem(name) is { } problem)
            throw new ArgumentException(problem, nameof(name));
        var slot = FreeSlot(name);
        Leave();
        Log.Info("Session", $"a new character in {slot}");
        Make(slot, Corrected(slot, new SaveGame { Name = name }));
        return slot;
    }

    /// <summary>
    /// Opens <paramref name="slot"/>: its save read, the open character left (saved) and it opened, with a world made and saved
    /// at once when it had none (a character of GM1 to GM3); or, when its save
    /// can't be read (damaged, unreadable here, or missing beside its backup), nothing changes and the result has what the
    /// damaged-save question needs: the backup's state and time, and the name.
    /// </summary>
    public OpenResult Open(string slot)
    {
        // The open one opened again: as it is now.
        if (slot == CurrentSlot && Battle is not null)
            Write(slot, WithBattle(Current!));
        var reading = Saves.Load<SaveGame>(slot);
        var (name, from) = NameOf(slot, reading);
        if (reading.Loaded)
        {
            Leave();
            var save = Corrected(slot, reading.Value);
            // The seed is drawn once: not again when the game ends before the next save.
            if (save.World != null && reading.Value.World == null)
                Write(slot, save);
            Enter(slot, save);
            Log.Info("Session", $"opened {slot}");
            return new OpenResult(slot, true, Name: name, NameFrom: from);
        }
        var backup = reading.Backup!.State switch
        {
            SaveState.Missing => BackupState.Missing,
            SaveState.Readable => BackupState.Readable,
            _ => BackupState.Damaged,
        };
        var backupFile = new FileInfo(Saves.BackupPath(slot));
        DateTimeOffset? time = backupFile.Exists ? new DateTimeOffset(backupFile.LastWriteTimeUtc) : null;
        Log.Info("Session", $"{slot} can't be opened: its save is {reading.Save.State.ToString().ToLowerInvariant()}" +
            $"{(reading.Save.Problem is { } why ? $" ({why})" : "")}, its backup {backup.ToString().ToLowerInvariant()}");
        return new OpenResult(slot, false, backup, time, name, from);
    }

    /// <summary>The damaged slot's readable backup saved in its place (the damaged save kept aside by the engine, Q39 of M9), then opened.</summary>
    /// <exception cref="InvalidOperationException">The slot's save reads (nothing to answer), or its backup doesn't.</exception>
    public void UseBackup(string slot)
    {
        var reading = Damaged(slot);
        if (reading.Backup is not { State: SaveState.Readable } backup)
            throw new InvalidOperationException($"{slot}'s backup can't be read");
        Leave();
        Log.Info("Session", $"{slot}: its backup used");
        Make(slot, Corrected(slot, backup.Value));
    }

    /// <summary>
    /// A new character in the damaged slot, its name kept (Q21): the backup's when it reads, else the slot's file name
    /// (Q25; cut to the 80 characters a name may have), then opened; the damaged save kept aside by the engine.
    /// </summary>
    /// <exception cref="InvalidOperationException">The slot's save reads (nothing to answer).</exception>
    public void StartNew(string slot)
    {
        var reading = Damaged(slot);
        var name = NameOf(slot, reading).Name;
        if (name.Length > SaveGame.MaxNameLength)
            name = name[..SaveGame.MaxNameLength].TrimEnd('-');
        Leave();
        Log.Info("Session", $"{slot}: started new");
        Make(slot, Corrected(slot, new SaveGame { Name = name }));
    }

    /// <summary>Removes <paramref name="slot"/>'s save and backup (Q41 of M9; files kept aside stay), closing it first if it is open (not saved).</summary>
    public void Delete(string slot)
    {
        if (CurrentSlot == slot)
        {
            (Current, CurrentSlot, Battle, BattlePage) = (null, null, null, BattlePage.Empty);
            Closed?.Invoke();
        }
        Saves.Delete(slot);
        Log.Info("Session", $"deleted {slot}");
        SlotsChanged?.Invoke();
        if (_settings.LastCharacter == slot)
            _settings.LastCharacter = null;
    }

    /// <summary>Changes the open character and saves it.</summary>
    /// <exception cref="InvalidOperationException">No character is open.</exception>
    /// <exception cref="ArgumentException">The changed save is one its checks refuse (nothing changes).</exception>
    public void Change(Func<SaveGame, SaveGame> update)
    {
        if (Current is null || CurrentSlot is null)
            throw new InvalidOperationException("no character is open");
        var changed = update(Current);
        if (RecordChecks.Check(changed) is [var problem, ..])
            throw new ArgumentException(problem.Message, nameof(update));
        Current = changed;
        Write(CurrentSlot, changed);
        Saved?.Invoke();
    }

    /// <summary>Saves and leaves the open character, if one is open, a battle they are in with what its page shows.</summary>
    public void Leave()
    {
        if (Current is null || CurrentSlot is null)
            return;
        Write(CurrentSlot, WithBattle(Current));
        (Current, CurrentSlot, Battle, BattlePage) = (null, null, null, BattlePage.Empty);
        Closed?.Invoke();
    }

    /// <summary>
    /// Writes the open character to the character file <paramref name="file"/> (the save's JSON form, replacing a file
    /// there); whether it was written ("Character saved" or "Character could not be saved"). False with no character open.
    /// </summary>
    public bool Export(string file)
    {
        if (Current is null)
            return false;
        try
        {
            CharacterFile.Export(file, WithBattle(Current));
            Log.Info("Session", $"{CurrentSlot} saved to {file}");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or RecordFormatException
            or ArgumentException or NotSupportedException)
        {
            Log.Warning("Session", $"{CurrentSlot} couldn't be saved to {file}: {e.Message}");
            return false;
        }
    }

    /// <summary>
    /// Loads the character file <paramref name="file"/> into a new slot under the name it holds (a number added to the
    /// slot when taken, Q9), leaves the open character (saved) and opens it; or nothing changes and the problem's words:
    /// <see cref="NotACharacterSave"/> for any file that isn't a <c>save.game</c> this game reads (an old game's file
    /// too, Q23), with the check's problem after it when its checks refuse it.
    /// </summary>
    public ImportResult Import(string file)
    {
        SaveGame save;
        try
        {
            save = CharacterFile.Import<SaveGame>(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException or RecordFormatException
            or ArgumentException or NotSupportedException)
        {
            Log.Info("Session", $"{file} isn't a character: {e.Message}");
            return new ImportResult(null, NotACharacterSave);
        }
        save = Corrected(file, save);
        // (The battle's checks are made already. What it names and the data doesn't know does nothing in it: no reason to refuse the character.)
        if (RecordChecks.Check(save with { Battle = null }, _data, _data is null ? null : new DataKinds(_data)) is [var problem, ..])
        {
            Log.Info("Session", $"{file} refused: {problem}");
            return new ImportResult(null, $"{NotACharacterSave}: {problem.Message}");
        }
        var slot = FreeSlot(save.Name);
        Leave();
        Log.Info("Session", $"{file} loaded into {slot}");
        Make(slot, save);
        return new ImportResult(slot, null);
    }

    /// <summary>
    /// <paramref name="save"/> as the game opens it (the user's Q45: out-of-range numbers corrected silently, as the old game's
    /// <c>normalizeCharacter</c>; <see cref="SaveGame.Corrected"/>): no message, nothing refused, nothing written until the
    /// next save; a line in the log for each part that changed (<paramref name="from"/> the slot or the file). With the game's
    /// data, ranks in what a spell no longer offers go (GM7-45), a slot holding an item the hero's race can't wear is emptied
    /// too (GM3-P31), the battle is one that can go on or none (<see cref="CorrectedBattle"/>), and out of one HP and Mana are held to the sheet's
    /// maximum: a battle's may be higher (an envious demon's, a class's), so a hero in one stays as they are; and the world is corrected by
    /// the continent, or made anew where there is none (GM4-P1).
    /// </summary>
    SaveGame Corrected(string from, SaveGame save)
    {
        var corrected = save.Corrected();
        if (corrected.Hero != save.Hero)
            Log.Info("Session", $"{from}: numbers out of range corrected as the old game did");
        var offered = corrected.Hero.SpellsOrEmpty.Any(spell => spell.Ranks.Count > 0) ? corrected.Corrected(spells: Spells()) : corrected;
        if (offered.Hero != corrected.Hero)
            Log.Info("Session", $"{from}: ranks in what a spell no longer offers taken off");
        corrected = offered;
        var rules = GearRules();
        if (rules is { } gear)
        {
            var worn = corrected.Corrected(gear.Items, gear.Context);
            if (worn.Hero != corrected.Hero)
                Log.Info("Session", $"{from}: items the race can't wear taken off as the old game did");
            corrected = worn;
        }
        if (corrected.Towns != save.Towns)
            Log.Info("Session", $"{from}: the towns' goods, recipes or counts corrected");
        corrected = corrected with { Battle = CorrectedBattle(from, corrected) };
        if (rules is { } sheets && corrected.Battle is null)
        {
            var hero = ActorRules.Settle(corrected.Hero, sheets.Items.Context(sheets.Context));
            if (hero != corrected.Hero)
                Log.Info("Session", $"{from}: HP or Mana above the sheet's maximum held to it as the old game did");
            corrected = corrected with { Hero = hero };
        }
        if (Continent is not { } continent)
            return corrected;
        if (corrected.World is null)
        {
            var world = WorldState.New(continent, WorldSeed());
            Log.Info("Session", $"{from}: a new world, its weather's seed {world.Seed}");
            return corrected with { World = world };
        }
        var there = corrected.Corrected(continent: continent);
        if (there.World != corrected.World)
            Log.Info("Session", $"{from}: the world corrected as the old game did");
        return there;
    }

    Continent? ReadContinent()
    {
        try
        {
            return _data is { } data && data.Exists(WorldNames.Continent) ? new Continent(WorldTables.Load(data)) : null;
        }
        catch (DataFileException e)
        {
            Log.Warning("Session", $"the world can't be read: {e.Message}");
            return null;
        }
    }

    (ItemRules Items, SheetContext Context)? _gearRules;
    bool _gearRulesRead;

    /// <summary>The item rules and the races the gear is corrected by (read once, from the game's data; none without it, or when its items can't make rules).</summary>
    (ItemRules Items, SheetContext Context)? GearRules()
    {
        if (!_gearRulesRead && _data is { } data)
        {
            _gearRulesRead = true;
            if (ItemRules.Read(data) is { } items && Races(data) is { } races)
                _gearRules = (items, SheetContext.Plain.WithRaces(races));
        }
        return _gearRules;
    }

    SpellCatalogue? _spells;

    /// <summary>The spells the ranks are corrected by (read once, from the game's data, when a character with ranks is first opened; none without the data).</summary>
    SpellCatalogue? Spells() => _spells ??= _data is { } data ? SpellCatalogue.Read(data) : null;

    /// <summary>The data's races, or none when an entry there isn't one (the races' own load says so where they are shown).</summary>
    static IReadOnlyList<RaceEntry>? Races(VirtualFileSystem data)
    {
        try
        {
            return RaceCatalogue.Load(data);
        }
        catch (DataFileException e)
        {
            Log.Info("Session", $"the races can't be read for the gear: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// The kinds of the record entries of the game's data, by path: what a loaded character file's names are checked against
    /// (as the editor's and the mod check's lookups). Each entry asked about is read once (a model's whole record: a file's
    /// look names a body and some parts, so a few).
    /// </summary>
    sealed class DataKinds(VirtualFileSystem data) : IReferenceLookup
    {
        readonly Dictionary<string, string?> _kinds = new(StringComparer.Ordinal);

        public string? KindAt(string path)
        {
            if (_kinds.TryGetValue(path, out var known))
                return known;
            return _kinds[path] = Read(path);
        }

        string? Read(string path)
        {
            if (PackPath.Problem(path) is not null || !data.Exists(path) || !data.IsRecord(path))
                return null;
            try
            {
                return data.Load(GameMods.GameKinds, path).GetType().GetCustomAttribute<RecordAttribute>()?.Name;
            }
            catch (DataFileException)
            {
                return null;
            }
        }
    }

    /// <summary>A slot's name and where it came from: the save's, else the backup's when it reads, else the slot's file name.</summary>
    static (string Name, SlotNameSource From) NameOf(string slot, SaveSlotReading<SaveGame> reading) =>
        reading.Loaded ? (reading.Value.Name, SlotNameSource.Save)
        : reading.Backup is { State: SaveState.Readable } backup ? (backup.Value.Name, SlotNameSource.Backup)
        : (slot, SlotNameSource.File);

    /// <summary>The slot read for the damaged-save question's answers; refused when its save reads.</summary>
    SaveSlotReading<SaveGame> Damaged(string slot)
    {
        var reading = Saves.Load<SaveGame>(slot);
        if (reading.Loaded)
            throw new InvalidOperationException($"{slot}'s save reads: it opens, there is nothing to answer");
        return reading;
    }

    /// <summary>A slot made or rewritten with <paramref name="save"/> and opened (the open character already left).</summary>
    void Make(string slot, SaveGame save)
    {
        Write(slot, save);
        Enter(slot, save);
        Saved?.Invoke();
    }

    void Enter(string slot, SaveGame save)
    {
        (Current, CurrentSlot) = (save, slot);
        _settings.LastCharacter = slot;
        Opened?.Invoke();
    }

    void Write(string slot, SaveGame save)
    {
        Saves.Save(slot, save);
        SlotsChanged?.Invoke();
    }

    /// <summary>The slot for a character named <paramref name="name"/>: <see cref="SlotNames.Free"/>, a slot taken when its save or backup is there.</summary>
    string FreeSlot(string name) => SlotNames.Free(name, Saves.Exists);
}
