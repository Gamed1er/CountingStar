using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CountingStar.Player
{
    /// <summary>
    /// Reads the "Player" action map from the project's Input Action asset and forwards it to
    /// <see cref="PlayerMotor"/> and <see cref="PlayerLook"/>. Also locks the cursor while playing:
    /// Esc releases it, a left click outside the UI locks it again.
    /// </summary>
    public class PlayerInputHandler : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerLook look;

        InputAction move, lookAction, jump, sprint;

        void Awake()
        {
            InputActionMap map = actions.FindActionMap("Player", throwIfNotFound: true);
            move = map.FindAction("Move", true);
            lookAction = map.FindAction("Look", true);
            jump = map.FindAction("Jump", true);
            sprint = map.FindAction("Sprint", true);
        }

        void OnEnable()
        {
            actions.FindActionMap("Player").Enable();
            LockCursor(true);
        }

        void OnDisable()
        {
            actions.FindActionMap("Player").Disable();
            LockCursor(false);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) LockCursor(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOverUI()) LockCursor(true);

            bool locked = Cursor.lockState == CursorLockMode.Locked;

            motor.SetMoveInput(locked ? move.ReadValue<Vector2>() : Vector2.zero);
            motor.SetSprint(locked && sprint.IsPressed());
            if (locked && jump.WasPressedThisFrame()) motor.QueueJump();
            if (locked) look.AddLook(lookAction.ReadValue<Vector2>());
        }

        static bool PointerOverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>The player only moves and looks around while the cursor is locked.</summary>
        public static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
