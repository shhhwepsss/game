using System.Collections.Generic;
using UnityEngine;

namespace PowerFantasy.Runtime
{
    /// <summary>A faceted, beveled stone profile with a separate material slot for exposed metal.</summary>
    internal static class StormCharacterMesh
    {
        internal static Mesh Plate(string name, Vector2[] outline, float thickness, float chamfer = 0.10f)
        {
            // Profile is in the XY plane. Build both faces so it reads from pursuit or head-on.
            if (SignedArea(outline) < 0f)
            {
                outline = (Vector2[])outline.Clone();
                System.Array.Reverse(outline);
            }

            var stone = new List<int>();
            var metal = new List<int>();
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            int count = outline.Length;
            var inset = new Vector2[count];
            for (int corner = 0; corner < count; corner++)
            {
                // Inset locally, rather than toward the center: arc segments are concave.
                Vector2 before = outline[(corner + count - 1) % count];
                Vector2 after = outline[(corner + 1) % count];
                Vector2 previous = (outline[corner] - before).normalized;
                Vector2 next = (after - outline[corner]).normalized;
                Vector2 direction = new Vector2(-previous.y - next.y, previous.x + next.x).normalized;
                float limit = Mathf.Min((outline[corner] - before).magnitude, (after - outline[corner]).magnitude) * 0.24f;
                inset[corner] = outline[corner] + direction * Mathf.Min(chamfer, limit);
            }

            float outer = thickness * 0.5f;
            float shoulder = outer * 0.57f;
            Vector3 At(Vector2 point, float depth) => new Vector3(point.x, point.y, depth);
            void Triangle(List<int> layer, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                layer.Add(vertices.Count);
                layer.Add(vertices.Count + 1);
                layer.Add(vertices.Count + 2);
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                normals.Add(normal); normals.Add(normal); normals.Add(normal);
            }
            void Quad(List<int> layer, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(layer, a, b, c);
                Triangle(layer, a, c, d);
            }

            foreach (var face in Triangulate(inset))
            {
                Triangle(stone, At(inset[face.x], outer), At(inset[face.y], outer), At(inset[face.z], outer));
                Triangle(stone, At(inset[face.z], -outer), At(inset[face.y], -outer), At(inset[face.x], -outer));
            }
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                Quad(stone, At(outline[i], shoulder), At(outline[j], shoulder),
                    At(inset[j], outer), At(inset[i], outer));
                Quad(metal, At(outline[i], -shoulder), At(outline[j], -shoulder),
                    At(outline[j], shoulder), At(outline[i], shoulder));
                Quad(stone, At(inset[i], -outer), At(inset[j], -outer),
                    At(outline[j], -shoulder), At(outline[i], -shoulder));
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(stone, 0);
            mesh.SetTriangles(metal, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Vector2[] Arc(float radius, float innerRadius, float from, float to, int segments)
        {
            var profile = new Vector2[(segments + 1) * 2];
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(from, to, i / (float)segments) * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float crest = Mathf.Sin(Mathf.PI * i / segments);
                profile[i] = direction * (radius + 0.16f * crest);
                profile[profile.Length - 1 - i] = direction * innerRadius;
            }
            return profile;
        }

        private static float SignedArea(Vector2[] outline)
        {
            float sum = 0f;
            for (int i = 0; i < outline.Length; i++)
                sum += Cross(outline[i], outline[(i + 1) % outline.Length]);
            return sum;
        }

        private static float Cross(Vector2 first, Vector2 second) => first.x * second.y - first.y * second.x;

        private static IEnumerable<Vector3Int> Triangulate(Vector2[] outline)
        {
            var remaining = new List<int>();
            for (int i = 0; i < outline.Length; i++) remaining.Add(i);
            while (remaining.Count > 3)
            {
                bool removed = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int first = remaining[(i + remaining.Count - 1) % remaining.Count];
                    int middle = remaining[i];
                    int last = remaining[(i + 1) % remaining.Count];
                    Vector2 a = outline[first], b = outline[middle], c = outline[last];
                    if (Cross(b - a, c - b) <= 0.00001f)
                        continue;

                    bool occupied = false;
                    foreach (int candidate in remaining)
                    {
                        if (candidate == first || candidate == middle || candidate == last) continue;
                        Vector2 point = outline[candidate];
                        if (Cross(b - a, point - a) > -0.00001f &&
                            Cross(c - b, point - b) > -0.00001f &&
                            Cross(a - c, point - c) > -0.00001f)
                        {
                            occupied = true;
                            break;
                        }
                    }
                    if (occupied) continue;
                    yield return new Vector3Int(first, middle, last);
                    remaining.RemoveAt(i);
                    removed = true;
                    break;
                }
                if (!removed)
                    throw new System.ArgumentException("A Storm Ring armor profile must be a simple polygon.");
            }

            yield return new Vector3Int(remaining[0], remaining[1], remaining[2]);
        }
    }
}
