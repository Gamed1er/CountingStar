using System.Collections.Generic;
using UnityEngine;

namespace CountingStar.Planet
{
    /// <summary>
    /// Builds the planet's visual mesh as a subdivided icosphere and sizes its SphereCollider,
    /// both from <see cref="PlanetGravity.Radius"/>. Unity's built-in sphere is too coarse at this
    /// size (up to ~1.7 m between mesh and collider); subdivision 6 keeps the gap under 1 cm.
    /// The mesh is generated, never saved as an asset.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(SphereCollider))]
    public class PlanetSurface : MonoBehaviour
    {
        [SerializeField, Range(0, 7)] int subdivisions = 6;

        Mesh mesh;

        void OnEnable() => Build();

        void OnDisable()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
            mesh = null;
        }

        void Build()
        {
            transform.SetPositionAndRotation(PlanetGravity.Center, Quaternion.identity);
            transform.localScale = Vector3.one;

            var collider = GetComponent<SphereCollider>();
            collider.center = Vector3.zero;
            collider.radius = PlanetGravity.Radius;

            if (mesh == null)
            {
                mesh = new Mesh { name = "Planet Icosphere", hideFlags = HideFlags.DontSave };
            }
            BuildIcosphere(mesh, PlanetGravity.Radius, subdivisions);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        static void BuildIcosphere(Mesh target, float radius, int subdivisions)
        {
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var verts = new List<Vector3>
            {
                new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
                new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
                new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1),
            };
            for (int i = 0; i < verts.Count; i++) verts[i] = verts[i].normalized;

            var tris = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };

            for (int s = 0; s < subdivisions; s++)
            {
                var midpoints = new Dictionary<long, int>();
                var next = new List<int>(tris.Count * 4);
                for (int i = 0; i < tris.Count; i += 3)
                {
                    int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    int ab = Midpoint(a, b, verts, midpoints);
                    int bc = Midpoint(b, c, verts, midpoints);
                    int ca = Midpoint(c, a, verts, midpoints);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                tris = next;
            }

            // Unity treats clockwise triangles as front-facing; make every face point outward.
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i + 1]], c = verts[tris[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a) < 0f)
                {
                    (tris[i + 1], tris[i + 2]) = (tris[i + 2], tris[i + 1]);
                }
            }

            var normals = new Vector3[verts.Count];
            var positions = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                normals[i] = verts[i];
                positions[i] = verts[i] * radius;
            }

            target.Clear();
            target.indexFormat = positions.Length > 65535
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            target.SetVertices(positions);
            target.SetNormals(normals);
            target.SetTriangles(tris, 0);
            target.RecalculateBounds();
        }

        static int Midpoint(int a, int b, List<Vector3> verts, Dictionary<long, int> cache)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int index)) return index;
            index = verts.Count;
            verts.Add(((verts[a] + verts[b]) * 0.5f).normalized);
            cache[key] = index;
            return index;
        }
    }
}
