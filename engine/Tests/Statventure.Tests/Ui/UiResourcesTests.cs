using System.Buffers.Binary;
using System.Text;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Canvas;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Packs;
using Statventure.UI;
using Statventure.UI.Css;
using Statventure.UI.Dom;
using Statventure.UI.Style;

namespace Statventure.Tests.Ui;

/// <summary>
/// The images and SVG text a window's document reads by url (Docs/Assets.md, "UI"; S7-1, S7-4, Q25): the
/// game's callbacks first, else the document's data, a PNG or JPEG decoded and an SVG read as UTF-8 text; what isn't
/// there or doesn't decode shows nothing and is reported once; damaged data stays an error. And the
/// committed ui.pak (Q1, S7-5, S7-6).
/// </summary>
public class UiResourcesTests
{
    static byte[] Png(TempFolder folder)
    {
        var image = new RgbaImage(3, 2);
        for (var i = 0; i < image.Pixels.Length; i++)
            image.Pixels[i] = (byte)(i * 11);
        ImageFile.SavePng(folder["made.png"], image);
        return File.ReadAllBytes(folder["made.png"]);
    }

    static readonly string[] JpegKinds = ["baseline", "progressive", "grey"];

    /// <summary>One of the small JPEGs (Data/Images/make-images.py).</summary>
    static byte[] Jpeg(string kind) => File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Data", "Images", $"jpeg-{kind}.jpg"));

    /// <summary>A JPEG whose markers stand as they should, but the scan names tables that aren't there.</summary>
    static byte[] Hollow => [0xFF, 0xD8, 0xFF, 0xC0, 0, 11, 8, 0, 8, 0, 8, 1, 1, 0x11, 0, 0xFF, 0xDA, 0, 8, 1, 7, 0, 0, 63, 0, 1, 2, 3, 0xFF, 0xD9];

    sealed class Setup : IDisposable
    {
        public readonly TempFolder Folder = new();
        public readonly VirtualFileSystem Files;
        public readonly UiDocument Document = new(TestFonts.Library);
        public readonly List<string> Reports = [];
        public readonly UiResources Resources;
        public readonly byte[] PngBytes;

        public Setup()
        {
            PngBytes = Png(Folder);
            Folder.Write("data/ui/images/a.png", PngBytes);
            Folder.Write("data/ui/images/broken.png", PngBytes[..40]);
            Folder.Write("data/ui/images/jpeg.png", [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3]);
            Folder.Write("data/ui/images/neither.png", "GIF89a"u8.ToArray());
            Folder.Write("data/ui/images/cut-off.jpg", Jpeg("baseline")[..2000]);
            Folder.Write("data/ui/images/hollow.jpg", Hollow);
            foreach (var kind in JpegKinds)
                Folder.Write($"data/ui/images/{kind}.jpg", Jpeg(kind));
            Folder.Write("data/ui/images/named-as-a.png", Jpeg("baseline"));
            Folder.Write("data/ui/images/a.svg", "<svg width=\"4\" height=\"2\"></svg>");
            Folder.Write("data/ui/images/bom.svg", [0xEF, 0xBB, 0xBF, .. "<svg>ä</svg>"u8]);
            Folder.Write("data/ui/images/latin1.svg", [.. "<svg>"u8, 0xE4, .. "</svg>"u8]);
            Folder.Write("data/ui/images/record.json", RecordSerializer.ToJson(new StylesheetRecord([], [], [])));
            Files = new VirtualFileSystem([Mount.Folder(Folder["data"])]);
            Document.Files = Files;
            Resources = new UiResources(Document, Reports.Add);
        }

        public void Dispose()
        {
            Files.Dispose();
            Folder.Dispose();
        }
    }

    [Fact]
    public void APngIsDecodedFromTheDocumentsData()
    {
        using var setup = new Setup();
        var image = setup.Resources.Image("ui/images/a.png")!;
        var expected = ImageFile.Load(setup.PngBytes);
        Assert.Equal((3, 2), (image.Width, image.Height));
        Assert.Equal(expected.Pixels, image.Pixels);
        Assert.Equal(Enumerable.Range(0, 24).Select(i => (byte)(i * 11)), image.Pixels);
        Assert.Empty(setup.Reports);
    }

