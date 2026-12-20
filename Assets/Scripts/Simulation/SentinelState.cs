using System;

namespace PowerFantasy.Simulation
{
    public struct SentinelState
    {
        private float flankTime;

        public float FlankDistance => 2f * (1f - MathF.Cos(flankTime * 2f));

        public void StepFlank(float deltaTime)
        {
            flankTime += deltaTime;
        }

        public static int ApplyHits(int health, int count) => Math.Max(0, health - count);
    }
}
