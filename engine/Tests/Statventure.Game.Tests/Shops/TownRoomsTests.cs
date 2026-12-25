using System.Globalization;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Settings;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The painted rooms behind the shops' windows (GM6 step C2; <see cref="TownRooms"/>, <see cref="RoomScene"/>): loaded when the hero is in a
/// settlement and let go when they leave it, there when a window opens, changed with the hour softly, and no fault where there are none. The
/// pictures are plain ones of the tests' own (<see cref="Painted"/>), for the game's lie in a pack the repository doesn't hold yet.
/// </summary>
[Collection("Game log")]
public class TownRoomsTests
{
    static readonly Lazy<string> Pack = new(() =>
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"statventure-rooms-{Environment.ProcessId}")).FullName;
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Directory.Delete(folder, recursive: true);
        var writer = new PackWriter();
        foreach (var room in (string[])["smithy", "armshall", "store", "emporium", "apothecary", "laboratory", "tailor"])
            foreach (var hour in (string[])["day", "dusk", "night"])
                writer.Add($"ui/images/rooms/{room}-oak-{hour}.jpg", Picture(folder, hour));
        // A family with one room of its own.
        writer.Add("ui/images/rooms/smithy-granite-day.jpg", Picture(folder, "day"));
        writer.Write(Path.Combine(folder, "rooms.pak"));
        return Path.Combine(folder, "rooms.pak");
    });

    /// <summary>A pack with a picture for every room by day (white), at dusk (red) and by night (black), and <c>smithy-granite-day</c>.</summary>
    internal static string Painted => Pack.Value;

    static byte[] Picture(string folder, string hour)
    {
        var image = new RgbaImage(32, 22);
        for (var i = 0; i < image.Pixels.Length; i += 4)
            (image.Pixels[i], image.Pixels[i + 1], image.Pixels[i + 2], image.Pixels[i + 3]) = hour switch { "day" => ((byte)255, (byte)255, (byte)255, (byte)255), "dusk" => ((byte)200, (byte)40, (byte)30, (byte)255), _ => ((byte)0, (byte)0, (byte)0, (byte)255) };
        // A picture is what its bytes say, not its name.
        ImageFile.SavePng(Path.Combine(folder, "one.png"), image);
        return File.ReadAllBytes(Path.Combine(folder, "one.png"));
    }

    static ShopWindow In(ShopPlace place, string? pack = null, double hour = 10) =>
        Settled(new ShopWindow(place: place, extra: pack ?? Painted), hour);

    static ShopWindow Settled(ShopWindow w, double hour)
    {
        w.Towns.Minutes = hour * 60;
        w.H.Frame();
        return w;
    }

    /// <summary>What stands behind the window, from the back to the front; "~" before one that is coming. A closed window isn't in the document.</summary>
    static string Behind(ShopWindow w, string prefix = "shop") => string.Join(", ", (w.Document.QuerySelector($"#{prefix}-scene")?.ElementChildren ?? []).Select(picture =>
        (picture.HasClass("is-coming") ? "~" : "") + Path.GetFileNameWithoutExtension(picture.GetAttribute("style")!.Split('\'')[1])));

    const string ByDay = "+ smithy-oak-day, + tailor-oak-day, + store-oak-day, + apothecary-oak-day";

    [Fact]
    public void TheSettlementsRoomsAreLoadedBeforeAWindowOpens()
    {
        using var w = In(ShopWindow.Millhaven);
        Assert.Equal(ByDay, w.Rooms.Since());
        // The clock within the hour, the lock and a window ask for nothing more.
        w.Towns.Minutes = 17 * 60 + 59;
        w.Towns.Busy = () => true;
        w.Towns.Busy = () => false;
        w.Open("blacksmith");
        w.Screen.Frame.Close();
        Assert.Equal("", w.Rooms.Since());
        // Another town in the same materials has the same rooms.
        w.Towns.Place = new(new("oakhollow", "verdant-reach", CastleCity: false), "Oakhollow");
        Assert.Equal("", w.Rooms.Since());
        // A castle city has its own, but for the Tailor's.
        w.Towns.Place = ShopWindow.Alderkeep;
        Assert.Equal("+ armshall-oak-day, + emporium-oak-day, + laboratory-oak-day, - smithy-oak-day, - store-oak-day, - apothecary-oak-day", w.Rooms.Since());
        // On the way there are none.
        w.Towns.Place = null;
        Assert.Equal("- tailor-oak-day, - armshall-oak-day, - emporium-oak-day, - laboratory-oak-day", w.Rooms.Since());
        Assert.Empty(w.Towns.Rooms.Kept);
    }

    /// <summary>The family is the place's (its region's, which GM4 reads); what it has no picture of is the usual one.</summary>
    [Fact]
    public void ThePlaceSaysWhatItsRoomsAreBuiltOf()
    {
        using var w = In(ShopWindow.Millhaven with { RoomFamily = "granite" });
        Assert.Equal("+ smithy-granite-day, + tailor-oak-day, + store-oak-day, + apothecary-oak-day", w.Rooms.Since());
        w.Towns.Minutes = 21 * 60;
        Assert.StartsWith("+ smithy-oak-night, ", w.Rooms.Since());
        // The same place with another family (its region's record was changed).
        w.Towns.Minutes = 24 * 60 + 10 * 60;
        w.Rooms.Since();
        w.Towns.Place = ShopWindow.Millhaven;
        Assert.Equal("+ smithy-oak-day, - smithy-granite-day", w.Rooms.Since());
    }

    /// <summary>A mod's region may name any family: one that can't be a file's name keeps nobody from the town.</summary>
    [Theory]
    [InlineData("Granite")]
    [InlineData("old oak")]
    [InlineData("../smithy")]
    [InlineData("o'ak\")")]
    [InlineData("")]
    public void AFamilyWithNoFilesNameHasTheUsualRooms(string family)
    {
        using var w = In(ShopWindow.Millhaven with { RoomFamily = family });
        Assert.Equal(ByDay, w.Rooms.Since());
    }

    [Fact]
    public void AWindowOpensWithItsRoom()
    {
        using var w = In(ShopWindow.Millhaven);
        foreach (var room in (string[])["smithy", "tailor", "store", "apothecary"])
            w.Rooms.Come($"{room}-oak-day");
        w.Open("blacksmith");
        Assert.Equal("smithy-oak-day", Behind(w));
        Assert.Equal("", Behind(w, "apothecary"));
        // The open window becomes another shop's.
        w.Open("general");
        Assert.Equal("store-oak-day", Behind(w));
        // Opened again on the same shop it stands as it stood.
        w.Open("general");
        Assert.Equal("store-oak-day", Behind(w));
        w.Screen.Frame.Close();
        Assert.Equal("", Behind(w));
        w.OpenApothecary();
        Assert.Equal("apothecary-oak-day", Behind(w, "apothecary"));
        Assert.Equal("", Behind(w));
        // It stays in memory for the next time.
        Assert.DoesNotContain("-", w.Rooms.Since().Split(", ").Select(told => told[..1]));
    }

    /// <summary>A picture that comes while its window is open covers the dark ground within a second.</summary>
    [Fact]
    public void ARoomThatComesLateComesSoftly()
    {
        using var w = In(ShopWindow.Millhaven);
        w.Open("blacksmith");
        Assert.Equal("", Behind(w));
        w.Rooms.Come("store-oak-day");
        Assert.Equal("", Behind(w));
        w.Rooms.Come("smithy-oak-day");
        Assert.Equal("~smithy-oak-day", Behind(w));
        // Another shop's that comes doesn't bring this one again.
        w.Rooms.Come("apothecary-oak-day");
        Assert.Equal("~smithy-oak-day", Behind(w));
        w.H.Wait(0.5);
        Assert.InRange(Opacity(w), 0.2, 0.8);
        w.H.Wait(0.6);
        Assert.Equal(1, Opacity(w));
        // The Tailor's isn't there yet: his window doesn't show the smithy.
        w.Open("tailor");
        Assert.Equal("", Behind(w));
    }

    static double Opacity(ShopWindow w) => w.Q("#shop-scene").ElementChildren.Last().Style!.Opacity;

    [Fact]
    public void TheHourChangesAnOpenShopsRoomSoftly()
    {
        using var w = In(ShopWindow.Millhaven, hour: 17.9);
        w.Rooms.AtOnce = true;
        w.Towns.Minutes = 21 * 60;
        w.Towns.Minutes = 17.9 * 60;
        w.Rooms.AtOnce = false;
        w.Open("general");
        w.H.Frame();
        Assert.Equal("store-oak-day", Behind(w));
        w.Rooms.Since();
        // The open shop's is asked for first; the others' of the last hour go, its own stays until it is covered.
        w.Towns.Minutes = 18 * 60;
        Assert.Equal("+ store-oak-dusk, + smithy-oak-dusk, + tailor-oak-dusk, + apothecary-oak-dusk, - smithy-oak-day, - tailor-oak-day, - apothecary-oak-day", Sorted(w.Rooms.Since()));
        w.H.Wait(2);
        Assert.Equal("store-oak-day", Behind(w));
        w.Rooms.Come("store-oak-dusk");
        Assert.Equal("store-oak-day, ~store-oak-dusk", Behind(w));
        w.H.Wait(0.5);
        Assert.InRange(Opacity(w), 0.2, 0.8);
        Assert.Equal("", w.Rooms.Since());
        w.H.Wait(0.6);
        Assert.Equal("~store-oak-dusk", Behind(w));
        Assert.Equal("- store-oak-day", w.Rooms.Since());
    }

    /// <summary>What was asked for in its order, what was let go in the shops'.</summary>
    static string Sorted(string told)
    {
        string[] shops = ["smithy", "tailor", "store", "apothecary"];
        var all = told.Split(", ");
        return string.Join(", ", all.Where(t => t[0] == '+').Concat(all.Where(t => t[0] == '-').OrderBy(t => Array.IndexOf(shops, t[2..].Split('-')[0]))));
    }

    /// <summary>"Reduce motion": the next hour's room at once, and the last hour's gone; also when it is switched on while one comes.</summary>
    [Fact]
    public void WithoutMotionTheNextHoursRoomIsThereAtOnce()
    {
        using var w = In(ShopWindow.Millhaven, hour: 17.9);
        void Reduce(bool value) => w.Document.Styles.SetEnvironment(w.Document.Styles.Environment with { ReducedMotion = value });
        Reduce(true);
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith");
        w.Rooms.Since();
        w.Towns.Minutes = 18 * 60;
        w.Rooms.Come("smithy-oak-dusk");
        Assert.Equal("smithy-oak-dusk", Behind(w));
        Assert.Contains("- smithy-oak-day", w.Rooms.Since());
        w.H.Frame();
        Assert.Equal(1, Opacity(w));

        Reduce(false);
        w.Towns.Minutes = 20 * 60;
        w.Rooms.Come("smithy-oak-night");
        w.H.Wait(0.2);
        Assert.Equal("smithy-oak-dusk, ~smithy-oak-night", Behind(w));
        Reduce(true);
        w.H.Wait(0.1);
        Assert.Equal("~smithy-oak-night", Behind(w));
        Assert.Contains("- smithy-oak-dusk", w.Rooms.Since());
    }

    /// <summary>The hour changes again before the last one's room covers the window (a long rest): each goes when the next one covers it, not before.</summary>
    [Fact]
    public void TwoHoursWithinOneFadeEndWithTheLast()
    {
        using var w = In(ShopWindow.Millhaven, hour: 17.9);
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith");
        w.Towns.Minutes = 18 * 60;
        w.Rooms.Come("smithy-oak-dusk");
        w.H.Wait(0.4);
        w.Towns.Minutes = 20 * 60;
        w.H.Wait(0.2);
        w.Rooms.Since();
        w.Rooms.Come("smithy-oak-night");
        Assert.Equal("smithy-oak-day, ~smithy-oak-dusk, ~smithy-oak-night", Behind(w));
        w.H.Wait(0.5);
        Assert.Equal("~smithy-oak-dusk, ~smithy-oak-night", Behind(w));
        Assert.Equal("- smithy-oak-day", w.Rooms.Since());
        w.H.Wait(0.6);
        Assert.Equal("~smithy-oak-night", Behind(w));
        Assert.Equal("- smithy-oak-dusk", w.Rooms.Since());
        // One that isn't there yet when its hour is over is never shown.
        w.Towns.Minutes = 24 * 60 + 5 * 60;
        w.Towns.Minutes = 24 * 60 + 6 * 60;
        w.Rooms.Come("smithy-oak-day");
        w.H.Wait(1.1);
        Assert.Equal("~smithy-oak-day", Behind(w));
        Assert.Contains("- smithy-oak-dusk", w.Rooms.Since());
        Assert.Equal(["smithy-oak-day", "apothecary-oak-day", "store-oak-day", "tailor-oak-day"], w.Towns.Rooms.Kept.Select(Path.GetFileNameWithoutExtension).OrderBy(name => name![..2] != "sm").ThenBy(name => name));
    }

    /// <summary>An hour that comes again before the one between has covered it (the clock jumps twice): its picture is there twice, and stays.</summary>
    [Fact]
    public void AnHourThatComesAgainWithinItsFadeStays()
    {
        using var w = In(ShopWindow.Millhaven, hour: 19.9);
        w.Rooms.Come("smithy-oak-dusk");
        w.Open("blacksmith");
        w.Towns.Minutes = 20 * 60;
        w.Rooms.Come("smithy-oak-night");
        w.H.Wait(0.3);
        w.Rooms.Since();
        w.Towns.Minutes = 24 * 60 + 5 * 60;
        // It was never let go, so it is there at once.
        Assert.Equal("smithy-oak-dusk, ~smithy-oak-night, ~smithy-oak-dusk", Behind(w));
        Assert.DoesNotContain("smithy", w.Rooms.Since());
        w.H.Wait(0.8);
        Assert.Equal("~smithy-oak-night, ~smithy-oak-dusk", Behind(w));
        Assert.Equal("", w.Rooms.Since());
        w.H.Wait(0.3);
        Assert.Equal("~smithy-oak-dusk", Behind(w));
        Assert.Equal("- smithy-oak-night", w.Rooms.Since());
        Assert.Contains("ui/images/rooms/smithy-oak-dusk.jpg", w.Towns.Rooms.Kept);
    }

    /// <summary>Another settlement while a shop's window is open (the map, one day): the window shuts, and opens with the room of that place.</summary>
    [Fact]
    public void AnotherSettlementShutsTheWindowAndItsRoomGoes()
    {
        using var w = In(ShopWindow.Millhaven, hour: 17.9);
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith");
        w.Towns.Minutes = 18 * 60;
        w.Rooms.Come("smithy-oak-dusk");
        w.H.Wait(0.3);
        w.Rooms.Since();
        w.Towns.Place = ShopWindow.Alderkeep with { RoomFamily = "granite" };
        Assert.False(w.Screen.IsOpen);
        Assert.Equal("", Behind(w));
        Assert.Equal(["- apothecary-oak-dusk", "- smithy-oak-day", "- smithy-oak-dusk", "- store-oak-dusk"], w.Rooms.Since().Split(", ").Where(told => told[0] == '-').Order(StringComparer.Ordinal));
        w.Rooms.Come("armshall-oak-dusk");
        w.Open("blacksmith");
        Assert.Equal("armshall-oak-dusk", Behind(w));
    }

    /// <summary>Arrived, left and arrived again before a picture is there: it is asked for anew, and the window waits for that one.</summary>
    [Fact]
    public void ArrivingAgainBeforeThePicturesAreThereAsksAnew()
    {
        using var w = In(ShopWindow.Millhaven);
        w.Towns.Place = null;
        w.Towns.Place = ShopWindow.Millhaven;
        Assert.Equal(9, w.Rooms.Since().Split(", ").Length - 3);
        w.Open("blacksmith");
        Assert.Equal("", Behind(w));
        w.Rooms.Come("smithy-oak-day");
        Assert.Equal("~smithy-oak-day", Behind(w));
        Assert.Equal(4, w.Towns.Rooms.Kept.Count);
    }

    /// <summary>The theme and the UI scale change while a room comes: it comes to its end all the same.</summary>
    [Fact]
    public void ThemeAndScaleLeaveAComingRoom()
    {
        using var w = In(ShopWindow.Millhaven, hour: 17.9);
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith");
        w.Towns.Minutes = 18 * 60;
        w.Rooms.Come("smithy-oak-dusk");
        w.H.Wait(0.3);
        w.H.Settings.Theme = GameTheme.Light;
        w.H.Wait(0.1);
        w.Document.SetViewport(960, 633);
        w.Document.SetZoom(1.5f, w.Document.PageZoom);
        w.H.Wait(0.1);
        Assert.Equal("smithy-oak-day, ~smithy-oak-dusk", Behind(w));
        Assert.InRange(Opacity(w), 0.2, 0.8);
        w.H.Wait(0.6);
        Assert.Equal("~smithy-oak-dusk", Behind(w));
        Assert.Contains("- smithy-oak-day", w.Rooms.Since());
    }

    /// <summary>A mod's sheet without the fade: the next room is there at once, and the last one goes.</summary>
    [Fact]
    public void WithoutTheFadeInTheSheetNoRoomStays()
    {
        using var w = In(ShopWindow.Millhaven, hour: 17.9);
        w.Document.AddStylesheet(".shop-room.is-coming { animation: none; }", "a mod's");
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith");
        w.Rooms.Since();
        w.Towns.Minutes = 18 * 60;
        w.Rooms.Come("smithy-oak-dusk");
        w.H.Wait(1.1);
        Assert.EndsWith("smithy-oak-dusk", Behind(w));
        Assert.DoesNotContain("day", Behind(w));
        Assert.Contains("- smithy-oak-day", w.Rooms.Since());
    }

    /// <summary>A window closed while its room changes leaves nothing behind it, and what no window needs any more goes.</summary>
    [Fact]
    public void AWindowClosedWhileItsRoomChangesLeavesNothing()
    {
        using var w = In(ShopWindow.Millhaven, hour: 17.9);
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith");
        w.Towns.Minutes = 18 * 60;
        w.Rooms.Come("smithy-oak-dusk");
        w.H.Wait(0.3);
        w.Rooms.Since();
        w.Screen.Frame.Close();
        Assert.Equal("", Behind(w));
        Assert.Equal("- smithy-oak-day", w.Rooms.Since());
        w.H.Wait(1);
        w.Open("blacksmith");
        Assert.Equal("smithy-oak-dusk", Behind(w));
        w.Screen.Frame.Close();
        // Behind a closed window nothing is put, so the hour after lets go of it.
        w.Towns.Minutes = 20 * 60;
        Assert.Contains("- smithy-oak-dusk", w.Rooms.Since());
        w.Rooms.Come("smithy-oak-night");
        w.Towns.Minutes = 24 * 60 + 10 * 60;
        Assert.Contains("- smithy-oak-night", w.Rooms.Since());
    }

    /// <summary>The log names each room as it is shown: the end-to-end run reads it there.</summary>
    [Fact]
    public void TheLogNamesTheRoom()
    {
        var log = string.Join('\n', GameTesting.CaptureLog(() =>
        {
            using var w = In(ShopWindow.Alderkeep);
            w.Rooms.Come("armshall-oak-day");
            w.Open("blacksmith");
        }));
        Assert.Contains("[Rooms] behind the window: armshall-oak-day", log, StringComparison.Ordinal);
    }

    /// <summary>Who leaves the settlement or the character leaves the rooms: the open window shuts and lets its own go too.</summary>
    [Fact]
    public void LeavingLetsTheRoomsGo()
    {
        using var w = In(ShopWindow.Millhaven);
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith");
        w.Rooms.Since();
        w.Towns.Place = null;
        Assert.False(w.Screen.IsOpen);
        Assert.Equal("", Behind(w));
        Assert.Equal("- apothecary-oak-day, - smithy-oak-day, - store-oak-day, - tailor-oak-day", string.Join(", ", w.Rooms.Since().Split(", ").Order(StringComparer.Ordinal)));
        w.Towns.Place = ShopWindow.Millhaven;
        Assert.Equal(ByDay, w.Rooms.Since());
        // Back in the town it has to come again: what was let go isn't there.
        w.Open("blacksmith");
        Assert.Equal("", Behind(w));
        w.S.Session.Leave();
        Assert.Equal(4, w.Rooms.Since().Split(", ").Count(told => told[0] == '-'));
        Assert.Empty(w.Towns.Rooms.Kept);
        // The next character stands in the town already.
        w.S.Session.New("Dame Oda");
        Assert.Equal(ByDay, w.Rooms.Since());
    }

    /// <summary>Without the pack, as the repository has it until the rooms are chosen: the windows on their dark ground, nothing asked for, nothing reported.</summary>
    [Fact]
    public void WithoutPicturesTheWindowsKeepTheirDarkGround()
    {
        var log = string.Join('\n', GameTesting.CaptureLog(() =>
        {
            using var w = Settled(new ShopWindow(place: ShopWindow.Alderkeep), 10);
            w.Open("blacksmith");
            w.H.Wait(0.2);
            Assert.True(w.Screen.IsOpen);
            Assert.Equal("", Behind(w));
            w.Towns.Minutes = 21 * 60;
            w.OpenApothecary();
            w.H.Wait(0.2);
            Assert.Equal("", Behind(w, "apothecary"));
            Assert.Empty(w.Rooms.Told);
            Assert.Empty(w.H.Reported);
        }));
        Assert.DoesNotContain("room", log, StringComparison.Ordinal);
        Assert.DoesNotContain("WARN", log, StringComparison.Ordinal);
        Assert.DoesNotContain("ERROR", log, StringComparison.Ordinal);
    }

    /// <summary>One that is there but can't be shown (damaged) leaves the dark ground and isn't asked for with every minute.</summary>
    [Fact]
    public void ADamagedPictureIsAskedForOnce()
    {
        using var w = In(ShopWindow.Millhaven);
        w.Open("blacksmith");
        w.Rooms.Since();
        w.Rooms.Come("smithy-oak-day", there: false);
        w.Towns.Minutes += 1;
        w.Towns.Place = new(new("oakhollow", "verdant-reach", CastleCity: false), "Oakhollow");
        w.Open("blacksmith");
        Assert.Equal("", Behind(w));
        Assert.Equal("", w.Rooms.Since());
    }

    /// <summary>In Dev Mode without a map: the castle city that isn't in the world, once a character is open.</summary>
    [Fact]
    public void TheMadeUpPlaceHasACastleCitysRooms()
    {
        using var w = In(ShopWindow.Millhaven);
        w.Towns.Place = null;
        w.Rooms.Since();
        w.H.Settings.DevMode = true;
        Assert.Equal("+ armshall-oak-day, + tailor-oak-day, + emporium-oak-day, + laboratory-oak-day", w.Rooms.Since());
        w.S.Session.Leave();
        Assert.Equal(4, w.Rooms.Told.Count(told => told[0] == '-'));
    }
}
