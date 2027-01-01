#version 460
// 3D meshes cel-shaded at each sample (Docs/Renderer-3D.md, "Cel shading"; the user's Q90, the manager's GM2-P52):
// the pipeline runs this shader once for every sample a triangle covers (sample-rate shading; Renderer3D.CelShading,
// on a device with it; mesh_cel_pixel.frag once per pixel on one without), its inputs taken at the sample, as Blender
// shades each of its samples where it lies. The reference's Blender material: a white Diffuse BSDF under the sun
// (strength / π · N·L) through Shader to RGB into a constant colour ramp, the shadow tone below the band edge and the
// lit tone from it; each sample takes one or the other (a hard step, celToneAtSample), and the resolve averages the
// pixel's four, as Blender's filter averages its samples. So where a pixel holds two surfaces, each sample has its own
// surface's light, not the light at the pixel's centre on whichever surface is drawn there (the line the band drew
// down the lizardman's legs, Q90). A triangle lit at its three corners is lit at every sample (litThroughout). Back
// faces (double-sided surfaces) shade with the normal flipped, as Blender does. Scenery takes the sun's shadow at the
// sample (sunVisibility). Also writes the surface record and the sheet for the ink pass: the record from the view
// position at the pixel's centre, the same in every sample, so the ink reads what it read when the shading ran once
// per pixel.
#include "mesh_cel_fragment.glsl"
