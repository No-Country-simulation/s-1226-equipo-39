using System.Collections.Generic;
using UnityEngine;
using EcoSurvive.Building;
using EcoSurvive.Resources;
using EcoSurvive.Search;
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
        public bool clampToIsoBounds = true;
        [Min(1f)] public float isoHalfExtent = 22.3f;

        [Header("Interaccion y Busqueda")]
        [Min(0.1f)] public float interactionRadius = 1.35f;
        [Min(1f)] public float searchPathDisplayDuration = 5.0f;

        private Rigidbody2D body;
        private ResourceInventory inventory;
        private SpriteRenderer spriteRenderer;
        private LineRenderer searchLine;
        private IsoGridMap gridMap;
        private SettlementSite settlementSite;
        private SurvivorAnimationController animationController;
        private Vector2 input;
        private float messageTime;
        private float searchPathTimer;

        private readonly List<Vector2Int> activeSearchPath = new List<Vector2Int>();

        public string LastMessage { get; private set; }
        public ResourceInventory Inventory { get { return inventory; } }
        public ResourcePickup NearbyPickup { get; private set; }
        public HarvestableNode NearbyNode { get; private set; }
        public Vector2 FacingDirection { get; private set; }
        public int LastSearchSteps { get; private set; }
        public string LastSearchTarget { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            inventory = GetComponent<ResourceInventory>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            animationController = GetComponent<SurvivorAnimationController>();
            if (animationController == null)
                animationController = gameObject.AddComponent<SurvivorAnimationController>();
            FacingDirection = Vector2.right;
            EnsureSearchLineRenderer();
        }

        private void Start()
        {
            gridMap = FindAnyObjectByType<IsoGridMap>();
            settlementSite = FindAnyObjectByType<SettlementSite>();
        }

        private void Update()
        {
            input = ReadMovementInput();
            if (input.sqrMagnitude > 0.01f)
            {
                FacingDirection = input.normalized;
                if (spriteRenderer != null && Mathf.Abs(input.x) > 0.05f)
                    spriteRenderer.flipX = input.x < 0f;
                if (animationController != null && Mathf.Abs(input.x) > 0.05f)
                    animationController.SetFacing(input.x < 0f);
            }

            if (animationController != null)
                animationController.SetMoving(input.sqrMagnitude > 0.01f);

            RefreshNearbyInteractables();

            if (WasInteractPressed())
                HandleInteract();

            if (WasSearchResourcePressed())
                TrackNearestResourceWithBFS();

            if (WasSearchSettlementPressed())
                TrackSettlementWithAStar();

            if (WasDrinkAnimationPressed())
            {
                if (animationController != null) animationController.PlayDrink();
                SetStatusMessage("Animacion de beber: prueba visual (sin consumir agua; falta el sistema de sed). ");
            }

            if (WasUpgradeAnimationPressed())
            {
                if (settlementSite != null && settlementSite.UpgradesEnabled)
                {
                    bool upgraded = settlementSite.TryUpgradeNearest(transform.position, inventory, out string feedback);
                    SetStatusMessage(feedback);
                    if (upgraded && animationController != null)
                        animationController.PlayUpgrade();
                }
                else
                {
                    if (animationController != null) animationController.PlayUpgrade();
                    SetStatusMessage("Animacion de mejora: prueba visual. Las mejoras reales se habilitan en el nivel 5.");
                }
            }

            HandleBuildingInput();

            if (messageTime > 0f)
                messageTime -= Time.deltaTime;

            if (searchPathTimer > 0f)
            {
                searchPathTimer -= Time.deltaTime;
                if (searchPathTimer <= 0f)
                    ClearSearchPath();
            }
        }

        private void FixedUpdate()
        {
            Vector2 movement = input;
            if (movement.sqrMagnitude > 1f)
                movement.Normalize();

            Vector2 nextPosition = body.position + movement * moveSpeed * Time.fixedDeltaTime;
            if (clampToIsoBounds)
                nextPosition = ClampToIsometricBounds(nextPosition);

            body.MovePosition(nextPosition);
        }

        // Limpia el ultimo input antes de desactivar el controlador al pausar.
        // Asi el personaje no da un paso residual al reanudar.
        public void ClearMovementInputForPause()
        {
            input = Vector2.zero;
            if (animationController != null)
                animationController.SetMoving(false);
        }

        public void RestoreFacingDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.right;

            FacingDirection = direction.normalized;
            if (spriteRenderer != null && Mathf.Abs(FacingDirection.x) > 0.05f)
                spriteRenderer.flipX = FacingDirection.x < 0f;
            if (animationController != null && Mathf.Abs(FacingDirection.x) > 0.05f)
                animationController.SetFacing(FacingDirection.x < 0f);
        }

        private void HandleInteract()
        {
            if (NearbyPickup != null)
            {
                if (NearbyPickup.IsLocked)
                {
                    string enemyName = NearbyPickup.guardian != null
                        ? NearbyPickup.guardian.DisplayName
                        : "Enemigo";
                    SetStatusMessage("Custodiado por " + enemyName + ": derrotalo primero");
                    return;
                }

                if (NearbyPickup.Collect(inventory))
                {
                    SetStatusMessage("+" + NearbyPickup.amount + " " + NearbyPickup.DisplayName);
                    if (animationController != null) animationController.PlayPickup();
                    RefreshNearbyInteractables();
                    ClearSearchPath();
                    return;
                }
            }

            if (NearbyNode != null && !NearbyNode.IsDepleted)
            {
                if (NearbyNode.TryHarvest(inventory, out string feedback))
                {
                    SetStatusMessage(feedback);
                    if (animationController != null)
                    {
                        if (NearbyNode.nodeKind == HarvestNodeKind.Tree) animationController.PlayChop();
                        else if (NearbyNode.nodeKind == HarvestNodeKind.Mine) animationController.PlayMine();
                        else animationController.PlayPickup();
                    }
                    RefreshNearbyInteractables();
                }
                else if (!string.IsNullOrEmpty(feedback))
                {
                    SetStatusMessage(feedback);
                }
            }
        }

        /// <summary>
        /// Construye el edificio solicitado desde el menu del HUD.
        /// Reutiliza las mismas validaciones, costos y restricciones que el control por teclado.
        /// </summary>
        public bool TryBuildFromUI(SettlementBuildingType type, out string feedback)
        {
            if (settlementSite == null)
                settlementSite = FindAnyObjectByType<SettlementSite>();
            if (inventory == null)
                inventory = GetComponent<ResourceInventory>();

            if (settlementSite == null)
            {
                feedback = "No se encontro el sitio de construccion.";
                SetStatusMessage(feedback);
                return false;
            }

            bool built = settlementSite.TryBuild(type, transform.position, inventory, out feedback);
            SetStatusMessage(feedback);
            if (built && animationController != null)
                animationController.PlayBuild();
            return built;
        }

        /// <summary>
        /// Mejora el edificio cercano desde el menu del HUD.
        /// Reutiliza costos, radio, validaciones y estado de mejora del sistema existente.
        /// </summary>
        public bool TryUpgradeFromUI(out string feedback)
        {
            if (settlementSite == null)
                settlementSite = FindAnyObjectByType<SettlementSite>();
            if (inventory == null)
                inventory = GetComponent<ResourceInventory>();

            if (settlementSite == null)
            {
                feedback = "No se encontro el sitio de construccion.";
                SetStatusMessage(feedback);
                return false;
            }

            if (!settlementSite.UpgradesEnabled)
            {
                feedback = "Las mejoras de edificios no estan habilitadas en este nivel.";
                SetStatusMessage(feedback);
                return false;
            }

            bool upgraded = settlementSite.TryUpgradeNearest(transform.position, inventory, out feedback);
            SetStatusMessage(feedback);
            if (upgraded && animationController != null)
                animationController.PlayUpgrade();
            return upgraded;
        }

        private void HandleBuildingInput()
        {
            if (settlementSite == null)
                return;

            SettlementBuildingType? requested = null;
            if (WasBuildShelterPressed())
                requested = SettlementBuildingType.Shelter;
            else if (WasBuildGranaryPressed())
                requested = SettlementBuildingType.Granary;
            else if (WasBuildWorkshopPressed())
                requested = SettlementBuildingType.Workshop;

            if (requested.HasValue)
            {
                bool built = settlementSite.TryBuild(requested.Value, transform.position, inventory, out string feedback);
                SetStatusMessage(feedback);
                if (built && animationController != null)
                    animationController.PlayBuild();
            }
        }

        public void TrackNearestResourceWithBFS()
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();

            ResourcePickup[] allPickups = FindObjectsByType<ResourcePickup>();

            if (gridMap == null || allPickups.Length == 0)
            {
                SetStatusMessage("No hay recursos sueltos; busca arboles, minas o cultivos");
                return;
            }

            Vector2Int playerCell = gridMap.WorldToCell(transform.position);
            ResourcePickup nearest;
            if (GridSearchAlgorithms.FindNearestResourceByBFS(gridMap, playerCell, allPickups, out nearest, activeSearchPath))
            {
                LastSearchSteps = Mathf.Max(0, activeSearchPath.Count - 1);
                LastSearchTarget = nearest.DisplayName;
                string lockNote = nearest.IsLocked ? " [Custodiado]" : " [Libre]";
                SetStatusMessage("BFS/A*: " + nearest.DisplayName + lockNote + " a " + LastSearchSteps + " celdas");
                RenderSearchPath(gridMap);
                searchPathTimer = searchPathDisplayDuration;
            }
            else
            {
                SetStatusMessage("Sin ruta transitable hacia recursos");
                ClearSearchPath();
            }
        }

        public void TrackSettlementWithAStar()
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();
            if (settlementSite == null)
                settlementSite = FindAnyObjectByType<SettlementSite>();

            if (gridMap == null || settlementSite == null)
            {
                SetStatusMessage("No se encontro sitio de asentamiento");
                return;
            }

            Vector2Int start = gridMap.WorldToCell(transform.position);
            Vector2Int goal = gridMap.WorldToCell(settlementSite.transform.position);

            if (GridSearchAlgorithms.FindPathAStar(gridMap, start, goal, activeSearchPath))
            {
                LastSearchSteps = Mathf.Max(0, activeSearchPath.Count - 1);
                LastSearchTarget = "Asentamiento";
                SetStatusMessage("A*: Ruta al Asentamiento (" + LastSearchSteps + " celdas)");
                RenderSearchPath(gridMap);
                searchPathTimer = searchPathDisplayDuration;
            }
            else
            {
                SetStatusMessage("Camino bloqueado: tala arboles o rodea rocas");
                ClearSearchPath();
            }
        }

        private Vector2 ClampToIsometricBounds(Vector2 worldPos)
        {
            float gridX = worldPos.x * 0.5f + worldPos.y;
            float gridY = worldPos.y - worldPos.x * 0.5f;

            gridX = Mathf.Clamp(gridX, -isoHalfExtent, isoHalfExtent);
            gridY = Mathf.Clamp(gridY, -isoHalfExtent, isoHalfExtent);

            return new Vector2(gridX - gridY, (gridX + gridY) * 0.5f);
        }

        private void RefreshNearbyInteractables()
        {
            Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, interactionRadius);
            ResourcePickup closestPickup = null;
            HarvestableNode closestNode = null;
            float bestPickupDist = float.MaxValue;
            float bestNodeDist = float.MaxValue;

            for (int i = 0; i < colliders.Length; i++)
            {
                Collider2D col = colliders[i];
                if (col == null)
                    continue;

                float dist = Vector2.SqrMagnitude((Vector2)col.transform.position - body.position);

                ResourcePickup pickup = col.GetComponent<ResourcePickup>();
                if (pickup != null && !pickup.IsCollected && dist < bestPickupDist)
                {
                    bestPickupDist = dist;
                    closestPickup = pickup;
                }

                HarvestableNode node = col.GetComponent<HarvestableNode>();
                if (node != null && !node.IsDepleted && dist < bestNodeDist)
                {
                    bestNodeDist = dist;
                    closestNode = node;
                }
            }

            NearbyPickup = closestPickup;
            NearbyNode = closestNode;
        }

        public bool HasRecentMessage
        {
            get { return messageTime > 0f && !string.IsNullOrEmpty(LastMessage); }
        }

        private void SetStatusMessage(string message)
        {
            LastMessage = message;
            messageTime = 2.8f;
        }

        private void EnsureSearchLineRenderer()
        {
            searchLine = GetComponent<LineRenderer>();
            if (searchLine == null)
                searchLine = gameObject.AddComponent<LineRenderer>();

            searchLine.positionCount = 0;
            searchLine.startWidth = 0.09f;
            searchLine.endWidth = 0.09f;
            searchLine.sortingOrder = 500;
            searchLine.useWorldSpace = true;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null && searchLine.sharedMaterial == null)
                searchLine.material = new Material(shader);

            searchLine.startColor = new Color(0.25f, 0.92f, 0.85f, 0.88f);
            searchLine.endColor = new Color(0.95f, 0.85f, 0.30f, 0.92f);
        }

        private void RenderSearchPath(IsoGridMap map)
        {
            if (searchLine == null || map == null)
                return;

            searchLine.positionCount = activeSearchPath.Count;
            for (int i = 0; i < activeSearchPath.Count; i++)
            {
                Vector3 pos = map.CellToWorld(activeSearchPath[i]);
                pos.z = -0.05f;
                searchLine.SetPosition(i, pos);
            }
        }

        private void ClearSearchPath()
        {
            activeSearchPath.Clear();
            if (searchLine != null)
                searchLine.positionCount = 0;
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

        private static bool WasInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.E);
#endif
        }

        private static bool WasSearchResourcePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.F);
#endif
        }

        private static bool WasSearchSettlementPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.G);
#endif
        }

        private static bool WasBuildShelterPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null &&
                   (Keyboard.current.bKey.wasPressedThisFrame || Keyboard.current.digit1Key.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.Alpha1);
#endif
        }

        private static bool WasBuildGranaryPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.digit2Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Alpha2);
#endif
        }

        private static bool WasBuildWorkshopPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.digit3Key.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Alpha3);
#endif
        }

        private static bool WasDrinkAnimationPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.T);
#endif
        }

        private static bool WasUpgradeAnimationPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.uKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.U);
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.25f, 0.85f, 0.9f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, interactionRadius);
        }
    }
}
