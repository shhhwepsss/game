using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using PowerFantasy.Runtime;
using PowerFantasy.Simulation;
using UnityEngine.UI;

namespace PowerFantasy.PlayMode.Tests
{
    public class SampleSceneFlightPlayModeTests
    {
        private const string CameraPreference = "PowerFantasy.FollowTargetWithCamera";
        private const string DifficultyPreference = "PowerFantasy.CombatDifficulty";
        private Keyboard keyboard;
        private bool hadCameraPreference;
        private int savedCameraPreference;
        private bool hadDifficultyPreference;
        private int savedDifficultyPreference;

        [UnitySetUp]
        public IEnumerator LoadSampleScene()
        {
            hadCameraPreference = PlayerPrefs.HasKey(CameraPreference);
            savedCameraPreference = PlayerPrefs.GetInt(CameraPreference);
            PlayerPrefs.DeleteKey(CameraPreference);
            hadDifficultyPreference = PlayerPrefs.HasKey(DifficultyPreference);
            savedDifficultyPreference = PlayerPrefs.GetInt(DifficultyPreference);
            PlayerPrefs.DeleteKey(DifficultyPreference);
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            yield return null;
            Assert.That(Object.FindFirstObjectByType<FighterSimulationRunner>(), Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator RemoveKeyboard()
        {
            if (keyboard != null && keyboard.added)
                InputSystem.RemoveDevice(keyboard);
            if (hadCameraPreference)
                PlayerPrefs.SetInt(CameraPreference, savedCameraPreference);
            else
                PlayerPrefs.DeleteKey(CameraPreference);
            if (hadDifficultyPreference)
                PlayerPrefs.SetInt(DifficultyPreference, savedDifficultyPreference);
            else
                PlayerPrefs.DeleteKey(DifficultyPreference);
            PlayerPrefs.Save();
            yield return null;
        }

        [UnityTest]
        [Category("Menu")]
        [Category("Camera")]
        [Category("FlightControls")]
        public IEnumerator Menu_SettingsSaveCameraChoiceAndPlayResumesFlight()
        {
            var runner = FindRunner();
            var spawn = runner.CurrentState.Position;
            SetKeys(Key.W);
            yield return new WaitForFixedUpdate();
            SetKeys();
            Assert.That(runner.CurrentState.Position, Is.EqualTo(spawn));

            Click("Settings");
            Click("FreeCamera");
            Click("Back");
            Click("Play");
            Assert.That(GameObject.Find("Settings"), Is.Null);
            Assert.That(runner.FollowTargetWithCamera, Is.False);

            SetKeys(Key.W);
            yield return new WaitForFixedUpdate();
            SetKeys();
            Assert.That(runner.CurrentState.Position.Z, Is.GreaterThan(spawn.Z));

            yield return SceneManager.LoadSceneAsync("SampleScene", LoadSceneMode.Single);
            yield return null;
            Assert.That(GameObject.Find("Play"), Is.Not.Null);
            Assert.That(FindRunner().FollowTargetWithCamera, Is.False);
        }

        [UnityTest]
        [Category("FlightControls")]
        public IEnumerator ExpandedArena_ShiftDashesAndHoldingQBoosts()
        {
            Click("Play");
            var runner = FindRunner();
            SetKeys(Key.LeftShift);
            SetKeys();
            yield return new WaitForFixedUpdate();
            Assert.That(runner.CurrentState.Velocity.Length(), Is.GreaterThan(80f));
            Assert.That(runner.CurrentState.DashCooldownRemaining, Is.GreaterThan(0f));

            SetKeys(Key.C);
            yield return new WaitForSeconds(1.2f);
            SetKeys(Key.W, Key.Q);
            yield return new WaitForSeconds(0.9f);
            SetKeys();
            Assert.That(runner.CurrentState.Velocity.Length(), Is.GreaterThan(30f));
            Assert.That(runner.CurrentState.DashCooldownRemaining, Is.GreaterThan(0f));
        }

        [UnityTest]
        [Category("Arena")]
        [Category("Combat")]
        [Category("Hud")]
        public IEnumerator ExpandedArena_FourEnemiesFireDistinctAttacksInTheirFacingDirection()
        {
            Click("Play");
            var runner = FindRunner();
            Assert.That(runner.EnemyCount, Is.EqualTo(4));
            Assert.That(runner.PlayerHealth, Is.EqualTo(5));
            yield return null;
            yield return null;
            Assert.That(GameObject.Find("Вы").GetComponentInChildren<Text>().text, Does.Contain("5/5"));
            Assert.That(GameObject.Find("Sable status").GetComponentInChildren<Text>().text, Is.EqualTo("Sable  3/3"));
            Assert.That(runner.GetEnemyModel(2).name, Is.EqualTo("Kestrel"));
            Assert.That(runner.GetEnemyModel(3).name, Is.EqualTo("Bastion"));
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                PressAttack(mouse);

                var burstIds = new System.Collections.Generic.HashSet<int>();
                var observedIds = new System.Collections.Generic.HashSet<int>();
                bool sawHeavy = false;
                for (int tick = 0; tick < 1100 && (!sawHeavy || burstIds.Count < 3); tick++)
                {
                    yield return new WaitForFixedUpdate();
                    foreach (var bolt in runner.EnemyBolts)
                    {
                        if (!observedIds.Add(bolt.Id))
                            continue;

                        int shooter = ClosestEnemyTo(runner, bolt.Position.ToUnity());
                        Assert.That(Vector3.Angle(runner.GetEnemyModel(shooter).forward, bolt.Velocity.ToUnity()), Is.LessThan(1f));
                        if (shooter == 2 && bolt.Kind == SentinelAttackKind.Burst)
                            burstIds.Add(bolt.Id);
                        if (shooter == 3)
                            sawHeavy = bolt.Kind == SentinelAttackKind.Heavy && bolt.Damage == 2 &&
                                bolt.Velocity.Length() < 34f;
                    }
                }

                Assert.That(sawHeavy, Is.True);
                Assert.That(burstIds.Count, Is.EqualTo(3));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("Arena")]
        [Category("Combat")]
        [Category("Menu")]
        public IEnumerator ExpandedArena_DifficultyIsSavedAndChangesOnlyForTheNextFight()
        {
            Click("Settings");
            Click("DifficultyHard");
            Click("Back");
            Click("Play");
            var runner = FindRunner();
            Assert.That(runner.RoundDifficulty, Is.EqualTo(CombatDifficulty.Hard));

            SetKeys(Key.Escape);
            SetKeys();
            Click("Settings");
            Click("DifficultyEasy");
            Click("Back");
            Click("Play");
            Assert.That(PlayerPrefs.GetInt(DifficultyPreference), Is.EqualTo((int)CombatDifficulty.Easy));
            Assert.That(runner.RoundDifficulty, Is.EqualTo(CombatDifficulty.Hard));

            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                PressAttack(mouse);
                for (int tick = 0; tick < 240 && runner.EnemyBolts.Count == 0; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.EnemyBolts.Count, Is.EqualTo(1));
                Assert.That(runner.EnemyBolts[0].Velocity.Length(), Is.GreaterThan(34f));
                for (int tick = 0; tick < 1200 && !runner.RoundFinished; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.PlayerHealth, Is.Zero);
                yield return null;
                Click("Rematch");
                Assert.That(runner.RoundDifficulty, Is.EqualTo(CombatDifficulty.Easy));
                Assert.That(runner.PlayerHealth, Is.EqualTo(5));
                Assert.That(runner.EnemyHealth, Is.EqualTo(12));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        private static int ClosestEnemyTo(FighterSimulationRunner runner, Vector3 position)
        {
            int closest = 0;
            for (int index = 1; index < runner.EnemyCount; index++)
            {
                if ((runner.GetEnemyModel(index).position - position).sqrMagnitude <
                    (runner.GetEnemyModel(closest).position - position).sqrMagnitude)
                    closest = index;
            }
            return closest;
        }

        [UnityTest]
        [Category("FlightControls")]
        public IEnumerator HoldingW_FliesForward()
        {
            Click("Play");
            var runner = FindRunner();
            var startingPosition = runner.CurrentState.Position;
            SetKeys(Key.W);
            yield return new WaitForSeconds(0.2f);
            SetKeys();
            Assert.That(runner.CurrentState.Position.Z, Is.GreaterThan(startingPosition.Z));
        }

        [UnityTest]
        [Category("Arena")]
        public IEnumerator BottomBoundary_ParticlesPointUpWhenTheArenaPushesUp()
        {
            Click("Play");
            var runner = FindRunner();
            var boundary = FindBoundaryParticles();
            Assert.That(boundary.particleCount, Is.Zero);

            var start = runner.CurrentState.Position;
            SetKeys(Key.LeftCtrl);
            for (int tick = 0; tick < 160 && boundary.particleCount == 0; tick++)
                yield return new WaitForFixedUpdate();

            SetKeys();
            Assert.That(runner.CurrentState.Position.Y, Is.LessThan(start.Y));
            Assert.That(boundary.particleCount, Is.GreaterThan(0));
            AssertParticleDirection(boundary, Vector3.up);
        }

        [UnityTest]
        [Category("Arena")]
        public IEnumerator SideBoundary_ParticlesPointInwardDuringForwardBoost()
        {
            Click("Play");
            var boundary = FindBoundaryParticles();
            SetKeys(Key.W, Key.Q);
            for (int tick = 0; tick < 260 && boundary.particleCount == 0; tick++)
                yield return new WaitForFixedUpdate();

            SetKeys();
            AssertParticleDirection(boundary, Vector3.back);
        }

        [UnityTest]
        [Category("Arena")]
        public IEnumerator TopBoundary_ParticlesPointDownDuringAscent()
        {
            Click("Play");
            var boundary = FindBoundaryParticles();
            SetKeys(Key.Space, Key.Q);
            for (int tick = 0; tick < 700 && boundary.particleCount == 0; tick++)
                yield return new WaitForFixedUpdate();

            SetKeys();
            AssertParticleDirection(boundary, Vector3.down);
        }

        [UnityTest]
        [Category("Combat")]
        [Category("TargetLock")]
        public IEnumerator SentinelInterrupt_SwitchAndHitDuringChargeSpendsTheShot()
        {
            Click("Play");
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return StartSentinelCharge(runner, mouse);
                PressAttack(mouse);
                for (int tick = 0; tick < 60 && runner.GetEnemyHealth(1) == 3; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.GetEnemyHealth(1), Is.EqualTo(2));
                Assert.That(runner.GetEnemyChargeProgress(1), Is.Zero);
                Assert.That(runner.InterruptCount, Is.EqualTo(1));
                yield return new WaitForSeconds(0.65f);
                Assert.That(runner.EnemyBolts, Is.Empty);
                Assert.That(runner.PlayerHealth, Is.EqualTo(5));

                for (int tick = 0; tick < 200 && runner.EnemyBolts.Count == 0; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.EnemyBolts.Count, Is.EqualTo(1));
                Assert.That(Vector3.Distance(runner.EnemyBolts[0].Position.ToUnity(), runner.GetEnemyModel(0).position),
                    Is.LessThan(1.5f));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("Combat")]
        public IEnumerator SentinelInterrupt_HitAfterReleaseLeavesTheBoltInFlight()
        {
            Click("Play");
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return StartSentinelCharge(runner, mouse);
                for (int tick = 0; tick < 90 && runner.EnemyBolts.Count == 0; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.EnemyBolts.Count, Is.EqualTo(1));
                int boltId = runner.EnemyBolts[0].Id;
                PressAttack(mouse);
                for (int tick = 0; tick < 60 && runner.GetEnemyHealth(1) == 3; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.GetEnemyHealth(1), Is.EqualTo(2));
                Assert.That(runner.InterruptCount, Is.Zero);
                Assert.That(runner.EnemyBolts.Count, Is.EqualTo(1));
                Assert.That(runner.EnemyBolts[0].Id, Is.EqualTo(boltId));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("Combat")]
        [Category("TargetLock")]
        public IEnumerator SentinelTeam_FirstHitStartsFlankAndPartnerShotThenTheySwap()
        {
            Click("Play");
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                var left = runner.GetEnemyModel(0);
                var right = runner.GetEnemyModel(1);
                Vector3 firstSpawn = left.position;
                Vector3 secondSpawn = right.position;
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTargetIndex, Is.Zero);
                PressAttack(mouse);

                for (int tick = 0; tick < 180 && runner.GetEnemyChargeProgress(1) == 0f; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.GetEnemyHealth(0), Is.EqualTo(2));
                Assert.That(runner.GetEnemyHealth(1), Is.EqualTo(3));
                Assert.That(runner.GetEnemyChargeProgress(1), Is.GreaterThan(0f));
                Assert.That(runner.GetEnemyChargeProgress(0), Is.Zero);
                Assert.That(Vector3.Distance(left.position, firstSpawn), Is.GreaterThan(0.1f));
                Assert.That(Vector3.Distance(right.position, secondSpawn), Is.GreaterThan(0.1f));
                SetKeys(Key.Tab);
                SetKeys();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTargetIndex, Is.EqualTo(1));

                for (int tick = 0; tick < 90 && runner.EnemyBolts.Count == 0; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.EnemyBolts.Count, Is.EqualTo(1));
                Assert.That(Vector3.Distance(runner.EnemyBolts[0].Position.ToUnity(), right.position), Is.LessThan(1.5f));
                SetKeys(Key.A, Key.LeftShift);
                yield return new WaitForSeconds(0.13f);
                SetKeys(Key.C);
                yield return new WaitForSeconds(1.1f);
                SetKeys();
                Assert.That(runner.PlayerHealth, Is.EqualTo(5));

                for (int tick = 0; tick < 180 && runner.GetEnemyChargeProgress(0) == 0f; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.GetEnemyChargeProgress(0), Is.GreaterThan(0f));
                Assert.That(runner.GetEnemyChargeProgress(1), Is.Zero);
                Assert.That(Vector3.Distance(right.position, secondSpawn), Is.GreaterThan(0.1f));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("TargetLock")]
        public IEnumerator VisibleTargetLock_CoverReleasesLockAndPreventsAcquisition()
        {
            Click("Play");
            var runner = FindRunner();
            SetKeys(Key.E);
            SetKeys();
            yield return new WaitForFixedUpdate();
            Assert.That(runner.LockedTarget, Is.Not.Null);
            var target = runner.LockedTarget;
            Vector3 position = target.position;
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.transform.position = position - Vector3.forward * 3f;
            cover.transform.localScale = new Vector3(20f, 20f, 1f);
            try
            {
                Physics.SyncTransforms();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTarget, Is.Null);
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTarget, Is.Not.SameAs(target));
            }
            finally
            {
                Object.Destroy(cover);
            }
        }

