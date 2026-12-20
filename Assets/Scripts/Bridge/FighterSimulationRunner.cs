using System.Collections.Generic;
using PowerFantasy.Simulation;
using UnityEngine;

namespace PowerFantasy.Runtime
{
    [DefaultExecutionOrder(-10)]
    public sealed class FighterSimulationRunner : MonoBehaviour
    {
        public const int PlayerMaxHealth = 5;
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
        private WardenFightState warden;
        private Enemy[] enemies;
        private FighterState spawnState;
        private int selectedEnemy = -1;
        private int nextBoltId;
        private int burstShotsRemaining;
        private float timeToBurstShot;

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
        internal bool IsWardenDuel { get; private set; }
        public WardenFightState WardenFight => warden;
        internal Vector3 WardenCore => enemies[0].Center;
        internal int WardenBlockCount { get; private set; }
        internal Vector3 LastWardenBlockPoint { get; private set; }
        public CombatDifficulty RoundDifficulty { get; private set; } = CombatDifficulty.Normal;
        public bool RoundFinished => PlayerHealth == 0 || EnemyHealth == 0;
        public float ChargeProgress => attackCycle.ChargeRemaining > 0f
            ? 1f - attackCycle.ChargeRemaining / settings.BoltChargeSeconds
            : 0f;
        public int HitCount { get; private set; }
        public int InterruptCount { get; private set; }
        public Vector3 LastInterruptPoint { get; private set; }
        public int LastHitEnemyIndex { get; private set; }
        public Vector3 LastHitPoint { get; private set; }
        public int PlayerHitCount { get; private set; }
        public Vector3 LastPlayerHitPoint { get; private set; }

        public Transform GetEnemyModel(int index) => enemies[index].Model;
        public int GetEnemyHealth(int index) => enemies[index].Health;
        public int GetEnemyMaxHealth(int index) => enemies[index].MaxHealth;
        public bool CanSeeEnemy(int index) => IsVisible(enemies[index]);
        public SentinelAttackKind GetEnemyAttackKind(int index) => enemies[index].AttackKind;
        public float GetEnemyChargeProgress(int index) => index == sentinelTeam.ShooterIndex && enemies[index].Health > 0
            ? sentinelTeam.ChargeProgress
            : 0f;

        internal int GetEnemyBurstShotsRemaining(int index) =>
            index == sentinelTeam.ShooterIndex && enemies[index].Health > 0 ? burstShotsRemaining : 0;

