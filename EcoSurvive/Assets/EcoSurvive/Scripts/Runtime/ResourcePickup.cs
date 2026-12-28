using UnityEngine;
using EcoSurvive.Combat;

namespace EcoSurvive
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class ResourcePickup : MonoBehaviour
    {
        public ResourceType resourceType = ResourceType.Water;
        [Min(1)] public int amount = 1;

        [Header("Custodia")]
        public EnemyEntity guardian;

        private bool collected;
        private SpriteRenderer spriteRenderer;
        [SerializeField] private string persistentIdOverride;

        public bool IsCollected { get { return collected; } }
        public string PersistentId
        {
            get
            {
                if (!string.IsNullOrEmpty(persistentIdOverride)) return persistentIdOverride;
                Vector3 p = transform.position;
                string positionKey = p.x.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "," +
                                     p.y.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) + "," +
                                     p.z.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
                return GameSession.GetPersistentObjectId(transform) + "@" + positionKey;
            }
        }
        public bool IsLocked { get { return guardian != null && guardian.IsAlive; } }

        public string DisplayName
        {
            get { return ResourceCatalog.GetDisplayName(resourceType); }
        }

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Start()
        {
            UpdateVisualLockState();
        }

        private void Update()
        {
            UpdateVisualLockState();
        }

        public void SetGuardian(EnemyEntity enemy)
        {
            guardian = enemy;
            UpdateVisualLockState();
        }

        public void SetPersistentId(string id)
        {
            persistentIdOverride = id;
        }

        public GamePickupSnapshot CapturePersistentState()
        {
            return new GamePickupSnapshot
            {
                persistentId = PersistentId,
                objectName = gameObject.name,
                resourceType = (int)resourceType,
                amount = amount,
                position = transform.position,
                guardianId = guardian != null ? guardian.PersistentId : string.Empty,
                isDynamicEncounter = transform.parent != null && transform.parent.name == "03 - Recursos dinamicos"
            };
        }

        public void RestorePersistentState(GamePickupSnapshot snapshot)
        {
            if (snapshot == null) return;
            if (!string.IsNullOrEmpty(snapshot.persistentId))
                persistentIdOverride = snapshot.persistentId;

            resourceType = (ResourceType)Mathf.Clamp(snapshot.resourceType, 0, 9);
            amount = Mathf.Max(1, snapshot.amount);
            transform.position = snapshot.position;
            collected = false;
            Collider2D pickupCollider = GetComponent<Collider2D>();
            if (pickupCollider != null) pickupCollider.enabled = true;
            UpdateVisualLockState();
        }

        public bool Collect(ResourceInventory inventory)
        {
            if (collected || inventory == null || IsLocked)
                return false;

            int added = inventory.Add(resourceType, amount);
            if (added <= 0)
                return false;

            collected = true;
            GameSession.RegisterCollectedPickup(PersistentId);
            Collider2D pickupCollider = GetComponent<Collider2D>();
            if (pickupCollider != null)
                pickupCollider.enabled = false;

            Destroy(gameObject);
            return true;
        }

        private void UpdateVisualLockState()
        {
            if (spriteRenderer == null)
                return;

            // Oscurece levemente el recurso mientras siga custodiado por un enemigo.
            spriteRenderer.color = IsLocked
                ? new Color(0.55f, 0.50f, 0.48f, 0.85f)
                : Color.white;
        }
    }
}