        [UnityTest]
        [Category("TargetLock")]
        public IEnumerator VisibleTargetLock_SwitchRequiresBothRangeAndSight()
        {
            Click("Play");
            var runner = FindRunner();
            const System.Reflection.BindingFlags Fields =
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var settings = (FlightPrototypeSettings)typeof(FighterSimulationRunner)
                .GetField("settings", Fields).GetValue(runner);
            var radiusField = typeof(FlightPrototypeSettings).GetField("targetSwitchRadius", Fields);
            float originalRadius = settings.TargetSwitchRadius;
            var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.SetActive(false);
            try
            {
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                yield return null;
                int first = runner.LockedTargetIndex;
                Assert.That(first, Is.EqualTo(0));
                radiusField.SetValue(settings, 1f);
                SetKeys(Key.Tab);
                SetKeys();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTargetIndex, Is.EqualTo(first));

                radiusField.SetValue(settings, 18f);
                Vector3 other = runner.GetEnemyModel(1).position;
                cover.transform.position = Vector3.MoveTowards(other, Camera.main.transform.position, 2f);
                cover.transform.localScale = Vector3.one * 1.8f;
                cover.SetActive(true);
                Physics.SyncTransforms();
                SetKeys(Key.Tab);
                SetKeys();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTargetIndex, Is.EqualTo(first));

