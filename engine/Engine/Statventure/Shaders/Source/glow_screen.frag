#version 460
// The new-style glow laid on (Docs/Renderer-3D.md, "New-style glow, how it's made"; GM3-P60, the user's Q28): step 9's compose.py in
// 8-bit sRGB, as Pillow made it. The halo is the wide blur times 0.88 and the tight one times 0.4 (compose.py's 1.1 and
// 0.5 times its gain 0.8), each rounded down, added; it is screened over the view, its lines included:
// 1 − (1 − view)(1 − halo), so it lies over everything, the glowing part's own model too, and only what held the glow
// out in its source keeps it off. Over a view's transparent pixels (premultiplied) it lies as a screen lies over whatever
// the view is laid on: its colour added, the view's and what lies behind it keeping 1 − halo, the alpha by the halo's
// strongest channel.
#include "common.glsl"

layout(push_constant, scalar) uniform Push
{
    uint scene;
    uint wide;
    uint core;
} pc;

layout(location = 0) in vec2 vUv;
layout(location = 0) out vec4 outColor;

float encode(float c) { return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1.0 / 2.4) - 0.055; }
float decode(float c) { return c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4); }

vec4 fetch(uint index, ivec2 p)
{
    return texelFetch(sampler2D(Textures[nonuniformEXT(index)], Samplers[SAMPLER_NEAREST_CLAMP]), p, 0);
}

void main()
{
    ivec2 p = ivec2(gl_FragCoord.xy);
    vec4 view = fetch(pc.scene, p);
    // Pillow's blurs are 8-bit pixels; compose.py's point() rounds each product down (a hair over, for the products
    // that are whole: 25 × 0.88).
    vec3 wide = round(clamp(fetch(pc.wide, p).rgb, 0.0, 1.0) * 255.0);
    vec3 core = round(clamp(fetch(pc.core, p).rgb, 0.0, 1.0) * 255.0);
    vec3 halo = min(floor(wide * 0.88 + 0.001) + floor(core * 0.4 + 0.001), vec3(255.0));
    vec3 straight = view.a > 0.0 ? view.rgb / view.a : vec3(0.0);
    vec3 under = round(vec3(encode(straight.r), encode(straight.g), encode(straight.b)) * view.a * 255.0);
    // ImageChops.screen: 255 − (255 − view)(255 − halo) / 255, the quotient rounded down.
    vec3 colour = (255.0 - floor((255.0 - under) * (255.0 - halo) / 255.0 + 0.0001)) / 255.0;
    float a = 1.0 - (1.0 - view.a) * (1.0 - max(halo.r, max(halo.g, halo.b)) / 255.0);
    vec3 result = a > 0.0 ? colour / a : vec3(0.0);
    outColor = vec4(vec3(decode(result.r), decode(result.g), decode(result.b)) * a, a);
}