    /// <summary>
    /// The JPEGs the engine reads, by what is in them and not by their name: the disc is sand-coloured, the bar red, and the grey one is
    /// grey. (That they look as in Chromium: the fixture image-jpeg, ImageScalingPaintReferenceTests.)
    /// </summary>
    [Theory]
    [InlineData("baseline")]
    [InlineData("progressive")]
    [InlineData("grey")]
    [InlineData("named-as-a")]
    public void AJpegIsDecodedFromTheDocumentsData(string kind)
    {
        using var setup = new Setup();
        var image = setup.Resources.Image($"ui/images/{kind}.{(kind == "named-as-a" ? "png" : "jpg")}")!;
        Assert.Equal((97, 66), (image.Width, image.Height));
        void Near((int R, int G, int B) wanted, int x, int y)
        {
            var (r, g, b, a) = image[x, y];
            Assert.True(Math.Abs(r - wanted.R) <= 6 && Math.Abs(g - wanted.G) <= 6 && Math.Abs(b - wanted.B) <= 6 && a == 255, $"{kind} at {x}, {y}: {r}, {g}, {b}, {a}");
        }
        Near(kind == "grey" ? (207, 207, 207) : (236, 206, 140), 29, 33);
        Near(kind == "grey" ? (90, 90, 90) : (190, 48, 40), 69, 33);
        Assert.Empty(setup.Reports);
    }

    static byte[] Exif(bool little, int orientation, int type = 3, int entries = 2)
    {
        byte[] U16(int v) => little ? [(byte)v, (byte)(v >> 8)] : [(byte)(v >> 8), (byte)v];
        byte[] U32(int v) => little ? [.. U16(v & 0xFFFF), .. U16(v >> 16)] : [.. U16(v >> 16), .. U16(v & 0xFFFF)];
        // Two entries: the width (0x0100) and the orientation (0x0112).
        byte[] tiff = [.. little ? "II"u8 : "MM"u8, .. U16(42), .. U32(8), .. U16(entries), .. U16(0x0100), .. U16(3), .. U32(1), .. U16(6), 0, 0, .. U16(0x0112), .. U16(type), .. U32(1), .. U16(orientation), 0, 0, .. U32(0)];
        return Segment(0xE1, [.. "Exif\0\0"u8, .. tiff]);
    }

    static byte[] Segment(byte marker, byte[] content) => [0xFF, marker, (byte)((content.Length + 2) >> 8), (byte)(content.Length + 2), .. content];

    /// <summary>A small JPEG with a segment put in right after its first two bytes.</summary>
    static byte[] With(byte[] segment, byte[]? file = null) => [0xFF, 0xD8, .. segment, .. (file ?? Jpeg("baseline"))[2..]];

    /// <summary>The small JPEG with a byte of its frame's header changed: 0 the bits, 5 the number of colours.</summary>
    static byte[] Frame(int at, byte value, byte marker = 0xC0)
    {
        var bytes = Jpeg("baseline");
        var header = bytes.AsSpan().IndexOf((ReadOnlySpan<byte>)[0xFF, 0xC0]);
        bytes[header + 1] = marker;
        if (at >= 0)
            bytes[header + 4 + at] = value;
        return bytes;
    }

