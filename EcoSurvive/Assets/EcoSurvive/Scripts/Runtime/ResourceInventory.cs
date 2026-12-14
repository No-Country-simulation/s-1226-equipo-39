using System;
using UnityEngine;

namespace EcoSurvive
{
    public enum ResourceType
    {
        Water,
        Food,
        Materials
    }

    /// <summary>
    /// Inventario inicial del prototipo. Se puede ampliar luego con energia,
    /// herramientas, medicamentos y combustible, definidos en el documento del juego.
    /// </summary>
    public class ResourceInventory : MonoBehaviour
    {
        [SerializeField] private int water;
        [SerializeField] private int food;
        [SerializeField] private int materials;

        public int Water { get { return water; } }
        public int Food { get { return food; } }
        public int Materials { get { return materials; } }

        public event Action Changed;

        public void Add(ResourceType resource, int amount)
        {
            if (amount <= 0)
                return;

            switch (resource)
            {
                case ResourceType.Water:
                    water += amount;
                    break;
                case ResourceType.Food:
                    food += amount;
                    break;
                case ResourceType.Materials:
                    materials += amount;
                    break;
            }

            if (Changed != null)
                Changed.Invoke();
        }
    }
}
