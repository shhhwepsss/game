using UnityEngine;

namespace PowerFantasy.Runtime
{
    [DefaultExecutionOrder(-20)]
    public sealed class FighterView : MonoBehaviour
    {
        private const float SwitchSeconds = 0.30f;
        private FighterSimulationRunner runner;
        private Transform cameraRig;
        private Transform followedTarget;
        private Vector3 renderedOffset;
        private Vector3 switchStartOffset;
        private Quaternion switchStartRotation;
        private float switchElapsed = SwitchSeconds;

        internal void Initialize(FighterSimulationRunner simulation, Transform cameraTransform)
        {
            runner = simulation;
            cameraRig = cameraTransform;
            Render(1f, 0f);
        }

        private void LateUpdate()
        {
            if (runner == null)
                return;

            float alpha = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            Render(alpha, Time.deltaTime);
        }

        private void Render(float alpha, float deltaTime)
        {
            var previous = runner.PreviousState;
            var current = runner.CurrentState;
            Vector3 position = Vector3.Lerp(previous.Position.ToUnity(), current.Position.ToUnity(), alpha);
            Quaternion lookRotation = Quaternion.Slerp(previous.LookRotation.ToUnity(), current.LookRotation.ToUnity(), alpha);

            Transform model = runner.FighterModel;
            Transform target = runner.LockedTarget;
            Vector3 towardTarget = target != null ? target.position - position : Vector3.zero;
            bool hasLockDirection = runner.IsTargetLocked && towardTarget.sqrMagnitude > 0.0001f;
            UpdateCamera(position, lookRotation, towardTarget, hasLockDirection ? target : null, deltaTime);

            Quaternion facing = hasLockDirection
                ? Quaternion.LookRotation(towardTarget, Vector3.up)
                : lookRotation;
            Quaternion modelRotation = Quaternion.RotateTowards(model.rotation, facing, 540f * deltaTime);
            model.SetPositionAndRotation(position, modelRotation);
        }

        private void UpdateCamera(Vector3 position, Quaternion lookRotation, Vector3 towardTarget,
            Transform target, float deltaTime)
        {
            if (!runner.FollowTargetWithCamera || target == null)
            {
                followedTarget = null;
                switchElapsed = SwitchSeconds;
                SetCameraPose(position, lookRotation * FlightPrototypeSettings.FreeCameraOffset, lookRotation);
                return;
            }

            if (followedTarget != null && followedTarget != target)
            {
                switchStartOffset = renderedOffset;
                switchStartRotation = cameraRig.rotation;
                switchElapsed = 0f;
            }
            followedTarget = target;

            Vector3 horizontalBearing = Vector3.ProjectOnPlane(towardTarget, Vector3.up);
            if (horizontalBearing.sqrMagnitude < 0.0001f)
                horizontalBearing = Vector3.ProjectOnPlane(lookRotation * Vector3.forward, Vector3.up);

            Quaternion bearing = Quaternion.LookRotation(horizontalBearing, Vector3.up);
            Vector3 lockedOffset = bearing * FlightPrototypeSettings.FreeCameraOffset;
            Quaternion aim = Quaternion.LookRotation(towardTarget - lockedOffset, Vector3.up);
            if (switchElapsed < SwitchSeconds)
            {
                switchElapsed = Mathf.Min(SwitchSeconds, switchElapsed + deltaTime);
                float blend = Mathf.SmoothStep(0f, 1f, switchElapsed / SwitchSeconds);
                lockedOffset = Vector3.Slerp(switchStartOffset, lockedOffset, blend);
                aim = Quaternion.Slerp(switchStartRotation, aim, blend);
            }

            SetCameraPose(position, lockedOffset, aim);
        }

        private void SetCameraPose(Vector3 position, Vector3 offset, Quaternion rotation)
        {
            renderedOffset = offset;
            cameraRig.SetPositionAndRotation(position + offset, rotation);
        }
    }
}
