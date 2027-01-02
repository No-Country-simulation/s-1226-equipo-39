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
        private CircleCollider2D pickupCollider;
        [SerializeField] private string persistentIdOverride;
        [SerializeField, Min(0.1f)] private float maxVisualWorldSize = 0.64f;
        private Vector3 baseLocalScale;
        private bool hasBaseLocalScale;
        private float baseColliderRadius;
        private Vector2 baseColliderOffset;
        private bool hasBaseColliderSettings;
        private Sprite normalizedSprite;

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
            pickupCollider = GetComponent<CircleCollider2D>();
            if (pickupCollider != null)
            {
                baseColliderRadius = pickupCollider.radius;
                baseColliderOffset = pickupCollider.offset;
                hasBaseColliderSettings = true;
            }
            RefreshVisualScaleForSprite();
        }

        private void Start()
        {
            // Start también cubre pickups de escena cuyo SpriteRenderer se asigna durante Awake de otro componente.
            RefreshVisualScaleForSprite();
            UpdateVisualLockState();
        }

        /// <summary>
        /// Normaliza sprites de UI grandes utilizados como recursos del mundo.
        /// Conserva el tamaño original de los pickups antiguos (por ejemplo 64x64 a 100 PPU)
        /// y reduce únicamente los iconos grandes de la interfaz.
        /// </summary>
        public void RefreshVisualScaleForSprite()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null || spriteRenderer.sprite == null)
                return;
            if (normalizedSprite == spriteRenderer.sprite)
                return;

            if (!hasBaseLocalScale)
            {
                baseLocalScale = transform.localScale;
                hasBaseLocalScale = true;
            }
            else
            {
                transform.localScale = baseLocalScale;
            }

            Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
            float largestDimension = Mathf.Max(spriteSize.x, spriteSize.y);
            float factor = largestDimension > maxVisualWorldSize && largestDimension > 0.001f
                ? maxVisualWorldSize / largestDimension
                : 1f;

            transform.localScale = baseLocalScale * factor;
            // El collider mantiene el mismo tamano en mundo: solo reducimos el dibujo.
            // Sin esta compensacion, el trigger tambien se achicaria y seria dificil recogerlo.
            if (pickupCollider == null)
                pickupCollider = GetComponent<CircleCollider2D>();
            if (pickupCollider != null && hasBaseColliderSettings)
            {
                float safeFactor = Mathf.Max(0.001f, factor);
                pickupCollider.radius = baseColliderRadius / safeFactor;
                pickupCollider.offset = baseColliderOffset / safeFactor;
            }
            normalizedSprite = spriteRenderer.sprite;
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
