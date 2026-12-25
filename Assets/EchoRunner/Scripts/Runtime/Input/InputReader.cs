using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoRunner
{
    /// <summary>Une teclado, mando y controles táctiles en una sola fuente de entrada.</summary>
    public class InputReader : SceneSingleton<InputReader>
    {
        [SerializeField] InputActionAsset actions;

        InputAction move, pulse, sneak, decoy, pause;
        Vector2 virtualMove; bool virtualPulse;

        public event Action PulsePressed, PulseReleased, DecoyPressed, PausePressed;
        public Vector2 Move { get; private set; }
        public bool SneakHeld { get; private set; }
        public bool UsingTouch { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            UsingTouch = Application.isMobilePlatform || Touchscreen.current != null && Keyboard.current == null;
            var map = actions.FindActionMap("Gameplay", true);
            move = map.FindAction("Move", true); pulse = map.FindAction("Pulse", true); sneak = map.FindAction("Sneak", true); decoy = map.FindAction("Decoy", true); pause = map.FindAction("Pause", true);
        }

        void OnEnable()
        {
            actions.Enable();
            pulse.performed += OnPulseDown; pulse.canceled += OnPulseUp; decoy.performed += OnDecoy; pause.performed += OnPause;
        }

        void OnDisable()
        {
            pulse.performed -= OnPulseDown; pulse.canceled -= OnPulseUp; decoy.performed -= OnDecoy; pause.performed -= OnPause;
            actions.Disable();
        }

        void OnPulseDown(InputAction.CallbackContext c) { UsingTouch = false; PulsePressed?.Invoke(); }
        void OnPulseUp(InputAction.CallbackContext c) { if (!virtualPulse) PulseReleased?.Invoke(); }
        void OnDecoy(InputAction.CallbackContext c) => DecoyPressed?.Invoke();
        void OnPause(InputAction.CallbackContext c) => PausePressed?.Invoke();

        void Update()
        {
            Vector2 physical = move.ReadValue<Vector2>();
            if (physical.sqrMagnitude > .04f) UsingTouch = false;
            Move = Vector2.ClampMagnitude(virtualMove.sqrMagnitude > .001f ? virtualMove : physical, 1f);
            SneakHeld = sneak.IsPressed();
        }

        // ---- llamadas desde los controles táctiles ----
        public void SetVirtualMove(Vector2 v) { virtualMove = v; if (v != Vector2.zero) UsingTouch = true; }
        public void VirtualPulseDown() { virtualPulse = true; UsingTouch = true; PulsePressed?.Invoke(); }
        public void VirtualPulseUp() { if (!virtualPulse) return; virtualPulse = false; PulseReleased?.Invoke(); }
        public void VirtualDecoy() { UsingTouch = true; DecoyPressed?.Invoke(); }

        public void ResetVirtual() { virtualMove = Vector2.zero; virtualPulse = false; Move = Vector2.zero; }
    }
}
