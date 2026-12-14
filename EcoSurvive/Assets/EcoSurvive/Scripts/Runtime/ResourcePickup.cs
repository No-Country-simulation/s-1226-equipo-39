using UnityEngine;

namespace EcoSurvive
{
    [RequireComponent(typeof(CircleCollider2D))]
    public class ResourcePickup : MonoBehaviour
    {
        public ResourceType resourceType = ResourceType.Water;
        [Min(1)] public int amount = 1;

        public string DisplayName
        {
            get
            {
                switch (resourceType)
                {
                    case ResourceType.Water: return "Agua";
                    case ResourceType.Food: return "Alimentos";
                    case ResourceType.Materials: return "Materiales";
                    default: return "Recurso";
                }
            }
        }

        public bool Collect(ResourceInventory inventory)
        {
            if (inventory == null)
                return false;

            inventory.Add(resourceType, amount);
            Destroy(gameObject);
            return true;
        }
    }
}