    public static TheoryData<string, byte[], string?> Jpegs => new()
    {
        { "as it is", Jpeg("baseline"), null },
        { "not turned, little-endian", With(Exif(true, 1)), null },
        { "not turned, big-endian", With(Exif(false, 1)), null },
        { "an orientation that is none", With(Exif(true, 9)), null },
        { "an orientation that is no number", With(Exif(true, 6, type: 2)), null },
        { "turned, little-endian", With(Exif(true, 6)), "is a JPEG to be turned by its EXIF orientation (6), which the engine doesn't do" },
        { "turned, big-endian", With(Exif(false, 8)), "is a JPEG to be turned by its EXIF orientation (8), which the engine doesn't do" },
        { "mirrored", With(Exif(false, 2)), "is a JPEG to be turned by its EXIF orientation (2), which the engine doesn't do" },
        { "an APP1 that isn't EXIF", With(Segment(0xE1, "http://ns.adobe.com/xap/1.0/\0<x/>"u8.ToArray())), null },
        { "EXIF cut short", With(Segment(0xE1, "Exif\0\0II*\0"u8.ToArray())), null },
        { "EXIF whose directory lies outside", With(Segment(0xE1, [.. "Exif\0\0II*\0"u8, 0xFF, 0xFF, 0xFF, 0x7F])), null },
        // Two bytes further the last places of a 32-bit number begin again at 0.
        { "EXIF whose directory lies at the end of all numbers", With(Segment(0xE1, [.. "Exif\0\0II*\0"u8, 0xFF, 0xFF, 0xFF, 0xFF])), null },
        { "EXIF whose directory lies just before it", With(Segment(0xE1, [.. "Exif\0\0MM\0*"u8, 0xFF, 0xFF, 0xFF, 0xFE])), null },
        { "filled up with 0xFF before a marker", [0xFF, 0xD8, 0xFF, 0xFF, .. Jpeg("baseline")[2..]], null },
        { "something after the end", [.. Jpeg("baseline"), 1, 2, 3], null },
        { "extended", Frame(-1, 0, 0xC1), null },
        { "lossless", Frame(-1, 0, 0xC3), "is a JPEG of a kind the engine doesn't read (SOF3)" },
        { "arithmetic", Frame(-1, 0, 0xC9), "is a JPEG of a kind the engine doesn't read (SOF9)" },
        { "12 bits", Frame(0, 12), "is a JPEG of 12 bits, not 8" },
        { "four inks", Frame(5, 4), "is a JPEG of 4 colours (a picture for print?), not one or three" },
        { "without its end", Jpeg("baseline")[..^2], "is a JPEG that is cut off" },
        { "the progressive one, half of it", Jpeg("progressive")[..1200], "is a JPEG that is cut off" },
        { "within a segment", Jpeg("baseline")[..60], "is a JPEG that is cut off" },
        { "within a segment's length", Jpeg("baseline")[..5], "is a JPEG that is cut off" },
        { "after its first two bytes", [0xFF, 0xD8, 0xFF], "is a JPEG that is cut off" },
        { "no picture in it", [0xFF, 0xD8, 0xFF, 0xD9], "is a damaged JPEG" },
        { "a scan of no picture", [0xFF, 0xD8, .. Hollow[15..]], "is a damaged JPEG" },
        { "a picture without a scan", [.. Hollow[..15], 0xFF, 0xD9], "is a damaged JPEG" },
        { "a restart outside a scan", [0xFF, 0xD8, 0xFF, 0xD3, .. Jpeg("baseline")[2..]], "is a damaged JPEG" },
        { "a marker without a segment", [0xFF, 0xD8, 0xFF, 0x01, .. Jpeg("baseline")[2..]], "is a damaged JPEG" },
        { "a restart within its scan", [.. Jpeg("baseline")[..^400], 0xFF, 0xD0, .. Jpeg("baseline")[^400..]], null },
        { "more EXIF entries promised than there are", With(Exif(true, 9, entries: 9)), null },
        { "no marker where one belongs", [0xFF, 0xD8, .. Segment(0xE0, [1, 2]), 7, .. Jpeg("baseline")[2..]], "is a damaged JPEG" },
        { "a segment shorter than its length", [0xFF, 0xD8, 0xFF, 0xE0, 0, 1, .. Jpeg("baseline")[2..]], "is a damaged JPEG" },
        { "a frame without its header", [0xFF, 0xD8, .. Segment(0xC0, [8, 0])], "is a damaged JPEG" },
        { "two frames", With(Segment(0xC0, [8, 0, 8, 0, 8, 1, 1, 0x11, 0])), "is a damaged JPEG" },
        { "a frame after the scans", [0xFF, 0xD8, .. Hollow[15..^2], .. Hollow[2..15], 0xFF, 0xD9], "is a damaged JPEG" },
    };

    /// <summary>What the engine would show otherwise than Chromium is found before it is decoded; nothing else is.</summary>
    [Theory]
    [MemberData(nameof(Jpegs))]
    public void AJpegIsLookedAtBeforeItIsDecoded(string what, byte[] file, string? problem)
    {
        Assert.True(JpegFile.Is(file));
        var found = JpegFile.Problem(file, out var size);
        Assert.True(problem == found, $"{what}: {found}");
        // What is let through decodes, in the size its header names.
        if (problem is null)
            Assert.Equal((97, 66, 97, 66), (size.Width, size.Height, ImageFile.Load(file).Width, ImageFile.Load(file).Height));
    }

