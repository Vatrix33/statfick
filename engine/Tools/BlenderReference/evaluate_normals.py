# Blender's normals of posed models (Docs/Renderer-3D.md, "GPU skinning, how it's done"): each scene of
# Tests/Statventure.Tests/Reference/normal-scenes.json (written by the tests, CornerNormalsTests) has its models imported
# as the references import them (Blender's glTF importer with its defaults: the file's normals kept as custom normals),
# placed and posed as render_scenes.py poses them, and every mesh's evaluated corner normals (what EEVEE shades with)
# written per glTF mesh and primitive, triangle by triangle, in world space and glTF's axes, into
# Golden/<scene>.json (the scenes named normals-…). Run by Tools/Scripts/make-blender-references.sh:
#   blender -b --factory-startup --python evaluate_normals.py -- <normal-scenes.json> <output folder> [scene ...]
import json
import os
import struct
import sys

import bpy
import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import render_scenes as rs  # noqa: E402

COMPONENTS = {"SCALAR": 1, "VEC3": 3}
TYPES = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}


def glb_meshes(path):
    """Each glTF mesh's primitives' positions and triangles (indices) as the file holds them."""
    data = open(path, "rb").read()
    length = struct.unpack_from("<I", data, 12)[0]
    gltf = json.loads(data[20:20 + length])
    binary = data[20 + length + 8:]

    def accessor(index):
        a = gltf["accessors"][index]
        view = gltf["bufferViews"][a["bufferView"]]
        kind = np.dtype(TYPES[a["componentType"]])
        width = COMPONENTS[a["type"]]
        stride = view.get("byteStride", kind.itemsize * width)
        offset = view.get("byteOffset", 0) + a.get("byteOffset", 0)
        rows = [np.frombuffer(binary, kind, width, offset + i * stride) for i in range(a["count"])]
        return np.array(rows)

    return [[(accessor(p["attributes"]["POSITION"]), accessor(p["indices"]).reshape(-1, 3).astype(np.int64)) for p in mesh["primitives"]]
            for mesh in gltf["meshes"]]


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    scenes_path, output = argv[0], argv[1]
    only = set(argv[2:])
    data = json.load(open(scenes_path))
    models = os.path.normpath(os.path.join(os.path.dirname(scenes_path), data["modelFolder"]))
    for spec in data["scenes"]:
        if only and spec["name"] not in only:
            continue
        rs.reset()
        scene = bpy.context.scene
        result = {"scene": spec["name"], "models": []}
        for model in spec["models"]:
            path = os.path.join(models, model["file"])
            before = set(bpy.data.objects)
            bpy.ops.import_scene.gltf(filepath=path)
            imported = [o for o in bpy.data.objects if o not in before]
            for obj in imported:
                obj.animation_data_clear()
            to_blender4 = rs.GLTF_TO_BLENDER.to_4x4()
            holder = bpy.data.objects.new("placement", None)
            scene.collection.objects.link(holder)
            holder.matrix_world = to_blender4 @ rs.column_matrix(model["matrix"]) @ to_blender4.inverted()
            for obj in imported:
                if obj.parent is None:
                    obj.parent = holder
            if model.get("pose"):
                rs.pose_model(imported + [holder], holder, model["pose"])
            bpy.context.view_layer.update()
            depsgraph = bpy.context.evaluated_depsgraph_get()
            meshes = glb_meshes(path)
            written = {}
            for obj in (o for o in imported if o.type == "MESH"):
                # The glTF mesh the object holds: the importer keeps each primitive's vertices (those its triangles
                # use, in order), primitives one after another.
                rest = np.empty(len(obj.data.vertices) * 3, np.float32)
                obj.data.vertices.foreach_get("co", rest)
                rest = rest.reshape(-1, 3)
                index = None
                for i, primitives in enumerate(meshes):
                    used = np.concatenate([positions[np.unique(triangles)] for positions, triangles in primitives])
                    if len(used) == len(rest) and np.allclose(np.stack([used[:, 0], -used[:, 2], used[:, 1]], axis=1), rest, atol=1e-5):
                        index = i
                if index is None:
                    continue                         # the importer's bone shape
                evaluated = obj.evaluated_get(depsgraph)
                mesh = evaluated.data
                normals = np.empty(len(mesh.loops) * 3, np.float32)
                mesh.corner_normals.foreach_get("vector", normals)
                normals = normals.reshape(-1, 3).astype(np.float64)
                world = np.array(evaluated.matrix_world)
                turn = np.linalg.inv(world[:3, :3]).T
                normals = normals @ turn.T
                normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-30)
                gltf = np.stack([normals[:, 0], normals[:, 2], -normals[:, 1]], axis=1)
                corners, out = 0, []
                for _, triangles in meshes[index]:
                    count = triangles.size
                    out.append([round(float(v), 6) for v in gltf[corners:corners + count].ravel()])
                    corners += count
                written[index] = out
            result["models"].append({"file": model["file"], "meshes": [{"mesh": i, "primitives": written[i]} for i in sorted(written)]})
        path = os.path.join(output, f"{spec['name']}.json")
        with open(path, "w") as f:
            json.dump(result, f, separators=(",", ":"))
            f.write("\n")
        print("wrote", path)


main()
