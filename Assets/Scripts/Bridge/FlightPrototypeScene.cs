using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace PowerFantasy.Runtime
{
    public sealed class FlightPrototypeScene : MonoBehaviour
    {
        [SerializeField] private FlightPrototypeSettings settings;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Camera flightCamera;
        [SerializeField] private Shader boundaryShader;
        [SerializeField] private Material stormStone;
        [SerializeField] private Shader fighterCoreShader;

        private static bool? nextEncounterIsWarden;
        private bool switchingEncounter;

        private void Awake()
        {
            var arena = settings.ReadArenaTuning();
            Vector3 spawn = arena.Center.ToUnity() + Vector3.down * (arena.Radius * 0.75f);
            var visuals = gameObject.AddComponent<FlightPrototypeVisuals>();
            visuals.Initialize(stormStone, boundaryShader);
            Transform fighter = visuals.CreateFighter(transform, fighterCoreShader).transform;
            bool launchImmediately = nextEncounterIsWarden.HasValue;
            bool wardenDuel = nextEncounterIsWarden.GetValueOrDefault();
            nextEncounterIsWarden = null;
            Vector3 closeSentinelPosition = spawn + new Vector3(13.7f, 7.1f, 25f);
            Vector3 burstPosition = spawn + new Vector3(-36f, 15f, 64f);
            Vector3 heavyPosition = spawn + new Vector3(42f, 30f, 74f);
            gameObject.AddComponent<StormRingGeometry>().Initialize(
                arena.Radius, spawn, closeSentinelPosition, burstPosition, heavyPosition, stormStone);

            var input = gameObject.AddComponent<PlayerInputReader>();
            input.Initialize(inputActions, settings.FollowTargetWithCameraByDefault);

            var simulation = gameObject.AddComponent<FighterSimulationRunner>();
            var start = new FighterState(spawn.ToNumerics(), Vector3.zero.ToNumerics(), Quaternion.identity.ToNumerics());
            if (wardenDuel)
            {
                Transform warden = visuals.CreateWarden(transform, spawn + new Vector3(12f, 8.5f, 37f),
                    fighterCoreShader).transform;
                simulation.Initialize(input, settings, start, fighter, flightCamera, true,
                    (warden, SentinelAttackKind.Warden));
            }
            else
            {
                Transform dummy = visuals.CreateDummy(transform, closeSentinelPosition, fighterCoreShader).transform;
                Transform secondSentinel = visuals.CreateDummy(
                    transform, spawn + new Vector3(22f, 8f, 29f), fighterCoreShader).transform;
                secondSentinel.name = "Amber Sentinel 2";
                Transform burstSentinel = visuals.CreateDummy(transform, burstPosition,
                    fighterCoreShader, SentinelAttackKind.Burst).transform;
                burstSentinel.name = "Burst Sentinel";
                Transform heavySentinel = visuals.CreateDummy(transform, heavyPosition,
                    fighterCoreShader, SentinelAttackKind.Heavy).transform;
                heavySentinel.name = "Heavy Sentinel";
                simulation.Initialize(input, settings, start, fighter, flightCamera, false,
                    (dummy, SentinelAttackKind.Standard), (secondSentinel, SentinelAttackKind.Standard),
                    (burstSentinel, SentinelAttackKind.Burst), (heavySentinel, SentinelAttackKind.Heavy));
            }

            var view = gameObject.AddComponent<FighterView>();
            view.Initialize(simulation, flightCamera.transform);
            gameObject.AddComponent<FighterMotionView>().Initialize(simulation);
            gameObject.AddComponent<EnergyAttackView>().Initialize(simulation);
            if (wardenDuel)
                gameObject.AddComponent<WardenFightView>().Initialize(simulation);
            gameObject.AddComponent<DuelHudView>().Initialize(simulation, flightCamera);
            gameObject.AddComponent<TargetLockView>().Initialize(simulation, flightCamera);
            gameObject.AddComponent<ArenaBoundaryView>().Initialize(simulation, settings, boundaryShader, flightCamera);

            var menu = gameObject.AddComponent<FlightMenuController>();
            menu.Initialize(input, simulation, inputActions, launchImmediately, () => SwitchEncounter(!wardenDuel));
        }

        private void SwitchEncounter(bool wardenDuel)
        {
            if (switchingEncounter)
                return;
            switchingEncounter = true;
            nextEncounterIsWarden = wardenDuel;
            SceneManager.LoadScene(gameObject.scene.buildIndex, LoadSceneMode.Single);
        }
    }
}
