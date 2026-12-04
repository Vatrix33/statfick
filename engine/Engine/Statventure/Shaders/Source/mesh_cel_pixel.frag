#version 460
// 3D meshes cel-shaded once per pixel: the cel shading of a device without sample-rate shading (Renderer3D.CelShading;
// the user's Q90: such a device keeps the shading as it was before; Docs/Renderer-3D.md, "Cel shading"); every other
// device runs mesh_cel.frag, at each sample. As the reference's Blender material computes it: a white Diffuse BSDF
// under the sun (strength / π · N·L) through Shader to RGB into a constant colour ramp, the shadow tone below the band
// edge and the lit tone from it. Back faces (double-sided surfaces) shade with the normal flipped, as Blender does. The
// band edge is antialiased: the lit share of the pixel is how far the light is past the edge over how much it changes
// across the pixel (fwidth), as Blender's filtered samples smooth it; but a triangle lit at its three corners is lit at
// every point, as each of Blender's samples on it is (litThroughout). Also writes the surface record and the sheet for
// the ink pass. Scenery takes the sun's shadow: Blender thresholds each of its samples, which sees a hard shadow from
// one point of the sun, and averages them, so the tone the light gives blends toward the shadow tone by the share of
// the sun hidden (sunVisibility).
#include "common.glsl"
#include "mesh_common.glsl"
#include "mesh_surface.glsl"

layout(location = 0) centroid in vec3 vNormal;
layout(location = 1) in vec3 vView;
layout(location = 2) in vec3 vWorld;
layout(location = 3) flat in uint vSheet;
layout(location = 4) centroid in vec2 vLit;
layout(location = 0) out vec4 outColor;
layout(location = 1) out uvec2 outSurface;
layout(location = 2) out uint outSheet;

#include "mesh_lighting.glsl"

void main()
{
    vec3 n = normalize(vNormal);
    if (!gl_FrontFacing)
        n = -n;
    outColor = celTone(n, pc.draw.color, pc.draw.shadow, litThroughout());
    outSurface = surfaceRecord(vView);
    outSheet = vSheet;
}
