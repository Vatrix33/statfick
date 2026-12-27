#version 460
// 3D meshes: model and camera matrices (uploaded as System.Numerics row-vector matrices, which
// GLSL reads transposed, so M * v here is v * M there). The normal goes to world space by the
// model's inverse transpose; centroid sampling keeps it inside the triangle on MSAA edges. The
// view position feeds the ink pass's surface record, the vertex's island its sheet. vLit: whether this corner is past
// the draw's band edge, seen from in front (x) and from behind (y): interpolated as the normal is, it is 1 all over a triangle
// whose three corners are lit, and only there (mesh_lighting.glsl, litThroughout).
#include "mesh_vertex.glsl"
