using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Brutal.GltfApi;
using Brutal.Numerics;

namespace Statventure.Render3D;

/// <summary>
/// Reads a glTF 2.0 file (.glb or .gltf) into <see cref="ModelData"/>. BRUTAL's glTF package parses
/// the container and the JSON; this decodes the accessors (component types, normalisation, strides,
/// matrix column padding, sparse values) as the specification lays them out, and builds the
/// hierarchy, materials and skins, a stage's cameras and its sun (Docs/Scene.md, step 3: perspective
/// and orthographic cameras; one KHR_lights_punctual directional light, white, its angle from its
/// extras; other kinds of light, a coloured sun and an infinite perspective refused). Points and lines
/// are skipped (the engine draws its own ink lines). BRUTAL drops extras, so the nodes' <c>ink</c>, the
/// materials' <c>hatch</c> and the lights' <c>angle</c> extras are read from the JSON here.
/// </summary>
public static class GltfImport
{
    /// <summary>
    /// Required extensions this reader handles: quantized attributes decode like any other accessor;
    /// Blender's exporter lists punctual lights as required whenever it writes one.
    /// </summary>
    static readonly HashSet<string> SupportedRequired = ["KHR_mesh_quantization", "KHR_lights_punctual"];

    public static ModelData Load(string path)
    {
        using var loader = new GltfLoader(Path.GetFullPath(path));
        var gltf = loader.GltfJson;
        foreach (var extension in gltf.ExtensionsRequired ?? [])
            if (!SupportedRequired.Contains(extension))
                throw new NotSupportedException($"{path} requires the glTF extension {extension}");
        var reader = new AccessorReader(loader, path);
        var (inkless, unhatched, events, angles, measures, contacts, grips, springs, colliders, limits) = ExtrasOf(path);
        var cameras = (gltf.Cameras ?? []).Select((c, i) => ReadCamera(c, i, path)).ToArray();
        var lights = ReadLights(gltf, angles, path);
        var nodes = ReadNodes(gltf, path, cameras.Length, lights.Length);
        for (var i = 0; i < nodes.Length; i++)
        {
            if (inkless.Contains(i))
                nodes[i] = nodes[i] with { Ink = false };
            if (springs.ContainsKey(i) || colliders.ContainsKey(i) || limits.ContainsKey(i))
                nodes[i] = nodes[i] with { Spring = springs.GetValueOrDefault(i), Colliders = colliders.GetValueOrDefault(i) ?? [], Limit = limits.GetValueOrDefault(i) };
        }
        var materials = (gltf.Materials ?? []).Select(ReadMaterial).ToArray();
        for (var i = 0; i < materials.Length; i++)
            if (unhatched.Contains(i))
                materials[i] = materials[i] with { Hatch = false };
        return new ModelData
        {
            Nodes = nodes,
            Meshes = (gltf.Meshes ?? []).Select(m => ReadMesh(reader, m)).ToArray(),
            Materials = materials,
            Skins = (gltf.Skins ?? []).Select(s => ReadSkin(reader, s)).ToArray(),
            Animations = (gltf.Animations ?? []).Select((a, i) => ReadAnimation(reader, a, i, nodes.Length) with
            {
                Events = events.TryGetValue(i, out var list) ? list : [],
                Measure = measures.TryGetValue(i, out var measure) ? measure : [],
                Contacts = contacts.GetValueOrDefault(i),
                Grip = grips.GetValueOrDefault(i),
            }).ToArray(),
            Roots = gltf.Scenes is { Length: > 0 } scenes
                ? scenes[gltf.Scene ?? 0].Nodes ?? []
                : Enumerable.Range(0, nodes.Length).Where(i => nodes[i].Parent < 0).ToArray(),
            Cameras = cameras,
            Lights = lights,
        };
    }

    /// <summary>
    /// A camera in the engine's terms (Docs/Scene.md, Q10, S3-1, S3-4): perspective by glTF's yfov,
    /// orthographic by twice its ymag (the height in view; xmag and the aspect ratio aren't used, as
    /// the engine keeps the vertical extent), with its near and far planes. A perspective camera
    /// without zfar (glTF's infinite projection; Blender's exporter always writes one) is refused,
    /// and so is one whose values make no projection (<see cref="ModelCamera.Problem"/>).
    /// </summary>
    static ModelCamera ReadCamera(Brutal.GltfApi.Camera camera, int index, string path)
    {
        var name = camera.Name ?? "";
        var where = $"{path}: camera {index} ({name})";
        ModelCamera read;
        if (camera.Type == Brutal.GltfApi.Camera.TypeEnum.Perspective)
        {
            var perspective = camera.Perspective ?? throw new InvalidDataException($"{where} is perspective without its perspective values");
            if (perspective.Zfar is not { } far)
                throw new NotSupportedException($"{where} has no far plane (an infinite projection), which the engine's cameras don't draw");
            read = new ModelCamera { Name = name, Projection = Projection.Perspective, VerticalFieldOfView = perspective.Yfov, Near = perspective.Znear, Far = far };
        }
        else
        {
            var orthographic = camera.Orthographic ?? throw new InvalidDataException($"{where} is orthographic without its orthographic values");
            read = new ModelCamera
            {
                Name = name, Projection = Projection.Orthographic, OrthographicHeight = 2 * orthographic.Ymag, Near = orthographic.Znear, Far = orthographic.Zfar,
            };
        }
        if (read.Problem() is { } problem)
            throw new InvalidDataException($"{where} has {problem}");
        return read;
    }

