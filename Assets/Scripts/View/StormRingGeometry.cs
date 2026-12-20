using System.Collections.Generic;
using UnityEngine;

namespace PowerFantasy.Runtime
{
    /// <summary>Builds a deterministic, static storm arena from a small set of shared meshes.</summary>
    internal sealed class StormRingGeometry : MonoBehaviour
    {
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private readonly List<Material> ownedMaterials = new List<Material>();
        private Transform geometryRoot;

        internal void Initialize(float radius, Vector3 spawn, Vector3 dummyPosition,
            Vector3 burstPosition, Vector3 heavyPosition, Material stoneTemplate)
        {
            ClearOwned();
            var root = new GameObject("Storm Ring Geometry");
            geometryRoot = root.transform;
            geometryRoot.SetParent(transform, false);

            var stone = MakeStone(stoneTemplate, new Color(0.83f, 0.93f, 1f));
            var edge = MakeStone(stoneTemplate, new Color(1.05f, 1.05f, 1.03f));
            var metal = MakeMaterial(new Color(0.32f, 0.24f, 0.12f));
            var shard = MakeStone(stoneTemplate, new Color(0.70f, 0.75f, 0.80f));

            // Build the left monument as an incomplete upright ring, with its platform sweeping out of frame.
            CreateLeftMonument(spawn, stone, edge, metal, shard);

            // Broken target platform: layered visible rim over a jagged suspended basalt mass.
            Vector3 platform = dummyPosition + Vector3.down * 1.95f;
            Quaternion terraceTilt = Quaternion.Euler(-13f, 23f, 0f);
            CreateArc("Target Platform Main Ring", platform, 4.7f, 4.2f, 360f, 0f, 0.68f, stone, terraceTilt);
            CreateArc("Target Platform Outer Bevel", platform, 6.8f, 0.5f, 354f, 23f, 0.84f, edge, terraceTilt);
            CreateArc("Target Platform Gold Inlay", platform + Vector3.up * 0.36f, 5.4f, 0.12f, 360f, 0f, 0.05f, metal, terraceTilt);
            CreateArc("Target Seat", platform, 1.48f, 2.96f, 360f, 0f, 0.85f, edge, terraceTilt);
            CreateCrags(platform + Vector3.down * 0.55f, 5.4f, 3.2f, shard, terraceTilt);

            CreateOutpost("Burst outpost", burstPosition + Vector3.down * 4f, 9f, stone, edge, shard);
            CreateOutpost("Heavy outpost", heavyPosition + Vector3.down * 13f, 12f, stone, edge, shard);
            CreateOutpost("Far turnaround island", spawn + new Vector3(0f, 25f, radius * 0.86f),
                17f, stone, edge, shard);

            Vector3 farIsland = spawn + new Vector3(-54f, 73f, 208f);
            Vector3 plateau = farIsland + Vector3.down * 16f;
            CreateArc("High Left Ring Island", plateau, 13f, 26f, 360f, 0f, 3f, stone);
            CreateCrags(plateau, 22f, 17f, shard);
            CreateRuins(plateau, 18f, edge);
            Quaternion farRingTilt = Quaternion.Euler(78f, -8f, -13f);
            CreateArc("High Left Broken Ring", farIsland, 17f, 3.4f, 275f, 49f, 2.7f, edge, farRingTilt);
            CreateArc("High Left Ring Inlay", farIsland + Vector3.up, 17f, 0.32f, 184f, 78f, 0.36f, metal, farRingTilt);
            Vector3 highRuins = spawn + new Vector3(147f, 76f, 248f);
            CreateRock("Upper Right Island", highRuins, new Vector3(28f, 8f, 20f),
                Quaternion.Euler(174f, 31f, -5f), shard);
            CreateCrags(highRuins, 13f, 14f, shard);
            CreateArc("Upper Right Island Ring", highRuins + Vector3.up * 4f, 14f, 1.35f, 220f, 113f, 0.85f,
                metal, Quaternion.Euler(7f, -6f, -14f));
            for (int index = 0; index < 3; index++)
            {
                CreateRock("Upper Right Stone Tower", highRuins + new Vector3(-7f + index * 7f, 8.5f, index * 3f),
                    new Vector3(4f, 13f - index * 2f, 4.5f), Quaternion.Euler(5f, 31f + 14f * index, -9f), edge);
            }
            Vector3 bridgeCenter = spawn + new Vector3(-17f, 30f, 64f);
            Quaternion bridgeTilt = Quaternion.Euler(0f, 0f, 10f);
            CreateArc("Mid Frame Broken Bridge", bridgeCenter, 105f, 12f, 82f, 289f, 5.5f, stone, bridgeTilt);
            CreateArc("Mid Frame Bridge Inlay", bridgeCenter + Vector3.up * 2.7f, 105f, 0.6f, 81f, 291f, 0.5f, metal, bridgeTilt);
            CreateArc("Far Split Bridge", bridgeCenter + new Vector3(12f, 2f, 5f), 108f, 6.5f, 48f, 9f, 4f, edge);
            for (int index = 0; index < 27; index++)
            {
                float bearing = 290f + index * 3f;
                Vector3 radial = BearingVector(bearing);
                float height = 6f + 15f * Mathf.Pow(Mathf.Abs(Mathf.Cos(index * Mathf.PI / 8f)), 8f);
                Vector3 anchor = bridgeCenter + bridgeTilt * (radial * 105f);
                CreateRock("Bridge foundation", anchor - Vector3.up * height * 0.5f,
                    new Vector3(9f, height, 10f), Quaternion.Euler(180f, bearing, -6f), shard);
                CreateRock("Bridge parapet", anchor + bridgeTilt * (radial * 5f + Vector3.up * 3f),
                    new Vector3(5.3f, 1.4f, 1.8f), Quaternion.Euler(0f, bearing, 12f), edge);
            }
            Vector3 lowerIsland = spawn + new Vector3(76f, -43f, 167f);
            CreateCrags(lowerIsland, 19f, 8f, shard);
            CreateRuins(lowerIsland, 9f, shard);
            CreateArc("Lower island terrace", lowerIsland, 10f, 20f, 360f, 0f, 3f, stone);
            CreateArc("Lower Island Rim", lowerIsland + Vector3.up * 1.5f, 20f, 3f, 250f, 166f, 1.4f, edge);
            CreateArc("Lower Island Metal Inlay", lowerIsland + Vector3.up * 1.7f, 17f, 0.85f, 245f, 174f, 0.45f, metal);
            for (int index = 0; index < 3; index++)
            {
                CreateRock("Lower Island Pillar", lowerIsland + new Vector3(-6f + index * 6f, 7.5f, index % 2 * 5f),
                    new Vector3(2.9f, 9.5f + index * 2.6f, 3.2f), Quaternion.Euler(9f, index * 25f, -5f), edge);
            }
        }

