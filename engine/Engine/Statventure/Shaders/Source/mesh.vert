#version 460
// 3D meshes: model and camera matrices (uploaded as System.Numerics row-vector matrices, which
// GLSL reads transposed, so M * v here is v * M there). The normal goes to world space by the
// model's inverse transpose; centroid sampling keeps it inside the triangle on MSAA edges. The
// view position feeds the ink pass's surface record, the vertex's island its sheet. vLit: whether this corner is past
// the draw's band edge, seen from in front (x) and from behind (y): interpolated as the normal is, it is 1 all over a triangle
// whose three corners are lit, and only there (mesh_lighting.glsl, litThroughout).
#include "common.glsl"
#include "mesh_common.glsl"

layout(location = 0) centroid out vec3 vNormal;
layout(location = 1) out vec3 vView;
layout(location = 2) out vec3 vWorld;
// The sheet the triangle lies on (mesh_types.glsl, sheetOf): a triangle's three vertices share their island.
layout(location = 3) flat out uint vSheet;
layout(location = 4) centroid out vec2 vLit;

void main()
{
    MeshVertex v = pc.vertices.items[gl_VertexIndex];
    vec4 world = pc.draw.model * vec4(v.position, 1.0);
    vNormal = mat3(pc.draw.normalMatrix) * v.normal;
    vView = (pc.scene.view * world).xyz;
    vWorld = world.xyz;
    uint island = pc.draw.islands != 0ul ? IslandIds(pc.draw.islands).items[gl_VertexIndex] : 0u;
    vSheet = sheetOf(pc.draw.sheet, island);
    // The corner's light as the fragment's would be (its normal turned toward the viewer on a back face); a corner
    // without a normal bounds nothing.
    float light = dot(vNormal, vNormal) > 0.0 ? dot(normalize(vNormal), pc.scene.sun.xyz) : 0.0;
    vLit = dot(vNormal, vNormal) > 0.0
        ? vec2(pc.scene.sun.w * light >= pc.draw.band ? 1.0 : 0.0, pc.scene.sun.w * -light >= pc.draw.band ? 1.0 : 0.0)
        : vec2(0.0);
    gl_Position = pc.scene.viewProjection * world;
}
