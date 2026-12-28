using UnityEngine;
using EcoSurvive.Search;

namespace EcoSurvive.Resources
{
    public enum HarvestNodeKind
    {
        Tree,
        Mine,
        Crop
    }

    /// <summary>
    /// Nodo extractivo interactivo: arboles talables (Madera), minas (Minerales) y cultivos (Cereales).
    /// Al agotar un arbol, libera su celda en IsoGridMap para que la aldea pueda avanzar.
    /// </summary>
    public class HarvestableNode : MonoBehaviour
    {
        [Header("Tipo y Produccion")]
        public HarvestNodeKind nodeKind = HarvestNodeKind.Tree;
        public ResourceType yieldType = ResourceType.Wood;
        [Min(1)] public int yieldPerHit = 1;
        [Min(1)] public int maxCharges = 3;

        [Header("Regeneracion")]
        public bool respawns = true;
        [Min(5f)] public float respawnDelay = 30f;

        private int remainingCharges;
        private float respawnTimer;
        private bool depleted;
        private float hitAnimTimer;
        private Vector3 baseScale;
        private SpriteRenderer spriteRenderer;
        private Collider2D nodeCollider;
        private IsoGridMap gridMap;

        public bool IsDepleted { get { return depleted; } }
        public int RemainingCharges { get { return remainingCharges; } }
        public string PersistentId { get { return GameSession.GetPersistentObjectId(transform); } }

        public GameHarvestNodeSnapshot CapturePersistentState()
        {
            return new GameHarvestNodeSnapshot
            {
                persistentId = PersistentId,
                remainingCharges = remainingCharges,
                depleted = depleted,
                respawnTimer = respawnTimer
            };
        }

        public void RestorePersistentState(GameHarvestNodeSnapshot snapshot)
        {
            if (snapshot == null) return;

            remainingCharges = Mathf.Clamp(snapshot.remainingCharges, 0, Mathf.Max(1, maxCharges));
            depleted = snapshot.depleted || remainingCharges <= 0;
            respawnTimer = Mathf.Max(0f, snapshot.respawnTimer);

            if (nodeCollider == null) nodeCollider = GetComponent<Collider2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (gridMap == null) gridMap = FindAnyObjectByType<IsoGridMap>();

            if (nodeCollider != null) nodeCollider.enabled = !depleted;
            if (spriteRenderer != null)
                spriteRenderer.color = depleted ? new Color(1f, 1f, 1f, 0.22f) : Color.white;

            if (gridMap != null && nodeKind == HarvestNodeKind.Tree)
                gridMap.SetBlocked(gridMap.WorldToCell(transform.position), !depleted);
        }

        public string ActionVerb
        {
            get
            {
                switch (nodeKind)
                {
                    case HarvestNodeKind.Tree: return "Talar arbol";
                    case HarvestNodeKind.Mine: return "Picar mina";
                    case HarvestNodeKind.Crop: return "Cosechar cereales";
                    default: return "Extraer";
                }
            }
        }

        public string DisplayName
        {
            get { return ResourceCatalog.GetDisplayName(yieldType); }
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            nodeCollider = GetComponent<Collider2D>();
            baseScale = transform.localScale;
            remainingCharges = maxCharges;
        }

        private void Start()
        {
            gridMap = FindAnyObjectByType<IsoGridMap>();
        }

        private void Update()
        {
            if (hitAnimTimer > 0f)
            {
                hitAnimTimer -= Time.deltaTime;
                if (hitAnimTimer <= 0f)
                    transform.localScale = baseScale;
            }

            if (depleted && respawns)
            {
                respawnTimer -= Time.deltaTime;
                if (respawnTimer <= 0f)
                    RestoreNode();
            }
        }

        public bool TryHarvest(ResourceInventory inventory, out string feedback)
        {
            feedback = string.Empty;
            if (depleted || inventory == null)
                return false;

            int added = inventory.Add(yieldType, yieldPerHit);
            if (added <= 0)
            {
                feedback = "Inventario lleno de " + DisplayName;
                return false;
            }

            remainingCharges--;
            transform.localScale = baseScale * 0.90f;
            hitAnimTimer = 0.14f;

            if (remainingCharges <= 0)
            {
                DepleteNode();
                feedback = "+" + added + " " + DisplayName + " (nodo agotado, paso despejado)";
            }
            else
            {
                feedback = "+" + added + " " + DisplayName + " (" + remainingCharges + "/" + maxCharges + ")";
            }

            return true;
        }

        private void DepleteNode()
        {
            depleted = true;
            respawnTimer = respawnDelay;

            if (nodeCollider != null)
                nodeCollider.enabled = false;

            if (spriteRenderer != null)
                spriteRenderer.color = new Color(1f, 1f, 1f, 0.22f);

            if (gridMap != null && nodeKind == HarvestNodeKind.Tree)
                gridMap.SetBlocked(gridMap.WorldToCell(transform.position), false);
        }

        private void RestoreNode()
        {
            depleted = false;
            remainingCharges = maxCharges;

            if (nodeCollider != null)
                nodeCollider.enabled = true;

            if (spriteRenderer != null)
                spriteRenderer.color = Color.white;

            if (gridMap != null && nodeKind == HarvestNodeKind.Tree)
                gridMap.SetBlocked(gridMap.WorldToCell(transform.position), true);
        }
    }
}
