using System.Numerics;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Screens.Battle;

/// <summary>Where a fighter stands on the stage, CSS px: its box, its feet in the box, the figure's scale and its depth (what is nearer lies over what is farther).</summary>
readonly record struct BattlePlace(float Left, float Top, float Width, float Height, Vector2 Feet, float Scale, int Depth)
{
    /// <summary>Where its feet are on the stage.</summary>
    public Vector2 Ground => new(Left + Feet.X, Top + Feet.Y);
}

/// <summary>
/// Where the fighters stand (GM5 step C4; the old stage's <c>FORMATIONS</c> and <c>layout</c>,
/// <c>old-game/scripts/battle-stage.js</c>, held to it number by number): the party on the left, the enemies on the right,
/// each side in its formation by its number, the ones behind smaller, more of them smaller still. The plates stand by these
/// numbers, and the figures by the same on the ground (<see cref="BattleView"/>). A scale of 1 is a stage 285 px high.
/// </summary>
static class BattlePlaces
{
    /// <summary>The turn list's room on the right, and in a stage narrower than <see cref="CompactBelow"/>.</summary>
    public const int TurnWidth = 150, CompactTurnWidth = 58;

    public const int CompactBelow = 760;

    /// <summary>The height of the stage at which a scale of 1 is 1 px (<c>unit</c>).</summary>
    public const float StageHeight = 285;

    /// <summary>The ground the fighters stand on: from its back to its front, as shares of the stage's height.</summary>
    public const float GroundBack = .47f, GroundFront = .9f;

    /// <summary>The box of a fighter of a human's size at scale 1 and its feet in it, looking right: the old drawn human's. Another's is as much larger or smaller as it is.</summary>
    public static readonly (float Width, float Height, float FeetX, float FeetY) Figure = (91, 114.6f, 31.5f, 110.6f);

    /// <summary>The narrowest plate with a name, px (the old <c>min-width</c>).</summary>
    public const float Plate = 74;

    // Across the side's half from the outer edge (1: the middle of the stage) and depth (0: at the back).
    static readonly (float Across, float Depth)[][] Formations =
    [
        [(.62f, .55f)],
        [(.7f, .3f), (.5f, .82f)],
        [(.74f, .5f), (.47f, .16f), (.45f, .88f)],
        [(.76f, .3f), (.72f, .86f), (.46f, .1f), (.42f, .6f)],
        [(.78f, .5f), (.6f, .1f), (.58f, .92f), (.36f, .34f), (.34f, .76f)],
        [(.78f, .3f), (.76f, .86f), (.55f, .08f), (.53f, .6f), (.3f, .32f), (.28f, .9f)],
        [(.8f, .5f), (.62f, .1f), (.6f, .92f), (.42f, .34f), (.4f, .78f), (.22f, .08f), (.2f, .6f)],
        [(.8f, .28f), (.78f, .84f), (.6f, .06f), (.58f, .56f), (.4f, .3f), (.38f, .9f), (.2f, .08f), (.18f, .6f)],
    ];

    /// <summary>
    /// The places of a side's fighters on a stage <paramref name="width"/> × <paramref name="height"/>, in the order given;
    /// <paramref name="sizes"/>: each one's size beside a human's (1). The party takes the formation's places in its own
    /// order, the enemies by their size, the smallest first, so that the large ones stand behind.
    /// </summary>
    public static BattlePlace[] Of(BattleSide side, IReadOnlyList<float> sizes, float width, float height)
    {
        var count = sizes.Count;
        var half = HalfOf(width);
        float back = height * GroundBack, front = height * GroundFront;
        var crowd = count > 6 ? .72f : count > 4 ? .8f : count > 2 ? .9f : 1;
        var (widest, highest) = count > 4 ? (.44f, .5f) : count > 2 ? (.56f, .58f) : (.86f, .66f);
        var most = MathF.Min(half * widest / Figure.Width, height * highest / Figure.Height);
        var places = new BattlePlace[count];
        var order = Enumerable.Range(0, count);
        var slot = 0;
        foreach (var i in side == BattleSide.Party ? order : order.OrderBy(i => sizes[i]))
        {
            var (across, depth) = Slot(slot++, count);
            var scale = MathF.Min(height / StageHeight * sizes[i] * crowd * (.88f + .12f * depth), most);
            var x = side == BattleSide.Party ? half * across : half * 2 - half * across;
            var y = back + (front - back) * depth;
            // The enemies look left: mirrored.
            var feet = new Vector2(side == BattleSide.Party ? Figure.FeetX : Figure.Width - Figure.FeetX, Figure.FeetY) * scale;
            places[i] = new(x - feet.X, y - feet.Y, Figure.Width * scale, Figure.Height * scale, feet, scale, 10 + (int)MathF.Round(depth * 100));
        }
        return places;
    }

