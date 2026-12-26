/* The old continent's caravans (GM4 step A1; Docs/Game/World.md, "How it works", "A1";
   old-game/scripts/world-engine.js: castleCity, caravanTrip, caravanTrips; shop-engine.js: spend):
     { part: "trip", from, to }   a trip between two castle cities: its region, name, km of road, minutes, fare in silver and
                                  way ([points, km, minutes on foot, digest]; every search from an empty table of edge
                                  times); null for a city to itself, a town or an unknown id
     { part: "list", caravans, from, vampire }   what the caravan offers at a castle city: the ids, nearest first.
                                  `caravans`: the castle cities whose caravan is open, in the order they were opened;
                                  `vampire`: whether the hero has the Vampire class, which Nocturne Keep asks for
     { part: "spend", purse, price }   the purse after paying, or null when it doesn't reach (the fare) */
const { SOURCES, load, number, summary } = require("../shared/world-cases.cjs");

/* The trips' searches go through the planner's table of edge times for a bonus of 0; it keeps the tables of the last 12
   bonuses, so thirteen searches along a road with others push that one out. */
let bonus = 0;
function emptyTable(W) {
  const [from, to] = ["alderkeep", "millhaven"].map(id => W.toContinent("alder-vale", W.regions["alder-vale"].settlements.find(place => place.id === id)));
  for (let i = 0; i < 13; i++) W.continentRoute(from, to, { all: 0, river: 0, carriageRoad: -(++bonus) });
}

module.exports = {
  where: "node",
  sources: [...SOURCES, "scripts/shop-engine.js"],
  cases(old) {
    const { W } = load(old), ids = W.castleCityIds(), shuffled = ["ravenwatch", "stormhold", "alderkeep", "westport", "nocturne-keep", "greenwatch", "lakespire"];
    const list = (caravans, from, vampire = false) => ({ part: "list", caravans, from, vampire });
    const spend = (silver, gold, platinum, price) => ({ part: "spend", purse: { silver, gold, platinum }, price });
    return [
      ...ids.flatMap(from => ids.filter(to => to !== from).map(to => ({ part: "trip", from, to }))),
      ...[["alderkeep", "alderkeep"], ["alderkeep", "millhaven"], ["millhaven", "alderkeep"], ["alderkeep", "no-such-city"], ["alderkeep", null]].map(([from, to]) => ({ part: "trip", from, to })),
      list([], "alderkeep"), list(["alderkeep"], "alderkeep"), list(["alderkeep", "greenwatch"], "alderkeep"), list(["alderkeep", "greenwatch"], "greenwatch"),
      list(["greenwatch"], "alderkeep"), list(["greenwatch", "crownspire"], "alderkeep"), list(["alderkeep", "greenwatch"], "millhaven"), list(["alderkeep", "greenwatch"], null),
      list(ids, "alderkeep"), list(ids, "alderkeep", true), list(ids, "nocturne-keep"), list(ids, "nocturne-keep", true), list(ids, "ravenwatch"), list([...ids].reverse(), "ravenwatch"),
      list(shuffled, "stormhold"), list(shuffled, "stormhold", true), list(["alderkeep", "nocturne-keep"], "alderkeep"), list(["alderkeep", "nocturne-keep"], "alderkeep", true),
      list(["alderkeep", "millhaven", "no-such-city", "greenwatch"], "alderkeep"), list(["alderkeep", "greenwatch", "greenwatch"], "alderkeep"), list(null, "alderkeep"),
      spend(0, 5, 0, 464), spend(0, 5, 0, 500), spend(0, 5, 0, 501), spend(0, 0, 0, 0), spend(0, 0, 0, 1), spend(50, 2, 1, 225), spend(99, 99, 0, 10000), spend(99, 99, 0, 9999), spend(1, 0, 1, 1),
      spend(0, 0, 3, 12345), spend(250, 0, 0, 100), spend(12.7, 1, 0, 12.9), spend(5, 0, 0, -3), spend(-5, 1, 0, 50), spend(5, 0, 0, "NaN"), spend(5, 0, 0, "Infinity"),
    ];
  },
  run(input, old) {
    const { W } = load(old);
    if (input.part === "spend") return old.require("scripts/shop-engine.js").spend(input.purse, number(input.price));
    emptyTable(W);
    if (input.part === "list") {
      W.setSettlementAccessResolver(classId => input.vampire && classId === "vampire");
      try { return W.caravanTrips({ caravans: input.caravans }, input.from).map(trip => trip.to); } finally { W.setSettlementAccessResolver(null); }
    }
    const trip = W.caravanTrip(input.from, input.to);
    return trip && { region: trip.toRegionId, name: trip.name, km: trip.km, minutes: trip.minutes, fare: trip.fare, way: summary(W, trip.start, trip.route) };
  },
};
