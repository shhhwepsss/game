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
        private Material bronze;
        private Material cyanEdge;
        private Material chargeWindow;
        internal static readonly Color AmberTint = new(1f, 0.32f, 0.025f);
        internal static readonly Color BurstTint = new(1f, 0.19f, 0.015f);
        internal static readonly Color HeavyTint = new(1f, 0.105f, 0.018f);
        internal static readonly Color WardenTint = new(1f, 0.62f, 0.27f);
        private readonly List<Mesh> ownedMeshes = new List<Mesh>();
        private readonly List<Material> ownedMaterials = new List<Material>();

        public void Initialize(Material stone, Shader haloShader)
        {
            glowShader = haloShader;
            armor = new Material(stone);
            armor.SetFloat("_Armor", 1f);
            armor.SetFloat("_Scale", 1.5f);
            ownedMaterials.Add(armor);
            bronze = Own(new Material(armor));
            bronze.SetFloat("_MetalTrim", 1f);
            bronze.SetColor("_Tint", new Color(0.44f, 0.33f, 0.23f));
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            cyanEdge = Own(new Material(unlit) { color = new Color(0.04f, 0.95f, 1.7f) });
            chargeWindow = Own(new Material(unlit) { color = new Color(0.26f, 0.075f, 0.016f) });
        }

        public GameObject CreateFighter(Transform parent, Shader coreShader)
        {
            var root = new GameObject("Player Fighter");
            root.transform.SetParent(parent, false);

            CreateCore(root.transform, coreShader, 0.60f, null);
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
            AddWingSeam(fragments.Find("Lower left fragment"), new(-0.84f, -0.69f, -0.47f), 0.16f);
            AddWingSeam(fragments.Find("Lower right fragment"), new(0.33f, -0.54f, -0.22f), -0.11f);
            AddWake(fragments.Find("Lower left fragment"), new(-0.49f, -0.26f, -0.21f),
                new(-2.2f, -0.76f, -2.35f));
            AddWake(fragments.Find("Lower right fragment"), new(0.27f, -0.27f, -0.09f),
                new(0.23f, -1.32f, -1.9f));
            return root;
        }

        public GameObject CreateDummy(Transform parent, Vector3 position, Shader coreShader,
            SentinelAttackKind attack = SentinelAttackKind.Standard)
        {
            var root = Group("Stationary Dummy", parent);
            root.position = position;
            root.rotation = Quaternion.Euler(0f, 23f, 0f);

            switch (attack)
            {
                case SentinelAttackKind.Burst:
                    CreateCore(root, coreShader, 0.94f, BurstTint);
                    BuildBurst(root);
                    break;
                case SentinelAttackKind.Heavy:
                    CreateCore(root, coreShader, 1.47f, HeavyTint);
                    BuildHeavy(root);
                    break;
                default:
                    CreateCore(root, coreShader, 1.02f, AmberTint);
                    BuildAmber(root);
                    break;
            }

            return root.gameObject;
        }

        public GameObject CreateWarden(Transform parent, Vector3 position, Shader coreShader)
        {
            var root = Group("Storm Warden", parent);
            root.position = position;
            root.rotation = Quaternion.Euler(0f, -9f, 0f);
            CreateCore(root, coreShader, 2.56f, WardenTint, true);
            AddHalo(root, 4.25f, new Color(0.54f, 0.18f, 0.89f));
            var crown = Group("Shattered crown", root);
            RingSection("Upper right crown", 45f, 84f, 3.80f, 2.57f, 0.81f);
            RingSection("Upper left crown", 97f, 139f, 3.89f, 2.57f, 0.91f);
            RingSection("Left shoulder", 151f, 212f, 3.98f, 2.24f, 1.17f);
            RingSection("Crescent base", 224f, 315f, 4.10f, 2.44f, 1.27f);
            RingSection("Right shoulder", 327f, 388f, 3.98f, 2.22f, 1.16f);
            return root.gameObject;

            void RingSection(string name, float from, float to, float outside, float inside, float depth)
                => Plate(name, crown, StormCharacterMesh.Arc(outside, inside, from, to, 7), depth);
        }

        private Material Own(Material material)
        {
            ownedMaterials.Add(material);
            return material;
        }

        private void CreateCore(Transform parent, Shader shader, float size, Color? color, bool eclipse = false)
        {
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "Core";
            core.transform.SetParent(parent, false);
            core.transform.localScale = Vector3.one * size;
            RemoveCollider(core);
            var material = Own(new Material(shader));
            if (color.HasValue) material.SetColor("_CoreTint", color.Value);
            material.SetFloat("_Eclipse", eclipse ? 1f : 0f);
            core.GetComponent<Renderer>().sharedMaterial = material;
        }

        private void BuildAmber(Transform root)
        {
            // Profile follows the approved pointed crescent, with daylight around the core.
            Vector2[] left = { new(-0.88f, -1.60f), new(-1.53f, -0.91f), new(-1.61f, -0.21f),
                new(-1.33f, 0.77f), new(-0.79f, 1.96f), new(-0.89f, 0.73f), new(-0.95f, -0.16f),
                new(-0.62f, -0.78f) };
            Plate("Left crown", root, left, 0.49f);
            Plate("Right crown", root, Mirror(left, 0.93f), 0.53f, z: 0.12f);
            Plate("Floating keystone", root, new Vector2[] { new(-0.37f, 0.53f), new(-0.44f, 1.76f),
                new(0.13f, 3.05f), new(0.38f, 1.54f), new(0.22f, 0.58f) }, 0.54f, z: 0.43f);
        }

        private void BuildBurst(Transform root)
        {
            var vanes = Group("Burst vanes", root);
            var windows = Group("Burst charge windows", root);
            // Three offset vanes rise from an off-center heart. The counterfoils frame its opposite side.
            const float length = 3.1f;
            float[] levels = { 0.37f, -0.04f, -0.45f };
            for (int i = 0; i < levels.Length; i++)
            {
                float y = levels[i];
                float tip = length - 0.24f * i;
                Plate("Vane " + (i + 1), vanes, new Vector2[] { new(0.43f, y - 0.13f), new(0.61f, y + 0.22f),
                    new(tip, y + 0.74f), new(tip - 0.33f, y + 0.35f), new(0.93f, y - 0.10f) },
                    0.39f, z: 0.05f * i);
                // Paired insets read from either side as the sentinel turns to fire.
                var cue = Group("Charge window " + (i + 1), windows);
                Vector2[] slot = { new(0.88f, y + 0.069f), new(0.99f, y + 0.16f),
                    new(1.39f, y + 0.24f), new(1.30f, y + 0.133f) };
                float depth = 0.05f * i;
                Plate("Near inset", cue, slot, 0.014f, slotMaterial: chargeWindow, z: -0.204f + depth,
                    bevel: 0.006f);
                Plate("Far inset", cue, slot, 0.014f, slotMaterial: chargeWindow, z: 0.204f + depth,
                    bevel: 0.006f);
            }
            Plate("Upper counterfoil", root, new Vector2[] { new(-0.52f, 0.17f), new(-1.17f, 0.04f),
                new(-1.42f, 0.35f), new(-1.18f, 0.79f), new(-0.29f, 1.37f), new(-0.48f, 0.83f),
                new(-0.89f, 0.55f) }, 0.45f);
            Plate("Lower counterfoil", root, new Vector2[] { new(-0.51f, -0.23f), new(-0.91f, -0.4f),
                new(-1.18f, -0.72f), new(-0.98f, -1.0f), new(-0.33f, -1.32f),
                new(-0.56f, -0.85f), new(-0.74f, -0.63f) }, 0.42f);
        }

        private void BuildHeavy(Transform root)
        {
            var armorGroup = Group("Heavy armor", root);
            Vector2[] clamp = { new(-0.91f, -1.12f), new(-1.62f, -1.13f), new(-2.31f, -0.29f),
                new(-2.28f, 0.41f), new(-1.66f, 0.99f), new(-0.99f, 0.85f), new(-0.79f, 0.55f),
                new(-1.03f, 0.24f), new(-0.99f, -0.38f), new(-0.78f, -0.75f) };
            Plate("Left clamp", armorGroup, clamp, 1.06f);
            Plate("Right clamp", armorGroup, Mirror(clamp), 1.12f);
            Plate("Crown keystone", armorGroup, new Vector2[] { new(-1.64f, 1.35f), new(-1.32f, 1.65f),
                new(0f, 2.04f), new(1.49f, 1.63f), new(1.62f, 1.31f), new(0.42f, 0.91f),
                new(-0.34f, 0.90f) }, 0.89f);
            var ring = Group("Equatorial glow", root).gameObject.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.widthMultiplier = 0.028f;
            ring.sharedMaterial = Own(new Material(Shader.Find("Universal Render Pipeline/Unlit"))
                { color = new Color(2.4f, 0.40f, 0.045f) });
            ring.positionCount = 64;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = 2f * Mathf.PI * i / ring.positionCount;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.94f);
            }
        }

        private static Vector2[] Mirror(Vector2[] outline, float yScale = 1f)
        {
            var mirrored = new Vector2[outline.Length];
            for (int i = 0; i < outline.Length; i++)
                mirrored[i] = new Vector2(-outline[i].x, outline[i].y * yScale);
            return mirrored;
        }

        private static Transform Group(string name, Transform parent)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent, false);
            return item;
        }

        private void Plate(string name, Transform parent, Vector2[] outline, float thickness,
            Material slotMaterial = null, float z = 0f, float bevel = 0.10f)
        {
            var group = Group(name, parent);
            group.localPosition = Vector3.forward * z;
            var mesh = StormCharacterMesh.Plate(name, outline, thickness, bevel);
            ownedMeshes.Add(mesh);
            group.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            group.gameObject.AddComponent<MeshRenderer>().sharedMaterials =
                new[] { slotMaterial ?? armor, slotMaterial ?? bronze };
        }

        private void AddWingSeam(Transform blade, Vector3 tip, float inset)
        {
            var line = Group("Cyan inner seam", blade).gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = cyanEdge;
            line.widthMultiplier = 0.029f;
            line.positionCount = 3;
            line.SetPosition(0, new Vector3(inset, 0.025f, -0.15f));
            line.SetPosition(1, tip * 0.50f + new Vector3(inset, 0.06f, -0.09f));
            line.SetPosition(2, tip + new Vector3(inset * 0.22f, 0.03f, -0.025f));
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
            if (collider == null) return;
            collider.enabled = false;
            Object.Destroy(collider);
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
