// mesh_cel.frag's body, and mesh_cel_instanced.frag's (mesh_instances.glsl).
#include "common.glsl"
#include "mesh_common.glsl"
#include "mesh_surface.glsl"

layout(location = 0) sample in vec3 vNormal;
layout(location = 1) in vec3 vView;
layout(location = 2) sample in vec3 vWorld;
layout(location = 3) flat in uint vSheet;
layout(location = 4) sample in vec2 vLit;
#ifdef INSTANCED
layout(location = 5) flat in uint vInstance;
#endif
layout(location = 0) out vec4 outColor;
layout(location = 1) out uvec2 outSurface;
layout(location = 2) out uint outSheet;

#include "mesh_lighting.glsl"

void main()
{
    vec3 n = normalize(vNormal);
    if (!gl_FrontFacing)
        n = -n;
    outColor = celToneAtSample(n, DRAW_LIT, DRAW_SHADOW, litThroughout());
    outSurface = surfaceRecord(interpolateAtOffset(vView, vec2(0.0)));
    outSheet = vSheet;
}
