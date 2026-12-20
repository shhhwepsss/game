using PowerFantasy.Simulation;
using UnityEngine;

namespace PowerFantasy.Runtime
{
    internal sealed class ArenaBoundaryView : MonoBehaviour
    {
        private static readonly int Strength = Shader.PropertyToID("_Strength");
        private FighterSimulationRunner runner;
        private FlightPrototypeSettings settings;
        private MeshRenderer surface;
        private Mesh surfaceMesh;
        private Material surfaceMaterial;
        private Material streakMaterial;
        private Mesh vistaMesh;
        private Material vistaMaterial;
        private ParticleSystem streaks;
        private float emissionCarry;
        private float spawnAngle;

        internal void Initialize(
            FighterSimulationRunner simulation, FlightPrototypeSettings tuning, Shader shader, Camera startingCamera)
        {
            runner = simulation;
            settings = tuning;
            var shell = new GameObject("Local storm boundary");
            shell.transform.SetParent(transform, false);
            surfaceMesh = CreateSurfaceMesh();
            shell.AddComponent<MeshFilter>().sharedMesh = surfaceMesh;
            surface = shell.AddComponent<MeshRenderer>();
            surfaceMaterial = new Material(shader);
            surface.sharedMaterial = surfaceMaterial;
            surface.enabled = false;
            streaks = CreateStreaks(shader);
            CreateDistantShell(startingCamera, tuning.ReadArenaTuning(), shader);
        }

        private void LateUpdate()
        {
            if (runner == null)
                return;

            ArenaTuning arena = settings.ReadArenaTuning();
            var simulationPosition = runner.CurrentState.Position;
            Vector3 position = simulationPosition.ToUnity();
            Vector3 center = arena.Center.ToUnity();
            Vector3 offset = position - center;
            float distance = offset.magnitude;
            float threshold = arena.Radius * arena.SoftThreshold;
            float warning = Mathf.InverseLerp(threshold - 8f, threshold + 2f, distance);
            surface.enabled = runner.enabled && warning > 0f;
            if (!surface.enabled)
            {
                emissionCarry = 0f;
                return;
            }

            Vector3 outward = offset / distance;
            Vector3 axis = Mathf.Abs(outward.y) < 0.9f ? Vector3.up : Vector3.forward;
            Quaternion orientation = Quaternion.LookRotation(outward, axis);
            surface.transform.SetPositionAndRotation(center, orientation);
            surface.transform.localScale = Vector3.one * threshold;
            surfaceMaterial.SetFloat(Strength, warning);

            Vector3 force = ArenaBounds.GetReturnForce(simulationPosition, arena).ToUnity();
            if (force.sqrMagnitude > 0f)
                EmitStreaks(position, orientation, force.normalized, force.magnitude);
        }

        private void EmitStreaks(Vector3 position, Quaternion orientation, Vector3 direction, float acceleration)
        {
            emissionCarry += Time.deltaTime * Mathf.Lerp(22f, 68f, acceleration / 55f);
            int count = Mathf.Min(Mathf.FloorToInt(emissionCarry), 10);
            emissionCarry -= count;
            for (int index = 0; index < count; index++)
            {
                spawnAngle += 2.399963f;
                float radius = 1.2f + Mathf.PingPong(spawnAngle, 2.8f);
                Vector3 spread = orientation *
                    new Vector3(Mathf.Cos(spawnAngle) * radius, Mathf.Sin(spawnAngle) * radius, 1.1f);
                streaks.Emit(new ParticleSystem.EmitParams
                {
                    position = position + spread,
                    velocity = direction * (15f + radius * 2f),
                    startSize = 0.065f + radius * 0.011f
                }, 1);
            }
        }

        private ParticleSystem CreateStreaks(Shader shader)
        {
            var host = new GameObject("Arena return particles");
            host.transform.SetParent(transform, false);
            var particles = host.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.42f;
            main.maxParticles = 96;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.enabled = false;
            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 0.85f;
            renderer.velocityScale = 0.055f;
            streakMaterial = new Material(shader);
            streakMaterial.SetFloat("_Streak", 1f);
            streakMaterial.SetFloat(Strength, 0.8f);
            renderer.sharedMaterial = streakMaterial;
            particles.Play();
            return particles;
        }

