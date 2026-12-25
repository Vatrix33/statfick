namespace Statventure.Game.Data.Shops;

/// <summary>The hours a shop's room is painted in (GM6-15): dawn shows <see cref="Dusk"/>'s light.</summary>
public enum RoomHour { Day, Dusk, Night }

/// <summary>
/// Which painted room stands behind a shop's window (GM6 step C2; Docs/Game/Towns.md): by the shop and the kind of settlement one of
/// seven rooms, by the region its materials (its family), by the clock its light. A picture is the file
/// <c>ui/images/rooms/&lt;room&gt;-&lt;family&gt;-&lt;hour&gt;.jpg</c> of the game's data (<c>rooms.pak</c>), so a mod gives another
/// one under the same name, or a family of its own by a region that names it.
/// </summary>
public static class ShopRooms
{
    /// <summary>The family every room is painted in, the green lands' oak: it serves where a place names none, or one without a picture.</summary>
    public const string Family = "oak";

    /// <summary>Where the pictures lie.</summary>
    public const string Folder = "ui/images/rooms";

    const double MinutesPerDay = 24 * 60;

    /// <summary>
    /// The light at a minute of the game's clock (counted from day 1, 00:00), by the old game's hours: day from 6 to 18, dusk to 20, night
    /// to 5, and dawn, from 5 to 6, in dusk's.
    /// </summary>
    public static RoomHour HourOf(double minutes)
    {
        var hour = (minutes % MinutesPerDay + MinutesPerDay) % MinutesPerDay / 60;
        return hour switch
        {
            >= 6 and < 18 => RoomHour.Day,
            >= 18 and < 20 or >= 5 and < 6 => RoomHour.Dusk,
            _ => RoomHour.Night,
        };
    }

    /// <summary>The room of a shop: a castle city has grander ones than a town, but for the Tailor's, which is the same.</summary>
    public static string RoomOf(ShopKind shop, bool castleCity) => shop switch
    {
        ShopKind.Blacksmith => castleCity ? "armshall" : "smithy",
        ShopKind.General => castleCity ? "emporium" : "store",
        ShopKind.Apothecary => castleCity ? "laboratory" : "apothecary",
        ShopKind.Tailor => "tailor",
        _ => throw new ArgumentOutOfRangeException(nameof(shop), shop, "no such shop"),
    };

    /// <summary>The path of a room's picture in the game's data.</summary>
    public static string PathOf(string room, string family, RoomHour hour) => $"{Folder}/{room}-{family}-{hour.ToString().ToLowerInvariant()}.jpg";

    /// <summary>
    /// The picture to show behind a shop's window: the family's own, else <see cref="Family"/>'s, else null, and the window keeps its dark
    /// ground.
    /// </summary>
    /// <param name="exists">Whether the game's data has a file.</param>
    public static string? PictureOf(ShopKind shop, bool castleCity, string family, double minutes, Func<string, bool> exists)
    {
        var (room, hour) = (RoomOf(shop, castleCity), HourOf(minutes));
        if (PathOf(room, family, hour) is var own && exists(own))
            return own;
        return PathOf(room, Family, hour) is var usual && exists(usual) ? usual : null;
    }
}