        private void CreateOutpost(string name, Vector3 center, float radius, Material stone, Material edge, Material shard)
        {
            CreateArc(name, center, radius, radius * 2f, 360f, 0f, 1.4f, stone);
            CreateArc(name + " broken rim", center + Vector3.up * 0.6f, radius, 0.8f, 280f, 135f, 0.8f, edge);
            CreateCrags(center + Vector3.down, radius, radius * 0.7f, shard);
        }

        private void CreateCrags(Vector3 center, float radius, float height, Material rock, Quaternion? tilt = null)
        {
            for (int index = 0; index < 26; index++)
            {
                float bearing = index * 137.5f;
                float reach = radius * Mathf.Sqrt((index + 1) / 26f);
                float drop = height * (1.24f - 0.83f * reach / radius) * (0.7f + index % 5 * 0.17f);
                Vector3 shoulder = center + (tilt ?? Quaternion.identity) * (BearingVector(bearing) * reach);
                CreateRock("Hanging basalt", shoulder - Vector3.up * drop * 0.48f,
                    new Vector3(radius * 0.43f, drop, radius * 0.46f),
                    Quaternion.Euler(180f, bearing, index % 3 * 6f - 6f), rock);
            }
        }

        private void CreateRuins(Vector3 center, float radius, Material stone)
        {
            for (int index = 0; index < 13; index++)
            {
                float height = 3f + index * 7 % 12;
                CreateRock("Ruined pinnacle", center + BearingVector(index * 139f) * radius
                    + Vector3.up * height * 0.46f, new Vector3(3.2f, height, 3f),
                    Quaternion.Euler(4f, index * 32f, -5f), stone);
            }
        }

