using System.Collections.Generic;
using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace PowerFantasy.Runtime
{
    [DefaultExecutionOrder(24)]
    internal sealed class WardenFightView : MonoBehaviour
    {
        private FighterSimulationRunner runner;
        private Transform wave;
        private Transform crown;
        private Renderer core;
        private Renderer coreHalo;
        private Material surface;
        private Material edge;
        private Material openingGuide;
        private Mesh dangerMesh;
        private Transform[] pieces;
        private Vector3[] fractureDirections;
        private float fracture;

        internal void Initialize(FighterSimulationRunner simulation)
        {
            runner = simulation;
            Transform model = simulation.GetEnemyModel(0);
            crown = model.Find("Shattered crown");
            core = model.Find("Core").GetComponent<Renderer>();
            coreHalo = model.Find("Core radiance").GetComponent<Renderer>();
            pieces = new Transform[crown.childCount];
            fractureDirections = new Vector3[pieces.Length];
            for (int i = 0; i < pieces.Length; i++)
            {
                pieces[i] = crown.GetChild(i);
                Vector3 center = pieces[i].GetComponent<MeshFilter>().sharedMesh.bounds.center;
                fractureDirections[i] = (center + Vector3.back * (i % 2 == 0 ? 1f : -0.5f)).normalized;
            }

            Shader shader = Resources.Load<Shader>("WardenWave");
            surface = new Material(shader);
            surface.SetFloat("_Striping", 1f);
            edge = new Material(shader);
            openingGuide = new Material(shader);
            wave = new GameObject("Warden sweep telegraph").transform;
            wave.SetParent(transform, false);

            dangerMesh = BuildDangerMesh();
            wave.gameObject.AddComponent<MeshFilter>().sharedMesh = dangerMesh;
            var renderer = wave.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            AddRing("Outer edge", WardenFightState.Radius, 0f, 360f, 96, edge, 0.13f, true);
            AddRing("Filled center edge", WardenFightState.FilledCenterRadius, 0f, 360f, 32, edge, 0.10f, true);
            foreach (float angle in new[] {
                WardenFightState.GapHalfDegrees, -WardenFightState.GapHalfDegrees,
                180f + WardenFightState.GapHalfDegrees, 180f - WardenFightState.GapHalfDegrees })
            {
                var guide = MakeLine("Opening edge", openingGuide, 0.085f);
                guide.positionCount = 2;
                guide.SetPosition(0, Polar(WardenFightState.FilledCenterRadius, angle));
                guide.SetPosition(1, Polar(WardenFightState.Radius, angle));
            }

            wave.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (runner == null)
                return;
            var fight = runner.WardenFight;
            bool warning = fight.Beat == WardenBeat.Warning;
            bool sweeping = fight.Beat == WardenBeat.Sweep;
            bool exposed = fight.Beat == WardenBeat.Exposed;
            bool defeated = fight.Beat == WardenBeat.Defeated;
            float progress = fight.Progress(runner.RoundDifficulty);
            wave.gameObject.SetActive(!runner.RoundFinished && (warning || sweeping));
            if (wave.gameObject.activeSelf)
            {
                Vector3 normal = fight.Normal.ToUnity();
                wave.SetPositionAndRotation(runner.WardenCore + normal * fight.WaveOffset,
                    Quaternion.LookRotation(normal, fight.GapUp.ToUnity()));
                float swell = warning ? Mathf.Lerp(0.19f, 0.34f, progress) : 0.60f;
                surface.color = new Color(1.38f, 0.50f, 0.13f, swell);
                edge.color = new Color(2.2f, 0.92f, 0.26f, warning ? 0.62f : 0.92f);
                openingGuide.color = new Color(1.42f, 1.44f, 1.19f, warning ? 0.63f : 0.89f);
            }

            core.enabled = !defeated;
            coreHalo.enabled = !defeated;
            core.sharedMaterial.SetFloat("_RearOpen", exposed ? 1f : 0f);
            core.sharedMaterial.SetVector("_ExposureDirection", fight.Normal.ToUnity());
            float expansion = fight.Beat switch
            {
                WardenBeat.Warning => 1f + 0.12f * progress,
                WardenBeat.Sweep => 1.12f,
                WardenBeat.Exposed => 1.23f,
                WardenBeat.Reform => Mathf.Lerp(1.23f, 1f, progress),
                _ => 1f
            };
            crown.localScale = Vector3.one * expansion;

            if (defeated)
            {
                fracture = Mathf.Min(1f, fracture + Time.unscaledDeltaTime / 0.70f);
                for (int i = 0; i < pieces.Length; i++)
                {
                    pieces[i].localPosition = fractureDirections[i] * (1.1f * fracture + 5.3f * fracture * fracture);
                    pieces[i].localScale = Vector3.one * Mathf.Max(0.01f, 1f - fracture);
                    pieces[i].gameObject.SetActive(fracture < 1f);
                }
            }
            else if (fracture > 0f)
            {
                fracture = 0f;
                foreach (Transform piece in pieces)
                {
                    piece.localPosition = Vector3.zero;
                    piece.localScale = Vector3.one;
                    piece.gameObject.SetActive(true);
                }
            }
        }

        private static Mesh BuildDangerMesh()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            AddSector(vertices, triangles, 0f, WardenFightState.FilledCenterRadius, 0f, 360f, 96);
            float gap = WardenFightState.GapHalfDegrees;
            AddSector(vertices, triangles, WardenFightState.FilledCenterRadius, WardenFightState.Radius,
                gap, 180f - gap, 36);
            AddSector(vertices, triangles, WardenFightState.FilledCenterRadius, WardenFightState.Radius,
                180f + gap, 360f - gap, 36);
            var mesh = new Mesh { name = "Warden wedge mask" };
            mesh.SetVertices(vertices);
            var uv = new List<Vector2>(vertices.Count);
            foreach (var vertex in vertices) uv.Add(new Vector2(vertex.x, vertex.y));
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddSector(List<Vector3> vertices, List<int> triangles,
            float inner, float outer, float start, float end, int steps)
        {
            // Use one center vertex for a solid disk, rather than forming degenerate quads.
            if (inner <= 0f)
            {
                int center = vertices.Count;
                vertices.Add(Vector3.zero);
                for (int i = 0; i <= steps; i++)
                {
                    vertices.Add(Polar(outer, Mathf.Lerp(start, end, i / (float)steps)));
                    if (i == 0) continue;
                    triangles.Add(center);
                    triangles.Add(center + i);
                    triangles.Add(center + i + 1);
                }
                return;
            }

            int first = vertices.Count;
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(start, end, i / (float)steps);
                vertices.Add(Polar(inner, angle));
                vertices.Add(Polar(outer, angle));
                if (i == 0) continue;
                int a = first + 2 * (i - 1);
                triangles.Add(a); triangles.Add(a + 1); triangles.Add(a + 3);
                triangles.Add(a); triangles.Add(a + 3); triangles.Add(a + 2);
            }
        }

        private void AddRing(string name, float radius, float from, float to, int steps,
            Material material, float width, bool loop)
        {
            var line = MakeLine(name, material, width);
            line.loop = loop;
            line.positionCount = loop ? steps : steps + 1;
            for (int i = 0; i < line.positionCount; i++)
                line.SetPosition(i, Polar(radius, Mathf.Lerp(from, to, i / (float)steps)));
        }

        private LineRenderer MakeLine(string name, Material material, float width)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(wave, false);
            var line = holder.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private static Vector3 Polar(float radius, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
        }

        private void OnDestroy()
        {
            Destroy(surface);
            Destroy(edge);
            Destroy(openingGuide);
            Destroy(dangerMesh);
        }
    }
}
