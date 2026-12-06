#version 460
// Ink lines, pass 2 (Docs/Renderer-3D.md, "Ink lines"): each line centred on the edge points
// ink_edges.frag found: where an edge crosses the middle of a pixel and its right (lower)
// neighbour, and the nearest points on the meshes' feature edges (inner lines). The line covers what lies within half its width of an edge point, so ends come out
// round and coverage falls off over a pixel. Drawn over the 3D view with straight alpha. A new-style model's lines
// (ink_edges.frag's bits 21-23: Docs/Renderer-3D.md, "New-style models") are covered on their own, in the new-style
// ink: a pixel takes the ink of the lines that cover it most (the view's ink where they cover it alike).
#include "common.glsl"

layout(set = 0, binding = 0) uniform utexture2D UintTextures[];
layout(push_constant, scalar) uniform Push
{
    uint edges;
    int reach;
    vec2 size;
    float outlineHalf;
    float innerHalf;
    vec4 ink;
    vec4 newStyleInk;
} pc;

layout(location = 0) in vec2 vUv;
layout(location = 0) out vec4 outColor;

void main()
{
    ivec2 q = ivec2(gl_FragCoord.xy);
    ivec2 size = ivec2(pc.size);
    // [0]: the view's ink, [1]: the new-style ink.
    float outline[2] = float[](1e9, 1e9);
    float inner[2] = float[](1e9, 1e9);
    for (int dy = -pc.reach; dy <= pc.reach; dy++)
        for (int dx = -pc.reach; dx <= pc.reach; dx++)
        {
            ivec2 c = q + ivec2(dx, dy);
            if (c.x < 0 || c.y < 0 || c.x >= size.x || c.y >= size.y)
                continue;
            uint e = texelFetch(usampler2D(UintTextures[nonuniformEXT(pc.edges)], Samplers[SAMPLER_NEAREST_CLAMP]), c, 0).x;
            if (e == 0u)
                continue;
            // Pixel c's edge points, from this pixel's centre: the crossing lies (count) / 4 from
            // c's left (top), on the middle row (column) of c.
            uint right = e & 31u;
            uint down = (e >> 5) & 31u;
            if ((e & (1u << 10)) != 0u)
            {
                vec2 offset = (vec2((e >> 11) & 31u, (e >> 16) & 31u) / 31.0 * 2.0 - 1.0) * 0.75;
                int s = int((e >> 23) & 1u);
                inner[s] = min(inner[s], length(vec2(dx, dy) + offset));
            }
            if (right != 0u)
            {
                float d = length(vec2(dx, dy) + vec2(float((right >> 2) + 1u) / 4.0 - 0.5, 0.0));
                int s = int((e >> 21) & 1u);
                if ((right & 3u) == 1u) inner[s] = min(inner[s], d); else outline[s] = min(outline[s], d);
            }
            if (down != 0u)
            {
                float d = length(vec2(dx, dy) + vec2(0.0, float((down >> 2) + 1u) / 4.0 - 0.5));
                int s = int((e >> 22) & 1u);
                if ((down & 3u) == 1u) inner[s] = min(inner[s], d); else outline[s] = min(outline[s], d);
            }
        }
    float viewInk = max(clamp(pc.outlineHalf - outline[0] + 0.5, 0.0, 1.0), clamp(pc.innerHalf - inner[0] + 0.5, 0.0, 1.0));
    float newStyleInk = max(clamp(pc.outlineHalf - outline[1] + 0.5, 0.0, 1.0), clamp(pc.innerHalf - inner[1] + 0.5, 0.0, 1.0));
    float coverage = max(viewInk, newStyleInk);
    if (coverage <= 0.0)
        discard;
    vec4 ink = newStyleInk > viewInk ? pc.newStyleInk : pc.ink;
    outColor = vec4(ink.rgb, coverage * ink.a);
}