    /// <summary>Each scan goes over the whole picture: a small file of thousands would keep the thread that decodes it for minutes, and the game from closing.</summary>
    [Theory]
    [InlineData("baseline", 3, null)]
    [InlineData("baseline", 4, "is a JPEG of more than 3 scans")]
    [InlineData("grey", 1, null)]
    [InlineData("grey", 2, "is a JPEG of more than 1 scan")]
    [InlineData("progressive", 100, null)]
    [InlineData("progressive", 101, "is a JPEG of more than 100 scans")]
    public void AJpegHasOnlySoManyScans(string kind, int scans, string? problem) => Assert.Equal(problem, JpegFile.Problem(Scans(Jpeg(kind), scans), out _));

    /// <summary>The file with its last scan repeated until it has so many.</summary>
    static byte[] Scans(byte[] file, int wanted)
    {
        ReadOnlySpan<byte> begin = [0xFF, 0xDA];
        var last = file.AsSpan().LastIndexOf(begin);
        var there = 0;
        for (var at = 0; file.AsSpan(at).IndexOf(begin) is >= 0 and var next; at += next + 2)
            there++;
        return [.. file[..^2], .. Enumerable.Repeat(file[last..^2], wanted - there).SelectMany(scan => scan), 0xFF, 0xD9];
    }

    /// <summary>
    /// Whatever a file from a stranger holds: cut off at every length, and three thousand times with a few bytes changed, most of them where the
    /// headers are. Nothing is thrown, and there is a picture or one line that says why not.
    /// </summary>
    [Theory]
    [InlineData("baseline")]
    [InlineData("progressive")]
    [InlineData("grey")]
    public void NoJpegBreaksTheReader(string kind)
    {
        using var setup = new Setup();
        var file = With(Exif(true, 1), Jpeg(kind));
        var random = new Random(kind.Length);
        var (shown, refused) = (0, 0);
        void Look(byte[] bytes)
        {
            const string url = "ui/images/a-strangers.jpg";
            setup.Folder.Write("data/" + url, bytes);
            setup.Files.Reload();
            var reports = new List<string>();
            var image = new UiResources(setup.Document, reports.Add).Image(url);
            Assert.Equal(image is null ? 1 : 0, reports.Count);
            _ = image is null ? refused++ : shown++;
        }
        for (var length = 0; length < file.Length; length += 1 + length / 100)
            Look(file[..length]);
        Assert.Equal(0, shown);
        for (var i = 0; i < 3000; i++)
        {
            var changed = (byte[])file.Clone();
            for (var n = random.Next(1, 8); n > 0; n--)
                changed[random.Next(random.Next(4) == 0 ? file.Length : 300)] = random.Next(4) switch { 0 => 0xFF, 1 => 0, _ => (byte)random.Next(256) };
            Look(changed);
        }
        // Both kinds came up, or it tests nothing.
        Assert.True(shown > 100 && refused > 100, $"{shown} shown, {refused} refused");
    }