        private void CreateLeftMonument(Vector3 spawn, Material stone, Material edge, Material metal, Material rock)
        {
            var path = new[]
            {
                FramePoint(spawn, 0.12f, -0.12f, 25f),
                FramePoint(spawn, 0.071f, 0.18f, 27f),
                FramePoint(spawn, 0.091f, 0.42f, 30f),
                FramePoint(spawn, 0.15f, 0.64f, 34f),
                FramePoint(spawn, 0.27f, 0.84f, 39f),
                FramePoint(spawn, 0.52f, 1.09f, 48f)
            };
            CreateSweptCourse("Foreground Broken Stone Arch", path, 4.4f, 0f, 3.1f, 0f, stone);
            CreateSweptCourse("Foreground Arch Inner Bevel", path, 0.42f, 1.86f, 0.43f, -1.58f, edge);
            CreateSweptCourse("Foreground Arch Bronze Inlay", path, 0.14f, 1.48f, 0.11f, -1.63f, metal);
            CreateSweptCourse("Foreground Arch Outer Band", path, 0.25f, -1.77f, 0.28f, -1.57f, edge);

            for (int index = 0; index < 18; index++)
            {
                float along = 0.16f + index * 0.227f;
                Vector3 point = SampleCurve(path, along);
                Vector3 tangent = (SampleCurve(path, along + 0.04f) - point).normalized;
                Quaternion rotation = Quaternion.LookRotation(Vector3.forward, tangent);
                CreateRock("Arch retaining plate", point - Vector3.forward * 1.73f,
                    new Vector3(4.53f, 0.32f, 0.44f), rotation, edge);
                CreateRock("Arch broken outer course", point + rotation * Vector3.right * 2.75f,
                    new Vector3(2f + index % 3, 3.5f, 4f), rotation, rock);
            }
            CreateRock("Foreground Cliff Base", FramePoint(spawn, -0.025f, 0.77f, 10f),
                new Vector3(4.4f, 7f, 3.8f), Quaternion.Euler(12f, 12f, -18f), rock);
            CreateRock("Foreground Cliff Shoulder", FramePoint(spawn, 0.016f, 0.46f, 17f),
                new Vector3(3.1f, 8.1f, 4.2f), Quaternion.Euler(-5f, 22f, 10f), stone);
            CreateRock("Foreground Fractured Cap", FramePoint(spawn, 0.08f, 0.30f, 23f),
                new Vector3(2f, 3.5f, 2.45f), Quaternion.Euler(19f, 17f, -25f), rock);
        }

        private void CreateSweptCourse(string name, Vector3[] path, float width, float offset,
            float depth, float depthOffset, Material material)
        {
            const int subdivisions = 8;
            int sections = (path.Length - 1) * subdivisions;
            var vertices = new List<Vector3>((sections + 1) * 4);
            var triangles = new List<int>(sections * 24 + 12);
            for (int section = 0; section <= sections; section++)
            {
                Vector3 sample = SampleCurve(path, (float)section / subdivisions);
                Vector3 before = SampleCurve(path, (section - 0.4f) / subdivisions);
                Vector3 after = SampleCurve(path, (section + 0.4f) / subdivisions);
                Vector3 across = Vector3.Cross(Vector3.forward, after - before).normalized;
                Vector3 center = sample + across * offset + Vector3.forward * depthOffset;
                Vector3 side = across * (width * 0.5f);
                Vector3 thickness = Vector3.forward * (depth * 0.5f);
                vertices.Add(center - side - thickness);
                vertices.Add(center + side - thickness);
                vertices.Add(center - side + thickness);
                vertices.Add(center + side + thickness);
                if (section == 0)
                    continue;

                int current = section * 4;
                int previous = current - 4;
                Quad(triangles, previous, previous + 1, current + 1, current);
                Quad(triangles, previous + 2, current + 2, current + 3, previous + 3);
                Quad(triangles, previous, current, current + 2, previous + 2);
                Quad(triangles, previous + 1, previous + 3, current + 3, current + 1);
            }

            int last = sections * 4;
            Quad(triangles, 0, 2, 3, 1);
            Quad(triangles, last, last + 1, last + 3, last + 2);
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            ownedMeshes.Add(mesh);
            var course = new GameObject(name);
            course.transform.SetParent(geometryRoot, false);
            course.AddComponent<MeshFilter>().sharedMesh = mesh;
            course.AddComponent<MeshRenderer>().sharedMaterial = material;
            course.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static Vector3 FramePoint(Vector3 spawn, float horizontal, float vertical, float depth)
        {
            float halfHeight = Mathf.Tan(26f * Mathf.Deg2Rad) * depth;
            return spawn + FlightPrototypeSettings.FreeCameraOffset +
                new Vector3((horizontal - 0.5f) * halfHeight * (32f / 9f),
                    (0.5f - vertical) * halfHeight * 2f, depth);
        }

        private static Vector3 SampleCurve(Vector3[] points, float offset)
        {
            float position = Mathf.Clamp(offset, 0f, points.Length - 1f);
            int left = Mathf.Min(Mathf.FloorToInt(position), points.Length - 2);
            float time = position - left;
            Vector3 start = points[left];
            Vector3 end = points[left + 1];
            Vector3 earlier = points[Mathf.Max(0, left - 1)];
            Vector3 later = points[Mathf.Min(points.Length - 1, left + 2)];
            return 0.5f * (2f * start + (end - earlier) * time +
                (2f * earlier - 5f * start + 4f * end - later) * time * time +
                (-earlier + 3f * start - 3f * end + later) * time * time * time);
        }

        private Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            material.SetFloat("_Metallic", 0.68f);
            material.SetFloat("_Smoothness", 0.41f);
            ownedMaterials.Add(material);
            return material;
        }

