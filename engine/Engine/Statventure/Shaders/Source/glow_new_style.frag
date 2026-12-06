#version 460
// The new-style glow's source (Docs/Renderer-3D.md, "New-style glow, how it's made"; GM3-P60, the user's Q28): as Blender's glow pass
// for step 9's compose.py, every surface drawn again, a new-style model's glowing material in its glow colour (linear,
// in the draw's shadow tone's place) and everything else black, so what lies in front of a glowing part holds it out.
// At four samples a pixel, resolved in linear light as Blender's film averages its samples.
#include "common.glsl"
#include "mesh_common.glsl"

layout(location = 0) out vec4 outGlow;

void main()
{
    outGlow = vec4(pc.draw.shadow.rgb, 1.0);
}
