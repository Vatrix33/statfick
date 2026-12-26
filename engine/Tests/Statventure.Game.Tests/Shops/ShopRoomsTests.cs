using Statventure.Game.Data.Shops;
using Statventure.Imaging;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;
using Statventure.UI;

namespace Statventure.Game.Tests;

/// <summary>Which painted room stands behind which shop, in what materials and light (GM6 step C2; <see cref="ShopRooms"/>).</summary>
public class ShopRoomsTests
{
    /// <summary>The old game's hours at each of their borders, on any day; dawn in dusk's light (GM6-15).</summary>
    [Theory]
    [InlineData(0, 0, RoomHour.Night)]
    [InlineData(4, 59, RoomHour.Night)]
    [InlineData(5, 0, RoomHour.Dusk)]
    [InlineData(5, 59, RoomHour.Dusk)]
    [InlineData(6, 0, RoomHour.Day)]
    [InlineData(17, 59, RoomHour.Day)]
    [InlineData(18, 0, RoomHour.Dusk)]
    [InlineData(19, 59, RoomHour.Dusk)]
    [InlineData(20, 0, RoomHour.Night)]
    [InlineData(23, 59, RoomHour.Night)]
    public void TheLightGoesByTheClock(int hour, int minute, RoomHour light)
    {
        foreach (var day in new[] { 0, 1, 41 })
            Assert.Equal(light, ShopRooms.HourOf(day * 1440 + hour * 60 + minute));
        // The clock may stand between two minutes, and the last of an hour is still that hour's.
        Assert.Equal(light, ShopRooms.HourOf(hour * 60 + minute + 0.99));
    }

    [Theory]
    [InlineData(ShopKind.Blacksmith, "smithy", "armshall")]
    [InlineData(ShopKind.General, "store", "emporium")]
    [InlineData(ShopKind.Apothecary, "apothecary", "laboratory")]
    [InlineData(ShopKind.Tailor, "tailor", "tailor")]
    public void ACastleCityHasGranderRooms(ShopKind shop, string town, string castle)
    {
        Assert.Equal((town, castle), (ShopRooms.RoomOf(shop, castleCity: false), ShopRooms.RoomOf(shop, castleCity: true)));
        Assert.Equal($"ui/images/rooms/{town}-oak-day.jpg", ShopRooms.PictureOf(shop, false, "oak", 600, _ => true));
        Assert.Equal($"ui/images/rooms/{castle}-sandstone-night.jpg", ShopRooms.PictureOf(shop, true, "sandstone", 1300, _ => true));
        Assert.Equal($"ui/images/rooms/{castle}-granite-dusk.jpg", ShopRooms.PictureOf(shop, true, "granite", 330, _ => true));
    }

    /// <summary>A family without this picture shows the usual one of the same room and hour; without that there is none.</summary>
    [Fact]
    public void WhatAFamilyHasNoPictureOfIsTheUsualOne()
    {
        string? Shown(string family, params string[] there) => ShopRooms.PictureOf(ShopKind.Blacksmith, true, family, 600, path => there.Contains(path));
        const string own = "ui/images/rooms/armshall-granite-day.jpg", usual = "ui/images/rooms/armshall-oak-day.jpg";
        Assert.Equal(own, Shown("granite", own, usual));
        Assert.Equal(own, Shown("granite", own));
        Assert.Equal(usual, Shown("granite", usual, "ui/images/rooms/armshall-granite-night.jpg", "ui/images/rooms/smithy-granite-day.jpg"));
        Assert.Equal(usual, Shown("", usual));
        Assert.Null(Shown("granite", "ui/images/rooms/smithy-oak-day.jpg", "ui/images/rooms/armshall-oak-night.jpg"));
        Assert.Null(Shown("oak"));
    }
    /// <summary>
    /// The pack of the painted rooms (<c>make-rooms-pack.sh --moves</c>): nothing but pictures the game asks for, every room at every hour in each
    /// of the four families, in the size the windows are measured with; and beside each what moves in it (GM6-115, GM6-189): sound, its cut-outs on
    /// its sheet.
    /// </summary>
    [Fact]
    public void ThePackHasEveryRoomAtEveryHour()
    {
        using var pack = PackFile.Open(Path.Combine(TestPaths.Packs, "rooms.pak"));
        var rooms = (from shop in Enum.GetValues<ShopKind>() from castle in new[] { false, true } select ShopRooms.RoomOf(shop, castle)).Distinct().ToList();
        Assert.Equal(7, rooms.Count);
        string[] families = [ShopRooms.Family, "sandstone", "granite", "basalt"];
        var pictures = (from room in rooms from family in families from hour in Enum.GetValues<RoomHour>() select ShopRooms.PathOf(room, family, hour)).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(84, pictures.Count);
        Assert.Equal(pictures, pack.Entries.Select(e => e.Path).Where(path => path.EndsWith(".jpg")).Order(StringComparer.Ordinal));
        var moving = pack.Entries.Where(e => e.IsRecord).ToList();
        Assert.Equal(pictures.Select(path => path[..^".jpg".Length] + "-moves"), moving.Select(e => e.Path).Order(StringComparer.Ordinal));
        foreach (var entry in moving)
        {
            Assert.EndsWith("-moves", entry.Path);
            Assert.NotNull(pack.Find(entry.Path[..^"-moves".Length] + ".jpg"));
            var moves = RecordSerializer.FromBinary<PictureMoves>(pack.Read(entry));
            Assert.Empty(RecordChecks.Check(moves));
            Assert.Equal(new(1920, 1350), moves.Size);
            var (width, height) = ImageFile.Decode(pack.Read(pack.Find(entry.Path + ".png")!), (width, height, _) => (width, height));
            Assert.True(moves.Map.X <= width && moves.Map.Y <= height, entry.Path);
            foreach (var (place, sheet) in moves.Layers.Select(layer => layer switch
            {
                PictureLayer.Still still => (still.Place, still.Sheet),
                PictureLayer.Flame flame => (flame.Place, flame.Sheet),
                _ => default,
            }))
                Assert.True(place.X >= 0 && place.Y >= 0 && place.Z <= 1920 && place.W <= 1350 && sheet.X + place.Z - place.X <= width && sheet.Y + place.W - place.Y <= height, $"{entry.Path}: {place} at {sheet}");
        }
        foreach (var entry in pack.Entries.Except(moving).Where(e => !moving.Exists(moves => e.Path == moves.Path + ".png")))
        {
            var name = entry.Path[(ShopRooms.Folder.Length + 1)..^".jpg".Length].Split('-');
            Assert.Equal(3, name.Length);
            Assert.Contains(name[0], rooms);
            Assert.Equal(entry.Path, ShopRooms.PathOf(name[0], name[1], Enum.Parse<RoomHour>(name[2], ignoreCase: true)));
            var bytes = pack.Read(entry);
            Assert.True(JpegFile.Is(bytes), entry.Path);
            Assert.Null(JpegFile.Problem(bytes, out _));
            Assert.Equal((1920, 1350), ImageFile.Decode(bytes, (width, height, _) => (width, height)));
        }
    }
}