        private Material MakeStone(Material template, Color tint)
        {
            var stone = new Material(template);
            stone.SetColor("_Tint", tint);
            ownedMaterials.Add(stone);
            return stone;
        }

        private void CreateArc(string name, Vector3 center, float radius, float width, float sweep, float start,
            float height, Material material, Quaternion? orientation = null)
        {
            int steps = Mathf.Max(20, Mathf.CeilToInt(sweep / 5f));
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            float inner = radius - width * 0.5f, outer = radius + width * 0.5f;
            for (int i = 0; i <= steps; i++)
            {
                float a = (start + sweep * i / steps) * Mathf.Deg2Rad;
                Vector3 axis = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                Vector3 mid = axis * radius;
                Vector3 normal = Vector3.up;
                vertices.Add(mid + axis * (inner - radius) - normal * height * 0.5f);
                vertices.Add(mid + axis * (outer - radius) - normal * height * 0.5f);
                vertices.Add(mid + axis * (inner - radius) + normal * height * 0.5f);
                vertices.Add(mid + axis * (outer - radius) + normal * height * 0.5f);
                if (i == 0) continue;
                int b = i * 4, p = b - 4;
                Quad(triangles, p, b, b + 1, p + 1); Quad(triangles, p + 2, p + 3, b + 3, b + 2);
                Quad(triangles, p, p + 2, b + 2, b); Quad(triangles, p + 1, b + 1, b + 3, p + 3);
            }
            int first = 0, last = steps * 4;
            Quad(triangles, first, first + 1, first + 3, first + 2);
            Quad(triangles, last, last + 2, last + 3, last + 1);
            var mesh = new Mesh { name = name }; mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds(); ownedMeshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(geometryRoot, false);
            go.transform.SetPositionAndRotation(center, orientation ?? Quaternion.identity);
            var filter = go.AddComponent<MeshFilter>(); filter.sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static Vector3 BearingVector(float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }

        private static void Quad(List<int> triangles, int a, int b, int c, int d)
        {
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
            triangles.Add(a);
            triangles.Add(c);
            triangles.Add(d);
        }

        // A beveled, irregular low-poly basalt chunk: tapered top plus alternating shoulders.
        private void CreateRock(string name, Vector3 position, Vector3 scale, Quaternion rotation, Material material)
        {
            Vector3[] ring = { new Vector3(-.5f,-.5f,-.5f), new Vector3(.5f,-.5f,-.5f), new Vector3(.5f,-.5f,.5f), new Vector3(-.5f,-.5f,.5f) };
            var vertices = new List<Vector3>();
            for (int i = 0; i < 4; i++) vertices.Add(Vector3.Scale(ring[i], scale));
            float taper = (rotation * Vector3.up).y < -0.75f ? 0.37f : 0.78f;
            for (int index = 0; index < 4; index++)
            {
                Vector3 peak = ring[index] * taper;
                peak.y = 0.36f + 0.14f * Mathf.Sin(index * 7.3f + position.x);
                peak.x += 0.07f;
                vertices.Add(Vector3.Scale(peak, scale));
            }
            int[] tris = { 0,2,1, 0,3,2, 0,1,5,0,5,4, 1,2,6,1,6,5, 2,3,7,2,7,6, 3,0,4,3,4,7, 4,5,6,4,6,7 };
            var faces = new Vector3[tris.Length];
            var indices = new int[tris.Length];
            for (int index = 0; index < tris.Length; index += 3)
            {
                faces[index] = vertices[tris[index]];
                faces[index + 1] = vertices[tris[index + 2]];
                faces[index + 2] = vertices[tris[index + 1]];
                indices[index] = index;
                indices[index + 1] = index + 1;
                indices[index + 2] = index + 2;
            }
            var mesh = new Mesh { name = name, vertices = faces, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            ownedMeshes.Add(mesh);
            var go = new GameObject(name); go.transform.SetParent(geometryRoot, false); go.transform.position = position; go.transform.rotation = rotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private void OnDestroy() { ClearOwned(); }
        private void ClearOwned()
        {
            if (geometryRoot != null) Destroy(geometryRoot.gameObject);
            geometryRoot = null;
            foreach (var mesh in ownedMeshes) if (mesh != null) Destroy(mesh);
            foreach (var material in ownedMaterials) if (material != null) Destroy(material);
            ownedMeshes.Clear(); ownedMaterials.Clear();
        }
    }
}
