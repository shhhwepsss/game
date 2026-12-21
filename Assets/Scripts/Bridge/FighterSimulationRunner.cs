using System.Collections.Generic;
using PowerFantasy.Simulation;
using UnityEngine;

namespace PowerFantasy.Runtime
{
    [DefaultExecutionOrder(-10)]
    public sealed class FighterSimulationRunner : MonoBehaviour
    {
        public const int PlayerMaxHealth = 5;
        public const float EnemyStunSeconds = SentinelState.StunSeconds;
        private const int EnemyMaxHealth = 3;
        private const float BurstInterval = 0.16f;
        private const float TargetRadius = 1.35f;
        private const float PlayerRadius = 1.05f;
        private PlayerInputReader input;
        private FlightPrototypeSettings settings;
        private Camera flightCamera;
        private readonly List<EnergyBolt> activeBolts = new List<EnergyBolt>();
        private readonly List<EnergyBolt> enemyBolts = new List<EnergyBolt>();
        private EnergyAttackCycle attackCycle;
        private SentinelTeamState sentinelTeam;
        private SentinelTeamState supportingAttack;
        private Enemy[] enemies;
        private FighterState spawnState;
        private int selectedEnemy = -1;
        private int nextBoltId;
        private int primaryCharges;
        private Vector3 observedPlayerVelocity;

        public FighterState CurrentState { get; private set; }
        public FighterState PreviousState { get; private set; }
        public bool IsTargetLocked => LockedTargetIndex >= 0;
        public int LockedTargetIndex => input != null && input.IsTargetLocked ? selectedEnemy : -1;
        public Transform LockedTarget => IsTargetLocked ? enemies[selectedEnemy].Model : null;
        public bool FollowTargetWithCamera => input != null && input.FollowTargetWithCamera;
        public Transform FighterModel { get; private set; }
        public IReadOnlyList<EnergyBolt> ActiveBolts => activeBolts;
        public IReadOnlyList<EnergyBolt> EnemyBolts => enemyBolts;
        public int PlayerHealth { get; private set; }
        public int EnemyHealth { get; private set; }
        public int EnemyCount => enemies.Length;
        public CombatDifficulty RoundDifficulty { get; private set; } = CombatDifficulty.Normal;
        public bool RoundFinished => PlayerHealth == 0 || EnemyHealth == 0;
        public bool IsCombatEngaged => HitCount > 0;
        public float ChargeProgress => attackCycle.ChargeRemaining > 0f
            ? 1f - attackCycle.ChargeRemaining / settings.BoltChargeSeconds
            : 0f;
        public bool IsPlayerCharging => IsInitializedAndFighting && attackCycle.ChargeRemaining > 0f;
        public int HitCount { get; private set; }
        public int InterruptCount { get; private set; }
        public Vector3 LastInterruptPoint { get; private set; }
        public int LastHitEnemyIndex { get; private set; }
        public Vector3 LastHitPoint { get; private set; }
        public int PlayerHitCount { get; private set; }
        public Vector3 LastPlayerHitPoint { get; private set; }
        public event System.Action<Vector3, bool> BoltFired;

        private bool IsInitializedAndFighting => input != null && !RoundFinished;

        public Transform GetEnemyModel(int index) => enemies[index].Model;
        public int GetEnemyHealth(int index) => enemies[index].Health;
        public int GetEnemyMaxHealth(int index) => enemies[index].MaxHealth;
        public bool CanSeeEnemy(int index) => IsVisible(enemies[index]);
        public SentinelAttackKind GetEnemyAttackKind(int index) => enemies[index].AttackKind;
        public float GetEnemyStunRemaining(int index) => enemies[index].StunRemaining;
        public bool IsEnemyCharging(int index) => IsInitializedAndFighting && enemies[index].Health > 0 &&
            (index == sentinelTeam.ShooterIndex && sentinelTeam.IsCharging ||
             index == supportingAttack.ShooterIndex && supportingAttack.IsCharging);
        public float GetEnemyChargeProgress(int index) => !IsEnemyCharging(index) ? 0f :
            index == sentinelTeam.ShooterIndex ? sentinelTeam.ChargeProgress : supportingAttack.ChargeProgress;

