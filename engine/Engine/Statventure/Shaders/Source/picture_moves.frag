#version 460
// What moves in a painted picture (MovingPicture.cs), premultiplied: the light that dims a little, cut-outs that stand still, flames bent from
// their foot up, steam, sparks. All of it follows from the time by smooth noise, which never comes round again.
#include "picture_moves_types.glsl"

layout(location = 0) flat in uint vIndex;
layout(location = 1) in vec2 vAt;
layout(location = 0) out vec4 outColor;

float grain(ivec2 cell)
{
    uvec2 q = uvec2(cell) * uvec2(1597334677u, 3812015801u);
    uint n = (q.x ^ q.y) * 1597334677u;
    return float((n ^ (n >> 15)) & 0xffffu) / 32767.5 - 1.0;
}

// From -1 to 1, smooth, a cell a unit.
float noise(vec2 p)
{
    ivec2 cell = ivec2(floor(p));
    vec2 f = p - vec2(cell);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(grain(cell), grain(cell + ivec2(1, 0)), f.x), mix(grain(cell + ivec2(0, 1)), grain(cell + ivec2(1, 1)), f.x), f.y);
}

// How much of the painted light is left here.
float light(vec2 at)
{
    if (pc.dim == vec3(0.0))
        return 1.0;
    vec2 on = clamp(at / pc.pictureSize * pc.mapSize, vec2(0.5), pc.mapSize - 0.5);
    vec3 share = sampleTextureLod(pc.sheet, SAMPLER_LINEAR_CLAMP, on / pc.sheetSize, 0.0).rgb;
    return clamp(1.0 - dot(share, pc.dim), 0.0, 1.0);
}

// The cut-out where `at` of the picture is on it: nothing outside it.
vec4 cut(MovingQuad q, vec2 at)
{
    vec2 on = at - q.place.xy, size = q.place.zw - q.place.xy;
    vec2 inside = clamp(min(on, size - on) + 0.5, 0.0, 1.0);
    vec4 c = sampleTextureLod(pc.sheet, SAMPLER_LINEAR_CLAMP, (q.sheet + clamp(on, vec2(0.5), size - 0.5)) / pc.sheetSize, 0.0);
    return c * inside.x * inside.y;
}

vec4 flame(MovingQuad q)
{
    // Measured by the flame: a cell of the noise is a tongue, and the noise climbs as the hot air does.
    float up = (q.foot - vAt.y) / q.high, x = vAt.x / q.high, t = pc.time + q.seed, y = vAt.y / q.high;
    float grow = 1.0 + q.strength * (0.08 + 0.28 * noise(vec2(x * 2.6 + q.seed, t * 1.25)) + 0.16 * noise(vec2(x * 6.0 + 31.0, y * 1.7 + t * 2.6)));
    float climb = y * 2.2 + t * 1.9;
    float sway = 0.09 * q.strength * pow(clamp(up, 0.0, 1.2), 1.2) * (noise(vec2(x * 1.6 + q.seed, climb)) + 0.55 * noise(vec2(x * 4.4 + 50.0, climb * 2.1 + 9.0)));
    return cut(q, vec2(vAt.x + sway * q.high, q.foot - (q.foot - vAt.y) / max(grow, 0.5)));
}

vec4 steam(MovingQuad q)
{
    vec2 from = q.place.xy;
    float wide = q.place.z, up = (from.y - vAt.y) / q.place.w, t = pc.time + q.seed;
    if (up > 1.0)
        return vec4(0.0);
    // The plume of paint.py, its bends climbing.
    float high = max(up, 0.0), r = wide * (1.0 + 1.3 * high), under = max(vAt.y - from.y, 0.0) / (1.15 * wide);
    float bend = 0.9 * wide * (0.4 + high) * (noise(vec2(up * 2.2 - t * 0.42, q.seed)) + 0.5 * noise(vec2(up * 4.6 - t * 0.75, q.seed + 7.0)));
    float away = (vAt.x - from.x - bend) / r;
    float thick = exp(-(away * away + under * under) * 1.4) * pow(1.0 - high, 0.8);
    vec2 p = vec2(vAt.x - bend * 0.7, vAt.y) / (2.4 * wide);
    float rise = t * 0.40 * q.place.w / (2.4 * wide);
    float wisps = noise(p * vec2(1.7, 1.1) + vec2(q.seed, rise)) + 0.6 * noise(p * vec2(3.6, 2.2) + vec2(q.seed + 3.0, rise * 2.1)) + 0.35 * noise(p * vec2(7.0, 4.4) + vec2(q.seed + 9.0, rise * 4.3));
    float a = thick * (0.35 + 0.65 * smoothstep(-0.55, 0.60, wisps)) * q.color.a;
    return vec4(q.color.rgb, 1.0) * a;
}

vec4 spark(MovingQuad q)
{
    vec2 a = q.place.xy, b = q.place.zw - a, p = vAt - a;
    float along = clamp(dot(p, b) / max(dot(b, b), 1e-4), 0.0, 1.0);
    float off = length(p - b * along) / q.high;
    // A hard little core and a faint glow, laid over as light.
    float core = 1.0 - smoothstep(0.6, 1.4, off), glow = 0.22 * exp(-off * off * 0.2);
    float bright = q.color.a * mix(1.0, 0.25, along);
    return vec4(q.color.rgb * (core + glow) * bright, core * bright * 0.8);
}

void main()
{
    MovingQuad q = pc.quads.items[vIndex];
    if (q.kind == LIGHT)
        outColor = vec4(0.0, 0.0, 0.0, 1.0 - light(vAt));
    else if (q.kind == STILL)
    {
        vec4 c = cut(q, vAt);
        outColor = vec4(c.rgb * light(vAt), c.a);
    }
    else if (q.kind == FLAME)
        outColor = flame(q);
    else if (q.kind == STEAM)
        outColor = steam(q);
    else
        outColor = spark(q);
}
