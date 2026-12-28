using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace EcoSurvive
{
    /// <summary>
    /// Sigue al jugador y permite ajustar el zoom de la camara ortografica.
    /// Se reutiliza en todos los niveles que tengan este componente en Main Camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Seguimiento")]
        public Transform target;
        [Min(0f)] public float smoothSpeed = 8f;
        public Vector3 offset = new Vector3(0f, 0f, -10f);

        [Header("Zoom")]
        [Tooltip("Limite de acercamiento. Un valor menor acerca mas la camara.")]
        [Min(0.1f)] public float minZoom = 5.5f;

        [Tooltip("Limite de alejamiento. Un valor mayor aleja mas la camara.")]
        [Min(0.1f)] public float maxZoom = 11.5f;

        [Tooltip("Cambio de zoom por cada pulsacion de + o -.")]
        [Min(0.1f)] public float keyboardZoomStep = 0.75f;

        [Tooltip("Cambio aproximado por cada paso de la rueda del raton.")]
        [Min(0.05f)] public float scrollZoomStep = 0.65f;

        [Tooltip("Velocidad con la que la camara suaviza el cambio de zoom.")]
        [Min(0.1f)] public float zoomSmoothSpeed = 12f;

        private Camera controlledCamera;
        private float targetOrthographicSize;

#if ENABLE_INPUT_SYSTEM
        private Keyboard cachedKeyboard;
        private KeyControl layoutPlusKey;
        private KeyControl layoutMinusKey;
#endif

        private void Awake()
        {
            controlledCamera = GetComponent<Camera>();
            if (controlledCamera == null)
                controlledCamera = Camera.main;

            // Conserva el encuadre inicial que ya tiene cada nivel (8, 8.3 o 8.5),
            // siempre que se encuentre dentro del rango permitido.
            if (controlledCamera != null && controlledCamera.orthographic)
            {
                EnsureZoomLimitsAreValid();
                targetOrthographicSize = Mathf.Clamp(
                    controlledCamera.orthographicSize,
                    minZoom,
                    maxZoom
                );
                controlledCamera.orthographicSize = targetOrthographicSize;
            }
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    target = player.transform;
            }
        }

        private void Update()
        {
            if (controlledCamera == null || !controlledCamera.orthographic)
                return;

            // La pausa y el popup de nivel completado congelan el juego con
            // Time.timeScale = 0. No permitimos modificar el zoom en ese estado.
            if (Time.timeScale <= 0f)
                return;

            HandleZoomInput();

            // Suavizado independiente de la tasa de frames.
            float smoothing = 1f - Mathf.Exp(-zoomSmoothSpeed * Time.unscaledDeltaTime);
            controlledCamera.orthographicSize = Mathf.Lerp(
                controlledCamera.orthographicSize,
                targetOrthographicSize,
                smoothing
            );

            if (Mathf.Abs(controlledCamera.orthographicSize - targetOrthographicSize) < 0.001f)
                controlledCamera.orthographicSize = targetOrthographicSize;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 desiredPosition = target.position + offset;
            transform.position = Vector3.Lerp(
                transform.position,
                desiredPosition,
                1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
            );
        }

        public void SetZoom(float orthographicSize)
        {
            if (controlledCamera == null)
                controlledCamera = GetComponent<Camera>();
            if (controlledCamera == null || !controlledCamera.orthographic)
                return;

            EnsureZoomLimitsAreValid();
            targetOrthographicSize = Mathf.Clamp(orthographicSize, minZoom, maxZoom);
            controlledCamera.orthographicSize = targetOrthographicSize;
        }

        public float GetCurrentZoom()
        {
            if (controlledCamera == null)
                controlledCamera = GetComponent<Camera>();
            return controlledCamera != null ? controlledCamera.orthographicSize : -1f;
        }

        private void HandleZoomInput()
        {
            float keyboardDirection = 0f;

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                CacheLayoutSpecificKeys(keyboard);

                bool plusPressed =
                    (layoutPlusKey != null && layoutPlusKey.wasPressedThisFrame) ||
                    keyboard[Key.Equals].wasPressedThisFrame ||
                    keyboard[Key.NumpadPlus].wasPressedThisFrame;

                bool minusPressed =
                    (layoutMinusKey != null && layoutMinusKey.wasPressedThisFrame) ||
                    keyboard[Key.Minus].wasPressedThisFrame ||
                    keyboard[Key.NumpadMinus].wasPressedThisFrame;

                if (plusPressed)
                    keyboardDirection -= 1f;
                if (minusPressed)
                    keyboardDirection += 1f;
            }

            if (Mouse.current != null)
            {
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                {
                    // Input System puede entregar el scroll normalizado (-1..1)
                    // o en unidades nativas de Windows (-120..120). Ambos casos
                    // se convierten a pasos de rueda aproximados.
                    float scrollSteps = Mathf.Abs(scrollY) > 1.5f
                        ? scrollY / 120f
                        : scrollY;

                    scrollSteps = Mathf.Clamp(scrollSteps, -4f, 4f);
                    targetOrthographicSize -= scrollSteps * scrollZoomStep;
                }
            }
#else
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
                keyboardDirection -= 1f;
            if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
                keyboardDirection += 1f;

            float scrollY = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scrollY) > 0.01f)
                targetOrthographicSize -= Mathf.Clamp(scrollY, -4f, 4f) * scrollZoomStep;
#endif

            targetOrthographicSize += keyboardDirection * keyboardZoomStep;
            targetOrthographicSize = Mathf.Clamp(targetOrthographicSize, minZoom, maxZoom);
        }

#if ENABLE_INPUT_SYSTEM
        private void CacheLayoutSpecificKeys(Keyboard keyboard)
        {
            if (cachedKeyboard == keyboard)
                return;

            cachedKeyboard = keyboard;

            // Busca los caracteres reales del layout activo. Esto permite usar
            // las teclas + y - aunque estén en posiciones distintas en teclados
            // españoles/latinoamericanos. Se conservan también los atajos físicos
            // Equals/Minus y los del teclado numérico como compatibilidad.
            layoutPlusKey = keyboard.FindKeyOnCurrentKeyboardLayout("+");
            layoutMinusKey = keyboard.FindKeyOnCurrentKeyboardLayout("-");
        }
#endif

        private void EnsureZoomLimitsAreValid()
        {
            minZoom = Mathf.Max(0.1f, minZoom);
            maxZoom = Mathf.Max(minZoom, maxZoom);
            keyboardZoomStep = Mathf.Max(0.1f, keyboardZoomStep);
            scrollZoomStep = Mathf.Max(0.05f, scrollZoomStep);
            zoomSmoothSpeed = Mathf.Max(0.1f, zoomSmoothSpeed);
        }
    }
}
