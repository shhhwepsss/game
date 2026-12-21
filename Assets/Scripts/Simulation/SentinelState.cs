using System;
using System.Numerics;

namespace PowerFantasy.Simulation
{
    public struct SentinelState
    {
        public const float StunSeconds = 0.75f;
        private float flankTime;
        private float dodgeCooldown;
        private float dodgeRemaining;
        private Vector3 dodgeDirection;

        public float StunRemaining { get; private set; }
        public Vector3 DodgeDirection => dodgeRemaining > 0f ? dodgeDirection : Vector3.Zero;

        public void Stun()
        {
            if (StunRemaining > 0f)
                return;

            StunRemaining = StunSeconds;
            dodgeRemaining = 0f;
        }

        public void AdvanceClock(float deltaTime)
        {
            StunRemaining = Tick(StunRemaining, deltaTime);
            dodgeCooldown = Tick(dodgeCooldown, deltaTime);
            dodgeRemaining = Tick(dodgeRemaining, deltaTime);
        }

        public bool TryDodge(EnergyBolt bolt, Vector3 center, int side, CombatDifficulty difficulty)
        {
            float reactionTime = difficulty == CombatDifficulty.Hard ? 0.36f : 0.28f;
            if (difficulty == CombatDifficulty.Easy || StunRemaining > 0f || dodgeCooldown > 0f ||
                !EnergyBoltSimulation.Step(bolt, center, 1.45f, reactionTime).Hit)
                return false;

            Vector3 perpendicular = Vector3.Cross(Vector3.UnitY, bolt.Velocity);
            if (perpendicular.LengthSquared() < 0.0001f)
                perpendicular = Vector3.UnitX;

            dodgeDirection = SimulationMath.NormalizeOrZero(perpendicular) * side;
            dodgeRemaining = 0.20f;
            dodgeCooldown = difficulty == CombatDifficulty.Hard ? 2f : 3.2f;
            return true;
        }

        public Vector3 Move(Vector3 position, Vector3 player, int side, bool charging, float deltaTime)
        {
            if (StunRemaining > 0f)
                return Vector3.Zero;
            if (DodgeDirection != Vector3.Zero)
                return DodgeDirection * (13f * deltaTime);

            flankTime += deltaTime;
            Vector3 towardPlayer = player - position;
            float distance = towardPlayer.Length();
            Vector3 approach = SimulationMath.NormalizeOrZero(towardPlayer, distance);
            Vector3 strafe = SimulationMath.NormalizeOrZero(Vector3.Cross(approach, Vector3.UnitY));
            float rangeAdjustment = Math.Clamp((distance - 21f) * 0.4f, -5f, 6f);
            float movementScale = charging ? 0.3f : 1f;
            Vector3 flank = strafe * (side * (2f + MathF.Cos(flankTime * 1.8f)));
            Vector3 climb = Vector3.UnitY * (side * 1.4f * MathF.Sin(flankTime * 1.6f));
            return (approach * rangeAdjustment + flank + climb) * (movementScale * deltaTime);
        }

        public static int ApplyHits(int health, int count) => Math.Max(0, health - count);

        public static Vector3 LeadAim(Vector3 origin, Vector3 target, Vector3 velocity, float boltSpeed,
            CombatDifficulty difficulty)
        {
            if (boltSpeed <= 0f)
                return target;

            float lead = difficulty == CombatDifficulty.Hard ? 0.8f :
                difficulty == CombatDifficulty.Easy ? 0.2f : 0.55f;
            float transit = Vector3.Distance(origin, target) / boltSpeed;
            Vector3 offset = velocity * (transit * lead);
            return target + SimulationMath.ClampMagnitude(offset, 8f);
        }

        private static float Tick(float remaining, float deltaTime)
            => remaining - deltaTime <= 0.00001f ? 0f : remaining - deltaTime;
    }
}
