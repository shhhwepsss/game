using System;
using System.Numerics;

namespace PowerFantasy.Simulation
{
    public readonly struct FighterState
    {
        public readonly Vector3 Position;
        public readonly Vector3 Velocity;
        public readonly Quaternion LookRotation;
        internal readonly DashState Dash;

        public float DashCooldownRemaining => (float)Dash.CooldownRemaining;
        public float DashFirstRechargeRemaining => (float)Dash.FirstRechargeRemaining;
        public float DashSecondRechargeRemaining => (float)Dash.SecondRechargeRemaining;
        public int DashCharges => Dash.Charges;
        public int DashCount => Dash.Count;

        public FighterState(
            Vector3 position, Vector3 velocity, Quaternion lookRotation, float dashCooldownRemaining = 0f)
            : this(position, velocity, lookRotation, new DashState(dashCooldownRemaining))
        {
        }

        internal FighterState(Vector3 position, Vector3 velocity, Quaternion lookRotation, DashState dash)
        {
            Position = position;
            Velocity = velocity;
            LookRotation = lookRotation;
            Dash = dash;
        }
    }

    internal readonly struct DashState
    {
        public readonly double CooldownRemaining;
        public readonly double FirstRechargeRemaining;
        public readonly double SecondRechargeRemaining;
        public readonly int Count;

        public int Charges => (FirstRechargeRemaining == 0d ? 1 : 0) + (SecondRechargeRemaining == 0d ? 1 : 0);

        public DashState(double cooldown, double firstRecharge = 0d, double secondRecharge = 0d, int count = 0)
        {
            CooldownRemaining = cooldown;
            FirstRechargeRemaining = firstRecharge;
            SecondRechargeRemaining = secondRecharge;
            Count = count;
        }

        public DashState Tick(float seconds)
        {
            return new DashState(TickTimer(CooldownRemaining, seconds),
                TickTimer(FirstRechargeRemaining, seconds), TickTimer(SecondRechargeRemaining, seconds), Count);
        }

        public DashState Spend(float cooldown, float recharge)
        {
            return FirstRechargeRemaining == 0d
                ? new DashState(cooldown, recharge, SecondRechargeRemaining, Count + 1)
                : new DashState(cooldown, FirstRechargeRemaining, recharge, Count + 1);
        }

        private static double TickTimer(double remaining, float seconds)
        {
            // Treat a fixed step within float input precision of expiry as the expiry step.
            return remaining - seconds > 0.000001d ? remaining - seconds : 0d;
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
        public readonly float DashRechargeSeconds;

        public FlightTuning(
            float acceleration, float maximumSpeed, float deceleration, float boostMaximumSpeed = 0f,
            float brakeDeceleration = 0f, float dashSpeed = 0f, float dashCooldown = 0f, float dashRechargeSeconds = 10f)
        {
            Acceleration = acceleration;
            MaximumSpeed = maximumSpeed;
            Deceleration = deceleration;
            BoostMaximumSpeed = boostMaximumSpeed;
            BrakeDeceleration = brakeDeceleration;
            DashSpeed = dashSpeed;
            DashCooldown = dashCooldown;
            DashRechargeSeconds = dashRechargeSeconds;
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
                    state.Dash);
            }

            Quaternion movementRotation = input.MovementRotation ?? state.LookRotation;
            DashState dash = state.Dash.Tick(deltaTime);
            if (input.DashPressed && dash.CooldownRemaining == 0d && dash.Charges > 0 && tuning.DashSpeed > 0f)
            {
                var dashInput = new Vector3(input.LocalMovement.X, 0f, input.LocalMovement.Z);
                Vector3 localDirection = SimulationMath.IsNearlyZero(dashInput)
                    ? Vector3.UnitZ
                    : SimulationMath.NormalizeOrZero(dashInput);
                Vector3 dashVelocity = Vector3.Transform(localDirection, movementRotation) * tuning.DashSpeed;
                return Advance(state, dashVelocity, dash.Spend(tuning.DashCooldown, tuning.DashRechargeSeconds),
                    arena, deltaTime);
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
            return Advance(state, velocity, dash, arena, deltaTime);
        }

        private static FighterState Advance(
            FighterState state, Vector3 velocity, DashState dash, ArenaTuning arena, float deltaTime)
        {
            velocity += ArenaBounds.GetReturnForce(state.Position, arena) * deltaTime;
            return new FighterState(state.Position + velocity * deltaTime, velocity, state.LookRotation, dash);
        }
    }
}