    /// <summary>The largest images that are read, and the smallest that aren't: by the size a file names, before anything is made of it.</summary>
    [Theory]
    [InlineData(4096, 4096, true)]
    [InlineData(4096, 4097, false)]
    [InlineData(16384, 1024, true)]
    [InlineData(16385, 1, false)]
    [InlineData(1, 16385, false)]
    [InlineData(65535, 65535, false)]
    public void ASizeThatLiesIsNoMemory(int width, int height, bool read)
    {
        using var setup = new Setup();
        var jpeg = Jpeg("grey");
        var frame = jpeg.AsSpan().IndexOf((ReadOnlySpan<byte>)[0xFF, 0xC0]);
        BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(frame + 5), (ushort)height);
        BinaryPrimitives.WriteUInt16BigEndian(jpeg.AsSpan(frame + 7), (ushort)width);
        var png = (byte[])setup.PngBytes.Clone();
        BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(20), height);
        setup.Folder.Write("data/ui/images/lies.jpg", jpeg);
        setup.Folder.Write("data/ui/images/lies.png", png);
        setup.Files.Reload();
        foreach (var name in (string[])["lies.jpg", "lies.png"])
        {
            var image = setup.Resources.Image($"ui/images/{name}");
            var report = setup.Reports.LastOrDefault() ?? "";
            var tooLarge = $"'ui/images/{name}' is {width} × {height} pixels, more than the engine shows (16384 on a side, 16 million in all): it shows nothing";
            // What it holds is too little for the size it names: a decoder may make something of it or not.
            Assert.True(read ? report != tooLarge : image is null && report == tooLarge, $"{name}: {report}");
        }
    }

    [Fact]
    public void AnSvgIsReadAsUtf8Text()
    {
        using var setup = new Setup();
        Assert.Equal("<svg width=\"4\" height=\"2\"></svg>", setup.Resources.Text("ui/images/a.svg"));
        Assert.Equal("<svg>ä</svg>", setup.Resources.Text("ui/images/bom.svg"));
        // An SVG isn't an image to decode: the painter draws it from its text.
        Assert.Null(setup.Resources.Image("ui/images/a.svg"));
        Assert.Null(setup.Resources.Image("data:image/svg+xml,%3Csvg%3E%3C/svg%3E"));
        Assert.Empty(setup.Reports);
    }

    [Fact]
    public void TheGamesCallbacksComeFirst()
    {
        using var setup = new Setup();
        var given = new RgbaImage(1, 1);
        setup.Resources.LoadImage = url => url is "ui/images/a.png" or "game:cursor" ? given : null;
        setup.Resources.LoadText = url => url == "ui/images/a.svg" ? "given" : null;
        Assert.Same(given, setup.Resources.Image("ui/images/a.png"));
        Assert.Same(given, setup.Resources.Image("game:cursor"));
        Assert.Equal("given", setup.Resources.Text("ui/images/a.svg"));
        // Nothing given: the data.
        Assert.Equal("<svg>ä</svg>", setup.Resources.Text("ui/images/bom.svg"));
        setup.Folder.Write("data/ui/images/b.png", setup.PngBytes);
        setup.Files.Reload();
        Assert.Equal(3, setup.Resources.Image("ui/images/b.png")!.Width);
        // Without data only the callbacks.
        var bare = new UiResources(new UiDocument(TestFonts.Library), setup.Reports.Add) { LoadImage = _ => given };
        Assert.Same(given, bare.Image("anything"));
        Assert.Null(new UiResources(new UiDocument(TestFonts.Library), setup.Reports.Add).Image("ui/images/a.png"));
        Assert.Null(new UiResources(new UiDocument(TestFonts.Library), setup.Reports.Add).Text("ui/images/a.svg"));
        Assert.Empty(setup.Reports);
    }

    public static TheoryData<string, bool, string> Unusable => new()
    {
        { "ui/images/gone.png", false, "'ui/images/gone.png' isn't in the game's data: it shows nothing" },
        { "ui/images/broken.png", false, "'ui/images/broken.png' doesn't decode as a PNG image: it shows nothing" },
        { "ui/images/neither.png", false, "'ui/images/neither.png' isn't a PNG or JPEG image: it shows nothing" },
        { "ui/images/jpeg.png", false, "'ui/images/jpeg.png' is a JPEG that is cut off: it shows nothing" },
        { "ui/images/cut-off.jpg", false, "'ui/images/cut-off.jpg' is a JPEG that is cut off: it shows nothing" },
        { "ui/images/hollow.jpg", false, "'ui/images/hollow.jpg' doesn't decode as a JPEG image: it shows nothing" },
        { "ui/images/a.svg.png", false, "'ui/images/a.svg.png' isn't in the game's data: it shows nothing" },
        { "ui/images/record", false, "'ui/images/record' is a record, not a file: it shows nothing" },
        { "../images/a.png", false, "'../images/a.png' isn't a data path (the name '..' ends in a dot): it shows nothing" },
        { "objects/Race-Elf.png", false, "'objects/Race-Elf.png' isn't a data path ('R' isn't allowed" },
        { "data:image/png;base64,AA==", false, "'data:image/png;base64,AA==' is a data: url of a kind the engine doesn't decode (only SVG): it shows nothing" },
        { "ui/images/gone.svg", true, "'ui/images/gone.svg' isn't in the game's data: it shows nothing" },
        { "ui/images/latin1.svg", true, "'ui/images/latin1.svg' isn't UTF-8 text: it shows nothing" },
        { "ui/images/record", true, "'ui/images/record' is a record, not a file: it shows nothing" },
    };

    [Theory]
    [MemberData(nameof(Unusable))]
    public void WhatCantBeShownIsReportedOnce(string url, bool text, string report)
    {
        using var setup = new Setup();
        for (var i = 0; i < 3; i++)
            Assert.Null(text ? setup.Resources.Text(url) : setup.Resources.Image(url));
        var line = Assert.Single(setup.Reports);
        Assert.StartsWith(report, line);
    }

    [Fact]
    public void DamagedDataIsAnError()
    {
        using var folder = new TempFolder();
        var png = Png(folder);
        var writer = new PackWriter();
        writer.Add("ui/images/a.png", png);
        writer.Write(folder["ui.pak"]);
        using (var pack = PackFile.Open(folder["ui.pak"]))
        {
            var bytes = File.ReadAllBytes(folder["ui.pak"]);
            bytes[pack.Entries[0].Offset + pack.Entries[0].StoredLength / 2] ^= 0x10;
            File.WriteAllBytes(folder["damaged.pak"], bytes);
        }
        using var files = new VirtualFileSystem([Mount.Pack(folder["damaged.pak"])]);
        var reports = new List<string>();
        var resources = new UiResources(new UiDocument(TestFonts.Library) { Files = files }, reports.Add);
        Assert.Equal("ui/images/a.png", Assert.Throws<DataFileException>(() => resources.Image("ui/images/a.png")).Entry);
        Assert.Empty(reports);
    }

    // ---------- The committed ui.pak ----------

    static string CommittedPack => Path.Combine(TestPaths.Packs, "ui.pak");

    /// <summary>The pack's files and the old game's files they are (S7-5, S7-6).</summary>
    public static readonly (string Path, string File)[] Contents =
    [
        ("ui/fonts/lato-bold.ttf", "Lato-Bold.ttf"),
        ("ui/fonts/lato-ofl.txt", "Lato-OFL.txt"),
        ("ui/fonts/lato-regular.ttf", "Lato-Regular.ttf"),
        ("ui/fonts/lato-semibold.ttf", "Lato-Semibold.ttf"),
        ("ui/fonts/stix-ofl.txt", "STIX-OFL.txt"),
        ("ui/fonts/stixtwotext-italic.otf", "STIXTwoText-Italic.otf"),
        ("ui/fonts/stixtwotext-regular.otf", "STIXTwoText-Regular.otf"),
    ];

    /// <summary>The port's stylesheets in the pack (GM1-P8): each compiled from engine/Assets/UI/styles/&lt;name&gt;.css (GM1 step 8's document, dialogs and controls beside step 1a's game; step 10's picker, settings and slots; step 9's start, sheet, menu and about; GM3 step 15's inventory, step 17's catalogue; GM5 step C2's battle; GM6 step B2's shop, step B4's apothecary).</summary>
    public static readonly string[] Stylesheets = ["about", "apothecary", "battle", "catalogue", "controls", "dialogs", "document", "game", "inventory", "maker", "map", "menu", "picker", "races", "settings", "sheet", "shop", "shop-rooms", "slots", "start"];

    static string StylesheetSource(string name) => Path.Combine(TestPaths.Packs, "..", "UI", "styles", name + ".css");

    /// <summary>The pictures of a folder of engine/Assets/UI, which are in the pack at ui/ as they are (the game's tests hold what they show): the race emblems (GM2 step 10, two sizes more for the map's hero in GM4 step C2) and the map's gauntlets (GM4 step C2).</summary>
    static IReadOnlyList<string> Pictures(string folder) => [.. Directory.GetFiles(Path.Combine(TestPaths.Packs, "..", "UI", folder), "*.png").Select(f => $"{folder}/{Path.GetFileName(f)}").Order(StringComparer.Ordinal)];

    [Fact]
    public void TheCommittedPackHoldsTheOldGamesFiveFontsTheirLicencesAndThePortsStylesheets()
    {
        using var pack = PackFile.Open(CommittedPack);
        var (emblems, cursors) = (Pictures("emblems"), Pictures("cursors"));
        Assert.Equal((108, 6), (emblems.Count, cursors.Count));
        Assert.Equal(Contents.Select(c => (c.Path, false)).Concat(Stylesheets.Select(s => ($"ui/styles/{s}", true))).Concat(emblems.Concat(cursors).Select(e => ($"ui/{e}", false))).Order(),
            pack.Entries.Select(e => (e.Path, e.IsRecord)).Order());
        foreach (var picture in emblems.Concat(cursors))
            Assert.Equal(File.ReadAllBytes(Path.Combine(TestPaths.Packs, "..", "UI", picture)), pack.Read(pack.Find($"ui/{picture}")!));
        foreach (var (path, file) in Contents)
        {
            var content = pack.Read(pack.Find(path)!);
            Assert.Equal(File.ReadAllBytes(Path.Combine(TestPaths.OldGame, "objects", "fonts", file)), content);
            // The tests' own copies are the same files.
            Assert.Equal(File.ReadAllBytes(GameStylesheets.FontFile(file)), content);
        }
        // The licences are text the dump shows (S3-2).
        Assert.Contains("SIL Open Font License", Encoding.UTF8.GetString(pack.Read(pack.Find("ui/fonts/lato-ofl.txt")!)));
        Assert.Contains("\"text\"", PackDump.ToText(pack, RecordTypes.Engine));
    }

    /// <summary>Packing the committed pack's extraction again gives the same bytes reusing its entries, and the same entries compressed afresh.</summary>
    [Fact]
    public void TheCommittedPackRepacksToTheSameBytes()
    {
        using var folder = new TempFolder();
        using var committed = PackFile.Open(CommittedPack);
        committed.ExtractTo(folder["extracted"]);
        var reused = new PackWriter();
        reused.AddFolder(folder["extracted"]);
        using (var output = new MemoryStream())
        {
            reused.WriteTo(output, committed);
            Assert.Equal(File.ReadAllBytes(CommittedPack), output.ToArray());
        }
        var fresh = new PackWriter();
        fresh.AddFolder(folder["extracted"]);
        fresh.Write(folder["fresh.pak"]);
        using var again = PackFile.Open(folder["fresh.pak"]);
        Assert.Equal(committed.Entries.Select(e => (e.Path, e.IsRecord, e.ContentLength, e.HashHex)), again.Entries.Select(e => (e.Path, e.IsRecord, e.ContentLength, e.HashHex)));
    }

    /// <summary>
    /// The port's stylesheet (GM1 step 1a): <c>ui/styles/game</c> loads from the committed pack and is the compile of the
    /// committed source, engine/Assets/UI/styles/game.css, byte for byte in its record and part for part as a sheet
    /// (Tools/Scripts/make-ui-pack.sh made the pack from it; run it again when the source changes).
    /// </summary>
    [Fact]
    public void ThePortsStylesheetLoadsFromThePackAndIsItsSourcesCompile()
    {
        using var files = new VirtualFileSystem([Mount.Pack(CommittedPack)]);
        foreach (var name in Stylesheets)
        {
            var loaded = Stylesheet.Load(files, $"ui/styles/{name}");
            var compiled = Stylesheet.Compile(File.ReadAllText(StylesheetSource(name)), path => files.Exists(path));
            Assert.Empty(compiled.Problems);
            Assert.Equal(RecordSerializer.ToBinary(compiled.Record), RecordSerializer.ToBinary(files.Load<StylesheetRecord>($"ui/styles/{name}")));
            Assert.Equal(StylesheetText.Of(Stylesheet.FromRecord(compiled.Record)), StylesheetText.Of(loaded));
        }
    }

    /// <summary>The game sheet's source is today's old stylesheet with its five @font-face urls as ui.pak's data paths (when it was made: the port's own file since).</summary>
    [Fact]
    public void TheGameSheetsSourceStartedAsTheOldGamesStylesheet()
    {
        var source = File.ReadAllText(StylesheetSource("game"));
        foreach (var (url, path, _) in GameStylesheets.Fonts)
        {
            Assert.DoesNotContain(url, source);
            Assert.Single(source.Split($"url(\"{path}\")").Skip(1));
        }
        Assert.Contains("@property --exotic-tone", source);
    }
}

