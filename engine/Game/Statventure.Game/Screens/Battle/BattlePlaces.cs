using System.Numerics;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Screens.Battle;

/// <summary>Where a fighter stands on the stage, CSS px: its box, its feet in the box, the figure's scale and its depth (what is nearer lies over what is farther).</summary>
readonly record struct BattlePlace(float Left, float Top, float Width, float Height, Vector2 Feet, float Scale, int Depth);

/// <summary>
/// Where the fighters stand (GM5 step C2; the old stage's <c>FORMATIONS</c> and <c>layout</c>,
/// <c>old-game/scripts/battle-stage.js</c>): the party on the left, the enemies on the right, each side in its formation by
/// its number, the ones behind smaller. <b>Step C4 replaces this</b> by the stage's own: there a figure stands in 3D and its
/// plate follows it. Until then no figure is there, and every plate stands where an old figure of a human's size had it
/// (<see cref="Figure"/>).
/// </summary>
static class BattlePlaces
{
    /// <summary>The turn list's room on the right, and in a stage narrower than <see cref="CompactBelow"/>.</summary>
    public const int TurnWidth = 150, CompactTurnWidth = 58;

    public const int CompactBelow = 760;

    /// <summary>The old drawn human's box and feet at scale 1, looking right.</summary>
    static readonly (float Width, float Height, float FeetX, float FeetY) Figure = (91, 114.6f, 31.5f, 110.6f);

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

    /// <summary>The place of the <paramref name="index"/>th of <paramref name="count"/> on a side of a stage <paramref name="width"/> × <paramref name="height"/>.</summary>
    public static BattlePlace Of(BattleSide side, int index, int count, float width, float height)
    {
        var half = (width - (width < CompactBelow ? CompactTurnWidth : TurnWidth) - 10) / 2;
        float groundTop = height * .47f, groundBottom = height * .9f;
        var (across, depth) = Slot(index, count);
        var crowd = count > 6 ? .72f : count > 4 ? .8f : count > 2 ? .9f : 1;
        var (widest, highest) = count > 4 ? (.44f, .5f) : count > 2 ? (.56f, .58f) : (.86f, .66f);
        var scale = MathF.Min(height / 285 * crowd * (.88f + .12f * depth), MathF.Min(half * widest / Figure.Width, height * highest / Figure.Height));
        var x = side == BattleSide.Party ? half * across : half * 2 - half * across;
        var y = groundTop + (groundBottom - groundTop) * MathF.Min(1, depth);
        // The enemies look left: mirrored.
        var feet = new Vector2(side == BattleSide.Party ? Figure.FeetX : Figure.Width - Figure.FeetX, Figure.FeetY) * scale;
        return new(x - feet.X, y - feet.Y, Figure.Width * scale, Figure.Height * scale, feet, scale, 10 + (int)MathF.Round(depth * 100));
    }

    static (float Across, float Depth) Slot(int index, int count)
    {
        if (count <= Formations.Length)
            return Formations[count - 1][index];
        var columns = (count + 1) / 2;
        var column = index / 2;
        return (.84f - column * (.74f / Math.Max(1, columns - 1)), index % 2 == 1 ? .82f : .22f + column % 2 * .12f);
    }
}
