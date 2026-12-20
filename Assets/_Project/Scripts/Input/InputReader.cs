// Dosya: Assets/_Project/Scripts/Input/InputReader.cs
// Eklenecek obje: _Systems prefabının kök objesi
// Görev: Yeni Input System ile klavye + gamepad girdisini tek yerden okur.
// Eylemler kodda tanımlıdır; ayrı bir .inputactions dosyası gerekmez.
//   Hareket      : WASD / Ok tuşları / Sol analog
//   Koş          : Sol Shift / Sağ tetik (RT, R2)
//   Saldırı      : Sol tık / J / Sol yüz tuşu (X, Kare)
//   Zıpla        : Boşluk / Alt yüz tuşu (A, Çarpı; yakında etkileşilecek bir şey yoksa)
//   Kaçınma      : Sol Ctrl / C / Sağ yüz tuşu (B, Daire)
//   Element gücü : Sağ tık / Q / Üst yüz tuşu (Y, Üçgen)
//   Sonraki element: Tab / Sağ omuz (RB, R1)
//   Etkileşim    : E / Alt yüz tuşu (A, Çarpı)
//   Diyalog ilerlet: E / Boşluk / Enter / Sol tık / Alt yüz tuşu
//   Duraklat     : Esc / Start (Options)
// Not: Aynı tuşun birden fazla eylemde olması sorun değil; sistemler oyun durumuna göre
// (Playing / Dialogue) sadece kendi eylemini dinler.
using UnityEngine;
using UnityEngine.InputSystem;

namespace GameCore
{
    [DefaultExecutionOrder(-90)]
    [DisallowMultipleComponent]
    public class InputReader : MonoBehaviour
    {
        public static InputReader Instance { get; private set; }

        private InputAction moveAction;
        private InputAction runAction;
        private InputAction attackAction;
        private InputAction dodgeAction;
        private InputAction jumpAction;
        private InputAction abilityAction;
        private InputAction nextElementAction;
        private InputAction interactAction;
        private InputAction submitAction;
        private InputAction pauseAction;
        private InputAction[] allActions;

        public Vector2 Move => moveAction != null ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;
        public bool RunHeld => runAction != null && runAction.IsPressed();
        public bool AttackPressed => Pressed(attackAction);
        public bool DodgePressed => Pressed(dodgeAction);
        public bool JumpPressed => Pressed(jumpAction);
        public bool JumpHeld => jumpAction != null && jumpAction.IsPressed();
        public bool AbilityPressed => Pressed(abilityAction);
        public bool NextElementPressed => Pressed(nextElementAction);
        public bool InteractPressed => Pressed(interactAction);
        public bool SubmitPressed => Pressed(submitAction);
        public bool PausePressed => Pressed(pauseAction);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            CreateActions();
        }

        private void OnEnable()
        {
            SetActionsEnabled(true);
        }

        private void OnDisable()
        {
            SetActionsEnabled(false);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;

            if (allActions == null) return;
            foreach (InputAction action in allActions)
            {
                action?.Dispose();
            }
        }

        private static bool Pressed(InputAction action)
        {
            return action != null && action.WasPressedThisFrame();
        }

        private void CreateActions()
        {
            moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            moveAction.AddBinding("<Gamepad>/leftStick");

            runAction = Button("Run", "<Keyboard>/leftShift", "<Gamepad>/rightTrigger");
            attackAction = Button("Attack", "<Mouse>/leftButton", "<Keyboard>/j", "<Gamepad>/buttonWest");
            dodgeAction = Button("Dodge", "<Keyboard>/leftCtrl", "<Keyboard>/c", "<Gamepad>/buttonEast");
            jumpAction = Button("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            abilityAction = Button("Ability", "<Mouse>/rightButton", "<Keyboard>/q", "<Gamepad>/buttonNorth");
            nextElementAction = Button("NextElement", "<Keyboard>/tab", "<Gamepad>/rightShoulder");
            interactAction = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonSouth");
            submitAction = Button("Submit", "<Keyboard>/e", "<Keyboard>/space", "<Keyboard>/enter", "<Mouse>/leftButton", "<Gamepad>/buttonSouth");
            pauseAction = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");

            allActions = new[]
            {
                moveAction, runAction, attackAction, dodgeAction, jumpAction, abilityAction,
                nextElementAction, interactAction, submitAction, pauseAction
            };
        }

        private static InputAction Button(string name, params string[] bindings)
        {
            InputAction action = new InputAction(name, InputActionType.Button);
            foreach (string binding in bindings)
            {
                action.AddBinding(binding);
            }
            return action;
        }

        private void SetActionsEnabled(bool value)
        {
            if (allActions == null) return;
            foreach (InputAction action in allActions)
            {
                if (action == null) continue;
                if (value) action.Enable();
                else action.Disable();
            }
        }
    }
}
