using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Souls.Player
{
    /// <summary>
    /// Device polling without an .inputactions asset, so the graybox works the moment it is opened.
    /// Edges are derived from held state rather than the device's own press flags, which keeps behaviour
    /// identical across gamepad, keyboard and mouse and independent of when this is polled.
    /// Phase 1 should move the bindings into an InputActionAsset once a rebinding UI exists.
    /// </summary>
    public sealed class InputProvider
    {
        const float MouseLookScale = 0.06f;

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool RunHeld { get; private set; }
        public bool GuardHeld { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool HeavyPressed { get; private set; }
        public bool RollPressed { get; private set; }
        public bool ParryPressed { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool LockPressed { get; private set; }
        public bool RestPressed { get; private set; }
        public bool UseItemPressed { get; private set; }

        /// <summary>Quick slot chosen this frame, or -1 when the player is not changing selection.</summary>
        public int SelectedSlot { get; private set; }

        bool previousAttack;
        bool previousHeavy;
        bool previousRoll;
        bool previousParry;
        bool previousInteract;
        bool previousLock;
        bool previousRest;
        bool previousUse;

        public void Poll()
        {
            ReadDevices(out Vector2 move, out Vector2 look, out bool run, out bool guard,
                out bool attack, out bool heavy, out bool roll, out bool parry,
                out bool interact, out bool lockToggle, out bool rest,
                out bool useItem, out int slot);

            Move = Vector2.ClampMagnitude(move, 1f);
            Look = look;
            RunHeld = run;
            GuardHeld = guard;
            SelectedSlot = slot;

            AttackPressed = attack && !previousAttack;
            HeavyPressed = heavy && !previousHeavy;
            RollPressed = roll && !previousRoll;
            ParryPressed = parry && !previousParry;
            InteractPressed = interact && !previousInteract;
            LockPressed = lockToggle && !previousLock;
            RestPressed = rest && !previousRest;
            UseItemPressed = useItem && !previousUse;

            previousAttack = attack;
            previousHeavy = heavy;
            previousRoll = roll;
            previousParry = parry;
            previousInteract = interact;
            previousLock = lockToggle;
            previousRest = rest;
            previousUse = useItem;
        }

        static void ReadDevices(out Vector2 move, out Vector2 look, out bool run, out bool guard,
                                out bool attack, out bool heavy, out bool roll, out bool parry,
                                out bool interact, out bool lockToggle, out bool rest,
                                out bool useItem, out int slot)
        {
            move = Vector2.zero;
            look = Vector2.zero;
            run = guard = attack = heavy = roll = parry = interact = lockToggle = rest = useItem = false;
            slot = -1;

#if ENABLE_INPUT_SYSTEM
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null)
            {
                move = gamepad.leftStick.ReadValue();
                look = gamepad.rightStick.ReadValue();
                run = gamepad.leftStickButton.isPressed;
                guard = gamepad.leftTrigger.isPressed;
                attack = gamepad.rightTrigger.isPressed;
                heavy = gamepad.buttonEast.isPressed;
                roll = gamepad.buttonSouth.isPressed;
                parry = gamepad.leftShoulder.isPressed;
                interact = gamepad.buttonWest.isPressed;
                lockToggle = gamepad.rightStickButton.isPressed;
                rest = gamepad.startButton.isPressed;

                Vector2 dpad = gamepad.dpad.ReadValue();
                if (dpad.y > 0.5f) slot = 0;
                else if (dpad.x > 0.5f) slot = 1;
                else if (dpad.y < -0.5f) slot = 2;
                else if (dpad.x < -0.5f) slot = 3;
                useItem = gamepad.buttonNorth.isPressed;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                Vector2 keys = Vector2.zero;
                if (keyboard.wKey.isPressed) keys.y += 1f;
                if (keyboard.sKey.isPressed) keys.y -= 1f;
                if (keyboard.aKey.isPressed) keys.x -= 1f;
                if (keyboard.dKey.isPressed) keys.x += 1f;
                if (keys.sqrMagnitude > move.sqrMagnitude) move = keys;

                Vector2 arrows = Vector2.zero;
                if (keyboard.upArrowKey.isPressed) arrows.y += 1f;
                if (keyboard.downArrowKey.isPressed) arrows.y -= 1f;
                if (keyboard.leftArrowKey.isPressed) arrows.x -= 1f;
                if (keyboard.rightArrowKey.isPressed) arrows.x += 1f;
                if (arrows.sqrMagnitude > look.sqrMagnitude) look = arrows;

                run |= keyboard.leftShiftKey.isPressed;
                guard |= keyboard.eKey.isPressed;
                attack |= keyboard.jKey.isPressed;
                heavy |= keyboard.kKey.isPressed;
                roll |= keyboard.spaceKey.isPressed;
                parry |= keyboard.lKey.isPressed;
                interact |= keyboard.fKey.isPressed;
                lockToggle |= keyboard.tabKey.isPressed;
                rest |= keyboard.rKey.isPressed;
                useItem |= keyboard.qKey.isPressed;

                if (slot < 0)
                {
                    if (keyboard.digit1Key.isPressed) slot = 0;
                    else if (keyboard.digit2Key.isPressed) slot = 1;
                    else if (keyboard.digit3Key.isPressed) slot = 2;
                    else if (keyboard.digit4Key.isPressed) slot = 3;
                }
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                attack |= mouse.leftButton.isPressed;
                heavy |= mouse.rightButton.isPressed;
                Vector2 delta = mouse.delta.ReadValue() * MouseLookScale;
                if (delta.sqrMagnitude > look.sqrMagnitude) look = delta;
            }
#else
            move.x = Input.GetAxisRaw("Horizontal");
            move.y = Input.GetAxisRaw("Vertical");
            look.x = Input.GetAxis("Mouse X") * 6f;
            look.y = Input.GetAxis("Mouse Y") * 6f;
            run = Input.GetKey(KeyCode.LeftShift);
            guard = Input.GetKey(KeyCode.E);
            attack = Input.GetMouseButton(0) || Input.GetKey(KeyCode.J);
            heavy = Input.GetMouseButton(1) || Input.GetKey(KeyCode.K);
            roll = Input.GetKey(KeyCode.Space);
            parry = Input.GetKey(KeyCode.L);
            interact = Input.GetKey(KeyCode.F);
            lockToggle = Input.GetKey(KeyCode.Tab);
            rest = Input.GetKey(KeyCode.R);
            useItem = Input.GetKey(KeyCode.Q);
            if (Input.GetKey(KeyCode.Alpha1)) slot = 0;
            else if (Input.GetKey(KeyCode.Alpha2)) slot = 1;
            else if (Input.GetKey(KeyCode.Alpha3)) slot = 2;
            else if (Input.GetKey(KeyCode.Alpha4)) slot = 3;
#endif
        }
    }
}