/// <summary>A window's host reads its document's images and SVG text through <see cref="UiResources"/> (a real window, hidden: skipped without a display).</summary>
[Collection("GPU")]
public class UiHostResourceTests(GpuFixture gpu)
{
    static bool HasDisplay => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"));

    [Fact]
    public void TheHostReadsImagesAndSvgTextFromTheDocumentsData()
    {
        if (!HasDisplay)
            return;
        using var folder = new TempFolder();
        var image = new RgbaImage(5, 4);
        ImageFile.SavePng(folder["data/ui/images/a.png"], image);
        folder.Write("data/ui/images/b.svg", "<svg width=\"8\" height=\"6\"></svg>");
        using var files = new VirtualFileSystem([Mount.Folder(folder["data"])]);
        var document = new UiDocument(TestFonts.Library) { Files = files };
        using var window = Statventure.Platform.Window.Create(new Statventure.Platform.WindowOptions { Title = "Statventure UI resources test", Width = 64, Height = 48, Visible = false });
        using var host = new UiHost(window, gpu.Device, document);
        Assert.Equal(new System.Numerics.Vector2(5, 4), document.Layout.Context.ImageSize!("ui/images/a.png"));
        Assert.Null(document.Layout.Context.ImageSize!("ui/images/gone.png"));
        Assert.Equal("<svg width=\"8\" height=\"6\"></svg>", host.Painter.TextResource!("ui/images/b.svg"));
        // The game's callbacks come first.
        host.LoadImage = url => url == "game:cursor" ? new RgbaImage(2, 2) : null;
        host.LoadText = url => url == "ui/images/c.svg" ? "<svg/>" : null;
        Assert.Equal(new System.Numerics.Vector2(2, 2), document.Layout.Context.ImageSize!("game:cursor"));
        Assert.Equal("<svg/>", host.Painter.TextResource!("ui/images/c.svg"));
        Assert.NotNull(host.LoadImage);
        Assert.NotNull(host.LoadText);
    }