        private void OnDestroy()
        {
            Destroy(surfaceMesh);
            Destroy(surfaceMaterial);
            Destroy(streakMaterial);
            Destroy(vistaMesh);
            Destroy(vistaMaterial);
        }

        private void CreateDistantShell(Camera camera, ArenaTuning arena, Shader shader)
        {
            const int rows = 24;
            const int columns = 5;
            const float referenceAspect = 16f / 9f;
            float verticalScale = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            Vector3 eye = camera.transform.position;
            Vector3 eyeOffset = eye - arena.Center.ToUnity();
            float shellRadius = arena.Radius * arena.SoftThreshold;
            float distanceTerm = eyeOffset.sqrMagnitude - shellRadius * shellRadius;
            if (distanceTerm >= 0f)
                return;

            var vertices = new Vector3[(rows + 1) * (columns + 1)];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[rows * columns * 6];
            int triangle = 0;
            for (int row = 0; row <= rows; row++)
            {
                float height = (float)row / rows;
                for (int column = 0; column <= columns; column++)
                {
                    int index = row * (columns + 1) + column;
                    float width = (float)column / columns;
                    float horizontal = 0.83f + height * (0.10f + height * 0.06f) + width * 0.18f;
                    float vertical = Mathf.Lerp(-0.08f, 1.08f, height);
                    Vector3 direction = camera.transform.rotation *
                        new Vector3((horizontal - 0.5f) * 2f * verticalScale * referenceAspect,
                            (vertical - 0.5f) * 2f * verticalScale, 1f).normalized;
                    float projection = Vector3.Dot(eyeOffset, direction);
                    float exitDistance = -projection + Mathf.Sqrt(projection * projection - distanceTerm);
                    vertices[index] = transform.InverseTransformPoint(eye + direction * exitDistance);
                    uv[index] = new Vector2(width, height);
                    if (row == rows || column == columns)
                        continue;

                    int nextRow = index + columns + 1;
                    triangles[triangle++] = index;
                    triangles[triangle++] = nextRow;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = nextRow;
                    triangles[triangle++] = nextRow + 1;
                }
            }

            vistaMesh = new Mesh { name = "Distant storm shell", vertices = vertices, uv = uv, triangles = triangles };
            vistaMesh.RecalculateBounds();
            vistaMaterial = new Material(shader);
            vistaMaterial.SetFloat("_Vista", 1f);
            vistaMaterial.SetFloat(Strength, 0.48f);
            var shell = new GameObject("Distant storm shell");
            shell.transform.SetParent(transform, false);
            shell.AddComponent<MeshFilter>().sharedMesh = vistaMesh;
            shell.AddComponent<MeshRenderer>().sharedMaterial = vistaMaterial;
        }

        private static Mesh CreateSurfaceMesh()
        {
            const int divisions = 16;
            const int stride = divisions + 1;
            var vertices = new Vector3[stride * stride];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[divisions * divisions * 6];
            int triangle = 0;
            for (int row = 0; row <= divisions; row++)
            {
                for (int column = 0; column <= divisions; column++)
                {
                    int index = row * stride + column;
                    uv[index] = new Vector2((float)column / divisions, (float)row / divisions);
                    Vector2 plane = (uv[index] * 2f - Vector2.one) * 0.31f;
                    vertices[index] = new Vector3(plane.x, plane.y, 1f).normalized;
                    if (row == divisions || column == divisions)
                        continue;

                    triangles[triangle++] = index;
                    triangles[triangle++] = index + stride;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index + stride;
                    triangles[triangle++] = index + stride + 1;
                }
            }
            var mesh = new Mesh { name = "Storm boundary shell" };
            mesh.vertices = vertices;
            mesh.uv = uv;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
