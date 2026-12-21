using UnityEngine;

namespace PowerFantasy.Runtime
{
    [DefaultExecutionOrder(-20)]
    public sealed class FighterView : MonoBehaviour
    {
        private const float SwitchSeconds = 0.30f;
        private const float FramingInset = 0.70f;
        private FighterSimulationRunner runner;
        private Camera viewCamera;
        private Transform followedTarget;
        private Vector3 lockedBearing;
        private float sideAngleDegrees;
        private Vector3 renderedOffset;
        private Vector3 switchStartOffset;
        private Quaternion switchStartRotation;
        private float switchElapsed = SwitchSeconds;

        internal void Initialize(FighterSimulationRunner simulation, Camera camera)
        {
            runner = simulation;
            viewCamera = camera;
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
                lockedBearing = Vector3.zero;
                sideAngleDegrees = 0f;
                switchElapsed = SwitchSeconds;
                SetCameraPose(position, lookRotation * FlightPrototypeSettings.FreeCameraOffset, lookRotation);
                return;
            }

            if (followedTarget != null && followedTarget != target)
            {
                switchStartOffset = renderedOffset;
                switchStartRotation = viewCamera.transform.rotation;
                switchElapsed = 0f;
            }
            followedTarget = target;

            Vector3 horizontalBearing = Vector3.ProjectOnPlane(towardTarget, Vector3.up);
            float horizontalFraction = horizontalBearing.magnitude / towardTarget.magnitude;
            if (lockedBearing == Vector3.zero)
            {
                lockedBearing = horizontalFraction > 0.15f
                    ? horizontalBearing.normalized
                    : Vector3.ProjectOnPlane(lookRotation * Vector3.forward, Vector3.up).normalized;
                if (lockedBearing == Vector3.zero)
                    lockedBearing = Vector3.forward;
            }
            if (horizontalFraction > 0.12f)
            {
                float steering = Mathf.InverseLerp(0.12f, 0.40f, horizontalFraction);
                lockedBearing = Vector3.RotateTowards(lockedBearing, horizontalBearing.normalized,
                    9f * steering * deltaTime, 0f);
            }

            float steepness = 1f - Mathf.InverseLerp(0.16f, 0.70f, horizontalFraction);
            Quaternion bearing = Quaternion.LookRotation(lockedBearing, Vector3.up);
            float desiredSideAngle = Mathf.SmoothStep(0f, 42f, steepness);
            sideAngleDegrees = Mathf.MoveTowards(sideAngleDegrees, desiredSideAngle, 150f * deltaTime);
            Quaternion sideAngle = Quaternion.AngleAxis(sideAngleDegrees, Vector3.up);
            Vector3 lockedOffset = sideAngle * bearing * FlightPrototypeSettings.FreeCameraOffset;
            Quaternion aim = FrameFighters(towardTarget, ref lockedOffset);
            if (switchElapsed < SwitchSeconds)
            {
                switchElapsed = Mathf.Min(SwitchSeconds, switchElapsed + deltaTime);
                float blend = Mathf.SmoothStep(0f, 1f, switchElapsed / SwitchSeconds);
                lockedOffset = Vector3.Slerp(switchStartOffset, lockedOffset, blend);
                aim = Quaternion.Slerp(switchStartRotation, aim, blend);
            }

            SetCameraPose(position, lockedOffset, aim);
        }

        private Quaternion FrameFighters(Vector3 towardTarget, ref Vector3 offset)
        {
            Vector3 playerRay = -offset;
            Vector3 enemyRay = towardTarget - offset;
            Vector3 enemyDirection = enemyRay.sqrMagnitude > 0.0001f ? enemyRay.normalized : playerRay.normalized;
            float vertical = Mathf.Tan(viewCamera.fieldOfView * Mathf.Deg2Rad * 0.5f) * FramingInset;
            float horizontal = vertical * viewCamera.aspect;
            Quaternion targetAim = UprightAim(enemyDirection);
            if (RequiredRetreat(targetAim, playerRay, enemyRay, horizontal, vertical) <= 0f)
                return targetAim;

            Quaternion sharedAim = UprightAim(Vector3.Slerp(enemyDirection, playerRay.normalized, 0.5f));
            float retreat = RequiredRetreat(sharedAim, playerRay, enemyRay, horizontal, vertical);
            if (retreat > 0f)
            {
                offset -= (sharedAim * Vector3.forward) * retreat;
                return sharedAim;
            }

            // Find the aim nearest the target that has room for both fighters at this distance.
            float outside = 0f;
            float inside = 1f;
            for (int attempt = 0; attempt < 8; attempt++)
            {
                float weight = (outside + inside) * 0.5f;
                Quaternion candidate = Quaternion.Slerp(targetAim, sharedAim, weight);
                if (RequiredRetreat(candidate, playerRay, enemyRay, horizontal, vertical) > 0f)
                    outside = weight;
                else
                    inside = weight;
            }
            return Quaternion.Slerp(targetAim, sharedAim, inside);
        }

        private Quaternion UprightAim(Vector3 forward)
        {
            Vector3 up = Vector3.Cross(forward, Vector3.Cross(Vector3.up, forward));
            if (up.sqrMagnitude < 0.0001f)
                up = Vector3.Cross(forward, Vector3.Cross(Vector3.up, lockedBearing));
            return Quaternion.LookRotation(forward, up);
        }

        private float RequiredRetreat(Quaternion aim, Vector3 playerRay, Vector3 enemyRay, float horizontal,
            float vertical)
        {
            Quaternion inverse = Quaternion.Inverse(aim);
            return Mathf.Max(RetreatForPoint(inverse * playerRay, horizontal, vertical),
                RetreatForPoint(inverse * enemyRay, horizontal, vertical));
        }

        private float RetreatForPoint(Vector3 point, float horizontal, float vertical)
        {
            float depth = Mathf.Max(Mathf.Abs(point.x) / horizontal, Mathf.Abs(point.y) / vertical);
            return Mathf.Max(depth, viewCamera.nearClipPlane + 0.2f) - point.z;
        }

        private void SetCameraPose(Vector3 position, Vector3 offset, Quaternion rotation)
        {
            renderedOffset = offset;
            viewCamera.transform.SetPositionAndRotation(position + offset, rotation);
        }
    }
}