    /// <summary>
    /// The file's punctual lights (KHR_lights_punctual) as suns (Docs/Scene.md, Q12, S3-2, S3-3): each a
    /// directional light (a point or spot light is refused), white (the engine's sun has no colour),
    /// with its angle in degrees in its extras (the stage export copies Blender's sun angle there; a
    /// light without it is refused); its strength the file's intensity (raw lighting units: Blender's
    /// own). More than one light is refused: one sun per view.
    /// </summary>
    static ModelLight[] ReadLights(Gltf gltf, Dictionary<int, double> angles, string path)
    {
        var source = gltf.LightData?.Lights ?? [];
        var lights = new ModelLight[source.Length];
        for (var i = 0; i < source.Length; i++)
        {
            var light = source[i];
            var name = light.Name ?? "";
            var where = $"{path}: light {i} ({name})";
            if (light.Type != "directional")
                throw new NotSupportedException($"{where} is a {light.Type} light: the engine draws one sun, a directional light, and no other kind");
            if (light.Color is { } color && !color.SequenceEqual([1f, 1f, 1f]))
                throw new NotSupportedException($"{where} has the colour ({string.Join(", ", color.Select(c => c.ToString(CultureInfo.InvariantCulture)))}): the engine's sun is white");
            if (!angles.TryGetValue(i, out var angle))
                throw new InvalidDataException($"{where} has no angle in its extras (the sun's size in degrees, which the stage export copies from Blender's sun)");
            lights[i] = new ModelLight(name, light.Intensity, (float)angle);
            if (lights[i].Problem() is { } problem)
                throw new InvalidDataException($"{where} has {problem}");
        }
        if (lights.Length > 1)
            throw new NotSupportedException($"{path}: {lights.Length} lights: a model has one sun or none");
        return lights;
    }

