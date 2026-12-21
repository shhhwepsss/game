using PowerFantasy.Simulation;
using UnityEngine;

namespace PowerFantasy.Runtime
{
    [CreateAssetMenu(menuName = "Power Fantasy/Flight Prototype Settings")]
    public sealed class FlightPrototypeSettings : ScriptableObject
    {
        internal static readonly Vector3 FreeCameraOffset = new Vector3(0f, 1.3f, -7.2f);
        [SerializeField] private bool followTargetWithCameraByDefault = true;
        [SerializeField, Min(0f)] private float acceleration = 45f;
        [SerializeField, Min(0f)] private float maximumSpeed = 24f;
        [SerializeField, Min(0f)] private float deceleration = 24f;
        [SerializeField, Min(0f)] private float boostMaximumSpeed = 50f;
        [SerializeField, Min(0f)] private float brakeDeceleration = 90f;
        [SerializeField, Min(0f)] private float dashSpeed = 95f;
        [SerializeField, Min(0f)] private float dashCooldown = 3f;
        [SerializeField, Min(0.01f)] private float dashRechargeSeconds = 10f;
        [SerializeField] private Vector3 arenaCenter = new Vector3(0f, 35f, 0f);
        [SerializeField, Min(1f)] private float arenaRadius = 300f;
        [SerializeField, Range(0f, 1f)] private float softThreshold = 0.9f;
        [SerializeField, Min(0f)] private float returnStrength = 12f;
        [SerializeField, Min(0.01f)] private float boltChargeSeconds = 0.22f;
        [SerializeField, Min(0f)] private float boltRecoverySeconds = 0.48f;
        [SerializeField, Min(1f)] private float boltSpeed = 90f;
        [SerializeField, Min(0.01f)] private float boltLifetime = 1.8f;
        [SerializeField, Min(0f)] private float targetSwitchRadius = 18f;

        public bool FollowTargetWithCameraByDefault => followTargetWithCameraByDefault;
        public float BoltChargeSeconds => boltChargeSeconds;
        public float BoltRecoverySeconds => boltRecoverySeconds;
        public float BoltSpeed => boltSpeed;
        public float BoltLifetime => boltLifetime;
        public float TargetSwitchRadius => Mathf.Max(0f, targetSwitchRadius);
        public float DashRechargeSeconds => dashRechargeSeconds;

        public FlightTuning ReadFlightTuning()
        {
            return new FlightTuning(
                acceleration, maximumSpeed, deceleration, boostMaximumSpeed, brakeDeceleration, dashSpeed, dashCooldown,
                dashRechargeSeconds);
        }

        public ArenaTuning ReadArenaTuning()
        {
            return new ArenaTuning(arenaCenter.ToNumerics(), arenaRadius, softThreshold, returnStrength);
        }
    }
}
