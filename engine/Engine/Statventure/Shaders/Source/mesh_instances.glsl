// Instances (Docs/Renderer-3D.md, "Instances"; Render3D/InstanceBatch.cs): one mesh drawn at many places in one call. After
// mesh_types.glsl. A stage defines INSTANCED before its includes to draw them; without it these names stand for the draw's
// own data, one mesh a call.
#ifdef INSTANCED
// An instance: where it stands; its size times its turn's cosine (across) and sine (along); its size; its rank, when it goes
// as the draw is thinned; which of the draw's tones it wears.
struct Placement { vec3 place; float across; float along; float size; float rank; uint tone; };
layout(buffer_reference, scalar) readonly buffer Placements { Placement items[]; };
layout(buffer_reference, scalar) readonly buffer InstanceTones { vec4 items[]; };
// A draw's instances: all the batch's placements; the tones they wear (lit, then shadow, linear; none: the draw's own); and
// how far the draw is thinned: an instance is grown by shown - rank * perRank, from 0 (not there) to 1 (its size).
layout(buffer_reference, scalar) readonly buffer MeshInstances { Placements placements; InstanceTones tones; uint toneCount; float shown; float perRank; };
// The instances a call draws, by their place in the batch.
layout(buffer_reference, scalar) readonly buffer InstanceList { uint items[]; };

// An instance's matrix, to the world from where the draw's own model matrix leads.
mat4 placementMatrix(Placement p, MeshInstances instances)
{
    float grown = clamp(instances.shown - p.rank * instances.perRank, 0.0, 1.0);
    float across = p.across * grown, along = p.along * grown;
    return mat4(vec4(across, 0.0, -along, 0.0), vec4(0.0, p.size * grown, 0.0, 0.0), vec4(along, 0.0, across, 0.0), vec4(p.place, 1.0));
}

// In a vertex stage: which instance this is, and its matrix, once PLACE_INSTANCE has read them.
uint instance;
mat4 placed;
#define PLACE_INSTANCE instance = pc.list.items[gl_InstanceIndex]; placed = placementMatrix(pc.instances.placements.items[instance], pc.instances);
// A point of the mesh in the world, and a normal's direction there (an instance's size is one on every axis).
#define PLACED(point) (placed * (pc.draw.model * (point)))
#define PLACED_NORMAL(normal) (mat3(placed) * (mat3(pc.draw.normalMatrix) * (normal)))
// Each instance is a mesh of its own to the ink's sheets.
#define DRAW_SHEET (pc.draw.sheet + instance)

// In a fragment stage (after vInstance): the instance's tones, and where its hatching moves with it.
#define INSTANCE_TONE(own, which) (pc.instances.toneCount == 0u ? (own) \
    : pc.instances.tones.items[pc.instances.placements.items[vInstance].tone % pc.instances.toneCount * 2u + (which)])
#define DRAW_LIT INSTANCE_TONE(pc.draw.color, 0u)
#define DRAW_SHADOW INSTANCE_TONE(pc.draw.shadow, 1u)
#define DRAW_ANCHOR (pc.draw.anchor + pc.instances.placements.items[vInstance].place)
#else
#define PLACE_INSTANCE
#define PLACED(point) (pc.draw.model * (point))
#define PLACED_NORMAL(normal) (mat3(pc.draw.normalMatrix) * (normal))
#define DRAW_SHEET pc.draw.sheet
#define DRAW_LIT pc.draw.color
#define DRAW_SHADOW pc.draw.shadow
#define DRAW_ANCHOR pc.draw.anchor
#endif
