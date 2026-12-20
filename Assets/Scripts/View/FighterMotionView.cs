using UnityEngine;

namespace PowerFantasy.Runtime
{
    [DefaultExecutionOrder(20)]
    internal sealed class FighterMotionView : MonoBehaviour
    {
        private FighterSimulationRunner runner;
        private Transform fragmentRig;
        private Transform[] fragments;
        private Vector3[] restingPositions;
        private TrailRenderer[] wakes;
        private LineRenderer[] links;
        private Material wakeMaterial;
        private float spread = 1f;
        private float bank;

        internal void Initialize(FighterSimulationRunner simulation)
        {
            runner = simulation;
            fragmentRig = runner.FighterModel.Find("Energy Fragments");
            fragments = new Transform[fragmentRig.childCount];
            restingPositions = new Vector3[fragments.Length];
            wakes = new TrailRenderer[fragments.Length];
            links = new LineRenderer[fragments.Length];
            wakeMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"))
                { color = new Color(0.13f, 0.9f, 1.65f) };

            for (int index = 0; index < fragments.Length; index++)
            {
                Transform fragment = fragmentRig.GetChild(index);
                fragments[index] = fragment;
                restingPositions[index] = fragment.localPosition;
                var trail = fragment.gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = wakeMaterial;
                trail.time = 0.16f;
                trail.minVertexDistance = 0.24f;
                trail.startWidth = 0.055f;
                trail.endWidth = 0f;
                trail.emitting = false;
                wakes[index] = trail;
                var link = new GameObject("Core energy filament");
                link.transform.SetParent(fragmentRig, false);
                var filament = link.AddComponent<LineRenderer>();
                filament.sharedMaterial = wakeMaterial;
                filament.positionCount = 2;
                filament.startWidth = 0.026f;
                filament.endWidth = 0.015f;
                links[index] = filament;
            }
        }

        private void LateUpdate()
        {
            if (runner == null)
                return;

            Vector3 localVelocity = runner.FighterModel.InverseTransformDirection(runner.CurrentState.Velocity.ToUnity());
            float speed = localVelocity.magnitude;
            float momentum = Mathf.InverseLerp(20f, 55f, speed);
            float extent = (1f + 0.36f * momentum) * (1f - 0.35f * runner.ChargeProgress);
            float turnBank = Mathf.Clamp(-localVelocity.x * 0.68f, -23f, 23f);
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 10f);
            spread = Mathf.Lerp(spread, extent, blend);
            bank = Mathf.Lerp(bank, turnBank, blend);
            fragmentRig.localRotation = Quaternion.Euler(0f, 0f, bank);

            Vector3 core = runner.FighterModel.position;
            for (int index = 0; index < fragments.Length; index++)
            {
                float breathing = Mathf.Sin(Time.time * 2.4f + index * 1.9f) * 0.035f;
                fragments[index].localPosition = restingPositions[index] * (spread + breathing);
                wakes[index].emitting = runner.enabled && speed > 17f;
                Vector3 towardFragment = fragments[index].position - core;
                links[index].SetPosition(0, core + towardFragment.normalized * 0.24f);
                links[index].SetPosition(1, core + towardFragment * 1.08f);
            }
        }

        private void OnDestroy()
        {
            Destroy(wakeMaterial);
        }
    }
}
