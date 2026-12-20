using System.Collections.Generic;
using PowerFantasy.Simulation;
using UnityEngine;

namespace PowerFantasy.Runtime
{
    /// <summary>Builds lightweight procedural views for the flight prototype.</summary>
    internal sealed class FlightPrototypeVisuals : MonoBehaviour
    {
        private Material armor;
        private Shader glowShader;
        private static readonly Color DummyColor = new Color(0.34f, 0.16f, 0.09f);
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private readonly List<Material> ownedMaterials = new List<Material>();

        public void Initialize(Material stone, Shader haloShader)
        {
            glowShader = haloShader;
            armor = new Material(stone);
            armor.SetFloat("_Armor", 1f);
            armor.SetFloat("_Scale", 1.5f);
            ownedMaterials.Add(armor);
        }

        public GameObject CreateFighter(Transform parent, Shader coreShader)
        {
            var root = new GameObject("Player Fighter");
            root.transform.SetParent(parent, false);

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Core";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.58f;
            RemoveCollider(core);
            var coreMaterial = new Material(coreShader);
            core.GetComponent<Renderer>().sharedMaterial = coreMaterial;
            ownedMaterials.Add(coreMaterial);
            AddHalo(root.transform, 1.94f, new Color(0.09f, 1.55f, 2.4f));

            var fragments = new GameObject("Energy Fragments").transform;
            fragments.SetParent(root.transform, false);
            CreateBladeView("Upper left fragment", fragments, new(-0.31f, 0.32f, 0.08f),
                new(-1.04f, 0.12f, -0.15f), new(0f, 0.13f, -0.08f), 0.25f);
            CreateBladeView("Upper right fragment", fragments, new(0.33f, 0.29f, 0.12f),
                new(0.48f, 0.19f, 0.04f), new(0f, -0.04f, -0.06f), 0.15f);
            CreateBladeView("Lower left fragment", fragments, new(-0.37f, -0.19f, -0.06f),
                new(-1.17f, -0.98f, -0.65f), new(-0.08f, 0.17f, -0.06f), 0.29f);
            CreateBladeView("Lower right fragment", fragments, new(0.4f, -0.22f, 0f),
                new(0.46f, -0.71f, -0.33f), new(0.11f, 0.09f, -0.04f), 0.21f);
            AddWake(fragments.Find("Lower left fragment"), new(-0.49f, -0.26f, -0.21f),
                new(-2.2f, -0.76f, -2.35f));
            AddWake(fragments.Find("Lower right fragment"), new(0.27f, -0.27f, -0.09f),
                new(0.23f, -1.32f, -1.9f));
            return root;
        }

        public GameObject CreateDummy(Transform parent, Vector3 position, Shader coreShader,
            SentinelAttackKind attack = SentinelAttackKind.Standard)
        {
            var root = new GameObject("Stationary Dummy");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.transform.rotation = Quaternion.Euler(0f, 23f, 0f);
            CreateMesh("Body", root.transform, CreateObeliskMesh(), Vector3.down * 1.04f,
                new Vector3(1.95f, 1.35f, 1.25f), DummyColor, 0.18f);
            CreateBladeView("Left crown", root.transform, new(-0.84f, -1.32f, 0f),
                new(0.45f, 4.12f, 0f), new(-0.14f, 0f, 0f), 0.36f);
            CreateBladeView("Right crown", root.transform, new(0.84f, -1.32f, 0f),
                new(0.13f, 3.53f, 0f), new(0.02f, 0f, 0f), 0.37f);
            CreateBladeView("Floating keystone", root.transform, new(0.12f, 1.34f, 0f),
                new(0.24f, 1.87f, 0f), Vector3.zero, 0.16f);
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Amber Core";
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.94f;
            RemoveCollider(core);
            var amber = new Material(coreShader);
            amber.SetFloat("_Amber", 1f);
            ownedMaterials.Add(amber);
            AddHalo(root.transform, 3.2f, new Color(3.8f, 0.72f, 0.035f));
            core.GetComponent<Renderer>().sharedMaterial = amber;
            if (attack == SentinelAttackKind.Burst)
            {
                CreateBladeView("Left swept fin", root.transform, new(-0.75f, 0.4f, 0f),
                    new(-2.2f, 0.85f, -0.5f), Vector3.left, 0.42f);
                CreateBladeView("Right swept fin", root.transform, new(0.75f, 0.4f, 0f),
                    new(2.2f, 0.85f, -0.5f), Vector3.right, 0.42f);
            }
            else if (attack == SentinelAttackKind.Heavy)
            {
                CreateBladeView("Left heavy shield", root.transform, new(-1.25f, -1.65f, 0.25f),
                    new(-0.8f, 4.65f, 0.4f), Vector3.left, 0.95f);
                CreateBladeView("Right heavy shield", root.transform, new(1.25f, -1.65f, 0.25f),
                    new(0.8f, 4.65f, 0.4f), Vector3.right, 0.95f);
                core.transform.localScale = Vector3.one * 1.28f;
            }
            return root;
        }

