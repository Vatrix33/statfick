// 3D meshes (M6): what a mesh draw pushes (mesh_types.glsl; mesh_instances.glsl for a draw of instances).
#include "mesh_types.glsl"
#include "mesh_instances.glsl"
#ifdef INSTANCED
layout(push_constant, scalar) uniform Push { MeshVertices vertices; MeshDraw draw; MeshScene scene; MeshInstances instances; InstanceList list; } pc;
#else
layout(push_constant, scalar) uniform Push { MeshVertices vertices; MeshDraw draw; MeshScene scene; } pc;
#endif