        internal void Initialize(
            PlayerInputReader reader, FlightPrototypeSettings prototypeSettings,
            FighterState initialState, Transform fighterModel, Camera camera,
            params (Transform model, SentinelAttackKind attack)[] roster)
        {
            input = reader;
            settings = prototypeSettings;
            flightCamera = camera;
            spawnState = initialState;
            FighterModel = fighterModel;
            enemies = new Enemy[roster.Length];
            for (int index = 0; index < roster.Length; index++)
            {
                var member = roster[index];
                int flank = index % 2 == 0 ? -1 : 1;
                enemies[index] = new Enemy(member.model, flank, member.attack);
            }
            ResetRound();
        }

        internal void SetRoundDifficulty(CombatDifficulty difficulty) => RoundDifficulty = difficulty;

        internal void ResetRound()
        {
            CurrentState = PreviousState = spawnState;
            input.ResetRound();
            selectedEnemy = -1;
            attackCycle = default;
            sentinelTeam = default;
            supportingAttack = default;
            activeBolts.Clear();
            enemyBolts.Clear();
            primaryCharges = 0;
            observedPlayerVelocity = Vector3.zero;
            PlayerHealth = PlayerMaxHealth;
            EnemyHealth = EnemyMaxHealth * enemies.Length;
            foreach (var enemy in enemies)
                enemy.Reset();
            HitCount = PlayerHitCount = 0;
            InterruptCount = 0;
            LastInterruptPoint = Vector3.zero;
            LastHitEnemyIndex = -1;
            LastHitPoint = LastPlayerHitPoint = Vector3.zero;
        }

        private void FixedUpdate()
        {
            if (input == null || RoundFinished)
                return;

            float deltaTime = Time.fixedDeltaTime;
            PreviousState = CurrentState;
            CurrentState = FlightSimulation.Step(
                CurrentState, input.ConsumeTick(flightCamera.transform.rotation), settings.ReadFlightTuning(), deltaTime,
                settings.ReadArenaTuning());

            Vector3 playerCenter = CurrentState.Position.ToUnity() + Vector3.up * 0.35f;
            observedPlayerVelocity = Vector3.Lerp(observedPlayerVelocity, CurrentState.Velocity.ToUnity(),
                1f - Mathf.Exp(-deltaTime / 0.18f));
            for (int index = 0; index < enemies.Length; index++)
                enemies[index].Advance(sentinelTeam.IsEngaged, IsEnemyCharging(index), playerCenter,
                    activeBolts, RoundDifficulty, deltaTime);

            AdvancePlayerBolts(deltaTime);
            UpdateTargetSelection();
            if (EnemyHealth == 0)
                return;

            AdvanceEnemyBolts(playerCenter, deltaTime);
            if (PlayerHealth == 0)
                return;

            AdvanceSentinelAttack(playerCenter, deltaTime);
            AdvancePlayerAttack(deltaTime, playerCenter);
        }

        private void AdvanceSentinelAttack(Vector3 playerCenter, float deltaTime)
        {
            if (!sentinelTeam.IsEngaged && !supportingAttack.IsEngaged && IsCombatEngaged)
                sentinelTeam.Engage(FindNextLivingEnemy(0));

            bool wasCharging = sentinelTeam.IsCharging;
            AdvanceAttack(ref sentinelTeam, playerCenter, deltaTime, true);
            if (!wasCharging && sentinelTeam.IsCharging && ++primaryCharges % 3 == 0)
                ScheduleSupportingAttack(playerCenter);

            AdvanceAttack(ref supportingAttack, playerCenter, deltaTime, false);
        }

        private void ScheduleSupportingAttack(Vector3 playerCenter)
        {
            if (supportingAttack.IsEngaged)
                return;

            int primary = sentinelTeam.ShooterIndex;
            Vector3 primaryDirection = (enemies[primary].Center - playerCenter).normalized;
            int partner = -1;
            float widestAngle = 0.86f;
            for (int index = 0; index < enemies.Length; index++)
            {
                var candidate = enemies[index];
                if (index == primary || candidate.Health == 0 || candidate.StunRemaining > 0f)
                    continue;

                float alignment = Vector3.Dot(primaryDirection, (candidate.Center - playerCenter).normalized);
                if (alignment < widestAngle)
                {
                    partner = index;
                    widestAngle = alignment;
                }
            }

            if (partner >= 0)
                supportingAttack.Engage(partner, 0.15f);
        }