        private void AddWake(Transform blade, Vector3 start, Vector3 direction)
        {
            var wake = new GameObject("Ion wake");
            wake.transform.SetParent(blade, false);
            var side = Vector3.Cross(direction, Vector3.forward).normalized;
            var end = start + direction;
            var mesh = new Mesh
            {
                name = "Tapered ion wake",
                vertices = new[] { start - side * 0.13f, start + side * 0.13f, end - side * 0.6f, end + side * 0.6f },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                triangles = new[] { 0, 1, 2, 1, 3, 2 }
            };
            ownedMeshes.Add(mesh);
            wake.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(glowShader);
            material.SetFloat("_Wake", 1f);
            ownedMaterials.Add(material);
            wake.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private void AddHalo(Transform parent, float diameter, Color tint)
        {
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "Core radiance";
            RemoveCollider(halo);
            halo.transform.SetParent(parent, false);
            var material = new Material(glowShader);
            material.SetFloat("_Halo", diameter);
            material.SetColor("_Color", tint);
            ownedMaterials.Add(material);
            var renderer = halo.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.localBounds = new Bounds(Vector3.zero, Vector3.one * diameter);
        }

        private void CreateBladeView(string name, Transform parent, Vector3 position,
            Vector3 tip, Vector3 bend, float width)
        {
            var blade = new GameObject(name);
            blade.transform.SetParent(parent, false);
            blade.transform.localPosition = position;
            var mesh = CreateBlade(tip, bend, width);
            ownedMeshes.Add(mesh);
            blade.AddComponent<MeshFilter>().sharedMesh = mesh;
            blade.AddComponent<MeshRenderer>().sharedMaterial = armor;
        }

        private GameObject CreateMesh(string name, Transform parent, Mesh mesh, Vector3 position,
            Vector3 scale, Color color, float emission)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localScale = scale;
            var filter = item.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            ownedMeshes.Add(mesh);
            var renderer = item.AddComponent<MeshRenderer>();
            SetMaterial(renderer, color, emission, true);
            return item;
        }

        private void SetMaterial(Renderer renderer, Color color, float emission, bool metallic)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            ownedMaterials.Add(material);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic ? 0.55f : 0f);
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * emission);
            }
            renderer.sharedMaterial = material;
        }

        private void OnDestroy()
        {
            foreach (var mesh in ownedMeshes)
                Destroy(mesh);
            foreach (var material in ownedMaterials)
                Destroy(material);
        }

        private static void RemoveCollider(GameObject item)
        {
            var collider = item.GetComponent<Collider>();
            if (collider != null) Object.Destroy(collider);
        }

        // Cross sections follow a curved spine. The ridge, bevel and underside have separate normals.
        private static Mesh CreateBlade(Vector3 tip, Vector3 bend, float width)
        {
            Vector2[] profile = {
                new(-1f, 0f), new(-0.88f, -0.26f), new(-0.22f, -0.65f),
                new(0.74f, -0.34f), new(1f, 0f), new(0.42f, 0.53f), new(-0.63f, 0.36f)
            };
            float[] spans = { 0f, 0.075f, 0.24f, 0.49f, 0.73f, 0.91f, 1f };
            float[] radii = { 0.67f, 0.92f, 1f, 0.8f, 0.52f, 0.22f, 0.012f };
            var points = new List<Vector3>();
            var faces = new List<int>();
            int count = profile.Length;
            for (int section = 0; section < spans.Length; section++)
            {
                float along = spans[section];
                Vector3 center = tip * along + bend * (4f * along * (1f - along));
                Vector3 tangent = tip + bend * (4f - 8f * along);
                Vector3 across = Vector3.Cross(Vector3.forward, tangent).normalized;
                Vector3 depth = Vector3.Cross(tangent.normalized, across);
                foreach (var corner in profile)
                    points.Add(center + (across * corner.x + depth * corner.y) * (width * radii[section]));

                if (section == 0) continue;
                for (int index = 0; index < count; index++)
                {
                    int current = section * count + index;
                    int next = section * count + (index + 1) % count;
                    faces.AddRange(new[] { current - count, next - count, current, current, next - count, next });
                }
            }
            int last = points.Count - count;
            for (int index = 1; index < count - 1; index++)
                faces.AddRange(new[] { 0, index + 1, index, last, last + index, last + index + 1 });
            return BuildMesh(points.ToArray(), faces.ToArray(), "Swept basalt blade");
        }

        private static Mesh CreateObeliskMesh() => BuildMesh(new[] {
            new Vector3(-0.5f,-0.5f,-0.5f), new Vector3(0.5f,-0.5f,-0.5f), new Vector3(0.5f,-0.5f,0.5f), new Vector3(-0.5f,-0.5f,0.5f),
            new Vector3(-0.34f,0.28f,-0.34f), new Vector3(0.34f,0.28f,-0.34f), new Vector3(0.34f,0.28f,0.34f), new Vector3(-0.34f,0.28f,0.34f),
            new Vector3(-0.2f,0.72f,0f), new Vector3(0.2f,0.72f,0f), new Vector3(0f,0.5f,0f)
        }, new[] {0,2,1,0,3,2, 0,1,5,0,5,4, 1,2,6,1,6,5, 2,3,7,2,7,6, 3,0,4,3,4,7,
            4,5,10,5,9,10,5,6,9,6,7,10,6,8,9,7,4,10,7,8,10,8,6,10}, "Split Amber Obelisk");

        private static Mesh BuildMesh(Vector3[] vertices, int[] triangles, string name)
        {
            var faces = new Vector3[triangles.Length];
            var indices = new int[triangles.Length];
            for (int index = 0; index < triangles.Length; index++)
            {
                faces[index] = vertices[triangles[index]];
                indices[index] = index;
            }
            var mesh = new Mesh { name = name, vertices = faces, triangles = indices };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
