#version 460
// Glow, pass 2 (Docs/Renderer-3D.md, "Glow"): one pass of Pillow's GaussianBlur, which the
// lizardman's compose.py used: an extended box (2·radius + 1 pixels at full weight, one more at each
// end at the fractional weight), three passes along each axis, the image's edge pixels repeated.
// Premultiplied colour, as compose.py blurred "RGBa". With encode (the new-style glow's first pass, "New-style glow,
// how it's made"), the source is the glow's resolved colours (linear, premultiplied by their coverage), taken as step 9's
// compose.py took Blender's glow pass: sRGB pixels laid over black (each sRGB-encoded, times its coverage). The PNG and
// each of Pillow's passes are 8-bit; rounded so, the halo moved by a hundredth of a level on average over the glow's
// scenes, which no test can tell, so the blur stays in floats.
#include "common.glsl"

layout(push_constant, scalar) uniform Push
{
    uint source;
    int radius;
    float fraction;
    int horizontal;
    vec2 size;
    int encode;
} pc;

layout(location = 0) in vec2 vUv;
layout(location = 0) out vec4 outColor;

float encodeChannel(float c)
{
    return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1.0 / 2.4) - 0.055;
}

vec4 fetch(ivec2 p)
{
    vec4 value = texelFetch(sampler2D(Textures[nonuniformEXT(pc.source)], Samplers[SAMPLER_NEAREST_CLAMP]), p, 0);
    if (pc.encode == 0)
        return value;
    vec3 straight = value.a > 0.0 ? clamp(value.rgb / value.a, 0.0, 1.0) : vec3(0.0);
    return vec4(vec3(encodeChannel(straight.r), encodeChannel(straight.g), encodeChannel(straight.b)) * value.a, 1.0);
}

void main()
{
    ivec2 p = ivec2(gl_FragCoord.xy);
    ivec2 step = pc.horizontal != 0 ? ivec2(1, 0) : ivec2(0, 1);
    ivec2 last = ivec2(pc.size) - 1;
    vec4 sum = vec4(0.0);
    for (int k = -pc.radius - 1; k <= pc.radius + 1; k++)
    {
        vec4 value = fetch(clamp(p + step * k, ivec2(0), last));
        sum += value * (abs(k) == pc.radius + 1 ? pc.fraction : 1.0);
    }
    outColor = sum / (2.0 * (float(pc.radius) + pc.fraction) + 1.0);
}