        private void AdvanceAttack(ref SentinelTeamState team, Vector3 playerCenter, float deltaTime, bool primary)
        {
            if (!team.IsEngaged)
                return;

            int shooter = team.ShooterIndex;
            var enemy = enemies[shooter];
            if (enemy.Health == 0)
            {
                if (primary)
                    team.ReplaceDefeatedShooter(FindNextLivingEnemy(shooter, excluded: supportingAttack.ShooterIndex));
                else
                    team = default;
                return;
            }
            if (enemy.StunRemaining > 0f)
                return;

            var profile = SentinelAttackProfile.For(enemy.AttackKind, RoundDifficulty);
            Vector3 aim = SentinelState.LeadAim(enemy.Center.ToNumerics(), playerCenter.ToNumerics(),
                observedPlayerVelocity.ToNumerics(), profile.BoltSpeed, RoundDifficulty).ToUnity();
            if (enemy.BurstShotsRemaining > 0)
            {
                enemy.TimeToBurstShot -= deltaTime;
                if (enemy.TimeToBurstShot <= 0f)
                    ReleaseEnemyShot(ref team, enemy, aim, profile, shooter, primary);
            }
            else if (team.Step(deltaTime, profile))
            {
                enemy.BurstShotsRemaining = profile.BoltCount;
                ReleaseEnemyShot(ref team, enemy, aim, profile, shooter, primary);
            }
            else if (team.IsCharging)
            {
                enemy.Face(aim);
            }
        }

        private void ReleaseEnemyShot(ref SentinelTeamState team, Enemy enemy, Vector3 aim,
            SentinelAttackProfile profile, int shooter, bool primary)
        {
            enemy.Face(aim);
            Vector3 muzzle = enemy.Center + enemy.Model.forward * 0.7f;
            enemyBolts.Add(EnergyBoltSimulation.Fire(++nextBoltId, muzzle.ToNumerics(),
                (muzzle + enemy.Model.forward).ToNumerics(),
                profile.BoltSpeed, 5f, profile.Damage, enemy.AttackKind));
            BoltFired?.Invoke(muzzle, true);
            enemy.BurstShotsRemaining--;
            enemy.TimeToBurstShot = BurstInterval;
            if (enemy.BurstShotsRemaining != 0)
                return;

            if (primary)
                team.PassTurn(FindNextLivingEnemy(shooter, excluded: supportingAttack.ShooterIndex));
            else
                team = default;
        }

        private int FindNextLivingEnemy(int previous, int direction = -1, int excluded = -1)
        {
            for (int offset = 1; offset <= enemies.Length; offset++)
            {
                int candidate = (previous + direction * offset + enemies.Length) % enemies.Length;
                if (candidate != excluded && enemies[candidate].Health > 0)
                    return candidate;
            }
            return -1;
        }

        private void UpdateTargetSelection()
        {
            bool cycle = input.ConsumeTargetCycle();
            if (!input.IsTargetLocked)
            {
                selectedEnemy = -1;
                return;
            }

            if (selectedEnemy < 0)
            {
                selectedEnemy = FindClosestToAim();
                if (selectedEnemy < 0)
                    ClearLock();
                return;
            }

            if (enemies[selectedEnemy].Health == 0 ||
                !FollowTargetWithCamera && !IsVisible(enemies[selectedEnemy]))
            {
                ClearLock();
                return;
            }

            if (!cycle)
                return;

            Vector3 center = enemies[selectedEnemy].Center;
            float radius = settings.TargetSwitchRadius;
            float radiusSquared = radius * radius;
            for (int offset = 1; offset < enemies.Length; offset++)
            {
                int candidate = (selectedEnemy + offset) % enemies.Length;
                if ((enemies[candidate].Center - center).sqrMagnitude <= radiusSquared &&
                    IsVisible(enemies[candidate]))
                {
                    selectedEnemy = candidate;
                    return;
                }
            }
        }

        private void LateUpdate()
        {
            if (IsTargetLocked && !(FollowTargetWithCamera
                    ? IsUnobstructed(enemies[selectedEnemy]) : IsVisible(enemies[selectedEnemy])))
                ClearLock();
        }

