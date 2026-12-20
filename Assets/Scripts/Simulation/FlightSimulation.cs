using System;
using System.Numerics;

namespace PowerFantasy.Simulation
{
    public readonly struct FighterState
    {
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly Quaternion LookRotation;
        public readonly float DashCooldownRemaining;

        public FighterState(
            Vector3 position, Vector3 velocity, Quaternion lookRotation, float dashCooldownRemaining = 0f)
        {
            Position = position;
            Velocity = velocity;
            LookRotation = lookRotation;
            DashCooldownRemaining = dashCooldownRemaining;
        }
    }

    public readonly struct PlayerInputFrame
    {
        public readonly Vector3 LocalMovement;
        public readonly bool BoostHeld;
        public readonly bool BrakeHeld;
        public readonly bool DashPressed;
        public readonly Quaternion? LookRotation;
        public readonly Quaternion? MovementRotation;

        public PlayerInputFrame(
            Vector3 localMovement, bool boostHeld = false, bool brakeHeld = false, bool dashPressed = false,
            Quaternion? lookRotation = null, Quaternion? movementRotation = null)
        {
            LocalMovement = localMovement;
            BoostHeld = boostHeld;
            BrakeHeld = brakeHeld;
            DashPressed = dashPressed;
            LookRotation = lookRotation;
            MovementRotation = movementRotation;
        }
    }

    public readonly struct FlightTuning
    {
        public readonly float Acceleration;
        public readonly float MaximumSpeed;
        public readonly float Deceleration;
        public readonly float BoostMaximumSpeed;
        public readonly float BrakeDeceleration;
        public readonly float DashSpeed;
        public readonly float DashCooldown;

        public FlightTuning(
            float acceleration, float maximumSpeed, float deceleration, float boostMaximumSpeed = 0f,
            float brakeDeceleration = 0f, float dashSpeed = 0f, float dashCooldown = 0f)
        {
            Acceleration = acceleration;
            MaximumSpeed = maximumSpeed;
            Deceleration = deceleration;
            BoostMaximumSpeed = boostMaximumSpeed;
            BrakeDeceleration = brakeDeceleration;
            DashSpeed = dashSpeed;
            DashCooldown = dashCooldown;
        }
    }

    public static class FlightSimulation
    {
        public static FighterState Step(
            FighterState state, PlayerInputFrame input, FlightTuning tuning, float deltaTime,
            ArenaTuning arena = default)
        {
            if (input.LookRotation.HasValue)
            {
                state = new FighterState(state.Position, state.Velocity, input.LookRotation.Value,
                    state.DashCooldownRemaining);
            }

            Quaternion movementRotation = input.MovementRotation ?? state.LookRotation;
            float cooldownRemaining = MathF.Max(0f, state.DashCooldownRemaining - deltaTime);
            if (input.DashPressed && cooldownRemaining == 0f && tuning.DashSpeed > 0f)
            {
                var dashInput = new Vector3(input.LocalMovement.X, 0f, input.LocalMovement.Z);
                Vector3 localDirection = SimulationMath.IsNearlyZero(dashInput)
                    ? Vector3.UnitZ
                    : SimulationMath.NormalizeOrZero(dashInput);
                Vector3 dashVelocity = Vector3.Transform(localDirection, movementRotation) * tuning.DashSpeed;
                return Advance(state, dashVelocity, tuning.DashCooldown, arena, deltaTime);
            }

            Vector3 localMovement = SimulationMath.ClampMagnitude(input.LocalMovement, 1f);
            Vector3 worldMovement = Vector3.Transform(localMovement, movementRotation);
            float maximumSpeed = input.BoostHeld
                ? MathF.Max(tuning.MaximumSpeed, tuning.BoostMaximumSpeed)
                : tuning.MaximumSpeed;
            Vector3 targetVelocity = worldMovement * maximumSpeed;
            float rate = SimulationMath.IsNearlyZero(localMovement) ? tuning.Deceleration : tuning.Acceleration;
            if (input.BrakeHeld)
            {
                targetVelocity = Vector3.Zero;
                rate = MathF.Max(tuning.Deceleration, tuning.BrakeDeceleration);
            }

            Vector3 velocity = SimulationMath.MoveTowards(state.Velocity, targetVelocity, rate * deltaTime);
            return Advance(state, velocity, cooldownRemaining, arena, deltaTime);
        }

        private static FighterState Advance(
            FighterState state, Vector3 velocity, float cooldownRemaining, ArenaTuning arena, float deltaTime)
        {
            velocity += ArenaBounds.GetReturnForce(state.Position, arena) * deltaTime;
            return new FighterState(state.Position + velocity * deltaTime, velocity, state.LookRotation, cooldownRemaining);
        }
    }
}
