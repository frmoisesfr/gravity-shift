using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GravityShift
{
    /// <summary>
    /// Reúne teclado, mando, gestos y botones táctiles. Deslizar llama a Steer y los botones de la
    /// interfaz a PressLeft/PressRight; FlipGravity() está en el componente GravityController del robot.
    /// </summary>
    public sealed class GameInput : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;

        InputAction move, flip, restart, pause, map;
        bool left, right;
        float steer;

        public event Action Flip, Restart, Pause, Map;
        /// <summary>Si tiene valor sustituye a los mandos (demostraciones y pruebas).</summary>
        public float? Override { get; set; }

        public float Move
        {
            get
            {
                if (Override.HasValue) return Override.Value;
                float v = move.ReadValue<float>();
                if (left) v -= 1;
                if (right) v += 1;
                v += steer;
                return Mathf.Clamp(v, -1, 1);
            }
        }

        void Awake()
        {
            InputActionMap game = actions.FindActionMap("Juego", true);
            move = game.FindAction("Mover", true);
            flip = game.FindAction("Gravedad", true);
            restart = game.FindAction("Reiniciar", true);
            pause = game.FindAction("Pausa", true);
            map = game.FindAction("Mapa", true);
        }

        void OnEnable()
        {
            actions.Enable();
            flip.performed += OnFlip;
            restart.performed += OnRestart;
            pause.performed += OnPause;
            map.performed += OnMap;
        }

        void OnDisable()
        {
            flip.performed -= OnFlip;
            restart.performed -= OnRestart;
            pause.performed -= OnPause;
            map.performed -= OnMap;
            actions.Disable();
            ReleaseAll();
        }

        void OnApplicationFocus(bool focus) { if (!focus) ReleaseAll(); }

        void OnFlip(InputAction.CallbackContext _) => Flip?.Invoke();
        void OnRestart(InputAction.CallbackContext _) => Restart?.Invoke();
        void OnPause(InputAction.CallbackContext _) => Pause?.Invoke();
        void OnMap(InputAction.CallbackContext _) => Map?.Invoke();

        public void PressLeft(bool down) => left = down;
        public void PressRight(bool down) => right = down;
        /// <summary>Dirección del gesto de deslizar, de -1 a 1. MovePad la envía en cada fotograma.</summary>
        public void Steer(float value) => steer = value;
        public void ReleaseAll() { left = right = false; steer = 0; }
    }
}
