// mesh_cel_pixel.frag's body, and mesh_cel_pixel_instanced.frag's (mesh_instances.glsl).
#include "common.glsl"
#include "mesh_common.glsl"
#include "mesh_surface.glsl"

layout(location = 0) centroid in vec3 vNormal;
layout(location = 1) in vec3 vView;
layout(location = 2) in vec3 vWorld;
layout(location = 3) flat in uint vSheet;
layout(location = 4) centroid in vec2 vLit;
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
    outColor = celTone(n, DRAW_LIT, DRAW_SHADOW, litThroughout());
    outSurface = surfaceRecord(vView);
    outSheet = vSheet;
}