        private void ClearLock()
        {
            selectedEnemy = -1;
            input.ClearTargetLock();
        }

        private bool IsVisible(Enemy enemy)
        {
            if (enemy.Health == 0)
                return false;

            Vector3 core = enemy.Model.position;
            Vector3 point = flightCamera.WorldToViewportPoint(core);
            return point.z >= flightCamera.nearClipPlane && point.z <= flightCamera.farClipPlane &&
                point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f && IsUnobstructed(enemy);
        }

        private bool IsUnobstructed(Enemy enemy) => enemy.Health > 0 &&
            !Physics.Linecast(flightCamera.transform.position, enemy.Model.position, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

        private int FindClosestToAim()
        {
            Vector3 origin = flightCamera.transform.position;
            Vector3 forward = flightCamera.transform.forward;
            int closest = -1;
            float bestAlignment = float.NegativeInfinity;
            for (int index = 0; index < enemies.Length; index++)
            {
                if (!IsVisible(enemies[index]))
                    continue;

                float alignment = Vector3.Dot(forward, (enemies[index].Center - origin).normalized);
                if (alignment > bestAlignment)
                {
                    bestAlignment = alignment;
                    closest = index;
                }
            }
            return closest;
        }

        private void AdvancePlayerAttack(float deltaTime, Vector3 muzzle)
        {
            attackCycle = attackCycle.Step(input.ConsumeAttack(), settings.BoltChargeSeconds,
                settings.BoltRecoverySeconds, deltaTime, out bool released);
            if (!released)
                return;

            Vector3 aim = IsTargetLocked ? enemies[selectedEnemy].Center : FindCrosshairAim();
            activeBolts.Add(EnergyBoltSimulation.Fire(++nextBoltId, muzzle.ToNumerics(), aim.ToNumerics(), settings.BoltSpeed,
                settings.BoltLifetime));
            BoltFired?.Invoke(muzzle, false);
        }

        private Vector3 FindCrosshairAim()
        {
            Quaternion look = CurrentState.LookRotation.ToUnity();
            Vector3 origin = CurrentState.Position.ToUnity() + look * FlightPrototypeSettings.FreeCameraOffset;
            Vector3 forward = look * Vector3.forward;
            Vector3 aim = origin;
            float bestDistance = float.PositiveInfinity;
            foreach (var enemy in enemies)
            {
                if (enemy.Health == 0)
                    continue;

                Vector3 candidate = EnergyBoltSimulation.AimPoint(origin.ToNumerics(), forward.ToNumerics(),
                    enemy.Center.ToNumerics(), TargetRadius, false).ToUnity();
                float distance = (candidate - origin).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    aim = candidate;
                }
            }
            return aim;
        }

        private void AdvancePlayerBolts(float deltaTime)
        {
            for (int boltIndex = activeBolts.Count - 1; boltIndex >= 0; boltIndex--)
            {
                EnergyBolt bolt = activeBolts[boltIndex];
                int hitEnemy = -1;
                EnergyBoltStep closestHit = default;
                float closestDistance = float.PositiveInfinity;
                for (int index = 0; index < enemies.Length; index++)
                {
                    var enemy = enemies[index];
                    if (enemy.Health == 0)
                        continue;

                    var step = EnergyBoltSimulation.Step(bolt, enemy.Center.ToNumerics(), TargetRadius, deltaTime,
                        enemy.Displacement.ToNumerics());
                    if (!step.Hit)
                        continue;

                    float distance = (step.Bolt.Position - bolt.Position).LengthSquared();
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        closestHit = step;
                        hitEnemy = index;
                    }
                }

                if (hitEnemy >= 0)
                {
                    activeBolts.RemoveAt(boltIndex);
                    var enemy = enemies[hitEnemy];
                    enemy.TakeHit();
                    EnemyHealth--;
                    if (!sentinelTeam.IsEngaged && EnemyHealth > 0)
                        sentinelTeam.Engage(FindNextLivingEnemy(hitEnemy, direction: 1));
                    if (!RecordInterrupt(hitEnemy, enemy.Model.position))
                        enemy.Stun();
                    HitCount++;
                    LastHitEnemyIndex = hitEnemy;
                    LastHitPoint = closestHit.Bolt.Position.ToUnity();
                }
                else
                {
                    StoreBoltStep(activeBolts, boltIndex, EnergyBoltSimulation.Travel(bolt, deltaTime));
                }
            }
        }

