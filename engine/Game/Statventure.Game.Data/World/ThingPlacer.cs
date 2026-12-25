using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>What became of a rule on one of its grounds (<see cref="ThingPlacer.Place"/>).</summary>
/// <param name="Rule">The rule's number in <see cref="WorldRegion.Scatter"/>.</param>
/// <param name="Cover">The ground's cover; null: ground that has none.</param>
/// <param name="Free">How many places of 2 by 2 of the region's units there are at the rule's distances from everything.</param>
/// <param name="Asked">How many the density asks for on them.</param>
/// <param name="Placed">How many found room; a row laid piece by piece is one.</param>
public readonly record struct PlacedCount(int Rule, string Thing, string? Cover, int Free, int Asked, int Placed);

/// <summary>
/// Works out where the things of a region stand (GM4 step D4; Docs/Game/World.md, "D4"), from its rules (<see cref="WorldScatter"/>), its single things
/// (<see cref="WorldFeature"/>), how each thing stands (<see cref="WorldStance"/>) and the baked ground (<see cref="ContinentTiles"/>). The tool that packs the game's places
/// and the game, for a region a mod changed, use the same rule.
/// <para>
/// Each region is worked out by itself, and everything in it by whole numbers and the plain sums every machine does alike, from chances that hang on the place alone: so
/// the same data gives the same bytes on every machine, in any order and with any number of threads, and a rule changed in one region moves nothing in
/// another.
/// </para>
/// <para>
/// <b>Whose a place is</b> says its ground's shares: a number between 0 and 1, the same all over a patch some ten of a region's units across, held against the shares of the
/// two or three regions one after another. So a wood thins out into its neighbour's in small groups, and no line shows. A thing's room lies in its own region's patches
/// altogether, so two regions' things keep apart without knowing of each other.
/// </para>
/// <para>
/// <b>How many:</b> each rule strews its density times the free places of each cover: the cells of 2 by 2 units that keep the rule's distances from roads, rivers and
/// settlements. The places are tried in an order of chance, so where little stands the thing groups and scatters as chance does, and nothing lies in rows. The first of
/// them are taken with more room between them: they are the ones still seen from afar, spread evenly over the ground.
/// </para>
/// </summary>
public sealed class ThingPlacer
{
    /// <summary>How much of a thing's height the map shows over its foot, in the ground's measure (GM4-32: the map leans, a height at 0.85 of its own).</summary>
    public const double Leaning = 0.85;

    /// <summary>How far apart, in the region's units, a tall thing's height is looked at for a road behind it: less than the narrowest road.</summary>
    const double HiddenStep = 2;

    /// <summary>How far, in the region's units, what is strewn in a zone may end to either side of the zone's own edge.</summary>
    const double ZoneStray = 24;

    /// <summary>The way it is worked out: one more whenever a change here moves a thing, so that the packs' places and a mod's are made again.</summary>
    const int Way = 1;

    /// <summary>A place is counted in this many steps between two of the ground's samples, so that it is told as finely as a <see cref="Placement"/> keeps it.</summary>
    const int Fine = Placement.Across / BucketPlace.Samples;

    /// <summary>One of those steps in the continent's units.</summary>
    const double Unit = WorldTile.Step / Fine;

    /// <summary>How far apart the middles of the patches are that a border's ground is given out by, in samples.</summary>
    const int Patch = 5;

    /// <summary>What strays does so by patches this part of its way across (<see cref="WorldScatter.Strays"/>); if that is less than two samples, each cell by itself.</summary>
    const double StrayPatch = 5;

    readonly WorldTables _tables;
    readonly Continent _continent;
    readonly ContinentTiles _tiles;
    readonly double _scale;
    readonly Lazy<byte[]>[] _marks;
    readonly (double Cos, double Sin)[] _turns = Turns();

    public ThingPlacer(WorldTables tables, Continent continent, ContinentTiles tiles)
    {
        (_tables, _continent, _tiles, _scale) = (tables, continent, tiles, continent.Record.Scale);
        _marks = [.. tiles.Places.Select((_, i) => new Lazy<byte[]>(() => MarkOf(i)))];
    }

    WorldStance StanceOf(string thing) => _tables.Models.GetValueOrDefault(thing)?.Stance ?? WorldStance.Plain;

    // ---------------- What it is worked out from ----------------

