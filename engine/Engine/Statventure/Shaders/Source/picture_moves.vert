#version 460
// What moves in a painted picture: a quad each, six vertices pulled by gl_VertexIndex; the fragment gets its place in the picture.
#include "picture_moves_types.glsl"

layout(location = 0) flat out uint vIndex;
layout(location = 1) out vec2 vAt;

const vec2 CORNERS[6] = vec2[](vec2(0.0, 0.0), vec2(1.0, 0.0), vec2(1.0, 1.0), vec2(0.0, 0.0), vec2(1.0, 1.0), vec2(0.0, 1.0));

void main()
{
    vIndex = uint(gl_VertexIndex) / 6u;
    vec4 area = pc.quads.items[vIndex].area;
    vAt = mix(area.xy, area.zw, CORNERS[gl_VertexIndex % 6]);
    gl_Position = vec4((vAt * pc.scale + pc.origin) / pc.size * 2.0 - 1.0, 0.0, 1.0);
}
