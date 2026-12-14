using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EcoSurvive
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(ResourceInventory))]
    public class IsoPlayerController : MonoBehaviour
    {
        [Header("Movimiento")]
        [Min(0.1f)] public float moveSpeed = 4.5f;

        [Header("Interaccion")]
        [Min(0.1f)] public float interactionRadius = 1.05f;

        private Rigidbody2D body;
        private ResourceInventory inventory;
        private Vector2 input;
        private float messageTime;

        public string LastMessage { get; private set; }
        public ResourceInventory Inventory { get { return inventory; } }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            inventory = GetComponent<ResourceInventory>();
        }

        private void Update()
        {
            input = ReadMovementInput();

            if (WasInteractPressed())
            {
                ResourcePickup pickup = GetNearbyPickup();
                if (pickup != null && pickup.Collect(inventory))
                {
                    LastMessage = "+" + pickup.amount + " " + pickup.DisplayName;
                    messageTime = 2.2f;
                }
            }

            if (messageTime > 0f)
                messageTime -= Time.deltaTime;
        }

        private void FixedUpdate()
        {
            // Controles relativos a la pantalla: arriba siempre mueve hacia arriba,
            // derecha hacia la derecha, etc. La proyeccion isometrica del escenario
            // no cambia; solo evitamos convertir las teclas en ejes diagonales de la grilla.
            Vector2 movement = input;

            // Normaliza las diagonales para mantener la misma velocidad en todas las direcciones.
            if (movement.sqrMagnitude > 1f)
                movement.Normalize();

            body.MovePosition(body.position + movement * moveSpeed * Time.fixedDeltaTime);
        }

        public ResourcePickup GetNearbyPickup()
        {
            Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, interactionRadius);
            ResourcePickup closest = null;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < colliders.Length; i++)
            {
                ResourcePickup candidate = colliders[i].GetComponent<ResourcePickup>();
                if (candidate == null)
                    continue;

                float distance = Vector2.SqrMagnitude((Vector2)candidate.transform.position - body.position);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = candidate;
                }
            }

            return closest;
        }

        public bool HasRecentMessage
        {
            get { return messageTime > 0f && !string.IsNullOrEmpty(LastMessage); }
        }

        private Vector2 ReadMovementInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null)
                return Vector2.zero;

            float horizontal = 0f;
            float vertical = 0f;

            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;
            if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) vertical -= 1f;
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) vertical += 1f;

            return new Vector2(horizontal, vertical);
#else
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
        }

        private bool WasInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.25f, 0.85f, 0.9f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