    /// <summary>A picture loaded beside the frame is the one the window lays out and draws: its file isn't read again (here it is gone).</summary>
    [Fact]
    public void TheHostDrawsAPictureLoadedBesideTheFrame()
    {
        if (!HasDisplay)
            return;
        using var folder = new TempFolder();
        var image = new RgbaImage(64, 48);
        for (var i = 0; i < image.Pixels.Length; i += 4)
            (image.Pixels[i], image.Pixels[i + 1], image.Pixels[i + 3]) = (200, 40, 255);
        var file = folder["data/ui/images/large.png"];
        ImageFile.SavePng(file, image);
        using var files = new VirtualFileSystem([Mount.Folder(folder["data"])]);
        var document = new UiDocument(TestFonts.Library) { Files = files };
        using var window = Statventure.Platform.Window.Create(new Statventure.Platform.WindowOptions { Title = "Statventure UI pictures test", Width = 64, Height = 48, Visible = false });
        using var host = new UiHost(window, gpu.Device, document);
        var there = false;
        host.Pictures.Load("ui/images/large.png", answer => there = answer);
        var time = 0.0;
        for (var watch = System.Diagnostics.Stopwatch.StartNew(); !there && watch.Elapsed.TotalSeconds < 60; Thread.Sleep(1))
            document.Update(time += 1 / 60.0);
        Assert.True(there);
        File.Delete(file);
        Assert.Equal(new System.Numerics.Vector2(64, 48), document.Layout.Context.ImageSize!("ui/images/large.png"));
        document.AddStylesheet("body { margin: 0; background: url('ui/images/large.png'); }");
        document.Update(time += 1 / 60.0);
        using var target = Statventure.Graphics.GpuImage.CreateRenderTarget(gpu.Device, 64, 48);
        var frame = gpu.Device.BeginFrame();
        host.Render(frame, target);
        gpu.Device.EndFrame(frame);
        gpu.Device.WaitIdle();
        Assert.Equal((200, 40, 0, 255), new RgbaImage(64, 48, target.ReadPixels())[20, 20]);
    }
}
