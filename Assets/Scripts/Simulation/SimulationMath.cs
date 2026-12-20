using System;
using System.Numerics;

namespace PowerFantasy.Simulation
{
    internal static class SimulationMath
    {
        private const float NormalizationThreshold = 0.00001f;

        internal static Vector3 NormalizeOrZero(Vector3 vector)
        {
            return NormalizeOrZero(vector, vector.Length());
        }

        internal static Vector3 NormalizeOrZero(Vector3 vector, float length)
        {
            return length > NormalizationThreshold ? vector / length : Vector3.Zero;
        }

        internal static bool IsNearlyZero(Vector3 vector)
        {
            return vector.LengthSquared() < NormalizationThreshold * NormalizationThreshold;
        }

        internal static bool Approximately(float first, float second)
        {
            float scale = MathF.Max(MathF.Abs(first), MathF.Abs(second));
            return MathF.Abs(first - second) < MathF.Max(0.000001f * scale, float.Epsilon * 8f);
        }

        internal static Vector3 ClampMagnitude(Vector3 vector, float maximumLength)
        {
            float lengthSquared = vector.LengthSquared();
            if (lengthSquared > maximumLength * maximumLength)
                return vector / MathF.Sqrt(lengthSquared) * maximumLength;

            return vector;
        }

        internal static Vector3 MoveTowards(Vector3 current, Vector3 target, float maximumDelta)
        {
            Vector3 offset = target - current;
            float distanceSquared = offset.LengthSquared();
            if (distanceSquared == 0f || (maximumDelta >= 0f && distanceSquared <= maximumDelta * maximumDelta))
                return target;

            return current + offset / MathF.Sqrt(distanceSquared) * maximumDelta;
        }
    }
}