        private bool RecordInterrupt(int hitEnemy, Vector3 targetPosition)
        {
            if (sentinelTeam.TryInterrupt(hitEnemy))
                sentinelTeam.PassTurn(FindNextLivingEnemy(hitEnemy, excluded: supportingAttack.ShooterIndex));
            else if (supportingAttack.TryInterrupt(hitEnemy))
                supportingAttack = default;
            else
                return false;

            InterruptCount++;
            LastInterruptPoint = targetPosition + Vector3.up * 1.3f;
            return true;
        }

        private void AdvanceEnemyBolts(Vector3 playerCenter, float deltaTime)
        {
            var playerDisplacement = CurrentState.Position - PreviousState.Position;
            for (int index = enemyBolts.Count - 1; index >= 0; index--)
            {
                var step = EnergyBoltSimulation.Step(enemyBolts[index], playerCenter.ToNumerics(), PlayerRadius, deltaTime,
                    playerDisplacement);
                StoreBoltStep(enemyBolts, index, step);
                if (step.Hit && PlayerHealth > 0)
                {
                    PlayerHealth = Mathf.Max(0, PlayerHealth - step.Bolt.Damage);
                    PlayerHitCount++;
                    LastPlayerHitPoint = step.Bolt.Position.ToUnity();
                }
            }
        }

        private static void StoreBoltStep(List<EnergyBolt> bolts, int index, EnergyBoltStep step)
        {
            if (step.Finished)
                bolts.RemoveAt(index);
            else
                bolts[index] = step.Bolt;
        }

        private sealed class Enemy
        {
            public readonly Transform Model;
            public readonly SentinelAttackKind AttackKind;
            private readonly Vector3 spawn;
            private readonly Quaternion spawnRotation;
            private readonly int flankSide;
            private SentinelState movement;
            public int Health { get; private set; }
            public int MaxHealth => EnemyMaxHealth;
            public Vector3 Displacement { get; private set; }
            public Vector3 Center => Model.position + Vector3.up * 0.25f;
            public float StunRemaining => movement.StunRemaining;
            public int BurstShotsRemaining { get; set; }
            public float TimeToBurstShot { get; set; }

            public Enemy(Transform model, int flank, SentinelAttackKind kind)
            {
                Model = model;
                spawn = model.position;
                spawnRotation = model.rotation;
                flankSide = flank;
                AttackKind = kind;
            }

            public void Reset()
            {
                Model.SetPositionAndRotation(spawn, spawnRotation);
                Model.gameObject.SetActive(true);
                Health = EnemyMaxHealth;
                movement = default;
                Displacement = Vector3.zero;
                BurstShotsRemaining = 0;
                TimeToBurstShot = 0f;
            }

            public void Advance(bool engaged, bool charging, Vector3 playerCenter,
                List<EnergyBolt> incomingBolts, CombatDifficulty difficulty, float deltaTime)
            {
                Displacement = Vector3.zero;
                movement.AdvanceClock(deltaTime);
                if (!engaged || Health == 0 || StunRemaining > 0f)
                    return;

                if (!charging)
                {
                    foreach (var bolt in incomingBolts)
                        if (movement.TryDodge(bolt, Center.ToNumerics(), flankSide, difficulty))
                            break;
                }

                Displacement = movement.Move(Model.position.ToNumerics(), playerCenter.ToNumerics(),
                    flankSide, charging, deltaTime).ToUnity();
                Model.position += Displacement;
            }

            public void Stun()
            {
                if (Health > 0)
                    movement.Stun();
            }

            public void TakeHit()
            {
                Health = SentinelState.ApplyHits(Health, 1);
                if (Health == 0)
                {
                    movement = default;
                    Model.gameObject.SetActive(false);
                }
            }

            public void Face(Vector3 aim)
            {
                Vector3 direction = aim - Center;
                if (direction.sqrMagnitude > 0.0001f)
                    Model.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
        }
    }
}
