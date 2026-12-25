using Statventure.Game.Data.Shops;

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
}
