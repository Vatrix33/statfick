import bpy
for o in bpy.data.objects:
    if o.type != "MESH":
        continue
    me = o.data
    hits = {}
    for poly in me.polygons:
        c = poly.center
        if 0.97 <= c.z <= 1.04 and abs(c.x) > 0.06 and c.y > 0.02:
            name = me.materials[poly.material_index].name
            hits[name] = hits.get(name, 0) + 1
    if hits:
        print("SCAN", o.name, hits)
