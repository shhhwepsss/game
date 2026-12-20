using System.Numerics;

namespace PowerFantasy.Simulation
{
    public readonly struct ArenaTuning
    {
        public readonly Vector3 Center;
        public readonly float Radius;
        public readonly float SoftThreshold;
        public readonly float ReturnStrength;

        public ArenaTuning(Vector3 center, float radius, float softThreshold, float returnStrength)
        {
            Center = center;
            Radius = radius;
            SoftThreshold = softThreshold;
            ReturnStrength = returnStrength;
        }
    }

    public static class ArenaBounds
    {
        public static Vector3 GetReturnForce(Vector3 position, ArenaTuning tuning)
        {
            if (tuning.Radius <= 0f)
            {
                return Vector3.Zero;
            }

            Vector3 offset = position - tuning.Center;
            float distance = offset.Length();
            float thresholdDistance = tuning.Radius * tuning.SoftThreshold;
            if (distance <= thresholdDistance || SimulationMath.Approximately(distance, thresholdDistance))
            {
                return Vector3.Zero;
            }

            float returnAcceleration = (distance - thresholdDistance) * tuning.ReturnStrength;
            return -SimulationMath.NormalizeOrZero(offset, distance) * returnAcceleration;
        }
    }
}