    /// <summary>
    /// The mark of everything a region's places come from (<see cref="WorldPlaced.From"/>): the rule's own number, the region's record, the things it names, what lies on
    /// the ground near it, its neighbours' roads and settlements too, and the tiles with its ground.
    /// </summary>
    public string MarkOf(string region)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Record<T>(T value) where T : notnull => hash.AppendData(RecordSerializer.ToBinary(value));
        void Number(double value) => hash.AppendData(BitConverter.GetBytes(value));
        var own = _continent.Region(region);
        Number(Way);
        Number(_scale);
        // (Only what the places come from: a name or a level changed in the region moves nothing.)
        foreach (var rule in own.Record.Scatter)
            Record(rule);
        foreach (var feature in own.Record.Features)
            Record(feature);
        foreach (var zone in own.Record.Scatter.Any(s => s.Zones.Count > 0) ? own.Record.Zones : [])
        {
            hash.AppendData(Encoding.UTF8.GetBytes(zone.Id));
            foreach (var shape in zone.Shapes)
                hash.AppendData(RecordSerializer.ToBinary(typeof(WorldShape), shape));
        }
        foreach (var thing in own.Record.Scatter.Select(s => s.Feature).Concat(own.Record.Features.Select(f => f.Feature)).Distinct().Order(StringComparer.Ordinal))
        {
            Record(StanceOf(thing));
            Number(_tables.Models.GetValueOrDefault(thing)?.Tile?.Across ?? 0);
        }
        var tiles = TilesOf(region);
        foreach (var line in Lines(tiles))
            foreach (var number in (ReadOnlySpan<double>)[line.X, line.Y, line.Dx, line.Dy, line.Half, line.Road ? 1 : 0])
                Number(number);
        foreach (var round in Rounds(tiles))
            foreach (var number in (ReadOnlySpan<double>)[round.X, round.Y, round.Room, round.Behind, round.Before, round.Place ? 1 : 0])
                Number(number);
        foreach (var hole in Holes(tiles))
        {
            foreach (var number in (ReadOnlySpan<double>)[hole.At.X, hole.At.Y, hole.Size, hole.Turn])
                Number(number);
            hash.AppendData(RecordSerializer.ToBinary(typeof(WorldOpening), hole.Opening));
        }
        foreach (var tile in tiles)
        {
            Number(_tiles.Places[tile].Column);
            Number(_tiles.Places[tile].Row);
            hash.AppendData(_marks[tile].Value);
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset().AsSpan(0, 16));
    }

    /// <summary>A tile's own mark: what its samples say, whoever baked it.</summary>
    byte[] MarkOf(int tile)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var (grounds, heights, shore, mixes) = _tiles.SamplesOf(tile);
        foreach (var ground in grounds)
            hash.AppendData(Encoding.UTF8.GetBytes($"{ground.Region} {ground.Cover} "));
        hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(heights.AsSpan()));
        hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(shore.AsSpan()));
        foreach (var part in new[] { mixes.Cells, mixes.Second, mixes.Shares, mixes.Third, mixes.ThirdShares })
            hash.AppendData(part ?? []);
        return hash.GetHashAndReset();
    }

    /// <summary>The tiles that have some of a region's ground, by their numbers.</summary>
    int[] TilesOf(string region) => [.. Enumerable.Range(0, _tiles.Places.Count).Where(i => _tiles.SamplesOf(i).Grounds.Any(g => g.Region == region))];

    // ---------------- What is in the way ----------------

    /// <summary>A straight part of a road or a river on the continent.</summary>
    /// <param name="Half">Half its width.</param>
    readonly record struct Line(double X, double Y, double Dx, double Dy, double Half, bool Road)
    {
        public double DistanceTo(double x, double y)
        {
            var length = Dx * Dx + Dy * Dy;
            var t = length > 0 ? Math.Clamp(((x - X) * Dx + (y - Y) * Dy) / length, 0, 1) : 0;
            double dx = x - (X + Dx * t), dy = y - (Y + Dy * t);
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>A round place where nothing is strewn: a settlement or a site with its room, a place kept free, a single thing.</summary>
    /// <param name="Place">Whether the rules' distance from settlements holds from its middle.</param>
    readonly record struct Round(double X, double Y, double Room, double Behind, double Before, bool Place)
    {
        /// <summary>Whether something with this room round it lies on it, or stands before it and hides as much as <paramref name="hides"/> behind itself.</summary>
        public bool Holds(double x, double y, double room, double hides)
        {
            var (across, south) = (Room + room, y - Y);
            var along = south > 0 ? Before + room + (Place ? hides : 0) : Behind + room;
            var dx = x - X;
            return dx * dx * along * along + south * south * across * across < across * across * along * along;
        }
    }

    /// <summary>Where the ground is open under a single thing.</summary>
    readonly record struct Hole(WorldPoint At, double Size, double Turn, WorldOpening Opening);

    // How far past a region's tiles something may lie and still be in the way.
    const double Reach = 200;

    (double X0, double Y0, double X1, double Y1) BoundsOf(int[] tiles) => tiles.Length == 0 ? default : (
        tiles.Min(t => _tiles.Places[t].Column) * WorldTile.Side - Reach, tiles.Min(t => _tiles.Places[t].Row) * WorldTile.Side - Reach,
        (tiles.Max(t => _tiles.Places[t].Column) + 1) * WorldTile.Side + Reach, (tiles.Max(t => _tiles.Places[t].Row) + 1) * WorldTile.Side + Reach);

    /// <summary>The roads and rivers of all regions near these tiles, the roads between regions among them.</summary>
    List<Line> Lines(int[] tiles)
    {
        var (x0, y0, x1, y1) = BoundsOf(tiles);
        var lines = new List<Line>();
        foreach (var region in _continent.Regions)
        {
            void Add(IReadOnlyList<WorldPoint> points, double width, bool road)
            {
                for (var i = 1; i < points.Count; i++)
                {
                    var (a, b) = (region.ToContinent(points[i - 1]), region.ToContinent(points[i]));
                    if (Math.Max(a.X, b.X) >= x0 && Math.Min(a.X, b.X) <= x1 && Math.Max(a.Y, b.Y) >= y0 && Math.Min(a.Y, b.Y) <= y1)
                        lines.Add(new(a.X, a.Y, b.X - a.X, b.Y - a.Y, width / 2 * _scale, road));
                }
            }
            var ground = region.Record.Ground ?? new();
            foreach (var road in region.Roads)
                Add(road, ground.RoadWidth, true);
            foreach (var river in region.Record.Rivers)
                Add(river.Points(), ground.RiverWidth, false);
        }
        return lines;
    }

    /// <summary>The settlements, sites, places kept free and single things of all regions near these tiles.</summary>
    List<Round> Rounds(int[] tiles)
    {
        var (x0, y0, x1, y1) = BoundsOf(tiles);
        var rounds = new List<Round>();
        void Add(WorldPoint at, double room, WorldStance? place = null)
        {
            if (at.X >= x0 && at.X <= x1 && at.Y >= y0 && at.Y <= y1)
                rounds.Add(new(at.X, at.Y, room * _scale, (place?.Behind ?? room) * _scale, (place?.Before ?? room) * _scale, place is not null));
        }
        void AddPlace(ContinentRegion region, WorldPoint at, string thing)
        {
            var stance = _tables.ModelIn(region.Id, thing)?.Stance ?? WorldStance.Plain;
            Add(region.ToContinent(at), stance.Room, stance);
        }
        foreach (var region in _continent.Regions)
        {
            foreach (var place in region.Record.Places)
                AddPlace(region, place.At, place.Model ?? place.Kind);
            foreach (var site in region.Record.Sites)
                AddPlace(region, site.At, site.Model ?? site.Kind);
            foreach (var feature in region.Record.Features)
                foreach (var at in PiecesOf(region, feature))
                    Add(at, StanceOf(feature.Feature).Room * feature.Size);
        }
        foreach (var guide in _tables.Guides.Values)
            foreach (var free in guide.FreePlaces)
                Add(_continent.Region(guide.Region).ToContinent(free.At), free.Radius);
        return rounds;
    }

    /// <summary>The ground that is open under single things near these tiles.</summary>
    List<Hole> Holes(int[] tiles)
    {
        var (x0, y0, x1, y1) = BoundsOf(tiles);
        return [.. from region in _continent.Regions
                   from feature in region.Record.Features
                   let opening = _tables.Models.GetValueOrDefault(feature.Feature)?.Opening
                   where opening is not null
                   let at = region.ToContinent(feature.At)
                   where at.X >= x0 && at.X <= x1 && at.Y >= y0 && at.Y <= y1
                   select new Hole(at, feature.Size, feature.Turn, opening)];
    }

    /// <summary>Where the pieces of a single thing stand on the continent: the first where the region says, each next one farther along its turned length.</summary>
    IEnumerable<WorldPoint> PiecesOf(ContinentRegion region, WorldFeature feature)
    {
        var (at, (cos, sin)) = (region.ToContinent(feature.At), _turns[(byte)TurnOf(feature.Turn)]);
        var across = (_tables.Models.GetValueOrDefault(feature.Feature)?.Tile?.Across ?? 0) * feature.Size * _scale;
        for (var i = 0; i < feature.Pieces; i++)
            yield return new(at.X + cos * across * i, at.Y + sin * across * i);
    }

    // ---------------- The places ----------------

    /// <summary>Where the things of a region stand; <paramref name="told"/> is told how many each rule asked for on each ground and how many found room.</summary>
    public WorldPlaced Place(string region, Action<PlacedCount>? told = null) => new Work(this, region, told).Run();

    /// <summary>A thing that stands: where in <see cref="Unit"/>s, and the room it takes in the continent's units.</summary>
    readonly record struct Standing(int X, int Y, double Room);

    /// <summary>One region being worked out.</summary>
    sealed class Work
    {
        const byte None = 0, Bare = 1, FirstCover = 2;

        readonly ThingPlacer _all;
        readonly ContinentRegion _region;
        readonly int[] _tiles;
        readonly double _scale;

        // The ground's samples over all of the region's tiles, each the middle of a cell.
        readonly int _column0, _row0, _columns, _rows;
        readonly byte[] _cover;
        readonly bool[] _owned;
        readonly float[] _heights;
        readonly sbyte[] _shore;
        readonly List<string> _covers = [];
        byte[]? _zones;

        // By buckets of 16 by 16 cells: the lines, places and openings that may reach into one, and what stands in one.
        const int Bin = 16;
        readonly int _binColumns, _binRows;
        readonly List<Line>?[] _lines;
        readonly List<Round>?[] _rounds;
        readonly List<Hole>?[] _holes;
        readonly Grid _standing;
        readonly double _mostRoom;

        readonly List<WorldPlacedThing> _things = [];
        readonly List<(BucketPlace, Placement)> _placed = [];

        readonly Action<PlacedCount>? _told;

        public Work(ThingPlacer all, string region, Action<PlacedCount>? told)
        {
            _told = told;
            (_all, _region, _tiles, _scale) = (all, all._continent.Region(region), all.TilesOf(region), all._scale);
            var places = _tiles.Select(t => all._tiles.Places[t]).ToArray();
            if (places.Length > 0)
                (_column0, _row0, _columns, _rows) = (places.Min(p => p.Column) * WorldTile.Size, places.Min(p => p.Row) * WorldTile.Size,
                    (places.Max(p => p.Column) - places.Min(p => p.Column) + 1) * WorldTile.Size, (places.Max(p => p.Row) - places.Min(p => p.Row) + 1) * WorldTile.Size);
            var cells = _columns * _rows;
            (_cover, _owned, _heights, _shore) = (new byte[cells], new bool[cells], new float[cells], new sbyte[cells]);
            Array.Fill(_shore, sbyte.MinValue);
            for (var i = 0; i < _tiles.Length; i++)
                Read(_tiles[i], places[i]);

            var record = _region.Record;
            _mostRoom = record.Scatter.Select(s => all.StanceOf(s.Feature).Room * s.Largest).Append(0).Max() * _scale;
            var mostHidden = record.Scatter.Select(s => all.StanceOf(s.Feature).Tall * s.Largest).Append(0).Max() * Leaning * _scale;
            var farthest = Math.Max(_mostRoom + mostHidden, record.Scatter.Select(s => Math.Max(s.FromRoads, s.FromPlaces)).Append(0).Max() * _scale);
            (_binColumns, _binRows) = (_columns / Bin, _rows / Bin);
            (_lines, _rounds, _holes) = (new List<Line>?[_binColumns * _binRows], new List<Round>?[_binColumns * _binRows], new List<Hole>?[_binColumns * _binRows]);
            foreach (var line in all.Lines(_tiles))
                Bins(_lines, line, Math.Min(line.X, line.X + line.Dx), Math.Min(line.Y, line.Y + line.Dy), Math.Max(line.X, line.X + line.Dx), Math.Max(line.Y, line.Y + line.Dy), farthest + line.Half);
            foreach (var round in all.Rounds(_tiles))
                Bins(_rounds, round, round.X, round.Y, round.X, round.Y, round.Place ? Math.Max(farthest, Math.Max(round.Room, Math.Max(round.Behind, round.Before)) + _mostRoom + mostHidden) : round.Room + _mostRoom);
            foreach (var hole in all.Holes(_tiles))
                Bins(_holes, hole, hole.At.X, hole.At.Y, hole.At.X, hole.At.Y, Reach + _mostRoom);
            _standing = new(this, 8 * _scale);
        }

        void Bins<T>(List<T>?[] bins, T value, double x0, double y0, double x1, double y1, double reach)
        {
            int Column(double x) => Math.Clamp((int)Math.Floor((x / WorldTile.Step - _column0) / Bin), -1, _binColumns);
            int Row(double y) => Math.Clamp((int)Math.Floor((y / WorldTile.Step - _row0) / Bin), -1, _binRows);
            for (var row = Math.Max(0, Row(y0 - reach - WorldTile.Step)); row <= Math.Min(_binRows - 1, Row(y1 + reach + WorldTile.Step)); row++)
                for (var column = Math.Max(0, Column(x0 - reach - WorldTile.Step)); column <= Math.Min(_binColumns - 1, Column(x1 + reach + WorldTile.Step)); column++)
                    (bins[row * _binColumns + column] ??= []).Add(value);
        }

        // Takes a tile's samples over: the region's own ground wherever it has some, and whether the place is the region's.
        void Read(int tile, TilePlace place)
        {
            var (grounds, heights, shore, mixes) = _all._tiles.SamplesOf(tile);
            byte NumberOf(string cover)
            {
                if (!_covers.Contains(cover))
                    _covers.Add(cover);
                return (byte)(FirstCover + _covers.IndexOf(cover));
            }
            var number = new byte[grounds.Count];
            for (var i = 0; i < number.Length; i++)
                if (grounds[i].Region == _region.Id)
                    number[i] = grounds[i].Cover is { } cover ? NumberOf(cover) : Bare;
            var (sea, lake) = (NumberOf(WorldNames.Sea), NumberOf(WorldNames.Lake));
            int left = place.Column * WorldTile.Size, top = place.Row * WorldTile.Size;
            for (var row = 0; row < WorldTile.Size; row++)
                for (var column = 0; column < WorldTile.Size; column++)
                {
                    var from = row * WorldTile.Size + column;
                    var to = (top - _row0 + row) * _columns + left - _column0 + column;
                    var mix = mixes[from];
                    (_heights[to], _shore[to]) = (heights[from], shore[from]);
                    var (first, second, third) = (number[mix.First], number[mix.Second], number[mix.Third]);
                    if ((first | second | third) == None)
                        continue;
                    // (Under water a tile has the ground of its bed, or none: what joins the sea lies at 0, a lake's at its shore's height.)
                    _cover[to] = shore[from] <= 0 ? heights[from] == ContinentTiles.SeaHeight ? sea : lake : first != None ? first : second != None ? second : third;
                    if (mix.Share == GroundMix.Whole)
                    {
                        _owned[to] = first != None;
                        continue;
                    }
                    var at = (int)((PatchAt(0x7061746368, Patch, left + column, top + row) >> 40) % GroundMix.Whole);
                    _owned[to] = (at < mix.Share ? first : at < mix.Share + mix.SecondShare ? second : third) != None;
                }
        }

        // The chance of the patch a sample lies in: that of the nearest middle, one of which lies anywhere in each square of so many samples.
        static ulong PatchAt(ulong seed, int side, int column, int row)
        {
            int c = Floor(column, side), r = Floor(row, side);
            var (best, number) = (long.MaxValue, 0UL);
            for (var y = r - 1; y <= r + 1; y++)
                for (var x = c - 1; x <= c + 1; x++)
                {
                    var chance = Chance(seed, x, y);
                    long dx = (long)column * Fine - ((long)x * side * Fine + (long)(chance % (ulong)(side * Fine))), dy = (long)row * Fine - ((long)y * side * Fine + (long)((chance >> 20) % (ulong)(side * Fine)));
                    var distance = dx * dx + dy * dy;
                    if (distance < best)
                        (best, number) = (distance, chance);
                }
            return number;
        }

        public WorldPlaced Run()
        {
            var record = _region.Record;
            foreach (var feature in record.Features)
                SetDown(feature);
            // The things that need the most room first, while there is some; those that need as much in the region's order.
            // (What lies about others comes after all that don't.)
            foreach (var (rule, index) in record.Scatter.Select((s, i) => (s, i)).OrderBy(s => s.s.Round.Count > 0).ThenByDescending(s => _all.StanceOf(s.s.Feature).Room * s.s.Largest).ThenBy(s => s.i))
                Strew(rule, index, Seed($"{_region.Id} {rule.Feature} {record.Scatter.Take(index).Count(s => s.Feature == rule.Feature)}"));
            return WorldPlaced.Of(_all.MarkOf(_region.Id), _things, _placed);
        }

        byte Thing(string thing, double smallest, double largest, bool single)
        {
            var known = _things.FindIndex(t => t.Thing == thing && t.Smallest == smallest && t.Largest == largest && t.Single == single);
            if (known < 0)
            {
                known = _things.Count;
                _things.Add(new() { Thing = thing, Smallest = smallest, Largest = largest, Single = single });
            }
            return known <= byte.MaxValue ? (byte)known : throw new InvalidDataException($"{_region.Id} has more than {byte.MaxValue + 1} things of different kinds and sizes: give some of its features the same size");
        }

        void SetDown(WorldFeature feature)
        {
            var thing = Thing(feature.Feature, feature.Size, feature.Size, true);
            foreach (var at in _all.PiecesOf(_region, feature))
            {
                var (x, y) = ((int)Math.Floor(at.X / Unit + 0.5), (int)Math.Floor(at.Y / Unit + 0.5));
                Put(x, y, thing, 0, (byte)TurnOf(feature.Turn), 0, (byte)(Chance(0x6F6E65, x, y) >> 56));
            }
        }

        void Put(int x, int y, byte thing, byte size, byte turn, byte rank, byte tone) =>
            _placed.Add((new(x >> Placement.PlaceBits, y >> Placement.PlaceBits), Placement.Of(x, y, thing, size, turn, rank, tone)));

        // ---------------- Strewing ----------------

        void Strew(WorldScatter rule, int index, ulong seed)
        {
            var thing = Thing(rule.Feature, rule.Smallest, rule.Largest, false);
            var stance = _all.StanceOf(rule.Feature);
            // The grounds it is strewn on: by cover, then the ground that has none.
            List<(byte Cover, double Density, bool Wet)> grounds = [.. rule.Density.Where(d => _covers.Contains(d.Key)).OrderBy(d => d.Key, StringComparer.Ordinal)
                .Select(d => ((byte)(FirstCover + _covers.IndexOf(d.Key)), d.Value, _all._tables.Covers.GetValueOrDefault(d.Key)?.Water == true))];
            if (rule.Bare > 0)
                grounds.Add((Bare, rule.Bare, false));
            var on = new bool[byte.MaxValue + 1];
            foreach (var ground in grounds)
                on[ground.Cover] = true;
            var edge = rule.FromEdge > 0 || rule.WithinEdge > 0 ? EdgesOf(on) : null;
            var zones = rule.Zones.Count > 0 ? ZonesOf(rule.Zones) : null;
            var round = rule.Round.Count > 0 ? new Grid(this, rule.WithinRound * _scale) : null;
            foreach (var (place, placement) in rule.Round.Count > 0 ? _placed : [])
                if (rule.Round.Contains(_things[placement.Thing].Thing))
                    round!.Add(new((place.Column << Placement.PlaceBits) + placement.X, (place.Row << Placement.PlaceBits) + placement.Y, 0));
            // On which of the grounds each place counts: its own, or, for what strays, that of a place some way off, the way and how far by chance.
            var straying = rule.Strays > 0 ? Strayed(rule.Strays, on) : _cover;
            var own = new List<Standing>();
            double sum = 0;
            var given = 0;
            foreach (var (cover, density, wet) in grounds)
            {
                // Its free cells, in an order of chance.
                var cells = new List<(ulong Order, int Cell)>();
                var free = 0;
                for (var cell = 0; cell < _cover.Length; cell++)
                {
                    if (straying[cell] != cover || !_owned[cell] || _shore[cell] > 0 == wet || zones is not null && !zones[cell])
                        continue;
                    var more = rule.Ragged > 0 ? rule.Ragged * More(_column0 + cell % _columns, _row0 + cell / _columns) : 0;
                    if (edge is not null && (edge[cell] < rule.FromEdge + more || rule.WithinEdge > 0 && edge[cell] > rule.WithinEdge))
                        continue;
                    var (x, y) = ((_column0 + cell % _columns) * WorldTile.Step, (_row0 + cell / _columns) * WorldTile.Step);
                    if (FromLines(cell, x, y, line => line.Road ? 0 : line.Half) < (rule.FromRoads + more) * _scale || FromPlaces(cell, x, y) < (rule.FromPlaces + more) * _scale)
                        continue;
                    if (!wet && more > 0 && WorldTile.ShoreOf(_shore[cell]) < (rule.FromWater + more) * _scale || rule.WithinWater > 0 && Math.Abs(WorldTile.ShoreOf(_shore[cell])) > rule.WithinWater * _scale)
                        continue;
                    // (Fewer the farther off: each place asks for them within a distance of its own.)
                    if (round is not null && !round.HasNear((_column0 + cell % _columns) * Fine, (_row0 + cell / _columns) * Fine, 0, rule.WithinRound * _scale * (Chance(seed ^ 0x726F756E64, _column0 + cell % _columns, _row0 + cell / _columns) >> 44) / (1 << 20)))
                        continue;
                    free++;
                    cells.Add((Chance(seed, _column0 + cell % _columns, _row0 + cell / _columns), cell));
                }
                sum += density * free;
                var wanted = (int)Math.Floor(sum + 0.5) - given;
                given += wanted;
                cells.Sort();
                var taken = Fill(rule, stance, thing, seed, cells, free, wanted, wet, own);
                _told?.Invoke(new(index, rule.Feature, cover == Bare ? null : _covers[cover - FirstCover], free, wanted, taken));
            }
        }

        // Takes places until there are as many as wanted. First a sixteenth of them, then an eighth, a quarter and half, with more room between them than they need: those seen from afar.
        int Fill(WorldScatter rule, WorldStance stance, byte thing, ulong seed, List<(ulong Order, int Cell)> cells, int free, int wanted, bool wet, List<Standing> own)
        {
            if (wanted <= 0)
                return 0;
            // (Of things that keep their distance no more fit than about so many: what is asked over that is only "as many as will".)
            var fitting = rule.Spacing > 0 ? Math.Min(wanted, 0.55 * 4 * free / (rule.Spacing * rule.Spacing)) : wanted;
            var apart = Math.Sqrt(4.0 * free / Math.Max(1, fitting));
            var taken = new List<List<Placed>>();
            var gone = new bool[cells.Count];
            foreach (var share in (ReadOnlySpan<int>)[16, 8, 4, 2, 1])
            {
                var goal = share == 1 ? wanted : (int)Math.Ceiling(fitting / share);
                if (taken.Count >= goal)
                    continue;
                var spacing = Math.Max(rule.Spacing, share == 1 ? 0 : 0.6 * Math.Sqrt(share) * apart) * _scale;
                var near = spacing > 0 ? new Grid(this, spacing) : null;
                if (near is not null)
                    foreach (var standing in own)
                        near.Add(standing);
                for (var i = 0; i < cells.Count && taken.Count < goal; i++)
                {
                    if (gone[i])
                        continue;
                    var row = Try(rule, stance, seed, cells[i].Cell, wet, near, spacing, out var never);
                    gone[i] = row is not null || never;
                    if (row is null)
                        continue;
                    taken.Add(row);
                    foreach (var piece in row)
                    {
                        _standing.Add(piece.Standing);
                        own.Add(piece.Standing);
                        near?.Add(piece.Standing);
                    }
                }
            }
            for (var i = 0; i < taken.Count; i++)
                foreach (var piece in taken[i])
                    Put(piece.Standing.X, piece.Standing.Y, thing, piece.Size, piece.Turn, (byte)((long)i * 256 / taken.Count), piece.Tone);
            return taken.Count;
        }

        readonly record struct Placed(Standing Standing, byte Size, byte Turn, byte Tone);

        /// <summary>A thing in a cell, or a row of its pieces, if there is room; <paramref name="never"/>: there never will be, however near its own kind may be.</summary>
        List<Placed>? Try(WorldScatter rule, WorldStance stance, ulong seed, int cell, bool wet, Grid? near, double spacing, out bool never)
        {
            int column = _column0 + cell % _columns, row = _row0 + cell / _columns;
            var chance = Chance(seed ^ 0x9E3779B97F4A7C15, column, row);
            var (x, y) = (column * Fine - Fine / 2 + (int)(chance & Fine - 1), row * Fine - Fine / 2 + (int)(chance >> 8 & Fine - 1));
            var size = (byte)(chance >> 16);
            // (Only the turns that lie within what the thing may have.)
            int least = (int)Math.Ceiling(-stance.TurnEast / Placement.TurnStep), most = Math.Min((int)Math.Floor(stance.TurnWest / Placement.TurnStep), least + 255);
            var turn = (byte)(least + (int)((chance >> 24 & 0xFFFF) % (ulong)(most - least + 1)));
            var factor = rule.Smallest + (rule.Largest - rule.Smallest) * size / byte.MaxValue;
            var room = stance.Room * factor * _scale;
            never = true;
            var hides = stance.Tall * factor * Leaning * _scale;
            if (!Free(rule, stance, x, y, room, hides, wet))
                return null;
            // (Later only more stands there, but its own kind may come nearer in the next step.)
            if (_standing.HasNear(x, y, room))
                return null;
            never = false;
            if (near?.HasNear(x, y, 0, spacing) == true)
                return null;
            var tone = (byte)(chance >> 40);
            List<Placed> pieces = [new(new(x, y, room), size, turn, tone)];
            if (rule.Pieces > 1 && _all._tables.Models.GetValueOrDefault(rule.Feature)?.Tile is { } tile)
            {
                var ((cos, sin), across) = (_all._turns[turn], tile.Across * factor * _scale / Unit);
                for (var i = 1; i <= (int)((chance >> 48) % (ulong)rule.Pieces); i++)
                {
                    var (atX, atY) = ((int)Math.Floor(x + cos * across * i + 0.5), (int)Math.Floor(y + sin * across * i + 0.5));
                    if (!OnItsGround(rule, atX, atY) || !Free(rule, stance, atX, atY, room, hides, wet) || _standing.HasNear(atX, atY, room) || near?.HasNear(atX, atY, 0, spacing) == true)
                        break;
                    pieces.Add(new(new(atX, atY, room), size, turn, (byte)(tone + i * 85)));
                }
            }
            return pieces;
        }

        int CellOf(int x, int y)
        {
            int column = Floor(x + Fine / 2, Fine) - _column0, row = Floor(y + Fine / 2, Fine) - _row0;
            return column < 0 || row < 0 || column >= _columns || row >= _rows ? -1 : row * _columns + column;
        }

        bool OnItsGround(WorldScatter rule, int x, int y) => CellOf(x, y) is >= 0 and var cell && _owned[cell]
            && (_cover[cell] >= FirstCover ? rule.Density.ContainsKey(_covers[_cover[cell] - FirstCover]) : _cover[cell] == Bare && rule.Bare > 0);

        /// <summary>Whether a thing with this room may stand at a place, but for the other things there; it hides as much of the ground behind it as <paramref name="hides"/>.</summary>
        bool Free(WorldScatter rule, WorldStance stance, int x, int y, double room, double hides, bool wet)
        {
            if (CellOf(x, y) is not (>= 0 and var cell))
                return false;
            var (atX, atY) = (x * Unit, y * Unit);
            var shore = ShoreAt(x, y);
            if (wet ? -shore < Math.Max(room, rule.FromWater * _scale) : shore <= 0 || shore < Math.Max(room, rule.FromWater * _scale))
                return false;
            if (!IsOurs(x, y, room))
                return false;
            // (Never on a road, whatever the rule says of its middle.)
            if (FromLines(cell, atX, atY, line => Math.Max(line.Road ? 0 : line.Half, line.Half + room - rule.FromRoads * _scale)) < rule.FromRoads * _scale)
                return false;
            // Nor before one, where its top would lie over it on the map: looked at every road's width up to the top.
            for (var top = hides; top > 0; top -= HiddenStep * _scale)
                if (FromLines(cell, atX, atY - top, line => line.Road ? line.Half : double.NegativeInfinity) < 0)
                    return false;
            foreach (var round in _rounds[BinOf(cell)] ?? [])
                if (round.Holds(atX, atY, room, hides) || round.Place && (round.X - atX) * (round.X - atX) + (round.Y - atY) * (round.Y - atY) < rule.FromPlaces * _scale * (rule.FromPlaces * _scale))
                    return false;
            foreach (var hole in _holes[BinOf(cell)] ?? [])
                if (IsOpen(hole, atX, atY, room))
                    return false;
            return stance.Even is not { } even || IsEven(cell, room, even);
        }

        /// <summary>Whether the ground is open within a thing's room, looked at in its middle and all round.</summary>
        bool IsOpen(Hole hole, double x, double y, double room)
        {
            var (cos, sin) = _all._turns[(byte)TurnOf(hole.Turn)];
            for (var i = -1; i < 16; i++)
            {
                var (dx, dy) = i < 0 ? (0, 0) : _all._turns[i * 16];
                double east = x + dx * room - hole.At.X, south = y + dy * room - hole.At.Y;
                if (hole.Opening.Holds(new((east * cos + south * sin) / (hole.Size * _scale), (south * cos - east * sin) / (hole.Size * _scale))))
                    return true;
            }
            return false;
        }

        /// <summary>Whether all of a round lies in the region's own patches.</summary>
        bool IsOurs(int x, int y, double room)
        {
            var reach = room / Unit;
            int left = Floor((int)Math.Floor(x - reach) + Fine / 2, Fine), right = Floor((int)Math.Ceiling(x + reach) + Fine / 2, Fine);
            int top = Floor((int)Math.Floor(y - reach) + Fine / 2, Fine), bottom = Floor((int)Math.Ceiling(y + reach) + Fine / 2, Fine);
            for (var row = top; row <= bottom; row++)
                for (var column = left; column <= right; column++)
                {
                    double dx = Math.Max(0, Math.Max(column * Fine - Fine / 2 - x, x - (column * Fine + Fine / 2))), dy = Math.Max(0, Math.Max(row * Fine - Fine / 2 - y, y - (row * Fine + Fine / 2)));
                    if (dx * dx + dy * dy > reach * reach)
                        continue;
                    int c = column - _column0, r = row - _row0;
                    if (c < 0 || r < 0 || c >= _columns || r >= _rows || !_owned[r * _columns + c])
                        return false;
                }
            return true;
        }

        /// <summary>The distance to the shore at a place, evenly between the four samples round it.</summary>
        double ShoreAt(int x, int y)
        {
            int column = Floor(x, Fine), row = Floor(y, Fine);
            double tx = (x - column * Fine) / (double)Fine, ty = (y - row * Fine) / (double)Fine;
            double At(int c, int r) => c < _column0 || r < _row0 || c >= _column0 + _columns || r >= _row0 + _rows ? ContinentTiles.SeaShore : WorldTile.ShoreOf(_shore[(r - _row0) * _columns + c - _column0]);
            return (At(column, row) * (1 - tx) + At(column + 1, row) * tx) * (1 - ty) + (At(column, row + 1) * (1 - tx) + At(column + 1, row + 1) * tx) * ty;
        }

        bool IsEven(int cell, double room, double even)
        {
            var reach = (int)Math.Ceiling(room / WorldTile.Step);
            var (least, most) = (float.MaxValue, float.MinValue);
            for (var row = -reach; row <= reach; row++)
                for (var column = -reach; column <= reach; column++)
                {
                    int c = cell % _columns + column, r = cell / _columns + row;
                    if (c < 0 || r < 0 || c >= _columns || r >= _rows)
                        return false;
                    var height = _heights[r * _columns + c];
                    (least, most) = (Math.Min(least, height), Math.Max(most, height));
                }
            return most - least <= even;
        }

        int BinOf(int cell) => cell / _columns / Bin * _binColumns + cell % _columns / Bin;

        /// <summary>How far a point is from the nearest road or river, less for each line what <paramref name="less"/> says.</summary>
        double FromLines(int cell, double x, double y, Func<Line, double> less)
        {
            var nearest = double.PositiveInfinity;
            foreach (var line in _lines[BinOf(cell)] ?? [])
                nearest = Math.Min(nearest, line.DistanceTo(x, y) - less(line));
            return nearest;
        }

        double FromPlaces(int cell, double x, double y)
        {
            var nearest = double.PositiveInfinity;
            foreach (var round in _rounds[BinOf(cell)] ?? [])
                if (round.Place)
                    nearest = Math.Min(nearest, Math.Sqrt((round.X - x) * (round.X - x) + (round.Y - y) * (round.Y - y)));
            return nearest;
        }

        bool[] ZonesOf(IReadOnlyList<string> zones)
        {
            if (_zones is null)
            {
                _zones = new byte[_cover.Length];
                var ids = _region.Record.Zones.Select(z => z.Id).ToList();
                for (var cell = 0; cell < _zones.Length; cell++)
                    if (_owned[cell])
                    {
                        int column = _column0 + cell % _columns, row = _row0 + cell / _columns;
                        var local = _region.ToLocal(new(column * WorldTile.Step, row * WorldTile.Step));
                        _zones[cell] = (byte)ids.IndexOf(_region.WildAt(new(local.X + Strays(0x78, column, row), local.Y + Strays(0x79, column, row))).Id!);
                    }
            }
            var wanted = zones.Select(z => _region.Record.Zones.Select(own => own.Id).ToList().IndexOf(z)).ToHashSet();
            return [.. _zones.Select((z, i) => _owned[i] && wanted.Contains(z))];
        }

        // How far a zone's edge lies beside where its shapes have it, in the region's units: they are ruled and round, and what is strewn up to them would show it.
        // Two waves of chance, one over the other.
        static double Strays(ulong seed, int column, int row) => Wave(seed, 40, column, row) * (ZoneStray - ZoneStray / 3) + Wave(seed, 10, column, row) * (ZoneStray / 3);

        // How much of a rule's raggedness (WorldScatter.Ragged) holds at a place, 0 to 1: the same for all rules there. Two waves of a few trees' widths.
        static double More(int column, int row) => Math.Clamp(0.5 + 0.55 * Wave(0x6D6F7265, 9, column, row) + 0.45 * Wave(0x6D6F7265, 4, column, row), 0, 1);

        // A wave of chance, -1 to 1, evenly between the corners of squares of so many samples.
        static double Wave(ulong seed, int side, int column, int row)
        {
            int c = Floor(column, side), r = Floor(row, side);
            double x = (column - c * side) / (double)side, y = (row - r * side) / (double)side;
            double At(int across, int down) => (Chance(seed + (ulong)side, c + across, r + down) >> 44) / (double)(1 << 19) - 1;
            return (At(0, 0) * (1 - x) + At(1, 0) * x) * (1 - y) + (At(0, 1) * (1 - x) + At(1, 1) * x) * y;
        }

        /// <summary>
        /// The ground each cell counts as for things that stray so far: that of a place some way off. A bit less than half of the way is a wave that is the same for a few trees' widths, so the edge
        /// between two of the rule's grounds wanders; the rest is chance, so on the way out over it fewer and fewer places still count as the ground inside, and as many
        /// inside no longer do. What strays far, as two closed woods do into each other, does so by patches with room for a few of its things: by single cells the kind that is
        /// strewn first would find a free one nearly everywhere, and the edge would be a line again. The same for every rule that strays as far: what one kind leaves the other takes.
        /// </summary>
        byte[] Strayed(double strays, bool[] on)
        {
            const double Wandering = 0.21, Scattered = 0.7;                    // (Along both ways, so 0.3 at most, and a round.)
            var samples = strays * _scale / WorldTile.Step;
            var side = Math.Clamp((int)(samples / StrayPatch), 1, Patch);
            var strayed = new byte[_cover.Length];
            for (var cell = 0; cell < strayed.Length; cell++)
            {
                strayed[cell] = _cover[cell];
                if (!_owned[cell] || !on[_cover[cell]])
                    continue;
                int column = cell % _columns, row = cell / _columns, x = _column0 + column, y = _row0 + row;
                var chance = side > 1 ? Mixed(PatchAt(0x7374726179, side, x, y)) : Chance(0x7374726179, x, y);
                var ((cos, sin), far) = (_all._turns[(byte)chance], Math.Sqrt((chance >> 40) / (double)(1 << 24)) * Scattered);
                int c = column + (int)Math.Floor((cos * far + Wandering * Wave(0x65617374, 14, x, y)) * samples + 0.5), r = row + (int)Math.Floor((sin * far + Wandering * Wave(0x736F757468, 14, x, y)) * samples + 0.5);
                // (Off the region's ground and on a ground the rule doesn't name it counts as what it is.)
                if (c >= 0 && r >= 0 && c < _columns && r < _rows && r * _columns + c is var there && on[_cover[there]])
                    strayed[cell] = _cover[there];
            }
            return strayed;
        }

        /// <summary>
        /// How far each cell of these grounds is from the nearest cell that is none of them, in the region's units, middle to middle. Where the region has no ground
        /// (past a border's blend) is no edge: the wood goes on there as the neighbour's.
        /// </summary>
        float[] EdgesOf(bool[] on)
        {
            // The square of the distance, first down and up each column, then along each row: the lowest of the parabolas over it.
            const double Far = 1e12;
            var squares = new double[_cover.Length];
            for (var column = 0; column < _columns; column++)
            {
                double away = Far;
                for (var row = 0; row < _rows; row++)
                {
                    var cell = row * _columns + column;
                    away = _cover[cell] != None && (!on[_cover[cell]] || _shore[cell] <= 0) ? 0 : Math.Min(Far, away + 1);
                    squares[cell] = away;
                }
                away = Far;
                for (var row = _rows - 1; row >= 0; row--)
                {
                    var cell = row * _columns + column;
                    away = Math.Min(squares[cell], away + 1);
                    squares[cell] = away >= Far ? Far : away * away;
                }
            }
            var edges = new float[_cover.Length];
            var (lowest, from) = (new int[_columns], new double[_columns + 1]);
            for (var row = 0; row < _rows; row++)
            {
                var line = squares.AsSpan(row * _columns, _columns);
                var k = 0;
                (lowest[0], from[0], from[1]) = (0, double.NegativeInfinity, double.PositiveInfinity);
                for (var q = 1; q < _columns; q++)
                {
                    double Meets(ReadOnlySpan<double> f, int p) => (f[q] + (double)q * q - (f[p] + (double)p * p)) / (2.0 * q - 2.0 * p);
                    var s = Meets(line, lowest[k]);
                    while (s <= from[k])
                        s = Meets(line, lowest[--k]);
                    (lowest[++k], from[k], from[k + 1]) = (q, s, double.PositiveInfinity);
                }
                k = 0;
                for (var q = 0; q < _columns; q++)
                {
                    while (from[k + 1] < q)
                        k++;
                    edges[row * _columns + q] = (float)(Math.Sqrt((double)(q - lowest[k]) * (q - lowest[k]) + line[lowest[k]]) * WorldTile.Step / _scale);
                }
            }
            return edges;
        }

        /// <summary>What stands where, by squares of one size.</summary>
        sealed class Grid
        {
            readonly double _side;
            readonly int _x0, _y0, _columns, _rows;
            readonly int[] _first;
            readonly List<(Standing Standing, int Next)> _all = [];
            double _most;

            public Grid(Work work, double side)
            {
                _side = Math.Max(side, WorldTile.Step) / Unit;
                (_x0, _y0) = (work._column0 * Fine - Fine, work._row0 * Fine - Fine);
                (_columns, _rows) = ((int)((work._columns + 2) * Fine / _side) + 1, (int)((work._rows + 2) * Fine / _side) + 1);
                _first = new int[_columns * _rows];
                Array.Fill(_first, -1);
            }

            int Column(double x) => Math.Clamp((int)Math.Floor((x - _x0) / _side), 0, _columns - 1);
            int Row(double y) => Math.Clamp((int)Math.Floor((y - _y0) / _side), 0, _rows - 1);

            public void Add(Standing standing)
            {
                var at = Row(standing.Y) * _columns + Column(standing.X);
                _all.Add((standing, _first[at]));
                _first[at] = _all.Count - 1;
                _most = Math.Max(_most, standing.Room);
            }

            /// <summary>Whether something stands nearer than both rooms together, or, with a <paramref name="distance"/>, nearer than that.</summary>
            public bool HasNear(int x, int y, double room, double? distance = null)
            {
                var reach = (distance ?? room + _most) / Unit;
                for (var row = Row(y - reach); row <= Row(y + reach); row++)
                    for (var column = Column(x - reach); column <= Column(x + reach); column++)
                        for (var i = _first[row * _columns + column]; i >= 0; i = _all[i].Next)
                        {
                            var (standing, _) = _all[i];
                            double dx = standing.X - (double)x, dy = standing.Y - (double)y, apart = (distance ?? room + standing.Room) / Unit;
                            if (dx * dx + dy * dy < apart * apart)
                                return true;
                        }
                return false;
            }
        }
    }

    // ---------------- Whole numbers and chance ----------------

    static int Floor(int value, int by) => value >= 0 ? value / by : -((by - 1 - value) / by);

    /// <summary>A turn in 256ths of a whole one, clockwise.</summary>
    static int TurnOf(double degrees) => (int)Math.Floor(degrees / Placement.TurnStep + 0.5) & 255;

    /// <summary>The cosines and sines of the 256 turns, out of roots alone, which every machine takes alike.</summary>
    static (double Cos, double Sin)[] Turns()
    {
        // From a quarter turn halved six times to a 256th of a whole one.
        double cos = 0;
        for (var i = 0; i < 6; i++)
            cos = Math.Sqrt((1 + cos) / 2);
        var sin = Math.Sqrt(1 - cos * cos);
        var turns = new (double Cos, double Sin)[256];
        turns[0] = (1, 0);
        for (var i = 1; i < 64; i++)
            turns[i] = (turns[i - 1].Cos * cos - turns[i - 1].Sin * sin, turns[i - 1].Sin * cos + turns[i - 1].Cos * sin);
        for (var i = 64; i < 256; i++)
            turns[i] = (-turns[i - 64].Sin, turns[i - 64].Cos);
        return turns;
    }

    static ulong Mixed(ulong x)
    {
        x = (x ^ x >> 30) * 0xBF58476D1CE4E5B9;
        x = (x ^ x >> 27) * 0x94D049BB133111EB;
        return x ^ x >> 31;
    }

    /// <summary>A chance that hangs on a place alone (and a seed).</summary>
    static ulong Chance(ulong seed, int x, int y) => Mixed(Mixed(seed + 0x9E3779B97F4A7C15 * (uint)x) + 0xC2B2AE3D27D4EB4F * (uint)y);

    static ulong Seed(string text)
    {
        ulong hash = 0xCBF29CE484222325;
        foreach (var b in Encoding.UTF8.GetBytes(text))
            hash = (hash ^ b) * 0x100000001B3;
        return Mixed(hash);
    }
}
