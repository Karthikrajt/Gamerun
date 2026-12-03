using System.Collections.Generic;
using UnityEngine;

namespace WildRun
{
    /// <summary>Access to Unity's primitive meshes plus a few procedural shapes, without leaving colliders behind.</summary>
    public static class ProceduralMeshes
    {
        private static readonly Dictionary<PrimitiveType, Mesh> Primitives = new Dictionary<PrimitiveType, Mesh>();
        private static Mesh _octahedron;

        public static Mesh Cube => Get(PrimitiveType.Cube);
        public static Mesh Sphere => Get(PrimitiveType.Sphere);
        public static Mesh Cylinder => Get(PrimitiveType.Cylinder);
        public static Mesh Capsule => Get(PrimitiveType.Capsule);
        public static Mesh Quad => Get(PrimitiveType.Quad);

        public static Mesh Get(PrimitiveType type)
        {
            if (Primitives.TryGetValue(type, out Mesh mesh) && mesh != null)
            {
                return mesh;
            }

            GameObject temp = GameObject.CreatePrimitive(type);
            mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            Primitives[type] = mesh;
            return mesh;
        }

        /// <summary>A faceted gem shape (unit height).</summary>
        public static Mesh Octahedron
        {
            get
            {
                if (_octahedron != null) return _octahedron;
                Vector3 top = new Vector3(0f, 0.5f, 0f);
                Vector3 bottom = new Vector3(0f, -0.5f, 0f);
                Vector3[] ring =
                {
                    new Vector3(0.35f, 0f, 0f), new Vector3(0f, 0f, 0.35f),
                    new Vector3(-0.35f, 0f, 0f), new Vector3(0f, 0f, -0.35f)
                };

                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = ring[i];
                    Vector3 b = ring[(i + 1) % 4];
                    AddTriangle(vertices, triangles, top, b, a);
                    AddTriangle(vertices, triangles, bottom, a, b);
                }

                _octahedron = new Mesh { name = "Octahedron" };
                _octahedron.SetVertices(vertices);
                _octahedron.SetTriangles(triangles, 0);
                _octahedron.RecalculateNormals();
                _octahedron.RecalculateBounds();
                return _octahedron;
            }
        }

        private static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }
    }

    /// <summary>
    /// Collects primitive pieces and merges them into one mesh per material. A whole track segment or obstacle then
    /// costs only a few draw calls.
    /// </summary>
    public sealed class MeshComposer
    {
        private readonly Dictionary<Material, List<CombineInstance>> _parts = new Dictionary<Material, List<CombineInstance>>();

        public void Add(Mesh mesh, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            Add(mesh, material, Matrix4x4.TRS(position, rotation, scale));
        }

        public void Add(Mesh mesh, Material material, Vector3 position, Vector3 scale)
        {
            Add(mesh, material, Matrix4x4.TRS(position, Quaternion.identity, scale));
        }

        public void Add(Mesh mesh, Material material, Matrix4x4 matrix)
        {
            if (!_parts.TryGetValue(material, out List<CombineInstance> list))
            {
                list = new List<CombineInstance>();
                _parts.Add(material, list);
            }

            list.Add(new CombineInstance { mesh = mesh, transform = matrix, subMeshIndex = 0 });
        }

        /// <summary>Creates one child renderer per material under <paramref name="parent"/>.</summary>
        public void Build(Transform parent, string name, bool castShadows = true)
        {
            foreach (KeyValuePair<Material, List<CombineInstance>> pair in _parts)
            {
                int vertexCount = 0;
                foreach (CombineInstance part in pair.Value) vertexCount += part.mesh.vertexCount;

                var mesh = new Mesh { name = name + "_" + pair.Key.name };
                if (vertexCount > 65000)
                {
                    mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                }

                mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                mesh.RecalculateBounds();

                var child = new GameObject(name + "_" + pair.Key.name);
                child.transform.SetParent(parent, false);
                child.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = child.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = pair.Key;
                renderer.shadowCastingMode = castShadows
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }

            _parts.Clear();
        }
    }
}
