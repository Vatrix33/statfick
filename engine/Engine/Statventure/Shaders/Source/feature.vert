#version 460
// Ink lines, feature edges (Docs/Renderer-3D.md, "Ink lines"): each crease, open edge or silhouette of a
// mesh (found at load by Model, welded across the mesh's primitives) drawn as a thin quad around it on
// screen, so feature.frag can mark the pixels it passes with the nearest point on it. Creases no
// sharper than the crease angle are dropped. Six vertices an edge, pulled by gl_VertexIndex. Each also
// carries the sheet it lies on (mesh_types.glsl, sheetOf), for the test of what covers it (ink_edges.frag), and
// whether it is drawn only as a silhouette. An edge's island has bit 31 set where two materials meet.
#include "common.glsl"
#include "mesh_types.glsl"

struct FeatureEdge { uint a; uint b; uint c; uint d; float cosine; uint island; };
layout(buffer_reference, scalar) readonly buffer FeatureEdges { FeatureEdge items[]; };
layout(push_constant, scalar) uniform FeaturePush { MeshVertices vertices; FeatureEdges edges; MeshDraw draw; MeshScene scene; float creaseCos; } pc;

layout(location = 0) flat out vec2 vA;
layout(location = 1) flat out vec2 vB;
layout(location = 2) flat out vec2 vDepth;
layout(location = 3) flat out uint vSheet;
// 1 for an edge drawn only as a silhouette (neither open nor a crease).
layout(location = 4) flat out uint vContour;

// The normal (view space, not unit) of the face of the edge (a, b) with its third corner, as they wind it; zero for none.
vec3 faceNormal(vec3 a, vec3 b, uint corner)
{
    if (corner == 0xFFFFFFFFu)
        return vec3(0.0);
    vec3 c = (pc.scene.view * (pc.draw.model * vec4(pc.vertices.items[corner].position, 1.0))).xyz;
    return cross(b - a, c - a);
}

void main()
{
    FeatureEdge e = pc.edges.items[gl_VertexIndex / 6];
    vec4 worldA = pc.draw.model * vec4(pc.vertices.items[e.a].position, 1.0);
    vec4 worldB = pc.draw.model * vec4(pc.vertices.items[e.b].position, 1.0);
    vec3 viewA = (pc.scene.view * worldA).xyz, viewB = (pc.scene.view * worldB).xyz;
    // Open edges (cosine −2) always; creases when their faces are further apart than the crease angle allows; on a
    // new-style model (Docs/Renderer-3D.md, "New-style models"), where two materials meet (the island's bit 31, Model's
    // FeaturesOf: Freestyle's material boundary) always; else silhouettes, one face toward the viewer and the other away
    // (Freestyle's on a mesh, its face smoothness off: the contour of a piece lying on another, which the per-pixel tests
    // see as one surface). The second face's normal, made from the edge as the first face runs it, points against its
    // own winding: the two face the same way when their normals don't.
    bool boundary = (e.island & 0x80000000u) != 0u && (pc.draw.flags & DRAW_NEW_STYLE) != 0u;
    bool contour = !boundary && e.cosine >= pc.creaseCos;
    if (contour)
    {
        vec3 nA = faceNormal(viewA, viewB, e.c), nB = faceNormal(viewA, viewB, e.d);
        vec3 toward = pc.scene.orthographic != 0u ? vec3(0.0, 0.0, 1.0) : -viewA;
        if (dot(nA, nA) == 0.0 || dot(nB, nB) == 0.0 || (dot(nA, toward) > 0.0) != (dot(nB, toward) > 0.0))
        {
            gl_Position = vec4(2.0, 2.0, 2.0, 1.0);
            return;
        }
    }
    vec4 a = pc.scene.viewProjection * worldA, b = pc.scene.viewProjection * worldB;
    vec2 sa = (a.xy / a.w * 0.5 + 0.5) * pc.scene.viewport, sb = (b.xy / b.w * 0.5 + 0.5) * pc.scene.viewport;
    vA = sa;
    vB = sb;
    vDepth = vec2(-viewA.z, -viewB.z);
    vContour = contour ? 1u : 0u;
    vSheet = sheetOf(pc.draw.sheet, e.island & 0x7FFFFFFFu);
    vec2 along = sb - sa;
    float length2 = dot(along, along);
    vec2 dir = length2 > 1e-8 ? along * inversesqrt(length2) : vec2(1.0, 0.0);
    vec2 side = vec2(-dir.y, dir.x);
    // The quad reaches a pixel and a half to each side and past each end.
    int corner = gl_VertexIndex % 6;
    bool first = corner == 0 || corner == 1 || corner == 3;
    float across = corner == 0 || corner == 2 || corner == 4 ? -1.5 : 1.5;
    vec2 pixel = (first ? sa - dir * 1.5 : sb + dir * 1.5) + side * across;
    vec4 clip = first ? a : b;
    gl_Position = vec4((pixel / pc.scene.viewport * 2.0 - 1.0) * clip.w, clip.z, clip.w);
}
