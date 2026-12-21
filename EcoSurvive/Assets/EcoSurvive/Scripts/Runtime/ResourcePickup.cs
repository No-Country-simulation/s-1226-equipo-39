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

        public bool IsCollected { get { return collected; } }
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

        public bool Collect(ResourceInventory inventory)
        {
            if (collected || inventory == null || IsLocked)
                return false;

            int added = inventory.Add(resourceType, amount);
            if (added <= 0)
                return false;

            collected = true;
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
