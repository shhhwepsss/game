using PowerFantasy.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PowerFantasy.Runtime
{
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private InputActionMap actions;
        private InputAction move;
        private InputAction look;
        private InputAction ascend;
        private InputAction descend;
        private InputAction boost;
        private InputAction brake;
        private InputAction dash;
        private InputAction targetLock;
        private InputAction cycleTarget;
        private InputAction attack;
        private bool dashPending;
        private bool attackPending;
        private bool cycleTargetPending;
        private float pitch;
        private float yaw;

        public bool IsTargetLocked { get; private set; }
        public bool FollowTargetWithCamera { get; internal set; }

        internal void Initialize(InputActionAsset inputAsset, bool followTargetWithCameraByDefault)
        {
            FollowTargetWithCamera = followTargetWithCameraByDefault;
            actions = inputAsset.FindActionMap("Player", true).Clone();
            move = actions.FindAction("Move", true);
            look = actions.FindAction("Look", true);
            ascend = actions.FindAction("Jump", true);
            boost = actions.FindAction("Sprint", true);
            brake = actions.FindAction("Crouch", true);
            attack = actions.FindAction("Attack", true);
            descend = AddButton("Descend", "<Keyboard>/leftCtrl", "<Gamepad>/leftShoulder");
            descend.AddBinding("<Keyboard>/rightCtrl");
            dash = AddButton("Dash", "<Keyboard>/leftShift", "<Gamepad>/rightShoulder");
            dash.AddBinding("<Keyboard>/rightShift");
            targetLock = AddButton("ToggleTargetLock", "<Keyboard>/e", "<Gamepad>/buttonNorth");
            cycleTarget = AddButton("CycleTarget", "<Keyboard>/tab", "<Gamepad>/dpad/right");
            dash.performed += QueueDash;
            targetLock.performed += ToggleTargetLock;
            cycleTarget.performed += QueueTargetCycle;
            attack.performed += QueueAttack;
        }

        internal void SetFlightInputEnabled(bool flightEnabled)
        {
            if (flightEnabled)
                actions.Enable();
            else
            {
                actions.Disable();
                dashPending = false;
                attackPending = false;
                cycleTargetPending = false;
            }
        }

        internal PlayerInputFrame ConsumeTick(Quaternion movementRotation)
        {
            Vector2 planar = move.ReadValue<Vector2>();
            float vertical = (ascend.IsPressed() ? 1f : 0f) - (descend.IsPressed() ? 1f : 0f);
            var input = new PlayerInputFrame(
                new System.Numerics.Vector3(planar.x, vertical, planar.y), boost.IsPressed(), brake.IsPressed(),
                dashPending, Quaternion.Euler(pitch, yaw, 0f).ToNumerics(), movementRotation.ToNumerics());
            dashPending = false;
            return input;
        }

        internal bool ConsumeAttack()
        {
            bool pressed = attackPending;
            attackPending = false;
            return pressed;
        }

        internal void ResetRound()
        {
            dashPending = false;
            attackPending = false;
            cycleTargetPending = false;
            IsTargetLocked = false;
            yaw = pitch = 0f;
        }

        internal bool ConsumeTargetCycle()
        {
            bool pressed = cycleTargetPending;
            cycleTargetPending = false;
            return pressed;
        }

        internal void ClearTargetLock()
        {
            IsTargetLocked = false;
            cycleTargetPending = false;
        }

        private void Update()
        {
            if (actions == null || !actions.enabled)
                return;

            if (!Application.isBatchMode && Mouse.current?.leftButton.wasPressedThisFrame == true)
                Cursor.lockState = CursorLockMode.Locked;

            bool usesStick = look.activeControl?.device is Gamepad;
            if (!usesStick && Cursor.lockState != CursorLockMode.Locked)
                return;

            float sensitivity = usesStick ? 160f * Time.deltaTime : 0.13f;
            Vector2 delta = look.ReadValue<Vector2>() * sensitivity;
            yaw = Mathf.Repeat(yaw + delta.x, 360f);
            pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
        }

        private void OnDisable()
        {
            actions?.Disable();
            dashPending = false;
            attackPending = false;
            cycleTargetPending = false;
            IsTargetLocked = false;
        }

        private void OnDestroy()
        {
            if (actions == null)
                return;

            dash.performed -= QueueDash;
            targetLock.performed -= ToggleTargetLock;
            cycleTarget.performed -= QueueTargetCycle;
            attack.performed -= QueueAttack;
            actions.Dispose();
        }

        private InputAction AddButton(string actionName, string keyboardPath, string gamepadPath)
        {
            var action = actions.AddAction(actionName, InputActionType.Button, keyboardPath);
            action.AddBinding(gamepadPath);
            return action;
        }

        private void QueueDash(InputAction.CallbackContext context)
        {
            dashPending = true;
        }

        private void ToggleTargetLock(InputAction.CallbackContext context)
        {
            IsTargetLocked = !IsTargetLocked;
        }

        private void QueueTargetCycle(InputAction.CallbackContext context)
        {
            cycleTargetPending = IsTargetLocked;
        }

        private void QueueAttack(InputAction.CallbackContext context)
        {
            if (context.control.device is Mouse && !Application.isBatchMode &&
                Cursor.lockState != CursorLockMode.Locked)
                return;

            attackPending = true;
        }
    }
}
