#version 460
// Ink lines, feature edges (Docs/Renderer-3D.md, "Ink lines"): each crease, open edge or silhouette of a
// mesh (found at load by Model, welded across the mesh's primitives) drawn as a thin quad around it on
// screen, so feature.frag can mark the pixels it passes with the nearest point on it. Creases no
// sharper than the crease angle are dropped. Six vertices an edge, pulled by gl_VertexIndex. Each also
// carries the sheet it lies on (mesh_types.glsl, sheetOf), for the test of what covers it (ink_edges.frag), and
// whether it is drawn only as a silhouette. An edge's island has bit 31 set where two materials meet.
#include "feature_vertex.glsl"