    /// <summary>
    /// What the extras say (BRUTAL drops them, so they're read from the JSON): nodes whose extras say
    /// <c>"ink": 0</c> and materials whose extras say <c>"hatch": 0</c> (or false), Blender's custom
    /// properties on objects and materials; and each animation's <c>"events"</c>, a list of
    /// <c>{name, time}</c> (the action's pose markers copied by the export script), sorted by time
    /// (stable, so two markers at one frame keep their order); and each punctual light's <c>"angle"</c>
    /// (a number: the sun's size in degrees, Blender's sun angle copied by the stage export into the
    /// light's custom property); and each animation's <c>"measure"</c>, a list of joint names (the action's custom
    /// property, which a family's clip library sets: GM2-P22, <see cref="ModelAnimation.Measure"/>), anything else there
    /// refused; and each animation's <c>"contacts"</c> (GM2-P37, <see cref="ModelAnimation.Contacts"/>), an object
    /// <c>{"keyedOn": "&lt;model&gt;", "root": "&lt;joint&gt;", "chains": [["top", "middle", "end"], ...]}</c>, the action's
    /// custom property the clip library sets, anything else there refused; and each animation's <c>"grip"</c> (GM3-P51,
    /// <see cref="ModelAnimation.Grip"/>), an object <c>{"keyedOn": "&lt;model&gt;", "main": "&lt;socket&gt;", "socket":
    /// "&lt;socket&gt;", "chain": ["upper arm", "forearm", "hand"]}</c> with <c>"until": "&lt;event&gt;"</c> or not and
    /// <c>"draw": [from, to]</c> (seconds) or not, the action's
    /// custom property the clip library sets, anything else there refused; and each node's <c>"spring"</c> (GM3-P4, a spring
    /// chain's root: <c>{"preset": "&lt;name&gt;", "colliders": ["&lt;group&gt;", ...]}</c>, the bone's custom property, with
    /// <c>"ties": ["&lt;root&gt;", ...]</c> too for a garment's tied chains, GM3-P66) and
    /// <c>"colliders"</c> (GM3-P62: a list of colliders, each <c>{"shape": "sphere", "radius": r, "offset": [x, y, z], "group":
    /// "&lt;group&gt;"}</c>, a capsule with its <c>"tail": [x, y, z]</c> too; or <c>"collider"</c>, one collider, as step 1
    /// wrote it; never both) and <c>"limit"</c> (GM3-P47, a chain's joint: <c>{"shape": "cone" or "hinge", "rotation": [x, y, z,
    /// w]}</c>), anything else there refused.
    /// </summary>
    static (HashSet<int> Inkless, HashSet<int> Unhatched, Dictionary<int, ModelAnimationEvent[]> Events, Dictionary<int, double> Angles,
        Dictionary<int, string[]> Measures, Dictionary<int, ModelContacts> Contacts, Dictionary<int, ModelGrip> Grips, Dictionary<int, ModelSpring> Springs,
        Dictionary<int, ModelCollider[]> Colliders, Dictionary<int, ModelLimit> Limits) ExtrasOf(string path)
    {
        var bytes = File.ReadAllBytes(path);
        ReadOnlySpan<byte> json = bytes;
        // A .glb: a 12-byte header, then the JSON chunk (length, type "JSON", data).
        if (bytes.Length >= 20 && BinaryPrimitives.ReadUInt32LittleEndian(bytes) == 0x46546C67)
            json = bytes.AsSpan(20, (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(12)));
        using var document = JsonDocument.Parse(json.ToArray());
        var root = document.RootElement;
        var events = new Dictionary<int, ModelAnimationEvent[]>();
        var measures = new Dictionary<int, string[]>();
        var contacts = new Dictionary<int, ModelContacts>();
        var grips = new Dictionary<int, ModelGrip>();
        if (root.TryGetProperty("animations"u8, out var animations))
        {
            var index = 0;
            foreach (var animation in animations.EnumerateArray())
            {
                if (animation.TryGetProperty("extras"u8, out var extras) && extras.ValueKind == JsonValueKind.Object)
                {
                    if (extras.TryGetProperty("events"u8, out var list) && list.ValueKind == JsonValueKind.Array)
                        events[index] = list.EnumerateArray()
                            .Where(e => e.ValueKind == JsonValueKind.Object && e.TryGetProperty("name"u8, out var n) && n.ValueKind == JsonValueKind.String
                                && e.TryGetProperty("time"u8, out var t) && t.ValueKind == JsonValueKind.Number)
                            .Select(e => new ModelAnimationEvent(e.GetProperty("name"u8).GetString()!, e.GetProperty("time"u8).GetDouble()))
                            .OrderBy(e => e.Time).ToArray();
                    if (extras.TryGetProperty("measure"u8, out var measure))
                    {
                        if (measure.ValueKind != JsonValueKind.Array || measure.EnumerateArray().Any(j => j.ValueKind != JsonValueKind.String))
                            throw new InvalidDataException($"{path}: animation {index}'s measure isn't a list of joints' names");
                        measures[index] = measure.EnumerateArray().Select(j => j.GetString()!).ToArray();
                    }
                    if (extras.TryGetProperty("contacts"u8, out var kept))
                        contacts[index] = ContactsOf(kept) ?? throw new InvalidDataException(
                            $"{path}: animation {index}'s contacts aren't {{\"keyedOn\": a model, \"root\": a joint, \"chains\": lists of joints' names}}");
                    if (extras.TryGetProperty("grip"u8, out var grip))
                        grips[index] = GripOf(grip) ?? throw new InvalidDataException(
                            $"{path}: animation {index}'s grip isn't {{\"keyedOn\": a model, \"main\": a socket, \"socket\": a socket, \"chain\": joints' names, \"until\": an event or nothing, \"draw\": two times or nothing}}");
                }
                index++;
            }
        }
        var angles = new Dictionary<int, double>();
        if (root.TryGetProperty("extensions"u8, out var extensions) && extensions.ValueKind == JsonValueKind.Object
            && extensions.TryGetProperty("KHR_lights_punctual"u8, out var punctual) && punctual.ValueKind == JsonValueKind.Object
            && punctual.TryGetProperty("lights"u8, out var lights) && lights.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var light in lights.EnumerateArray())
            {
                if (light.ValueKind == JsonValueKind.Object && light.TryGetProperty("extras"u8, out var extras) && extras.ValueKind == JsonValueKind.Object
                    && extras.TryGetProperty("angle"u8, out var angle) && angle.ValueKind == JsonValueKind.Number)
                    angles[index] = angle.GetDouble();
                index++;
            }
        }
        var springs = new Dictionary<int, ModelSpring>();
        var colliders = new Dictionary<int, ModelCollider[]>();
        var limits = new Dictionary<int, ModelLimit>();
        if (root.TryGetProperty("nodes"u8, out var nodeList) && nodeList.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var node in nodeList.EnumerateArray())
            {
                if (node.ValueKind == JsonValueKind.Object && node.TryGetProperty("extras"u8, out var extras) && extras.ValueKind == JsonValueKind.Object)
                {
                    if (extras.TryGetProperty("spring"u8, out var spring))
                        springs[index] = SpringOf(spring) ?? throw new InvalidDataException(
                            $"{path}: node {index}'s spring isn't {{\"preset\": a preset's name, \"colliders\": a list of collider groups}} (and \"ties\": a list of chains' roots)");
                    const string form = "{\"shape\": \"sphere\" or \"capsule\", \"radius\": a number, \"offset\": [x, y, z], \"tail\": [x, y, z] (a capsule's), \"group\": a name}";
                    var one = extras.TryGetProperty("collider"u8, out var collider);
                    if (one && extras.TryGetProperty("colliders"u8, out _))
                        throw new InvalidDataException($"{path}: node {index} has a collider and colliders: one or the other");
                    if (one)
                        colliders[index] = [ColliderOf(collider) ?? throw new InvalidDataException($"{path}: node {index}'s collider isn't {form}")];
                    if (extras.TryGetProperty("colliders"u8, out var list))
                        colliders[index] = list.ValueKind == JsonValueKind.Array && list.EnumerateArray().Select(ColliderOf).ToArray() is var read && read.All(c => c != null)
                            ? [.. read.Select(c => c!)]
                            : throw new InvalidDataException($"{path}: node {index}'s colliders aren't a list of colliders, each {form}");
                    if (extras.TryGetProperty("limit"u8, out var limit))
                        limits[index] = LimitOf(limit) ?? throw new InvalidDataException(
                            $"{path}: node {index}'s limit isn't {{\"shape\": \"cone\" or \"hinge\", \"rotation\": [x, y, z, w]}}");
                }
                index++;
            }
        }
        return (Off(root, "nodes"u8, "ink"u8), Off(root, "materials"u8, "hatch"u8), events, angles, measures, contacts, grips, springs, colliders, limits);

        // A spring chain's root: exactly its two keys of their kinds (and its ties, a list of names, GM3-P66), or null.
        static ModelSpring? SpringOf(JsonElement spring)
        {
            if (spring.ValueKind != JsonValueKind.Object || spring.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray() is not (["colliders", "preset"] or ["colliders", "preset", "ties"])
                || spring.GetProperty("preset"u8) is not { ValueKind: JsonValueKind.String } preset
                || spring.GetProperty("colliders"u8) is not { ValueKind: JsonValueKind.Array } groups
                || groups.EnumerateArray().Any(g => g.ValueKind != JsonValueKind.String))
                return null;
            var ties = spring.TryGetProperty("ties"u8, out var tied) ? tied : default;
            if (ties.ValueKind != JsonValueKind.Undefined && (ties.ValueKind != JsonValueKind.Array || ties.EnumerateArray().Any(t => t.ValueKind != JsonValueKind.String)))
                return null;
            return new ModelSpring
            {
                Preset = preset.GetString()!,
                Colliders = [.. groups.EnumerateArray().Select(g => g.GetString()!)],
                Ties = ties.ValueKind == JsonValueKind.Array ? [.. ties.EnumerateArray().Select(t => t.GetString()!)] : [],
            };
        }

        // A collider: a sphere's four keys or a capsule's five, of their kinds, or null.
        static ModelCollider? ColliderOf(JsonElement collider)
        {
            if (collider.ValueKind != JsonValueKind.Object || !collider.TryGetProperty("shape"u8, out var shape) || shape.ValueKind != JsonValueKind.String)
                return null;
            var kind = shape.GetString() switch { "sphere" => ColliderShape.Sphere, "capsule" => ColliderShape.Capsule, _ => (ColliderShape?)null };
            string[] keys = kind == ColliderShape.Capsule ? ["group", "offset", "radius", "shape", "tail"] : ["group", "offset", "radius", "shape"];
            if (kind is not { } known || !collider.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).SequenceEqual(keys)
                || collider.GetProperty("radius"u8) is not { ValueKind: JsonValueKind.Number } radius
                || collider.GetProperty("group"u8) is not { ValueKind: JsonValueKind.String } group
                || Point(collider.GetProperty("offset"u8)) is not { } offset)
                return null;
            var tail = Vector3.Zero;
            if (known == ColliderShape.Capsule)
            {
                if (Point(collider.GetProperty("tail"u8)) is not { } end)
                    return null;
                tail = end;
            }
            return new ModelCollider { Shape = known, Radius = radius.GetSingle(), Offset = offset, Tail = tail, Group = group.GetString()! };
        }

        // A joint's limit: exactly its two keys of their kinds, or null.
        static ModelLimit? LimitOf(JsonElement limit)
        {
            if (limit.ValueKind != JsonValueKind.Object || limit.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray() is not ["rotation", "shape"]
                || limit.GetProperty("shape"u8) is not { ValueKind: JsonValueKind.String } shape
                || shape.GetString() switch { "cone" => LimitShape.Cone, "hinge" => LimitShape.Hinge, _ => (LimitShape?)null } is not { } kind
                || limit.GetProperty("rotation"u8) is not { ValueKind: JsonValueKind.Array } rotation
                || rotation.GetArrayLength() != 4 || rotation.EnumerateArray().Any(c => c.ValueKind != JsonValueKind.Number))
                return null;
            return new ModelLimit { Shape = kind, Rotation = new Quaternion(rotation[0].GetSingle(), rotation[1].GetSingle(), rotation[2].GetSingle(), rotation[3].GetSingle()) };
        }

        static Vector3? Point(JsonElement point) =>
            point.ValueKind == JsonValueKind.Array && point.GetArrayLength() == 3 && point.EnumerateArray().All(c => c.ValueKind == JsonValueKind.Number)
                ? new Vector3(point[0].GetSingle(), point[1].GetSingle(), point[2].GetSingle())
                : null;

        // The contacts' object, exactly its three keys of their kinds, or null.
        static ModelContacts? ContactsOf(JsonElement kept)
        {
            if (kept.ValueKind != JsonValueKind.Object || kept.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray() is not ["chains", "keyedOn", "root"]
                || kept.GetProperty("keyedOn"u8) is not { ValueKind: JsonValueKind.String } keyedOn
                || kept.GetProperty("root"u8) is not { ValueKind: JsonValueKind.String } joint
                || kept.GetProperty("chains"u8) is not { ValueKind: JsonValueKind.Array } chains
                || chains.EnumerateArray().Any(c => c.ValueKind != JsonValueKind.Array || c.EnumerateArray().Any(j => j.ValueKind != JsonValueKind.String)))
                return null;
            return new ModelContacts(keyedOn.GetString()!, joint.GetString()!,
                [.. chains.EnumerateArray().Select(c => new ModelContactChain([.. c.EnumerateArray().Select(j => j.GetString()!)]))]);
        }

        // The grip's object, exactly its four keys of their kinds, "until" a name or not there and "draw" two numbers or not
        // there, or null.
        static ModelGrip? GripOf(JsonElement grip)
        {
            if (grip.ValueKind != JsonValueKind.Object)
                return null;
            var keys = grip.EnumerateObject().Select(p => p.Name).Where(n => n is not ("until" or "draw")).Order(StringComparer.Ordinal).ToArray();
            if (keys is not ["chain", "keyedOn", "main", "socket"]
                || grip.GetProperty("keyedOn"u8) is not { ValueKind: JsonValueKind.String } keyedOn
                || grip.GetProperty("main"u8) is not { ValueKind: JsonValueKind.String } main
                || grip.GetProperty("socket"u8) is not { ValueKind: JsonValueKind.String } socket
                || grip.GetProperty("chain"u8) is not { ValueKind: JsonValueKind.Array } chain
                || chain.EnumerateArray().Any(j => j.ValueKind != JsonValueKind.String))
                return null;
            string? until = null;
            if (grip.TryGetProperty("until"u8, out var holds))
            {
                if (holds.ValueKind != JsonValueKind.String)
                    return null;
                until = holds.GetString();
            }
            (double, double)? draw = null;
            if (grip.TryGetProperty("draw"u8, out var drawn))
            {
                if (drawn.ValueKind != JsonValueKind.Array || drawn.GetArrayLength() != 2 || drawn.EnumerateArray().Any(t => t.ValueKind != JsonValueKind.Number))
                    return null;
                draw = (drawn[0].GetDouble(), drawn[1].GetDouble());
            }
            return new ModelGrip(keyedOn.GetString()!, main.GetString()!, socket.GetString()!, [.. chain.EnumerateArray().Select(j => j.GetString()!)])
            {
                Until = until, DrawFrom = draw?.Item1, DrawTo = draw?.Item2,
            };
        }

        static HashSet<int> Off(JsonElement root, ReadOnlySpan<byte> list, ReadOnlySpan<byte> property)
        {
            var off = new HashSet<int>();
            if (!root.TryGetProperty(list, out var items))
                return off;
            var index = 0;
            foreach (var item in items.EnumerateArray())
            {
                if (item.TryGetProperty("extras"u8, out var extras) && extras.ValueKind == JsonValueKind.Object && extras.TryGetProperty(property, out var value)
                    && (value.ValueKind == JsonValueKind.False || value.ValueKind == JsonValueKind.Number && value.GetDouble() == 0))
                    off.Add(index);
                index++;
            }
            return off;
        }
    }

    /// <summary>
    /// The hierarchy: each node's parent (one at most, never itself), its local transform, mesh and skin,
    /// and the camera and light it carries (indices that must exist; one node at most carries the sun).
    /// </summary>
    static ModelNode[] ReadNodes(Gltf gltf, string path, int cameras, int lights)
    {
        var source = gltf.Nodes ?? [];
        var parents = new int[source.Length];
        Array.Fill(parents, -1);
        for (var i = 0; i < source.Length; i++)
            foreach (var child in source[i].Children ?? [])
            {
                if (child < 0 || child >= source.Length || parents[child] >= 0 || child == i)
                    throw new InvalidDataException($"{path}: node {child} has more than one parent or none that exists");
                parents[child] = i;
            }
        var nodes = new ModelNode[source.Length];
        for (var i = 0; i < source.Length; i++)
        {
            var n = source[i];
            var translation = new Vector3(n.Translation.X, n.Translation.Y, n.Translation.Z);
            var rotation = new Quaternion(n.Rotation.X, n.Rotation.Y, n.Rotation.Z, n.Rotation.W);
            var scale = new Vector3(n.Scale.X, n.Scale.Y, n.Scale.Z);
            // A node has a matrix or translation, rotation and scale; the parser leaves the other at
            // identity. T·R·S for column vectors is S·R·T for System.Numerics' row vectors.
            var local = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(rotation) * Matrix4x4.CreateTranslation(translation)
                * ToMatrix(n.Matrix);
            var camera = n.Camera ?? -1;
            var light = n.LightIndex ?? -1;
            if (camera < -1 || camera >= cameras)
                throw new InvalidDataException($"{path}: node {i} ({n.Name}) carries camera {camera}, which doesn't exist");
            if (light < -1 || light >= lights)
                throw new InvalidDataException($"{path}: node {i} ({n.Name}) carries light {light}, which doesn't exist");
            nodes[i] = new ModelNode(n.Name ?? "", parents[i], n.Children ?? [], local, translation, rotation, scale, n.Mesh ?? -1, n.Skin ?? -1)
            {
                Camera = camera,
                Light = light,
            };
        }
        if (Enumerable.Range(0, nodes.Length).Where(i => nodes[i].Light >= 0).Take(2).ToArray() is [var first, var second])
            throw new NotSupportedException($"{path}: nodes {first} ({nodes[first].Name}) and {second} ({nodes[second].Name}) both carry the sun: a model has one sun or none");
        return nodes;
    }

    /// <summary>
    /// glTF stores matrices by columns of the column-vector matrix; BRUTAL's float4x4 keeps them as X,
    /// Y, Z, W, which are System.Numerics' rows (row vectors): the same numbers in the same order.
    /// </summary>
    static Matrix4x4 ToMatrix(float4x4 m) => new(
        m.X.X, m.X.Y, m.X.Z, m.X.W,
        m.Y.X, m.Y.Y, m.Y.Z, m.Y.W,
        m.Z.X, m.Z.Y, m.Z.Z, m.Z.W,
        m.W.X, m.W.Y, m.W.Z, m.W.W);

    static ModelMaterial ReadMaterial(Material m)
    {
        var color = m.PbrMetallicRoughness?.BaseColorFactor ?? new float4(1, 1, 1, 1);
        var extensions = m.Extensions ?? [];
        var strength = extensions.TryGetValue("KHR_materials_emissive_strength", out var e) && e is JsonElement element
            && element.TryGetProperty("emissiveStrength"u8, out var value) ? value.GetSingle() : 1f;
        return new ModelMaterial(m.Name ?? "", new Vector4(color.X, color.Y, color.Z, color.W), m.DoubleSided)
        {
            Emission = new Vector3(m.EmissiveFactor.X, m.EmissiveFactor.Y, m.EmissiveFactor.Z) * strength,
            Unlit = extensions.ContainsKey("KHR_materials_unlit"),
        };
    }

    /// <summary>
    /// An animation's channels with their samplers' keys (glTF 2.0, "Animations"): times from the
    /// input accessor (scalars), values from the output accessor (normalised integer rotations
    /// decoded by glTF's formulas). Channels on morph target weights and channels without a node
    /// (left to extensions) are skipped.
    /// </summary>
    static ModelAnimation ReadAnimation(AccessorReader reader, Brutal.GltfApi.Animation a, int index, int nodeCount)
    {
        var samplers = a.Samplers ?? [];
        var channels = new List<ModelAnimationChannel>();
        foreach (var c in a.Channels ?? [])
        {
            if (c.Target.Node is not int node || c.Target.Path == AnimationChannelTarget.PathEnum.Weights)
                continue;
            if (node < 0 || node >= nodeCount || c.Sampler < 0 || c.Sampler >= samplers.Length)
                throw new InvalidDataException($"{reader.Path}: animation {index} has a channel on a node or sampler that doesn't exist");
            var sampler = samplers[c.Sampler];
            var path = c.Target.Path switch
            {
                AnimationChannelTarget.PathEnum.Translation => AnimationPath.Translation,
                AnimationChannelTarget.PathEnum.Rotation => AnimationPath.Rotation,
                _ => AnimationPath.Scale,
            };
            var interpolation = sampler.Interpolation switch
            {
                AnimationSampler.InterpolationEnum.Step => AnimationInterpolation.Step,
                AnimationSampler.InterpolationEnum.Cubicspline => AnimationInterpolation.CubicSpline,
                _ => AnimationInterpolation.Linear,
            };
            var times = reader.Floats(sampler.Input, Accessor.TypeEnum.Scalar);
            var values = reader.Floats(sampler.Output, path == AnimationPath.Rotation ? Accessor.TypeEnum.Vec4 : Accessor.TypeEnum.Vec3);
            var components = path == AnimationPath.Rotation ? 4 : 3;
            var perKey = interpolation == AnimationInterpolation.CubicSpline ? 3 * components : components;
            if (times.Length == 0 || values.Length != times.Length * perKey)
                throw new InvalidDataException($"{reader.Path}: animation {index} has a sampler whose output doesn't match its {times.Length} keys");
            if (interpolation == AnimationInterpolation.CubicSpline && times.Length < 2)
                throw new InvalidDataException($"{reader.Path}: animation {index} has a CUBICSPLINE sampler with fewer than 2 keys");
            for (var k = 1; k < times.Length; k++)
                if (!(times[k] > times[k - 1]))
                    throw new InvalidDataException($"{reader.Path}: animation {index} has key times that don't increase");
            channels.Add(new ModelAnimationChannel(node, path, interpolation, times, values));
        }
        return new ModelAnimation(a.Name ?? "", channels);
    }

    static ModelSkin ReadSkin(AccessorReader reader, Skin s)
    {
        var joints = s.Joints ?? [];
        Matrix4x4[] inverseBind;
        if (s.InverseBindMatrices is { } accessor)
        {
            var values = reader.Floats(accessor, Accessor.TypeEnum.Mat4);
            inverseBind = new Matrix4x4[values.Length / 16];
            for (var i = 0; i < inverseBind.Length; i++)
                inverseBind[i] = ToMatrix(values.AsSpan(i * 16, 16));
        }
        else
        {
            inverseBind = new Matrix4x4[joints.Length];
            Array.Fill(inverseBind, Matrix4x4.Identity);
        }
        if (inverseBind.Length < joints.Length)
            throw new InvalidDataException($"skin {s.Name}: {joints.Length} joints but {inverseBind.Length} inverse bind matrices");
        return new ModelSkin(s.Name ?? "", joints, inverseBind, s.Skeleton ?? -1);
    }

    static Matrix4x4 ToMatrix(ReadOnlySpan<float> m) => new(
        m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);

    static ModelMesh ReadMesh(AccessorReader reader, Brutal.GltfApi.Mesh mesh)
    {
        var primitives = new List<ModelPrimitive>();
        foreach (var p in mesh.Primitives ?? [])
            if (ReadPrimitive(reader, p) is { } primitive)
                primitives.Add(primitive);
        return new ModelMesh(mesh.Name ?? "", primitives);
    }

    static ModelPrimitive? ReadPrimitive(AccessorReader reader, MeshPrimitive p)
    {
        if (p.Mode is not (MeshPrimitive.ModeEnum.Triangles or MeshPrimitive.ModeEnum.TriangleStrip or MeshPrimitive.ModeEnum.TriangleFan))
            return null;
        var attributes = p.Attributes ?? [];
        if (!attributes.TryGetValue("POSITION", out var positionAccessor))
            return null;
        var positions = ToVector3(reader.Floats(positionAccessor, Accessor.TypeEnum.Vec3));
        var vertexCount = positions.Length;
        var order = p.Indices is { } indexAccessor ? reader.UInts(indexAccessor, Accessor.TypeEnum.Scalar) : Sequence(vertexCount);
        var indices = Triangles(order, p.Mode);
        foreach (var index in indices)
            if (index >= vertexCount)
                throw new InvalidDataException($"{reader.Path}: index {index} beyond {vertexCount} vertices");
        Vector3[]? normals = attributes.TryGetValue("NORMAL", out var n) ? ToVector3(reader.Floats(n, Accessor.TypeEnum.Vec3)) : null;
        Vector2[]? texCoords = attributes.TryGetValue("TEXCOORD_0", out var t) ? ToVector2(reader.Floats(t, Accessor.TypeEnum.Vec2)) : null;
        JointIndices[]? joints = attributes.TryGetValue("JOINTS_0", out var j) ? ToJoints(reader.UInts(j, Accessor.TypeEnum.Vec4)) : null;
        Vector4[]? weights = attributes.TryGetValue("WEIGHTS_0", out var w) ? ToVector4(reader.Floats(w, Accessor.TypeEnum.Vec4)) : null;
        // The second set, a vertex's next four joints (eight at most, GM3 step 18), with the first; a third set and beyond are
        // left out, as the second was before.
        JointIndices[]? moreJoints = null;
        Vector4[]? moreWeights = null;
        if (joints != null && weights != null && attributes.TryGetValue("JOINTS_1", out var mj) && attributes.TryGetValue("WEIGHTS_1", out var mw))
            (moreJoints, moreWeights) = (ToJoints(reader.UInts(mj, Accessor.TypeEnum.Vec4)), ToVector4(reader.Floats(mw, Accessor.TypeEnum.Vec4)));
        foreach (var (name, length) in new[] { ("NORMAL", normals?.Length), ("TEXCOORD_0", texCoords?.Length), ("JOINTS_0", joints?.Length), ("WEIGHTS_0", weights?.Length),
                     ("JOINTS_1", moreJoints?.Length), ("WEIGHTS_1", moreWeights?.Length) })
            if (length is { } l && l != vertexCount)
                throw new InvalidDataException($"{reader.Path}: {name} has {l} values for {vertexCount} vertices");
        if (normals == null)
        {
            // glTF: without normals, flat normals. Each triangle gets its own vertices.
            positions = Unweld(positions, indices);
            texCoords = texCoords == null ? null : Unweld(texCoords, indices);
            joints = joints == null ? null : Unweld(joints, indices);
            weights = weights == null ? null : Unweld(weights, indices);
            moreJoints = moreJoints == null ? null : Unweld(moreJoints, indices);
            moreWeights = moreWeights == null ? null : Unweld(moreWeights, indices);
            normals = new Vector3[positions.Length];
            for (var i = 0; i < positions.Length; i += 3)
            {
                var normal = Vector3.Cross(positions[i + 1] - positions[i], positions[i + 2] - positions[i]);
                normal = normal.LengthSquared() > 0 ? Vector3.Normalize(normal) : Vector3.UnitY;
                normals[i] = normals[i + 1] = normals[i + 2] = normal;
            }
            indices = Sequence(positions.Length);
        }
        return new ModelPrimitive
        {
            Positions = positions,
            Normals = normals,
            TexCoords = texCoords,
            Joints = joints,
            Weights = weights,
            Indices = indices,
            Material = p.Material ?? -1,
            MoreJoints = moreJoints,
            MoreWeights = moreWeights,
        };
    }

    static uint[] Sequence(int count)
    {
        var indices = new uint[count];
        for (var i = 0; i < count; i++)
            indices[i] = (uint)i;
        return indices;
    }

    /// <summary>Triangle lists from lists, strips and fans, as glTF's topologies define them.</summary>
    static uint[] Triangles(uint[] order, MeshPrimitive.ModeEnum mode)
    {
        switch (mode)
        {
            case MeshPrimitive.ModeEnum.Triangles:
                return order.Length % 3 == 0 ? order : order[..(order.Length / 3 * 3)];
            case MeshPrimitive.ModeEnum.TriangleStrip:
            {
                var list = new uint[Math.Max(0, order.Length - 2) * 3];
                for (var i = 0; i + 2 < order.Length; i++)
                {
                    // {p(i), p(i + 1 + i%2), p(i + 2 − i%2)}
                    list[i * 3] = order[i];
                    list[i * 3 + 1] = order[i + 1 + i % 2];
                    list[i * 3 + 2] = order[i + 2 - i % 2];
                }
                return list;
            }
            default:
            {
                // Fan: {p(i + 1), p(i + 2), p(0)}
                var list = new uint[Math.Max(0, order.Length - 2) * 3];
                for (var i = 0; i + 2 < order.Length; i++)
                {
                    list[i * 3] = order[i + 1];
                    list[i * 3 + 1] = order[i + 2];
                    list[i * 3 + 2] = order[0];
                }
                return list;
            }
        }
    }

    static T[] Unweld<T>(T[] values, uint[] indices)
    {
        var result = new T[indices.Length];
        for (var i = 0; i < indices.Length; i++)
            result[i] = values[indices[i]];
        return result;
    }

    static Vector2[] ToVector2(float[] v)
    {
        var result = new Vector2[v.Length / 2];
        for (var i = 0; i < result.Length; i++)
            result[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
        return result;
    }

    static Vector3[] ToVector3(float[] v)
    {
        var result = new Vector3[v.Length / 3];
        for (var i = 0; i < result.Length; i++)
            result[i] = new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]);
        return result;
    }

    static Vector4[] ToVector4(float[] v)
    {
        var result = new Vector4[v.Length / 4];
        for (var i = 0; i < result.Length; i++)
            result[i] = new Vector4(v[i * 4], v[i * 4 + 1], v[i * 4 + 2], v[i * 4 + 3]);
        return result;
    }

    static JointIndices[] ToJoints(uint[] v)
    {
        var result = new JointIndices[v.Length / 4];
        for (var i = 0; i < result.Length; i++)
            result[i] = new JointIndices((ushort)v[i * 4], (ushort)v[i * 4 + 1], (ushort)v[i * 4 + 2], (ushort)v[i * 4 + 3]);
        return result;
    }

    /// <summary>Decodes accessors into flat arrays of components.</summary>
    sealed class AccessorReader(GltfLoader loader, string path)
    {
        public string Path => path;

        Accessor Get(int index, Accessor.TypeEnum type)
        {
            var accessors = loader.GltfJson.Accessors ?? [];
            if (index < 0 || index >= accessors.Length)
                throw new InvalidDataException($"{path}: accessor {index} doesn't exist");
            var accessor = accessors[index];
            if (accessor.Type != type)
                throw new InvalidDataException($"{path}: accessor {index} is {accessor.Type}, expected {type}");
            return accessor;
        }

        /// <summary>Components as floats: normalised integers to −1..1 or 0..1 (glTF's formulas), others as their value.</summary>
        public float[] Floats(int index, Accessor.TypeEnum type)
        {
            var accessor = Get(index, type);
            var values = new float[accessor.Count * Components(type)];
            Decode(accessor, (i, bytes) => values[i] = Component(bytes, accessor.ComponentType, accessor.Normalized));
            return values;
        }

        /// <summary>Unsigned integer components (indices, joints).</summary>
        public uint[] UInts(int index, Accessor.TypeEnum type)
        {
            var accessor = Get(index, type);
            if (accessor.ComponentType is not (Accessor.ComponentTypeEnum.UnsignedByte or Accessor.ComponentTypeEnum.UnsignedShort or Accessor.ComponentTypeEnum.UnsignedInt))
                throw new InvalidDataException($"{path}: accessor {index} has {accessor.ComponentType} components, expected unsigned integers");
            var values = new uint[accessor.Count * Components(type)];
            Decode(accessor, (i, bytes) => values[i] = accessor.ComponentType switch
            {
                Accessor.ComponentTypeEnum.UnsignedByte => bytes[0],
                Accessor.ComponentTypeEnum.UnsignedShort => BinaryPrimitives.ReadUInt16LittleEndian(bytes),
                _ => BinaryPrimitives.ReadUInt32LittleEndian(bytes),
            });
            return values;
        }

        delegate void ComponentSink(int index, ReadOnlySpan<byte> bytes);

        /// <summary>
        /// Calls <paramref name="sink"/> for every component, element by element: from the buffer
        /// view (its stride, or tightly packed; matrix columns start on 4-byte boundaries), zero
        /// without one, then the sparse substitutions (tightly packed values).
        /// </summary>
        void Decode(Accessor accessor, ComponentSink sink)
        {
            var componentSize = ComponentSize(accessor.ComponentType);
            var (columns, rows) = Shape(accessor.Type);
            var columnStride = columns > 1 ? (rows * componentSize + 3) & ~3 : rows * componentSize;
            var elementSize = columns * columnStride;
            var components = columns * rows;
            Span<byte> zero = stackalloc byte[4];
            zero.Clear();
            if (accessor.BufferView is { } viewIndex)
            {
                var view = loader.GltfJson.BufferViews[viewIndex];
                var stride = view.ByteStride ?? elementSize;
                var data = loader.GetBufferView(viewIndex);
                if (accessor.Count > 0 && accessor.ByteOffset + (long)stride * (accessor.Count - 1) + elementSize > data.Length)
                    throw new InvalidDataException($"{path}: an accessor runs past its buffer view");
                for (var e = 0; e < accessor.Count; e++)
                    ReadElement(data[(accessor.ByteOffset + e * stride)..], e, sink);
            }
            else
                for (var i = 0; i < accessor.Count * components; i++)
                    sink(i, zero);
            if (accessor.Sparse is { Count: > 0 } sparse)
            {
                var indexSize = sparse.Indices.ComponentType switch
                {
                    AccessorSparseIndices.ComponentTypeEnum.UnsignedByte => 1,
                    AccessorSparseIndices.ComponentTypeEnum.UnsignedShort => 2,
                    _ => 4,
                };
                var indexData = loader.GetBufferView(sparse.Indices.BufferView)[sparse.Indices.ByteOffset..];
                var valueData = loader.GetBufferView(sparse.Values.BufferView)[sparse.Values.ByteOffset..];
                if (indexData.Length < sparse.Count * indexSize || valueData.Length < (long)sparse.Count * elementSize)
                    throw new InvalidDataException($"{path}: sparse values run past their buffer views");
                for (var s = 0; s < sparse.Count; s++)
                {
                    var target = indexSize switch
                    {
                        1 => indexData[s],
                        2 => BinaryPrimitives.ReadUInt16LittleEndian(indexData[(s * 2)..]),
                        _ => (int)BinaryPrimitives.ReadUInt32LittleEndian(indexData[(s * 4)..]),
                    };
                    if (target < 0 || target >= accessor.Count)
                        throw new InvalidDataException($"{path}: sparse index {target} beyond {accessor.Count} elements");
                    ReadElement(valueData[(s * elementSize)..], target, sink);
                }
            }

            void ReadElement(ReadOnlySpan<byte> element, int elementIndex, ComponentSink sink)
            {
                for (var c = 0; c < columns; c++)
                    for (var r = 0; r < rows; r++)
                        sink(elementIndex * components + c * rows + r, element[(c * columnStride + r * componentSize)..]);
            }
        }

        static float Component(ReadOnlySpan<byte> bytes, Accessor.ComponentTypeEnum type, bool normalized) => type switch
        {
            Accessor.ComponentTypeEnum.Float => BinaryPrimitives.ReadSingleLittleEndian(bytes),
            Accessor.ComponentTypeEnum.UnsignedByte => normalized ? bytes[0] / 255f : bytes[0],
            Accessor.ComponentTypeEnum.Byte => normalized ? MathF.Max((sbyte)bytes[0] / 127f, -1) : (sbyte)bytes[0],
            Accessor.ComponentTypeEnum.UnsignedShort => normalized
                ? BinaryPrimitives.ReadUInt16LittleEndian(bytes) / 65535f
                : BinaryPrimitives.ReadUInt16LittleEndian(bytes),
            Accessor.ComponentTypeEnum.Short => normalized
                ? MathF.Max(BinaryPrimitives.ReadInt16LittleEndian(bytes) / 32767f, -1)
                : BinaryPrimitives.ReadInt16LittleEndian(bytes),
            _ => BinaryPrimitives.ReadUInt32LittleEndian(bytes),
        };

        static int ComponentSize(Accessor.ComponentTypeEnum type) => type switch
        {
            Accessor.ComponentTypeEnum.Byte or Accessor.ComponentTypeEnum.UnsignedByte => 1,
            Accessor.ComponentTypeEnum.Short or Accessor.ComponentTypeEnum.UnsignedShort => 2,
            _ => 4,
        };

        static int Components(Accessor.TypeEnum type)
        {
            var (columns, rows) = Shape(type);
            return columns * rows;
        }

        /// <summary>Matrices are columns of rows; vectors and scalars one column.</summary>
        static (int Columns, int Rows) Shape(Accessor.TypeEnum type) => type switch
        {
            Accessor.TypeEnum.Scalar => (1, 1),
            Accessor.TypeEnum.Vec2 => (1, 2),
            Accessor.TypeEnum.Vec3 => (1, 3),
            Accessor.TypeEnum.Vec4 => (1, 4),
            Accessor.TypeEnum.Mat2 => (2, 2),
            Accessor.TypeEnum.Mat3 => (3, 3),
            _ => (4, 4),
        };
    }
}
