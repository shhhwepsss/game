using System;
using System.Numerics;

namespace PowerFantasy.Simulation
{
    public readonly struct EnergyBolt
    {
        public readonly int Id;
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly float LifetimeRemaining;
        public readonly int Damage;
        public readonly SentinelAttackKind Kind;

        public EnergyBolt(int id, Vector3 position, Vector3 velocity, float lifetimeRemaining, int damage = 1,
            SentinelAttackKind kind = SentinelAttackKind.Standard)
        {
            Id = id;
            Position = position;
            Velocity = velocity;
            LifetimeRemaining = lifetimeRemaining;
            Damage = damage;
            Kind = kind;
        }
    }

    public readonly struct EnergyBoltStep
    {
        public readonly EnergyBolt Bolt;
        public readonly bool Hit;
        public bool Finished => Hit || Bolt.LifetimeRemaining <= 0f;

        public EnergyBoltStep(EnergyBolt bolt, bool hit)
        {
            Bolt = bolt;
            Hit = hit;
        }
    }

    public static class EnergyBoltSimulation
    {
        private const float CrosshairDistance = 400f;

        public static EnergyBolt Fire(int id, Vector3 origin, Vector3 aimPoint, float speed, float lifetime,
            int damage = 1, SentinelAttackKind kind = SentinelAttackKind.Standard)
        {
            return new EnergyBolt(id, origin, SimulationMath.NormalizeOrZero(aimPoint - origin) * speed, lifetime, damage, kind);
        }

        public static Vector3 AimPoint(
            Vector3 viewOrigin, Vector3 viewDirection, Vector3 target, float targetRadius, bool locked)
        {
            if (locked)
                return target;

            float distance = RayHitsSphere(viewOrigin, viewDirection, CrosshairDistance, target, targetRadius,
                out float contact) ? contact : CrosshairDistance;
            return viewOrigin + viewDirection * distance;
        }

        public static EnergyBoltStep Step(EnergyBolt bolt, Vector3 target, float targetRadius, float deltaTime,
            Vector3 targetDisplacement = default)
        {
            if (bolt.LifetimeRemaining <= 0f || deltaTime <= 0f)
                return new EnergyBoltStep(bolt, false);

            float travelTime = MathF.Min(bolt.LifetimeRemaining, deltaTime);
            Vector3 displacement = bolt.Velocity * travelTime;
            Vector3 relativeDisplacement = displacement - targetDisplacement * (travelTime / deltaTime);
            float distance = relativeDisplacement.Length();
            bool hit = RayHitsSphere(bolt.Position, SimulationMath.NormalizeOrZero(relativeDisplacement, distance), distance,
                target - targetDisplacement, targetRadius, out float contact);
            float fraction = hit ? (distance > 0f ? contact / distance : 0f) : 1f;
            Vector3 position = bolt.Position + displacement * fraction;
            float remaining = hit ? 0f : bolt.LifetimeRemaining - travelTime;
            return new EnergyBoltStep(new EnergyBolt(bolt.Id, position, bolt.Velocity, remaining,
                bolt.Damage, bolt.Kind), hit);
        }

        public static EnergyBoltStep Travel(EnergyBolt bolt, float deltaTime)
        {
            float travelTime = Math.Clamp(deltaTime, 0f, MathF.Max(0f, bolt.LifetimeRemaining));
            return new EnergyBoltStep(new EnergyBolt(bolt.Id, bolt.Position + bolt.Velocity * travelTime,
                bolt.Velocity, bolt.LifetimeRemaining - travelTime, bolt.Damage, bolt.Kind), false);
        }

        private static bool RayHitsSphere(
            Vector3 origin, Vector3 direction, float maximumDistance, Vector3 center, float radius, out float contact)
        {
            Vector3 offset = origin - center;
            float outsideDistanceSquared = offset.LengthSquared() - radius * radius;
            contact = 0f;
            if (outsideDistanceSquared <= 0f)
                return true;

            float approach = -Vector3.Dot(offset, direction);
            float discriminant = approach * approach - outsideDistanceSquared;
            if (approach <= 0f || discriminant < 0f)
                return false;

            contact = approach - MathF.Sqrt(discriminant);
            return contact <= maximumDistance;
        }
    }
}
