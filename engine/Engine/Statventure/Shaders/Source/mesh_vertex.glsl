// The vertices of 3D meshes: mesh.vert (one mesh a draw) and mesh_instanced.vert (one an instance).
#include "common.glsl"
#include "mesh_common.glsl"

layout(location = 0) centroid out vec3 vNormal;
layout(location = 1) out vec3 vView;
layout(location = 2) out vec3 vWorld;
// The sheet the triangle lies on (mesh_types.glsl, sheetOf): a triangle's three vertices share their island.
layout(location = 3) flat out uint vSheet;
layout(location = 4) centroid out vec2 vLit;
#ifdef INSTANCED
layout(location = 5) flat out uint vInstance;
#endif

void main()
{
    PLACE_INSTANCE
#ifdef INSTANCED
    vInstance = instance;
#endif
    MeshVertex v = pc.vertices.items[gl_VertexIndex];
    vec4 world = PLACED(vec4(v.position, 1.0));
    vNormal = PLACED_NORMAL(v.normal);
    vView = (pc.scene.view * world).xyz;
    vWorld = world.xyz;
    uint island = pc.draw.islands != 0ul ? IslandIds(pc.draw.islands).items[gl_VertexIndex] : 0u;
    vSheet = sheetOf(DRAW_SHEET, island);
    // The corner's light as the fragment's would be (its normal turned toward the viewer on a back face); a corner
    // without a normal bounds nothing.
    float light = dot(vNormal, vNormal) > 0.0 ? dot(normalize(vNormal), pc.scene.sun.xyz) : 0.0;
    vLit = dot(vNormal, vNormal) > 0.0
        ? vec2(pc.scene.sun.w * light >= pc.draw.band ? 1.0 : 0.0, pc.scene.sun.w * -light >= pc.draw.band ? 1.0 : 0.0)
        : vec2(0.0);
    gl_Position = pc.scene.viewProjection * world;
}