                cover.SetActive(false);
                SetKeys(Key.Tab);
                SetKeys();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTargetIndex, Is.EqualTo(1));
            }
            finally
            {
                radiusField.SetValue(settings, originalRadius);
                Object.Destroy(cover);
            }
        }

        [UnityTest]
        [Category("TargetLock")]
        public IEnumerator VisibleTargetLock_TurningAwayClearsLockWithoutReacquiring()
        {
            Click("Settings");
            Click("FreeCamera");
            Click("Back");
            Click("Play");
            var runner = FindRunner();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                var previousTarget = runner.LockedTarget;
                Assert.That(previousTarget, Is.Not.Null);
                InputState.Change(pad, new GamepadState { rightStick = Vector2.left }, InputUpdateType.Dynamic);
                yield return new WaitForSeconds(0.55f);
                Assert.That(runner.LockedTarget, Is.Null);
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                Assert.That(runner.LockedTarget, Is.Null);

                InputState.Change(pad, new GamepadState { rightStick = Vector2.right }, InputUpdateType.Dynamic);
                yield return new WaitForSeconds(0.55f);
                InputState.Change(pad, new GamepadState(), InputUpdateType.Dynamic);
                yield return new WaitForFixedUpdate();
                var viewport = Camera.main.WorldToViewportPoint(previousTarget.position);
                Assert.That(viewport.x, Is.InRange(0f, 1f));
                Assert.That(viewport.z, Is.GreaterThan(0f));
                Assert.That(runner.LockedTarget, Is.Null);
            }
            finally
            {
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        [Category("Camera")]
        [Category("TargetLock")]
        public IEnumerator CameraTargetSwitch_EasesTowardNewLockAndFinishesAligned()
        {
            int previousCaptureRate = Time.captureFramerate;
            Time.captureFramerate = 60;
            try
            {
                Click("Play");
                var runner = FindRunner();
                var camera = Camera.main;
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                yield return null;
                Quaternion initialRotation = camera.transform.rotation;
                Vector3 initialPosition = camera.transform.position;

                SetKeys(Key.Tab);
                SetKeys();
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(runner.LockedTargetIndex, Is.EqualTo(1));
                Vector3 towardTarget = runner.LockedTarget.position - camera.transform.position;
                Assert.That(Vector3.Angle(camera.transform.forward, towardTarget), Is.GreaterThan(2f));
                Assert.That(Vector3.Distance(camera.transform.position, initialPosition), Is.LessThan(0.35f));

                yield return new WaitForSeconds(0.12f);
                Assert.That(Quaternion.Angle(initialRotation, camera.transform.rotation), Is.GreaterThan(2f));
                towardTarget = runner.LockedTarget.position - camera.transform.position;
                Assert.That(Vector3.Angle(camera.transform.forward, towardTarget), Is.GreaterThan(1f));

                yield return new WaitForSeconds(0.24f);
                AssertInView(camera, runner.LockedTarget.position);
                AssertInView(camera, runner.FighterModel.position);
            }
            finally
            {
                Time.captureFramerate = previousCaptureRate;
            }
        }

        [UnityTest]
        [Category("TargetLock")]
        [Category("Combat")]
        [Category("Hud")]
        public IEnumerator TargetLock_CyclesBetweenTwoSentinelsAndChangesWhereTheShotGoes()
        {
            Click("Play");
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                Assert.That(runner.EnemyCount, Is.EqualTo(4));
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                int first = runner.LockedTargetIndex;
                Assert.That(first, Is.InRange(0, 1));
                yield return null;
                var marker = GameObject.Find("Target lock").transform.Find("Marker");
                Assert.That(marker.gameObject.activeSelf, Is.True);
                Assert.That(marker.GetComponentInChildren<Text>(true).text, Is.EqualTo(runner.GetEnemyModel(first).name));
                SetKeys(Key.Tab);
                SetKeys();
                yield return new WaitForFixedUpdate();
                int second = runner.LockedTargetIndex;
                Assert.That(second, Is.EqualTo(1 - first));
                Assert.That(runner.LockedTarget, Is.SameAs(runner.GetEnemyModel(second)));
                yield return null;
                Assert.That(marker.GetComponentInChildren<Text>(true).text, Is.EqualTo(runner.GetEnemyModel(second).name));

                PressAttack(mouse);
                yield return new WaitForSeconds(0.85f);
                Assert.That(runner.GetEnemyHealth(second), Is.EqualTo(2));
                Assert.That(runner.GetEnemyHealth(first), Is.EqualTo(3));
                for (int shot = 0; shot < 5 && runner.GetEnemyHealth(second) > 0; shot++)
                {
                    PressAttack(mouse);
                    yield return new WaitForSeconds(0.85f);
                }
                Assert.That(runner.GetEnemyHealth(second), Is.Zero);
                Assert.That(runner.GetEnemyHealth(first), Is.EqualTo(3));
                Assert.That(runner.LockedTargetIndex, Is.EqualTo(-1));
                Assert.That(runner.LockedTarget, Is.Null);
                yield return null;
                yield return null;
                Assert.That(marker.gameObject.activeSelf, Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("Combat")]
        [Category("Menu")]
        [Category("TargetLock")]
        public IEnumerator SentinelTeam_StandingStillLosesAndRematchResetsRoles()
        {
            Click("Play");
            var runner = FindRunner();
            var spawn = runner.CurrentState.Position;
            var target = GameObject.Find("Sable").transform;
            var targetSpawn = target.position;
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                PressAttack(mouse);
                yield return new WaitForSeconds(0.9f);
                Assert.That(runner.GetEnemyHealth(0), Is.EqualTo(2));
                Assert.That(runner.GetEnemyStunRemaining(0), Is.GreaterThan(0f));

                for (int tick = 0; tick < 210 && runner.GetEnemyChargeProgress(1) == 0f; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.GetEnemyChargeProgress(1), Is.GreaterThan(0f));
                Assert.That(runner.EnemyBolts, Is.Empty);

                for (int tick = 0; tick < 1400 && runner.PlayerHealth > 0; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.PlayerHealth, Is.Zero);
                yield return null;
                Click("Rematch");
                Assert.That(runner.CurrentState.Position, Is.EqualTo(spawn));
                Assert.That(target.position, Is.EqualTo(targetSpawn));
                Assert.That(runner.PlayerHealth, Is.EqualTo(5));
                Assert.That(runner.EnemyHealth, Is.EqualTo(12));
                Assert.That(runner.EnemyBolts, Is.Empty);
                Assert.That(runner.ActiveBolts, Is.Empty);
                Assert.That(runner.IsTargetLocked, Is.False);
                yield return new WaitForSeconds(2.5f);
                Assert.That(runner.PlayerHealth, Is.EqualTo(5));
                Assert.That(runner.GetEnemyChargeProgress(0), Is.Zero);
                Assert.That(runner.GetEnemyChargeProgress(1), Is.Zero);
                Assert.That(runner.EnemyBolts, Is.Empty);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("Combat")]
        [Category("FlightControls")]
        public IEnumerator Duel_DashDodgesReleasedShot()
        {
            Click("Play");
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                PressAttack(mouse);
                for (int tick = 0; tick < 240 && runner.EnemyBolts.Count == 0; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.EnemyBolts.Count, Is.EqualTo(1));
                var shotVelocity = runner.EnemyBolts[0].Velocity;
                SetKeys(Key.A, Key.LeftShift);
                yield return new WaitForFixedUpdate();
                SetKeys();
                Assert.That(runner.EnemyBolts[0].Velocity, Is.EqualTo(shotVelocity));
                yield return new WaitForSeconds(0.12f);
                SetKeys(Key.C);
                yield return new WaitForSeconds(0.95f);
                SetKeys();
                Assert.That(runner.PlayerHealth, Is.EqualTo(5));

            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("TargetLock")]
        [Category("Combat")]
        public IEnumerator VisibleTargetLock_CanReacquireAnotherEnemyAfterDefeat()
        {
            Click("Play");
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                for (int enemy = 0; enemy < 2; enemy++)
                {
                    SetKeys(Key.E);
                    SetKeys();
                    yield return new WaitForFixedUpdate();
                    Assert.That(runner.LockedTargetIndex, Is.EqualTo(enemy));
                    for (int shot = 0; shot < 5 && runner.GetEnemyHealth(enemy) > 0; shot++)
                    {
                        PressAttack(mouse);
                        yield return new WaitForSeconds(0.85f);
                    }
                    Assert.That(runner.GetEnemyHealth(enemy), Is.Zero);
                    Assert.That(runner.LockedTarget, Is.Null);
                }

                Assert.That(runner.PlayerHealth, Is.GreaterThan(0));
                Assert.That(runner.EnemyHealth, Is.EqualTo(6));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("Menu")]
        [Category("Combat")]
        public IEnumerator MouseAttack_MenuClickDoesNotFireAndLockedShotHitsOnce()
        {
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                PressAttack(mouse);
                yield return new WaitForFixedUpdate();
                Assert.That(runner.ChargeProgress, Is.Zero);
                Assert.That(runner.ActiveBolts, Is.Empty);

                Click("Play");
                SetKeys(Key.E);
                SetKeys();
                PressAttack(mouse);
                yield return new WaitForSeconds(0.1f);
                Assert.That(runner.ChargeProgress, Is.GreaterThan(0f));
                Assert.That(runner.ActiveBolts, Is.Empty);
                yield return new WaitForSeconds(0.8f);
                Assert.That(runner.HitCount, Is.EqualTo(1));
                Assert.That(runner.ActiveBolts, Is.Empty);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("Combat")]
        [Category("Camera")]
        public IEnumerator MouseAttack_WithoutLockFollowsCrosshairAndMissesOffAxisDummy()
        {
            Click("Play");
            var runner = FindRunner();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                PressAttack(mouse);
                for (int tick = 0; tick < 30 && runner.ActiveBolts.Count == 0; tick++)
                    yield return new WaitForFixedUpdate();

                Assert.That(runner.ActiveBolts.Count, Is.EqualTo(1));
                Assert.That(runner.ActiveBolts[0].Velocity.X, Is.EqualTo(0f).Within(0.001f));
                yield return new WaitForSeconds(0.5f);
                Assert.That(runner.HitCount, Is.Zero);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("FlightControls")]
        [Category("Camera")]
        public IEnumerator TiltedLook_SpaceAndControlUseCameraVertical()
        {
            Click("Play");
            var runner = FindRunner();
            var gamepad = InputSystem.AddDevice<Gamepad>();
            try
            {
                InputState.Change(gamepad, new GamepadState { rightStick = Vector2.up }, InputUpdateType.Dynamic);
                yield return new WaitForSeconds(0.15f);
                InputState.Change(gamepad, new GamepadState(), InputUpdateType.Dynamic);
                yield return new WaitForFixedUpdate();

                yield return null;
                Vector3 lookUp = Camera.main.transform.up;
                Assert.That(Mathf.Abs(lookUp.z), Is.GreaterThan(0.1f));

                SetKeys(Key.Space);
                yield return new WaitForFixedUpdate();
                Assert.That(Vector3.Dot(runner.CurrentState.Velocity.ToUnity().normalized, lookUp), Is.GreaterThan(0.99f));
                SetKeys(Key.LeftCtrl);
                yield return new WaitForSeconds(0.12f);
                Assert.That(Vector3.Dot(runner.CurrentState.Velocity.ToUnity().normalized, -lookUp), Is.GreaterThan(0.99f));
            }
            finally
            {
                InputSystem.RemoveDevice(gamepad);
            }
        }

        [UnityTest]
        [Category("Arena")]
        [Category("Camera")]
        public IEnumerator StormPortrait_ShowsSweptWingsAndOpenSentinel()
        {
            Click("Play");
            yield return null;
            Camera camera = Camera.main;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var portrait = RenderTexture.GetTemporary(1600, 900, 24);
            var pixels = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = portrait;
                camera.Render();
                RenderTexture.active = portrait;
                pixels.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
                if (Application.isEditor)
                    System.IO.File.WriteAllBytes("Logs/StormPortrait.rgb", pixels.GetRawTextureData());
                var wings = FindRunner().FighterModel.Find("Energy Fragments");
                var left = wings.Find("Lower left fragment").GetComponent<Renderer>().bounds;
                var right = wings.Find("Lower right fragment").GetComponent<Renderer>().bounds;
                Assert.That(left.size.x, Is.GreaterThan(right.size.x * 1.4f));
                var target = GameObject.Find("Sable").transform;
                var center = target.position;
                AssertCoreColor(camera, pixels, center, true);
                AssertCoreColor(camera, pixels, FindRunner().FighterModel.position, false);
                var sightline = new Ray(camera.transform.position, center - camera.transform.position);
                foreach (string part in new[] { "Left crown", "Right crown" })
                {
                    var crown = target.Find(part);
                    Assert.That(crown, Is.Not.Null, part);
                    var bounds = crown.GetComponent<Renderer>().bounds;
                    Assert.That(bounds.max.y, Is.GreaterThan(center.y + 1f));
                    Assert.That(bounds.IntersectRay(sightline), Is.False, part);
                }
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(portrait);
                Object.Destroy(pixels);
            }
        }

        [UnityTest]
        [Category("Arena")]
        [Category("Camera")]
        public IEnumerator Spawn_FighterAndDummyStartInCameraViewAt60Hz()
        {
            Click("Play");
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(1f / 60f).Within(0.000001f));
            var camera = Camera.main;
            AssertInView(camera, FindRunner().FighterModel.position);
            AssertInView(camera, GameObject.Find("Sable").transform.position);
            yield return null;
        }

        [UnityTest]
        [Category("Arena")]
        [Category("Camera")]
        [Category("TargetLock")]
        [Category("Combat")]
        public IEnumerator Spawn_ComposesFighterAndAmberTargetLikeTheStormConceptAndCanHitTarget()
        {
            Click("Play");
            Camera camera = Camera.main;
            camera.aspect = 16f / 9f;
            var runner = FindRunner();
            var fighter = runner.FighterModel.position;
            var dummy = GameObject.Find("Sable").transform.position;

            Vector3 fighterViewport = camera.WorldToViewportPoint(fighter);
            Vector3 dummyViewport = camera.WorldToViewportPoint(dummy);
            Assert.That(fighterViewport.x, Is.EqualTo(0.50f).Within(0.02f));
            Assert.That(fighterViewport.y, Is.EqualTo(0.315f).Within(0.025f));
            Assert.That(dummyViewport.x, Is.EqualTo(0.745f).Within(0.025f));
            Assert.That(dummyViewport.y, Is.EqualTo(0.685f).Within(0.025f));

            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                PressAttack(mouse);
                yield return new WaitForSeconds(0.85f);
                Assert.That(runner.IsTargetLocked, Is.True);
                Assert.That(runner.HitCount, Is.EqualTo(1));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        [Category("FlightControls")]
        [Category("Camera")]
        public IEnumerator CameraRelativeFlight_FollowModeForwardUpAndDashRight()
        {
            Click("Play");
            var runner = FindRunner();
            var camera = Camera.main;
            SetKeys(Key.E);
            SetKeys();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(runner.IsTargetLocked, Is.True);

            Vector3 forward = camera.transform.forward;
            Assert.That(forward.y, Is.GreaterThan(0.1f));
            SetKeys(Key.W);
            yield return new WaitForFixedUpdate();
            SetKeys();
            Assert.That(runner.CurrentState.Velocity.Y, Is.GreaterThan(0f));
            Assert.That(Vector3.Angle(runner.CurrentState.Velocity.ToUnity(), forward), Is.LessThan(2f));

            Vector3 right = camera.transform.right;
            SetKeys(Key.D, Key.LeftShift);
            yield return new WaitForFixedUpdate();
            SetKeys();
            Assert.That(runner.CurrentState.Velocity.Length(), Is.GreaterThan(25f));
            Assert.That(Vector3.Angle(runner.CurrentState.Velocity.ToUnity(), right), Is.LessThan(2f));
        }

        [UnityTest]
        [Category("FlightControls")]
        [Category("Camera")]
        public IEnumerator CameraRelativeFlight_TiltedFreeCameraUsesForwardAndUpAxes()
        {
            Click("Settings");
            Click("FreeCamera");
            Click("Back");
            Click("Play");
            var runner = FindRunner();
            var camera = Camera.main;
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                InputState.Change(pad, new GamepadState { rightStick = Vector2.up }, InputUpdateType.Dynamic);
                yield return new WaitForSeconds(0.22f);
                InputState.Change(pad, new GamepadState(), InputUpdateType.Dynamic);
                yield return new WaitForFixedUpdate();
                yield return null;

                Assert.That(runner.IsTargetLocked, Is.True);
                Assert.That(camera.transform.forward.y, Is.GreaterThan(0.25f));
                Key[] keys = { Key.Space, Key.LeftCtrl, Key.W, Key.S, Key.A, Key.D };
                Vector3[] directions = {
                    camera.transform.up, -camera.transform.up, camera.transform.forward, -camera.transform.forward,
                    -camera.transform.right, camera.transform.right
                };
                for (int index = 0; index < keys.Length; index++)
                {
                    SetKeys(keys[index]);
                    yield return new WaitForFixedUpdate();
                    Assert.That(runner.CurrentState.Velocity.LengthSquared(), Is.GreaterThan(0f));
                    Assert.That(Vector3.Angle(runner.CurrentState.Velocity.ToUnity(), directions[index]), Is.LessThan(2f));
                    SetKeys(Key.C);
                    yield return new WaitForFixedUpdate();
                }

                SetKeys(Key.LeftShift);
                yield return new WaitForFixedUpdate();
                Assert.That(Vector3.Angle(runner.CurrentState.Velocity.ToUnity(), camera.transform.forward), Is.LessThan(2f));
            }
            finally
            {
                SetKeys();
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        [Category("FlightControls")]
        [Category("Camera")]
        [Category("TargetLock")]
        public IEnumerator CameraRelativeFlight_FollowsDisplayedCameraDuringTargetSwitch()
        {
            int previousCaptureRate = Time.captureFramerate;
            Time.captureFramerate = 60;
            try
            {
                Click("Play");
                var runner = FindRunner();
                var camera = Camera.main;
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                yield return null;

                SetKeys(Key.Tab);
                SetKeys();
                yield return new WaitForSeconds(0.12f);
                Assert.That(runner.LockedTargetIndex, Is.EqualTo(1));
                Vector3 forward = camera.transform.forward;
                Assert.That(Vector3.Angle(forward, runner.LockedTarget.position - camera.transform.position),
                    Is.GreaterThan(2f));
                SetKeys(Key.W);
                yield return new WaitForFixedUpdate();
                Assert.That(Vector3.Angle(runner.CurrentState.Velocity.ToUnity(), forward), Is.LessThan(2f));
            }
            finally
            {
                SetKeys();
                Time.captureFramerate = previousCaptureRate;
            }
        }

        [UnityTest]
        [Category("FlightControls")]
        public IEnumerator PortableSimulation_UsesUnityCameraAxesThroughTheBridge()
        {
            Click("Play");
            var runner = FindRunner();
            SetKeys(Key.E);
            SetKeys();
            yield return new WaitForFixedUpdate();
            yield return null;

            var cameraRotation = Camera.main.transform.rotation;
            Vector3 direction = cameraRotation * Vector3.forward;
            Assert.That(Vector3.Angle(direction, Vector3.forward), Is.GreaterThan(15f));
            Assert.That(cameraRotation.ToNumerics().ToUnity(), Is.EqualTo(cameraRotation));
            SetKeys(Key.W);
            yield return new WaitForFixedUpdate();
            SetKeys();

            Vector3 velocity = runner.CurrentState.Velocity.ToUnity();
            Assert.That(velocity.sqrMagnitude, Is.GreaterThan(0f));
            Assert.That(Vector3.Angle(velocity, direction), Is.LessThan(2f));
        }

        [UnityTest]
        [Category("FlightControls")]
        public IEnumerator QuickShiftTap_BetweenSimulationTicks_ProducesOneDash()
        {
            Click("Play");
            var runner = FindRunner();
            var startingVelocity = runner.CurrentState.Velocity;
            SetKeys(Key.LeftShift);
            SetKeys();
            yield return new WaitForFixedUpdate();
            Assert.That(runner.CurrentState.Velocity.Length(), Is.GreaterThan(startingVelocity.Length() + 20f));
            float initialCooldown = runner.CurrentState.DashCooldownRemaining;
            Assert.That(initialCooldown, Is.GreaterThan(0f));
            for (int tick = 0; tick < 40; tick++)
                yield return new WaitForFixedUpdate();
            Assert.That(runner.CurrentState.DashCooldownRemaining, Is.GreaterThan(0f));
            Assert.That(runner.CurrentState.DashCount, Is.EqualTo(1));
        }

        [UnityTest]
        [Category("Camera")]
        [Category("TargetLock")]
        [Category("FlightControls")]
        public IEnumerator LockMode_TogglesCameraTrackingWithoutChangingFreeLook()
        {
            Click("Play");
            var runner = FindRunner();
            Assert.That(runner.FighterModel, Is.Not.Null);
            var initial = runner.CurrentState;
            var dummy = GameObject.Find("Sable").transform;
            var camera = Camera.main;
            var cameraPosition = camera.transform.position;
            var cameraRotation = camera.transform.rotation;
            var initialFacing = runner.FighterModel.forward;
            var towardDummy = (dummy.position - runner.FighterModel.position).normalized;
            Assert.That(Vector3.Angle(initialFacing, towardDummy), Is.GreaterThan(15f));

            SetKeys(Key.E);
            yield return new WaitForSeconds(0.25f);
            Assert.That(runner.IsTargetLocked, Is.True);
            Assert.That(Vector3.Angle(runner.FighterModel.forward, towardDummy), Is.LessThan(2f));
            AssertInView(camera, dummy.position);
            AssertInView(camera, runner.FighterModel.position);

            SetKeys(Key.Escape);
            SetKeys();
            Click("Settings");
            Click("FreeCamera");
            Click("Back");
            Click("Play");
            yield return null;
            Assert.That(runner.IsTargetLocked, Is.True);
            Assert.That((runner.CurrentState.Position - initial.Position).Length(), Is.LessThan(0.001f));
            Assert.That(runner.CurrentState.Velocity, Is.EqualTo(initial.Velocity));
            Assert.That(runner.CurrentState.LookRotation, Is.EqualTo(initial.LookRotation));
            Assert.That(Vector3.Distance(camera.transform.position, cameraPosition), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(camera.transform.rotation, cameraRotation), Is.LessThan(0.01f));
            Assert.That(Vector3.Angle(runner.FighterModel.forward, towardDummy), Is.LessThan(2f));

            SetKeys(Key.Escape);
            SetKeys();
            Click("Settings");
            Click("FollowTarget");
            Click("Back");
            Click("Play");
            yield return null;
            yield return null;
            Vector3 followForward = camera.transform.forward;
            SetKeys(Key.W);
            yield return new WaitForSeconds(0.25f);
            AssertInView(camera, dummy.position);
            AssertInView(camera, runner.FighterModel.position);
            Assert.That(runner.CurrentState.Position.Z, Is.GreaterThan(initial.Position.Z));
            Assert.That(Vector3.Angle(runner.CurrentState.Velocity.ToUnity(), followForward), Is.LessThan(2f));
            Assert.That(runner.CurrentState.LookRotation, Is.EqualTo(initial.LookRotation));

            SetKeys(Key.E);
            yield return new WaitForSeconds(0.25f);
            Assert.That(runner.IsTargetLocked, Is.False);
            Assert.That(Vector3.Angle(runner.FighterModel.forward, initialFacing), Is.LessThan(2f));
            Assert.That(Quaternion.Angle(camera.transform.rotation, cameraRotation), Is.LessThan(0.01f));
        }

        private IEnumerator StartSentinelCharge(FighterSimulationRunner runner, Mouse mouse)
        {
            SetKeys(Key.E);
            SetKeys();
            yield return new WaitForFixedUpdate();
            Assert.That(runner.LockedTargetIndex, Is.Zero);
            PressAttack(mouse);
            for (int tick = 0; tick < 180 && runner.GetEnemyChargeProgress(1) == 0f; tick++)
                yield return new WaitForFixedUpdate();

            Assert.That(runner.GetEnemyChargeProgress(1), Is.GreaterThan(0f));
            SetKeys(Key.Tab);
            SetKeys();
            yield return new WaitForFixedUpdate();
            Assert.That(runner.LockedTargetIndex, Is.EqualTo(1));
        }

        [UnityTest]
        [Category("Camera")]
        public IEnumerator LockOn_ClimbingPastVerticalKeepsBothFightersFramed()
        {
            Click("Play");
            var runner = FindRunner();
            SetKeys(Key.E);
            SetKeys();
            yield return new WaitForFixedUpdate();
            yield return null;

            var target = runner.LockedTarget;
            Assert.That(target, Is.Not.Null);
            var view = Object.FindFirstObjectByType<FighterView>();
            var camera = Camera.main;
            var original = runner.CurrentState;
            var current = typeof(FighterSimulationRunner).GetProperty(nameof(FighterSimulationRunner.CurrentState));
            var previous = typeof(FighterSimulationRunner).GetProperty(nameof(FighterSimulationRunner.PreviousState));
            Quaternion lastRotation = camera.transform.rotation;
            foreach (float height in new[] { 12f, 30f, 58f, -40f })
            {
                var position = target.position + Vector3.up * height;
                var state = new FighterState(position.ToNumerics(), System.Numerics.Vector3.Zero, original.LookRotation);
                current.SetValue(runner, state);
                previous.SetValue(runner, state);
                view.SendMessage("LateUpdate");

                AssertInView(camera, target.position);
                AssertInView(camera, runner.FighterModel.position);
                Vector3 playerViewport = camera.WorldToViewportPoint(runner.FighterModel.position);
                Assert.That(playerViewport.y, Is.InRange(0.14f, 0.86f), $"Player height {height}");
                Assert.That(Vector3.Dot(lastRotation * Vector3.right, camera.transform.right), Is.GreaterThan(0f));
                lastRotation = camera.transform.rotation;
            }
        }

        [UnityTest]
        [Category("Hud")]
        public IEnumerator CombinedCombatHudShowsDashAndStunRecoveryAndLoadsAudio()
        {
            Click("Play");
            yield return null;
            var runner = FindRunner();
            var duelHud = GameObject.Find("Duel health");
            Assert.That(duelHud, Is.Not.Null);
            var playerHud = duelHud.transform.Find("Вы").GetComponent<RectTransform>();
            Assert.That(playerHud.anchorMin, Is.EqualTo(new Vector2(0.5f, 0f)));
            Assert.That(playerHud.Find("Dash charge 1/Fill").GetComponent<RectTransform>().anchorMax.x, Is.EqualTo(1f));
            Assert.That(playerHud.Find("Dash charge 2/Fill").GetComponent<RectTransform>().anchorMax.x, Is.EqualTo(1f));
            Assert.That(Object.FindFirstObjectByType<FlightCombatAudioView>(), Is.Not.Null);
            foreach (string clip in new[] { "Atmosphere", "CombatPulse", "Wind", "Charge", "Dash", "Fire", "Interrupt" })
                Assert.That(Resources.Load<AudioClip>($"StormRingAudio/{clip}"), Is.Not.Null, clip);

            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                SetKeys(Key.E);
                SetKeys();
                yield return new WaitForFixedUpdate();
                var target = runner.LockedTarget;
                Assert.That(target, Is.Not.Null);
                var stun = duelHud.transform.Find($"{target.name} status/Stun recovery");
                Assert.That(stun.gameObject.activeSelf, Is.False);
                PressAttack(mouse);
                for (int tick = 0; tick < 100 && runner.HitCount == 0; tick++)
                    yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(runner.HitCount, Is.EqualTo(1));
                Assert.That(stun.gameObject.activeSelf, Is.True);
                var bar = stun.Find("Stun countdown/Fill").GetComponent<RectTransform>();
                float fraction = bar.anchorMax.x;
                yield return new WaitForSeconds(0.2f);
                Assert.That(bar.anchorMax.x, Is.LessThan(fraction));
                yield return new WaitForSeconds(0.65f);
                Assert.That(stun.gameObject.activeSelf, Is.False);

                SetKeys(Key.LeftShift);
                SetKeys();
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(playerHud.Find("Dash charge 1/Fill").GetComponent<RectTransform>().anchorMax.x,
                    Is.LessThan(1f));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
            }
        }

        private static void AssertCoreColor(Camera camera, Texture2D pixels, Vector3 position, bool amber)
        {
            Vector3 center = camera.WorldToScreenPoint(position);
            // Include the colored shell around the white-hot center of each sphere.
            int radius = amber ? 10 : 25;
            int matching = 0;
            for (int row = -radius; row <= radius; row++)
            for (int column = -radius; column <= radius; column++)
            {
                Color sample = pixels.GetPixel((int)center.x + column, (int)center.y + row);
                if (amber ? sample.r > 0.65f && sample.r > sample.b + 0.25f
                          : sample.b > 0.65f && sample.b > sample.r + 0.08f)
                    matching++;
            }
            Assert.That(matching, Is.GreaterThan(radius * radius / 2), amber ? "Amber target" : "Cyan fighter");
        }

        private static FighterSimulationRunner FindRunner() =>
            Object.FindFirstObjectByType<FighterSimulationRunner>();

        private static ParticleSystem FindBoundaryParticles()
        {
            var particles = GameObject.Find("Arena return particles")?.GetComponent<ParticleSystem>();
            Assert.That(particles, Is.Not.Null);
            return particles;
        }

        private static void AssertParticleDirection(ParticleSystem system, Vector3 direction)
        {
            var particles = new ParticleSystem.Particle[1];
            Assert.That(system.GetParticles(particles), Is.EqualTo(1));
            Assert.That(Vector3.Dot(particles[0].velocity, direction), Is.GreaterThan(0f));
        }

        private static void PressAttack(Mouse mouse)
        {
            InputState.Change(mouse, new MouseState().WithButton(MouseButton.Left), InputUpdateType.Dynamic);
            InputState.Change(mouse, new MouseState(), InputUpdateType.Dynamic);
        }

        private static void Click(string name)
        {
            var button = GameObject.Find(name)?.GetComponent<Button>();
            Assert.That(button, Is.Not.Null, $"Expected menu button {name}.");
            button.onClick.Invoke();
        }

        private static void AssertInView(Camera camera, Vector3 position)
        {
            Vector3 viewport = camera.WorldToViewportPoint(position);
            Assert.That(viewport.z, Is.GreaterThan(camera.nearClipPlane));
            Assert.That(viewport.x, Is.InRange(0.05f, 0.95f));
            Assert.That(viewport.y, Is.InRange(0.05f, 0.95f));
        }

        private void SetKeys(params Key[] keys)
        {
            // Write the simulated device state directly, independent of editor window focus.
            InputState.Change(keyboard, new KeyboardState(keys), InputUpdateType.Dynamic);
        }
    }
}
