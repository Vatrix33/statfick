// What moves in a painted picture (MovingPicture.cs): one quad as drawn, and what a draw pushes. Places are in the picture's
// pixels, those on the sheet in the sheet's.
#include "common.glsl"

const uint LIGHT = 0u, STILL = 1u, FLAME = 2u, STEAM = 3u, SPARK = 4u;

struct MovingQuad
{
    vec4 area;                      // what it can cover: left, top, right, bottom
    vec4 place;                     // a cut-out's place; steam: where it rises from, its width, its height; a spark: its two ends
    vec4 color;                     // steam: colour and thickness; a spark: colour and brightness
    vec2 sheet;                     // where the cut-out's corner is on the sheet
    float foot, high, strength;     // a flame's; high: a spark's radius
    float seed;                     // so that no two move alike
    uint kind;
};
layout(buffer_reference, scalar) readonly buffer MovingQuads { MovingQuad items[]; };
layout(push_constant, scalar) uniform MovingPush
{
    MovingQuads quads;
    vec2 size;                      // the target's
    vec2 origin;                    // where the picture's corner lies in it
    float scale;                    // its pixels a pixel of the picture
    float time;                     // seconds
    vec2 sheetSize;
    vec2 mapSize;
    vec2 pictureSize;
    vec3 dim;                       // how much of each light is gone now
    uint sheet;
} pc;
