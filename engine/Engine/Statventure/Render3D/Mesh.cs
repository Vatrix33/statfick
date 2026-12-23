using System.Numerics;
using System.Runtime.InteropServices;
using Brutal.VulkanApi;
using Statventure.Graphics;

namespace Statventure.Render3D;

/// <summary>A mesh vertex as the shaders read it (scalar layout, 32 bytes).</summary>
[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct Vertex3D(Vector3 position, Vector3 normal, Vector2 uv)
{
    public Vector3 Position = position;
    public Vector3 Normal = normal;
    public Vector2 Uv = uv;
}

/// <summary>
/// Triangles on the GPU: vertices pulled by their buffer's address, 32-bit indices, and their bounds. The primitives of a
/// model's mesh share both buffers (<see cref="CreateParts"/>): each is a run of the indices, which count from the buffer's
/// first vertex, so all of them are drawn from one address and skinned at once (Docs/Renderer-3D.md, "GPU skinning").
/// </summary>
public sealed class Mesh : IDisposable
{
    public GpuBuffer Vertices { get; }
    public GpuBuffer Indices { get; }
    /// <summary>Where its indices start in <see cref="Indices"/> (0 unless it shares them).</summary>
    public int FirstIndex { get; private init; }
    public int IndexCount { get; }
    /// <summary>Its own vertices (of the buffer's, which may hold others').</summary>
    public int VertexCount { get; }
    /// <summary>The smallest and largest vertex position (the mesh's own space).</summary>
    public Vector3 BoundsMin { get; }
    public Vector3 BoundsMax { get; }

    Mesh(GpuBuffer vertices, GpuBuffer indices, int vertexCount, int indexCount, Vector3 boundsMin, Vector3 boundsMax)
    {
        Vertices = vertices;
        Indices = indices;
        VertexCount = vertexCount;
        IndexCount = indexCount;
        BoundsMin = boundsMin;
        BoundsMax = boundsMax;
    }

    public static Mesh Create(GpuDevice device, ReadOnlySpan<Vertex3D> vertices, ReadOnlySpan<uint> indices)
    {
        if (vertices.Length == 0 || indices.Length == 0 || indices.Length % 3 != 0)
            throw new ArgumentException("a mesh needs vertices and whole triangles");
        var (min, max) = BoundsOf(vertices);
        var vertexBuffer = GpuBuffer.CreateWithData(device, vertices, VkBufferUsageFlags.StorageBufferBit);
        var indexBuffer = GpuBuffer.CreateWithData(device, indices, VkBufferUsageFlags.IndexBufferBit);
        return new Mesh(vertexBuffer, indexBuffer, vertices.Length, indices.Length, min, max);
    }

    static (Vector3 Min, Vector3 Max) BoundsOf(ReadOnlySpan<Vertex3D> vertices)
    {
        var (min, max) = (new Vector3(float.MaxValue), new Vector3(float.MinValue));
        foreach (var vertex in vertices)
        {
            min = Vector3.Min(min, vertex.Position);
            max = Vector3.Max(max, vertex.Position);
        }
        return (min, max);
    }

    /// <summary>
    /// A mesh for each part (a model's mesh's primitives, in their order), all of them in one vertex and one index buffer,
    /// each part's vertices and triangles after the ones before it. The buffers go with the first mesh disposed: they are
    /// disposed together.
    /// </summary>
    internal static Mesh[] CreateParts(GpuDevice device, IReadOnlyList<(Vertex3D[] Vertices, uint[] Indices)> parts)
    {
        if (parts.Any(p => p.Vertices.Length == 0 || p.Indices.Length == 0 || p.Indices.Length % 3 != 0))
            throw new ArgumentException("a mesh needs vertices and whole triangles");
        if (parts.Count == 0)
            return [];
        var vertices = new List<Vertex3D>();
        var indices = new List<uint>();
        var starts = new List<int>();
        foreach (var part in parts)
        {
            starts.Add(indices.Count);
            var first = (uint)vertices.Count;
            indices.AddRange(part.Indices.Select(i => first + i));
            vertices.AddRange(part.Vertices);
        }
        var vertexBuffer = GpuBuffer.CreateWithData<Vertex3D>(device, CollectionsMarshal.AsSpan(vertices), VkBufferUsageFlags.StorageBufferBit);
        var indexBuffer = GpuBuffer.CreateWithData<uint>(device, CollectionsMarshal.AsSpan(indices), VkBufferUsageFlags.IndexBufferBit);
        return parts.Select((part, i) =>
        {
            var (min, max) = BoundsOf(part.Vertices);
            return new Mesh(vertexBuffer, indexBuffer, part.Vertices.Length, part.Indices.Length, min, max) { FirstIndex = starts[i] };
        }).ToArray();
    }

    /// <summary>
    /// A mesh with flat faces from positions and triangles: each triangle gets its own three
    /// vertices with the face's normal (counter-clockwise triangles face outward, as in glTF).
    /// </summary>
    public static Mesh FromTriangles(GpuDevice device, ReadOnlySpan<Vector3> positions, ReadOnlySpan<int> triangles)
    {
        var vertices = new Vertex3D[triangles.Length];
        var indices = new uint[triangles.Length];
        for (var i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = positions[triangles[i]], b = positions[triangles[i + 1]], c = positions[triangles[i + 2]];
            var normal = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            vertices[i] = new Vertex3D(a, normal, default);
            vertices[i + 1] = new Vertex3D(b, normal, default);
            vertices[i + 2] = new Vertex3D(c, normal, default);
            indices[i] = (uint)i;
            indices[i + 1] = (uint)(i + 1);
            indices[i + 2] = (uint)(i + 2);
        }
        return Create(device, vertices, indices);
    }

    public void Dispose()
    {
        Vertices.Dispose();
        Indices.Dispose();
    }
}
