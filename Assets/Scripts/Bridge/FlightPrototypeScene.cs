using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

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

        private void Awake()
        {
            var arena = settings.ReadArenaTuning();
            Vector3 spawn = arena.Center.ToUnity() + Vector3.down * (arena.Radius * 0.75f);
            var visuals = gameObject.AddComponent<FlightPrototypeVisuals>();
            visuals.Initialize(stormStone, boundaryShader);
            Transform fighter = visuals.CreateFighter(transform, fighterCoreShader).transform;
            Transform dummy = visuals.CreateDummy(transform, spawn + new Vector3(13.7f, 7.1f, 25f), fighterCoreShader).transform;
            dummy.name = "Sable";
            Transform secondSentinel = visuals.CreateDummy(
                transform, spawn + new Vector3(22f, 8f, 29f), fighterCoreShader).transform;
            secondSentinel.name = "Vesper";
            Transform burstSentinel = visuals.CreateDummy(transform, spawn + new Vector3(-36f, 15f, 64f),
                fighterCoreShader, SentinelAttackKind.Burst).transform;
            burstSentinel.name = "Kestrel";
            Transform heavySentinel = visuals.CreateDummy(transform, spawn + new Vector3(42f, 30f, 74f),
                fighterCoreShader, SentinelAttackKind.Heavy).transform;
            heavySentinel.name = "Bastion";
            gameObject.AddComponent<StormRingGeometry>().Initialize(
                arena.Radius, spawn, dummy.position, burstSentinel.position, heavySentinel.position, stormStone);

            var input = gameObject.AddComponent<PlayerInputReader>();
            input.Initialize(inputActions, settings.FollowTargetWithCameraByDefault);

            var simulation = gameObject.AddComponent<FighterSimulationRunner>();
            var start = new FighterState(spawn.ToNumerics(), Vector3.zero.ToNumerics(), Quaternion.identity.ToNumerics());
            simulation.Initialize(input, settings, start,
                fighter, flightCamera, (dummy, SentinelAttackKind.Standard),
                (secondSentinel, SentinelAttackKind.Standard), (burstSentinel, SentinelAttackKind.Burst),
                (heavySentinel, SentinelAttackKind.Heavy));

            var view = gameObject.AddComponent<FighterView>();
            view.Initialize(simulation, flightCamera);
            gameObject.AddComponent<FighterMotionView>().Initialize(simulation);
            gameObject.AddComponent<EnergyAttackView>().Initialize(simulation);
            gameObject.AddComponent<FlightCombatAudioView>().Initialize(simulation);
            gameObject.AddComponent<DuelHudView>().Initialize(simulation, flightCamera, settings.DashRechargeSeconds);
            gameObject.AddComponent<TargetLockView>().Initialize(simulation, flightCamera);
            gameObject.AddComponent<ArenaBoundaryView>().Initialize(simulation, settings, boundaryShader, flightCamera);

            var menu = gameObject.AddComponent<FlightMenuController>();
            menu.Initialize(input, simulation, inputActions);
        }
    }
}
