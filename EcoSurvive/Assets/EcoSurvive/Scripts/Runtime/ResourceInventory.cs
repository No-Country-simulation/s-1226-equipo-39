using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSurvive
{
    public enum ResourceType
    {
        Water = 0,
        Food = 1,
        Materials = 2,
        Energy = 3,
        Tools = 4,
        Medicine = 5,
        Fuel = 6,
        Wood = 7,
        Minerals = 8,
        Cereals = 9
    }

    public static class ResourceCatalog
    {
        public static readonly ResourceType[] AllTypes =
        {
            ResourceType.Water,
            ResourceType.Food,
            ResourceType.Materials,
            ResourceType.Energy,
            ResourceType.Tools,
            ResourceType.Medicine,
            ResourceType.Fuel,
            ResourceType.Wood,
            ResourceType.Minerals,
            ResourceType.Cereals
        };

        public static readonly ResourceType[] EncounterDropTypes =
        {
            ResourceType.Water,
            ResourceType.Food,
            ResourceType.Materials,
            ResourceType.Energy,
            ResourceType.Tools,
            ResourceType.Medicine,
            ResourceType.Fuel
        };

        public static string GetDisplayName(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Water: return "Agua";
                case ResourceType.Food: return "Alimentos";
                case ResourceType.Materials: return "Materiales";
                case ResourceType.Energy: return "Energia";
                case ResourceType.Tools: return "Herramientas";
                case ResourceType.Medicine: return "Medicamentos";
                case ResourceType.Fuel: return "Combustible";
                case ResourceType.Wood: return "Madera";
                case ResourceType.Minerals: return "Minerales";
                case ResourceType.Cereals: return "Cereales";
                default: return "Recurso";
            }
        }

        public static int GetDefaultCapacity(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Tools:
                case ResourceType.Medicine:
                    return 30;
                default:
                    return 199;
            }
        }
    }

    /// <summary>
    /// Inventario consolidado para los recursos de EcoSurvive (incluye Madera, Minerales y Cereales).
    /// Inicia en cero al comenzar la partida.
    /// </summary>
    public class ResourceInventory : MonoBehaviour
    {
        [SerializeField] private int water;
        [SerializeField] private int food;
        [SerializeField] private int materials;
        [SerializeField] private int energy;
        [SerializeField] private int tools;
        [SerializeField] private int medicine;
        [SerializeField] private int fuel;
        [SerializeField] private int wood;
        [SerializeField] private int minerals;
        [SerializeField] private int cereals;
        [SerializeField] private bool enforceCapacity = true;

        public int Water { get { return water; } }
        public int Food { get { return food; } }
        public int Materials { get { return materials; } }
        public int Energy { get { return energy; } }
        public int Tools { get { return tools; } }
        public int Medicine { get { return medicine; } }
        public int Fuel { get { return fuel; } }
        public int Wood { get { return wood; } }
        public int Minerals { get { return minerals; } }
        public int Cereals { get { return cereals; } }

        public event Action Changed;

        private readonly Dictionary<ResourceType, int> customCapacities = new Dictionary<ResourceType, int>();

        private void Awake()
        {
            ResetToZero();
        }

        public void ResetToZero()
        {
            water = 0;
            food = 0;
            materials = 0;
            energy = 0;
            tools = 0;
            medicine = 0;
            fuel = 0;
            wood = 0;
            minerals = 0;
            cereals = 0;
            NotifyChanged();
        }

        /// <summary>Restaura todos los recursos desde el archivo de partida.</summary>
        public void RestoreFromSnapshot(GameResourceSnapshot snapshot)
        {
            if (snapshot == null)
            {
                ResetToZero();
                return;
            }

            water = Mathf.Max(0, snapshot.water);
            food = Mathf.Max(0, snapshot.food);
            materials = Mathf.Max(0, snapshot.materials);
            energy = Mathf.Max(0, snapshot.energy);
            tools = Mathf.Max(0, snapshot.tools);
            medicine = Mathf.Max(0, snapshot.medicine);
            fuel = Mathf.Max(0, snapshot.fuel);
            wood = Mathf.Max(0, snapshot.wood);
            minerals = Mathf.Max(0, snapshot.minerals);
            cereals = Mathf.Max(0, snapshot.cereals);
            NotifyChanged();
        }

        public int Get(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Water: return water;
                case ResourceType.Food: return food;
                case ResourceType.Materials: return materials;
                case ResourceType.Energy: return energy;
                case ResourceType.Tools: return tools;
                case ResourceType.Medicine: return medicine;
                case ResourceType.Fuel: return fuel;
                case ResourceType.Wood: return wood;
                case ResourceType.Minerals: return minerals;
                case ResourceType.Cereals: return cereals;
                default: return 0;
            }
        }

        public int GetCapacity(ResourceType resource)
        {
            int cap;
            if (customCapacities.TryGetValue(resource, out cap))
                return cap;
            return ResourceCatalog.GetDefaultCapacity(resource);
        }

        public void SetCapacity(ResourceType resource, int capacity)
        {
            customCapacities[resource] = Mathf.Max(1, capacity);
        }

        public int Add(ResourceType resource, int amount)
        {
            if (amount <= 0)
                return 0;

            int current = Get(resource);
            int cap = enforceCapacity ? GetCapacity(resource) : int.MaxValue;
            int next = Mathf.Min(cap, current + amount);
            int added = next - current;

            if (added <= 0)
                return 0;

            SetInternal(resource, next);
            NotifyChanged();
            return added;
        }

        public bool TryConsume(ResourceType resource, int amount)
        {
            if (amount <= 0)
                return true;

            int current = Get(resource);
            if (current < amount)
                return false;

            SetInternal(resource, current - amount);
            NotifyChanged();
            return true;
        }

        public int TotalResources
        {
            get
            {
                return water + food + materials + energy + tools + medicine + fuel + wood + minerals + cereals;
            }
        }

        private void SetInternal(ResourceType resource, int value)
        {
            switch (resource)
            {
                case ResourceType.Water: water = value; break;
                case ResourceType.Food: food = value; break;
                case ResourceType.Materials: materials = value; break;
                case ResourceType.Energy: energy = value; break;
                case ResourceType.Tools: tools = value; break;
                case ResourceType.Medicine: medicine = value; break;
                case ResourceType.Fuel: fuel = value; break;
                case ResourceType.Wood: wood = value; break;
                case ResourceType.Minerals: minerals = value; break;
                case ResourceType.Cereals: cereals = value; break;
            }
        }

        private void NotifyChanged()
        {
            if (Changed != null)
                Changed.Invoke();
        }
    }
}