    /// <summary>
    /// How far a body that lies on its back reaches from its place, metres of its own: over its head, its weapon beside it, and before
    /// its feet, where its foe stands; and how far up or down the stage it keeps from another body, and from somebody's feet.
    /// </summary>
    const float OverHead = 1.4f, BeforeFeet = .7f, FromBodies = .8f, FromFeet = .5f;

    /// <summary>Where whoever falls beside its foe may come to lie, from there, metres: (back from the foe, down the stage).</summary>
    static readonly (float Back, float Down)[] Spots =
        [.. from back in new[] { 0, 2.2f } from step in Enumerable.Range(3, 10) from side in new[] { -1, 1 } select (back, side * step * .2f)];

    /// <summary>What a spot costs that isn't quite free, against one that is a metre further back, and one further up or down the stage.</summary>
    const float Tight = 6, Further = .5f;

    /// <summary>One who lies on the stage: its feet, px, the way it looks (1: to the right) and its metre, px.</summary>
    public readonly record struct Body(Vector2 At, int Side, float Metre);

    /// <summary>
    /// Where <paramref name="falls"/>, struck beside its foe, comes to lie on a stage <paramref name="height"/> px high (GM5-176): a
    /// little up or down the stage from there, in none who lies already and under nobody's <paramref name="feet"/> (px): the places
    /// of all, and where the next ones stand at that foe. Where that is too far off, a little nearer to them.
    /// </summary>
    public static Vector2 SpotOf(Body falls, IReadOnlyList<Body> lying, IReadOnlyList<Vector2> feet, float height)
    {
        var down = falls.Metre * MathF.Sin(BattleView.Elevation * MathF.PI / 180);
        // 1 and more: free of it.
        float From(Vector2 at, Vector2 other, (float From, float To) reach, float keeps)
        {
            var (from, to) = Reach(falls with { At = at });
            return from < reach.To && reach.From < to ? MathF.Abs(at.Y - other.Y) / down / keeps : 1;
        }
        float Free(Vector2 at) => feet.Append(falls.At).Select(foot => From(at, foot, (foot.X - .35f * falls.Metre, foot.X + .35f * falls.Metre), FromFeet))
            .Concat(lying.Select(body => From(at, body.At, Reach(body), FromBodies))).Min();
        return Spots.Select(spot => (At: falls.At + new Vector2(-falls.Side * spot.Back * falls.Metre, spot.Down * down), Costs: spot.Back + Further * MathF.Abs(spot.Down)))
            .Where(spot => spot.At.Y >= height * GroundBack && spot.At.Y <= height * GroundFront).DefaultIfEmpty((At: falls.At, 0))
            .MinBy(spot => spot.Costs + Tight * MathF.Max(0, 1 - Free(spot.At))).At;
    }

    // From where to where across the stage a body lies.
    static (float From, float To) Reach(Body body)
    {
        var (head, feet) = (body.At.X - body.Side * OverHead * body.Metre, body.At.X + body.Side * BeforeFeet * body.Metre);
        return (MathF.Min(head, feet), MathF.Max(head, feet));
    }

    /// <summary>
    /// How much room the plate of each of a side's <paramref name="count"/> fighters has beside its neighbour's, px. Under
    /// <see cref="Plate"/> even the narrowest lie over each other: from 13 a side on a stage 1256 px wide (a window of
    /// 1280), from 15 on the widest (1500), from 9 where it is 940 or narrower. Up to eight have room (they stand in formation).
    /// </summary>
    public static float RoomOf(int count, float width) => count <= Formations.Length ? float.PositiveInfinity : HalfOf(width) * Apart(count);

    static float HalfOf(float width) => (width - (width < CompactBelow ? CompactTurnWidth : TurnWidth) - 10) / 2;

    // Between neighbours in one of the two rows, of the side's half.
    static float Apart(int count) => .74f / ((count + 1) / 2 - 1);

    // Up to eight have places of their own; more stand in two staggered rows.
    static (float Across, float Depth) Slot(int index, int count)
    {
        if (count <= Formations.Length)
            return Formations[count - 1][index];
        var column = index / 2;
        return (.84f - column * Apart(count), index % 2 == 1 ? .82f : .22f + column % 2 * .12f);
    }
}