        internal void Initialize(
            PlayerInputReader reader, FlightPrototypeSettings prototypeSettings,
            FighterState initialState, Transform fighterModel, Camera camera, bool wardenDuel,
            params (Transform model, SentinelAttackKind attack)[] roster)
        {
            input = reader;
            settings = prototypeSettings;
            flightCamera = camera;
            IsWardenDuel = wardenDuel;
            spawnState = initialState;
            FighterModel = fighterModel;
            enemies = new Enemy[roster.Length];
            for (int index = 0; index < roster.Length; index++)
            {
                var member = roster[index];
                Vector3 flank = index % 2 == 0 ? Vector3.left : Vector3.right;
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
            activeBolts.Clear();
            enemyBolts.Clear();
            burstShotsRemaining = 0;
            timeToBurstShot = 0f;
            PlayerHealth = PlayerMaxHealth;
            EnemyHealth = IsWardenDuel ? WardenFightState.SealCount : EnemyMaxHealth * enemies.Length;
            foreach (var enemy in enemies)
                enemy.Reset();
            warden = IsWardenDuel
                ? WardenFightState.Start(WardenCore.ToNumerics(), spawnState.Position)
                : default;
            if (IsWardenDuel)
                ApplyWardenFacing();
            WardenBlockCount = 0;
            LastWardenBlockPoint = Vector3.zero;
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
            if (IsWardenDuel)
            {
                AdvanceWarden(playerCenter, deltaTime);
                return;
            }

            for (int index = 0; index < enemies.Length; index++)
                enemies[index].Advance(sentinelTeam.IsEngaged && index != sentinelTeam.ShooterIndex, deltaTime);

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

        private void AdvanceWarden(Vector3 playerCenter, float deltaTime)
        {
            Vector3 previousCenter = PreviousState.Position.ToUnity() + Vector3.up * 0.35f;
            if (warden.Step(deltaTime, WardenCore.ToNumerics(), previousCenter.ToNumerics(),
                playerCenter.ToNumerics(), RoundDifficulty))
                DamagePlayer(1, playerCenter);

            ApplyWardenFacing();
            if (PlayerHealth == 0)
                return;
            AdvancePlayerBolts(deltaTime);
            UpdateTargetSelection();
            if (EnemyHealth > 0)
                AdvancePlayerAttack(deltaTime, playerCenter);
        }

        private void ApplyWardenFacing()
        {
            // Gap rotation belongs to the spell, not the whole Warden mesh.
            var normal = warden.Normal.ToUnity();
            Vector3 up = Mathf.Abs(Vector3.Dot(normal, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
            enemies[0].Model.rotation = Quaternion.LookRotation(normal, up);
        }

        private void DamagePlayer(int damage, Vector3 position)
        {
            PlayerHealth = Mathf.Max(0, PlayerHealth - damage);
            PlayerHitCount++;
            LastPlayerHitPoint = position;
        }

        private void AdvanceSentinelAttack(Vector3 playerCenter, float deltaTime)
        {
            if (!sentinelTeam.IsEngaged)
                return;

            int shooter = sentinelTeam.ShooterIndex;
            var enemy = enemies[shooter];
            if (enemy.Health == 0)
            {
                burstShotsRemaining = 0;
                timeToBurstShot = 0f;
                sentinelTeam.ReplaceDefeatedShooter(FindNextLivingEnemy(shooter));
                return;
            }

            var profile = SentinelAttackProfile.For(enemy.AttackKind, RoundDifficulty);
            if (burstShotsRemaining > 0)
            {
                timeToBurstShot -= deltaTime;
                if (timeToBurstShot <= 0f)
                    ReleaseEnemyShot(enemy, playerCenter, profile, shooter);
            }
            else if (sentinelTeam.Step(deltaTime, profile))
            {
                burstShotsRemaining = profile.BoltCount;
                ReleaseEnemyShot(enemy, playerCenter, profile, shooter);
            }
            else if (sentinelTeam.ChargeProgress > 0f)
            {
                enemy.Face(playerCenter);
            }
        }

        private void ReleaseEnemyShot(Enemy enemy, Vector3 playerCenter, SentinelAttackProfile profile, int shooter)
        {
            enemy.Face(playerCenter);
            Vector3 muzzle = enemy.Center + enemy.Model.forward * 0.7f;
            enemyBolts.Add(EnergyBoltSimulation.Fire(++nextBoltId, muzzle.ToNumerics(),
                (muzzle + enemy.Model.forward).ToNumerics(),
                profile.BoltSpeed, 5f, profile.Damage, enemy.AttackKind));
            burstShotsRemaining--;
            timeToBurstShot = BurstInterval;
            if (burstShotsRemaining == 0)
                sentinelTeam.PassTurn(FindNextLivingEnemy(shooter));
        }

        private int FindNextLivingEnemy(int previous, int direction = -1)
        {
            for (int offset = 1; offset <= enemies.Length; offset++)
            {
                int candidate = (previous + direction * offset + enemies.Length) % enemies.Length;
                if (enemies[candidate].Health > 0)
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

            if (!IsVisible(enemies[selectedEnemy]))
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
            if (IsTargetLocked && !IsVisible(enemies[selectedEnemy]))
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
                point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f &&
                !Physics.Linecast(flightCamera.transform.position, core, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);
        }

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
                    if (IsWardenDuel && !warden.TryBreakSeal(enemy.Center.ToNumerics(), closestHit.Bolt.Position))
                    {
                        WardenBlockCount++;
                        LastWardenBlockPoint = closestHit.Bolt.Position.ToUnity();
                        continue;
                    }

                    enemy.TakeHit();
                    EnemyHealth--;
                    if (!IsWardenDuel)
                    {
                        if (!sentinelTeam.IsEngaged && EnemyHealth > 0)
                            sentinelTeam.Engage(FindNextLivingEnemy(hitEnemy, direction: 1));
                        RecordInterrupt(hitEnemy, enemy.Model.position);
                    }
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

        private void RecordInterrupt(int hitEnemy, Vector3 targetPosition)
        {
            if (!sentinelTeam.TryInterrupt(hitEnemy))
                return;

            sentinelTeam.PassTurn(FindNextLivingEnemy(hitEnemy));
            InterruptCount++;
            LastInterruptPoint = targetPosition + Vector3.up * 1.3f;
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
                    DamagePlayer(step.Bolt.Damage, step.Bolt.Position.ToUnity());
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
            private readonly Vector3 flankDirection;
            private SentinelState movement;
            public int Health { get; private set; }
            public int MaxHealth => AttackKind == SentinelAttackKind.Warden ? WardenFightState.SealCount : EnemyMaxHealth;
            public Vector3 Displacement { get; private set; }
            public Vector3 Center => AttackKind == SentinelAttackKind.Warden
                ? Model.position
                : Model.position + Vector3.up * 0.25f;

            public Enemy(Transform model, Vector3 flank, SentinelAttackKind kind)
            {
                Model = model;
                spawn = model.position;
                spawnRotation = model.rotation;
                flankDirection = flank;
                AttackKind = kind;
            }

            public void Reset()
            {
                Model.SetPositionAndRotation(spawn, spawnRotation);
                Model.gameObject.SetActive(true);
                Health = MaxHealth;
                movement = default;
                Displacement = Vector3.zero;
            }

            public void Advance(bool flanking, float deltaTime)
            {
                Vector3 previousPosition = Model.position;
                if (flanking && Health > 0)
                    movement.StepFlank(deltaTime);
                Model.position = spawn + flankDirection * movement.FlankDistance;
                Displacement = Model.position - previousPosition;
            }

            public void TakeHit()
            {
                Health = SentinelState.ApplyHits(Health, 1);
                if (Health == 0 && AttackKind != SentinelAttackKind.Warden)
                    Model.gameObject.SetActive(false);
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
