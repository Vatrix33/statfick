#version 460
// 3D meshes drawn as instances (mesh_instances.glsl; Docs/Renderer-3D.md, "Instances"): mesh.vert's vertices, moved by the
// draw's model matrix and then to the instance's place. vInstance: which instance, for its tone and its hatching's anchor.
#define INSTANCED
#include "mesh_vertex.glsl"
