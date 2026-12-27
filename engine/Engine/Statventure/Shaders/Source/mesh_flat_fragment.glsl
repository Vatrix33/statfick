// mesh_flat.frag's body, and mesh_flat_instanced.frag's (mesh_instances.glsl).
#include "common.glsl"
#include "mesh_common.glsl"
#include "mesh_surface.glsl"

layout(location = 0) centroid in vec3 vNormal;
layout(location = 1) in vec3 vView;
layout(location = 2) in vec3 vWorld;
layout(location = 3) flat in uint vSheet;
#ifdef INSTANCED
layout(location = 5) flat in uint vInstance;
#endif
layout(location = 0) out vec4 outColor;
layout(location = 1) out uvec2 outSurface;
layout(location = 2) out uint outSheet;

void main()
{
    outColor = DRAW_LIT;
    outSurface = surfaceRecord(vView);
    outSheet = vSheet;
}
