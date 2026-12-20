using System;

namespace PowerFantasy.Simulation
{
    public readonly struct EnergyAttackCycle
    {
        public readonly float ChargeRemaining;
        public readonly float CooldownRemaining;

        private EnergyAttackCycle(float chargeRemaining, float cooldownRemaining)
        {
            ChargeRemaining = chargeRemaining;
            CooldownRemaining = cooldownRemaining;
        }

        public EnergyAttackCycle Step(bool attackPressed, float chargeDuration, float cooldown, float deltaTime,
            out bool released)
        {
            released = false;
            if (ChargeRemaining > 0f)
            {
                float remaining = MathF.Max(0f, ChargeRemaining - deltaTime);
                released = remaining <= 0f;
                return released
                    ? new EnergyAttackCycle(0f, cooldown)
                    : new EnergyAttackCycle(remaining, 0f);
            }

            float recovery = MathF.Max(0f, CooldownRemaining - deltaTime);
            if (attackPressed && recovery <= 0f)
                return new EnergyAttackCycle(chargeDuration, 0f);

            return new EnergyAttackCycle(0f, recovery);
        }
    }
}
