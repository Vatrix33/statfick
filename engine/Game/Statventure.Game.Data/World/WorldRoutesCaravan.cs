namespace Statventure.Game.Data.World;

/// <summary>A caravan's trip between two castle cities (the old <c>caravanTrip</c>; W7, W8): along the roads alone.</summary>
/// <param name="From">The id of the city it leaves.</param>
/// <param name="To">The id of the city it goes to.</param>
/// <param name="Region">The region that city is in.</param>
/// <param name="Place">The city itself.</param>
/// <param name="Way">Its way, as one would walk it.</param>
/// <param name="Km">How long it is by road.</param>
/// <param name="Minutes">How long the caravan takes, in whole minutes.</param>
/// <param name="Fare">What it costs, in whole silver.</param>
public sealed record WorldCaravanTrip(string From, string To, ContinentRegion Region, WorldPlace Place, WorldRoute Way, double Km, double Minutes, double Fare);
