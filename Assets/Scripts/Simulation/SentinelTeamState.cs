namespace PowerFantasy.Simulation
{
    public struct SentinelTeamState
    {
        private int shooterSlot;
        private float timeBeforeCharge;
        private EnergyAttackCycle attack;
        private SentinelAttackProfile chargingProfile;

        public int ShooterIndex => shooterSlot - 1;
        public bool IsEngaged => shooterSlot > 0;
        public bool IsCharging => attack.ChargeRemaining > 0f;
        public float ChargeProgress => attack.ChargeRemaining > 0f
            ? 1f - attack.ChargeRemaining / chargingProfile.ChargeSeconds
            : 0f;

        public void Engage(int shooter, float delay = 1.4f)
        {
            shooterSlot = shooter + 1;
            timeBeforeCharge = delay;
        }

        public void ReplaceDefeatedShooter(int shooter)
        {
            shooterSlot = shooter + 1;
            timeBeforeCharge = 0.5f;
            attack = default;
        }

        public void PassTurn(int shooter)
        {
            shooterSlot = shooter + 1;
        }

        public bool TryInterrupt(int hitEnemy)
        {
            if (hitEnemy != ShooterIndex || attack.ChargeRemaining <= 0f)
                return false;

            attack = default;
            timeBeforeCharge = chargingProfile.RecoverySeconds;
            return true;
        }

        public bool Step(float deltaTime, SentinelAttackProfile profile)
        {
            timeBeforeCharge -= deltaTime;
            bool wasCharging = attack.ChargeRemaining > 0f;
            if (wasCharging)
                profile = chargingProfile;

            attack = attack.Step(timeBeforeCharge <= 0f, profile.ChargeSeconds, profile.RecoverySeconds,
                deltaTime, out bool released);
            if (!wasCharging && attack.ChargeRemaining > 0f)
                chargingProfile = profile;

            return released;
        }
    }

    public enum CombatDifficulty
    {
        Easy,
        Normal,
        Hard
    }

    public enum SentinelAttackKind
    {
        Standard,
        Burst,
        Heavy
    }

    public readonly struct SentinelAttackProfile
    {
        public readonly float ChargeSeconds;
        public readonly float RecoverySeconds;
        public readonly float BoltSpeed;
        public readonly int BoltCount;
        public readonly int Damage;

        private SentinelAttackProfile(float chargeSeconds, float recoverySeconds, float boltSpeed, int boltCount,
            int damage)
        {
            ChargeSeconds = chargeSeconds;
            RecoverySeconds = recoverySeconds;
            BoltSpeed = boltSpeed;
            BoltCount = boltCount;
            Damage = damage;
        }

        public static SentinelAttackProfile For(SentinelAttackKind kind, CombatDifficulty difficulty)
        {
            SentinelAttackProfile attack = kind switch
            {
                SentinelAttackKind.Burst => new SentinelAttackProfile(1.05f, 2.3f, 30f, 3, 1),
                SentinelAttackKind.Heavy => new SentinelAttackProfile(1.4f, 2.5f, 24f, 1, 2),
                _ => new SentinelAttackProfile(0.9f, 2f, 34f, 1, 1)
            };

            return difficulty switch
            {
                CombatDifficulty.Easy => new SentinelAttackProfile(attack.ChargeSeconds * 1.2f,
                    attack.RecoverySeconds * 1.2f, attack.BoltSpeed * 0.85f, attack.BoltCount, attack.Damage),
                CombatDifficulty.Hard => new SentinelAttackProfile(attack.ChargeSeconds * 0.85f,
                    attack.RecoverySeconds * 0.8f, attack.BoltSpeed * 1.15f, attack.BoltCount, attack.Damage),
                _ => attack
            };
        }
    }
}
