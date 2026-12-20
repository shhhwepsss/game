using System;
using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace PowerFantasy.Runtime
{
    public sealed class FlightMenuController : MonoBehaviour
    {
        private const string CameraPreference = "PowerFantasy.FollowTargetWithCamera";
        private const string DifficultyPreference = "PowerFantasy.CombatDifficulty";

        private PlayerInputReader input;
        private FighterSimulationRunner simulation;
        private EventSystem eventSystem;
        private InputSystemUIInputModule menuInput;
        private FlightMenuView view;
        private InputAction menuShortcut;
        private bool hasStarted;
        private bool settingsOpen;
        private bool resultOpen;
        private CombatDifficulty difficulty;

        internal void Initialize(PlayerInputReader reader, FighterSimulationRunner runner, InputActionAsset actions,
            bool launchImmediately, Action switchEncounter)
        {
            input = reader;
            simulation = runner;
            input.FollowTargetWithCamera =
                PlayerPrefs.GetInt(CameraPreference, input.FollowTargetWithCamera ? 1 : 0) != 0;
            difficulty = ReadDifficulty();

            eventSystem = gameObject.AddComponent<EventSystem>();
            menuInput = gameObject.AddComponent<InputSystemUIInputModule>();
            menuInput.actionsAsset = actions;

            var menuRoot = new GameObject("Flight Menu", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(menuRoot, gameObject.scene);
            view = menuRoot.AddComponent<FlightMenuView>();
            view.Initialize(Play, OpenSettings, SelectCameraMode, SelectDifficulty, OpenMainMenu, Rematch,
                runner.IsWardenDuel, switchEncounter);
            OpenMainMenu();

            menuShortcut = new InputAction("Open Flight Menu", InputActionType.Button, "<Keyboard>/escape");
            menuShortcut.AddBinding("<Gamepad>/start");
            menuShortcut.performed += HandleMenuShortcut;
            menuShortcut.Enable();
            if (launchImmediately)
                Play();
        }

        private void Play()
        {
            if (!hasStarted)
                simulation.SetRoundDifficulty(difficulty);

            hasStarted = true;
            eventSystem.SetSelectedGameObject(null);
            menuInput.enabled = false;
            view.Hide();
            input.SetFlightInputEnabled(true);
            simulation.enabled = true;
            SetCursorForMenu(false);
        }

        private void Rematch()
        {
            simulation.SetRoundDifficulty(difficulty);
            simulation.ResetRound();
            resultOpen = false;
            Play();
        }

        private void Update()
        {
            if (simulation == null || !simulation.RoundFinished || resultOpen)
                return;

            resultOpen = true;
            simulation.enabled = false;
            input.SetFlightInputEnabled(false);
            menuInput.enabled = true;
            view.ShowResult(simulation.EnemyHealth == 0);
            SetCursorForMenu(true);
        }

        private void OpenMainMenu()
        {
            settingsOpen = false;
            simulation.enabled = false;
            input.SetFlightInputEnabled(false);
            menuInput.enabled = true;
            view.ShowMain();
            SetCursorForMenu(true);
        }

        private void OpenSettings()
        {
            settingsOpen = true;
            view.ShowSettings(input.FollowTargetWithCamera, difficulty);
        }

        private void SelectCameraMode(bool follow)
        {
            input.FollowTargetWithCamera = follow;
            PlayerPrefs.SetInt(CameraPreference, follow ? 1 : 0);
            PlayerPrefs.Save();
            view.UpdateSettings(follow, difficulty);
        }

        private void SelectDifficulty(CombatDifficulty selectedDifficulty)
        {
            difficulty = selectedDifficulty;
            PlayerPrefs.SetInt(DifficultyPreference, (int)difficulty);
            PlayerPrefs.Save();
            view.UpdateSettings(input.FollowTargetWithCamera, difficulty);
        }

        private void HandleMenuShortcut(InputAction.CallbackContext context)
        {
            if (resultOpen || simulation.RoundFinished)
                return;

            if (simulation.enabled || settingsOpen)
                OpenMainMenu();
            else if (hasStarted)
                Play();
        }

        private void OnDestroy()
        {
            if (menuShortcut != null)
            {
                menuShortcut.performed -= HandleMenuShortcut;
                menuShortcut.Dispose();
            }
            if (view != null)
                Destroy(view.gameObject);

            SetCursorForMenu(true);
        }

        private static CombatDifficulty ReadDifficulty()
        {
            var preference = (CombatDifficulty)PlayerPrefs.GetInt(DifficultyPreference, (int)CombatDifficulty.Normal);
            return preference switch
            {
                CombatDifficulty.Easy => CombatDifficulty.Easy,
                CombatDifficulty.Hard => CombatDifficulty.Hard,
                _ => CombatDifficulty.Normal,
            };
        }

        private static void SetCursorForMenu(bool menuVisible)
        {
            if (Application.isBatchMode)
                return;

            Cursor.lockState = menuVisible ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = menuVisible;
        }
    }
}
