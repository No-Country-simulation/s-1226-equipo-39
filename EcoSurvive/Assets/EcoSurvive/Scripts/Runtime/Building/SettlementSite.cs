using System.Collections.Generic;
using UnityEngine;
using EcoSurvive.Combat;
using EcoSurvive.Search;

namespace EcoSurvive.Building
{
    public enum SettlementBuildingType
    {
        Shelter = 0,
        Granary = 1,
        Workshop = 2
    }

    /// <summary>
    /// Sitio de construccion y produccion pasiva de la aldea.
    /// Puede iniciar con edificios preconstruidos y habilitar mejoras para niveles concretos.
    /// </summary>
    public class SettlementSite : MonoBehaviour
    {
        [Header("Area de Asentamiento")]
        [Min(2f)] public float buildRadius = 6.5f;
        [Min(2f)] public float enemyBlockRadius = 7.5f;
        [Min(3f)] public float passiveTickSeconds = 12f;

        [Header("Sprites de Edificios")]
        public Sprite shelterSprite;
        public Sprite granarySprite;
        public Sprite workshopSprite;

        [Header("Construccion y edificios iniciales")]
        public bool allowBuildingConstruction = true;
        public bool spawnInitialBuildingsOnStart;
        [Min(0)] public int initialShelterCount;
        [Min(0)] public int initialGranaryCount;
        [Min(0)] public int initialWorkshopCount;

        [Header("Mejoras de edificios")]
        public bool allowBuildingUpgrades;
        [Min(0.5f)] public float upgradeRadius = 2.3f;
        [Min(0)] public int upgradeWoodCost = 2;
        [Min(0)] public int upgradeMineralCost = 2;
        [Min(0)] public int upgradeToolsCost = 1;

        private readonly List<GameObject> constructedBuildings = new List<GameObject>();
        private IsoGridMap gridMap;
        private ResourceInventory leaderInventory;
        private float passiveTimer;
        private int shelterCount;
        private int granaryCount;
        private int workshopCount;

        public bool IsFounded { get { return shelterCount > 0; } }
        public int BuildingsCount { get { return constructedBuildings.Count; } }
        public int ShelterCount { get { return shelterCount; } }
        public int GranaryCount { get { return granaryCount; } }
        public int WorkshopCount { get { return workshopCount; } }
        public bool UpgradesEnabled { get { return allowBuildingUpgrades; } }
        public int UpgradedBuildingsCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < constructedBuildings.Count; i++)
                {
                    if (constructedBuildings[i] == null) continue;
                    SettlementBuildingInstance state = constructedBuildings[i].GetComponent<SettlementBuildingInstance>();
                    if (state != null && state.IsUpgraded) count++;
                }
                return count;
            }
        }

        private void Start()
        {
            gridMap = FindAnyObjectByType<IsoGridMap>();
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                leaderInventory = player.GetComponent<ResourceInventory>();
            passiveTimer = passiveTickSeconds;

            if (spawnInitialBuildingsOnStart)
                SpawnInitialBuildings();
        }

        private void Update()
        {
            if (BuildingsCount == 0 || leaderInventory == null)
                return;

            passiveTimer -= Time.deltaTime;
            if (passiveTimer <= 0f)
            {
                passiveTimer = passiveTickSeconds;
                if (granaryCount > 0)
                {
                    leaderInventory.Add(ResourceType.Cereals, granaryCount);
                    leaderInventory.Add(ResourceType.Food, granaryCount);
                }
                if (workshopCount > 0)
                {
                    leaderInventory.Add(ResourceType.Minerals, workshopCount);
                    // La aldea produce herramientas periodicamente. Un tick equivale a una herramienta.
                    leaderInventory.Add(ResourceType.Tools, 1);
                }
            }
        }

        private void SpawnInitialBuildings()
        {
            if (constructedBuildings.Count > 0) return;
            for (int i = 0; i < initialShelterCount; i++)
            {
                CreateBuilding(SettlementBuildingType.Shelter, transform.position, false);
                IncrementBuildingCount(SettlementBuildingType.Shelter);
            }
            for (int i = 0; i < initialGranaryCount; i++)
            {
                CreateBuilding(SettlementBuildingType.Granary, transform.position, false);
                IncrementBuildingCount(SettlementBuildingType.Granary);
            }
            for (int i = 0; i < initialWorkshopCount; i++)
            {
                CreateBuilding(SettlementBuildingType.Workshop, transform.position, false);
                IncrementBuildingCount(SettlementBuildingType.Workshop);
            }
        }

        public bool IsPlayerInside(Vector3 playerPos)
        {
            return Vector2.Distance(playerPos, transform.position) <= buildRadius;
        }

        public void CapturePersistentState(GameLevelSnapshot snapshot)
        {
            if (snapshot == null) return;
            snapshot.settlementPassiveTimer = passiveTimer;

            for (int i = 0; i < constructedBuildings.Count; i++)
            {
                GameObject building = constructedBuildings[i];
                if (building == null) continue;

                SettlementBuildingInstance instance = building.GetComponent<SettlementBuildingInstance>();
                SettlementBuildingType type = instance != null ? instance.BuildingType : GetTypeFromName(building.name);
                int level = instance != null ? instance.UpgradeLevel : 1;

                snapshot.buildings.Add(new GameBuildingSnapshot
                {
                    buildingType = (int)type,
                    buildingLevel = Mathf.Clamp(level, 1, 2),
                    position = building.transform.position
                });
            }
        }

        public void RestorePersistentState(GameLevelSnapshot snapshot)
        {
            if (snapshot == null) return;
            if (gridMap == null) gridMap = FindAnyObjectByType<IsoGridMap>();

            for (int i = 0; i < constructedBuildings.Count; i++)
                if (constructedBuildings[i] != null)
                    Destroy(constructedBuildings[i]);

            constructedBuildings.Clear();
            shelterCount = 0;
            granaryCount = 0;
            workshopCount = 0;

            if (snapshot.buildings != null)
            {
                for (int i = 0; i < snapshot.buildings.Count; i++)
                {
                    GameBuildingSnapshot saved = snapshot.buildings[i];
                    SettlementBuildingType type = (SettlementBuildingType)Mathf.Clamp(saved.buildingType, 0, 2);
                    int level = Mathf.Clamp(saved.buildingLevel <= 0 ? 1 : saved.buildingLevel, 1, 2);
                    if (gridMap != null)
                        gridMap.SetBlocked(gridMap.WorldToCell(saved.position), true);

                    SpawnBuildingObject(type, saved.position, level);
                    IncrementBuildingCount(type);
                }
            }

            passiveTimer = snapshot.settlementPassiveTimer >= 0f
                ? snapshot.settlementPassiveTimer
                : passiveTickSeconds;
        }

        public bool HasHostilesNearby(out int hostileCount)
        {
            hostileCount = 0;
            EnemyEntity[] enemies = FindObjectsByType<EnemyEntity>();
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] != null && enemies[i].IsAlive &&
                    Vector2.Distance(enemies[i].transform.position, transform.position) <= enemyBlockRadius)
                {
                    hostileCount++;
                }
            }
            return hostileCount > 0;
        }

        public static string GetBuildingLabel(SettlementBuildingType type)
        {
            switch (type)
            {
                case SettlementBuildingType.Shelter: return "Refugio de Aldea (4 Madera, 2 Minerales)";
                case SettlementBuildingType.Granary: return "Granero de Cereales (3 Madera, 1 Mineral)";
                case SettlementBuildingType.Workshop: return "Taller Minero (3 Madera, 3 Minerales)";
                default: return "Edificio";
            }
        }

        public bool TryBuild(
            SettlementBuildingType type,
            Vector3 leaderPos,
            ResourceInventory inventory,
            out string feedback)
        {
            if (!allowBuildingConstruction)
            {
                feedback = "La aldea ya esta fundada. En este nivel debes mejorar los edificios existentes con U.";
                return false;
            }

            if (!IsPlayerInside(leaderPos))
            {
                feedback = "Lleva al superviviente al Sitio de Asentamiento para construir (tecla G para guiar)";
                return false;
            }

            int hostiles;
            if (HasHostilesNearby(out hostiles))
            {
                feedback = "Zona peligrosa: derrota a " + hostiles + " enemigo(s) cerca del asentamiento primero";
                return false;
            }

            if (inventory == null)
            {
                feedback = "Sin inventario disponible";
                return false;
            }

            int woodCost;
            int mineralCost;
            GetCost(type, out woodCost, out mineralCost);

            if (inventory.Wood < woodCost || inventory.Minerals < mineralCost)
            {
                feedback = "Faltan recursos para " + GetBuildingLabel(type);
                return false;
            }

            inventory.TryConsume(ResourceType.Wood, woodCost);
            inventory.TryConsume(ResourceType.Minerals, mineralCost);
            CreateBuilding(type, leaderPos, true);
            IncrementBuildingCount(type);

            feedback = shelterCount == 1 && BuildingsCount == 1
                ? "Asentamiento fundado! La aldea de 25 habitantes se instala aqui"
                : "Construido: " + type + " (Total edificios: " + BuildingsCount + ")";
            return true;
        }

        public bool TryUpgradeNearest(Vector3 leaderPos, ResourceInventory inventory, out string feedback)
        {
            feedback = string.Empty;
            if (!allowBuildingUpgrades)
            {
                feedback = "Las mejoras de edificios estaran disponibles en una etapa posterior.";
                return false;
            }

            if (inventory == null)
            {
                feedback = "Sin inventario disponible.";
                return false;
            }

            int hostiles;
            if (HasHostilesNearby(out hostiles))
            {
                feedback = "No podes mejorar con enemigos cerca de la aldea. Derrota a " + hostiles + " primero.";
                return false;
            }

            GameObject nearest = null;
            float nearestDistance = float.MaxValue;
            bool anyBuildingNearby = false;
            for (int i = 0; i < constructedBuildings.Count; i++)
            {
                GameObject building = constructedBuildings[i];
                if (building == null) continue;
                float distance = Vector2.Distance(leaderPos, building.transform.position);
                if (distance > upgradeRadius) continue;
                anyBuildingNearby = true;

                SettlementBuildingInstance state = building.GetComponent<SettlementBuildingInstance>();
                if (state == null || state.IsUpgraded) continue;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = building;
                }
            }

            if (nearest == null)
            {
                feedback = anyBuildingNearby
                    ? "Este edificio ya esta mejorado. Busca otro edificio pendiente."
                    : "Acercate a un edificio (radio " + upgradeRadius.ToString("0.0") + ") y presiona U para mejorarlo.";
                return false;
            }

            if (inventory.Wood < upgradeWoodCost || inventory.Minerals < upgradeMineralCost || inventory.Tools < upgradeToolsCost)
            {
                feedback = "Faltan recursos para mejorar: " + upgradeWoodCost + " Madera, " +
                    upgradeMineralCost + " Minerales y " + upgradeToolsCost + " Herramienta(s).";
                return false;
            }

            inventory.TryConsume(ResourceType.Wood, upgradeWoodCost);
            inventory.TryConsume(ResourceType.Minerals, upgradeMineralCost);
            inventory.TryConsume(ResourceType.Tools, upgradeToolsCost);

            SettlementBuildingInstance buildingState = nearest.GetComponent<SettlementBuildingInstance>();
            buildingState.SetUpgradeLevel(2);
            feedback = "Mejorado: " + GetBuildingDisplayName(buildingState.BuildingType) + " (Nivel 2).";
            return true;
        }

        private static string GetBuildingDisplayName(SettlementBuildingType type)
        {
            switch (type)
            {
                case SettlementBuildingType.Shelter: return "Refugio";
                case SettlementBuildingType.Granary: return "Granero";
                case SettlementBuildingType.Workshop: return "Taller";
                default: return "Edificio";
            }
        }

        private void CreateBuilding(SettlementBuildingType type, Vector3 nearPosition, bool useSlot, int level = 1)
        {
            Vector3 position = useSlot ? FindBuildSlot(nearPosition) : FindBuildSlot(transform.position);
            SpawnBuildingObject(type, position, level);
        }

        private void IncrementBuildingCount(SettlementBuildingType type)
        {
            switch (type)
            {
                case SettlementBuildingType.Shelter: shelterCount++; break;
                case SettlementBuildingType.Granary: granaryCount++; break;
                case SettlementBuildingType.Workshop: workshopCount++; break;
            }
        }

        private static SettlementBuildingType GetTypeFromName(string objectName)
        {
            if (objectName.IndexOf("Granary", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return SettlementBuildingType.Granary;
            if (objectName.IndexOf("Workshop", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return SettlementBuildingType.Workshop;
            return SettlementBuildingType.Shelter;
        }

        private static void GetCost(SettlementBuildingType type, out int woodCost, out int mineralCost)
        {
            switch (type)
            {
                case SettlementBuildingType.Shelter:
                    woodCost = 4; mineralCost = 2; break;
                case SettlementBuildingType.Granary:
                    woodCost = 3; mineralCost = 1; break;
                case SettlementBuildingType.Workshop:
                    woodCost = 3; mineralCost = 3; break;
                default:
                    woodCost = 3; mineralCost = 2; break;
            }
        }

        private Vector3 FindBuildSlot(Vector3 nearPos)
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();

            int index = constructedBuildings.Count;
            Vector2Int[] preferredOffsets =
            {
                new Vector2Int(-3, -1), new Vector2Int(-1, -3),
                new Vector2Int(1, -3), new Vector2Int(3, -1),
                new Vector2Int(2, 2), new Vector2Int(-2, 2)
            };
            Vector2Int offset;
            if (index < preferredOffsets.Length)
                offset = preferredOffsets[index];
            else
                offset = new Vector2Int((index % 3 - 1) * 2, ((index / 3) % 3 - 1) * 2);

            Vector2Int baseCell = gridMap != null
                ? gridMap.WorldToCell(transform.position) + offset
                : Vector2Int.zero;

            if (gridMap != null && GridSearchAlgorithms.TryFindClosestWalkableBFS(gridMap, baseCell, 4, out Vector2Int slot))
            {
                gridMap.SetBlocked(slot, true);
                return gridMap.CellToWorld(slot);
            }

            return nearPos + new Vector3(1.5f * ((index % 2 == 0) ? 1 : -1), 0.7f, 0f);
        }

        private void SpawnBuildingObject(SettlementBuildingType type, Vector3 position, int level = 1)
        {
            GameObject building = new GameObject("Edificio_" + type + "_" + (constructedBuildings.Count + 1));
            building.transform.SetParent(transform, true);
            building.transform.position = position;

            SpriteRenderer sr = building.AddComponent<SpriteRenderer>();
            sr.sprite = GetSprite(type);
            building.AddComponent<SortByY>();
            SettlementBuildingInstance instance = building.AddComponent<SettlementBuildingInstance>();
            instance.Configure(type, level);

            CircleCollider2D col = building.AddComponent<CircleCollider2D>();
            col.radius = 0.55f;
            col.offset = new Vector2(0f, 0.35f);

            constructedBuildings.Add(building);
        }

        private Sprite GetSprite(SettlementBuildingType type)
        {
            switch (type)
            {
                case SettlementBuildingType.Shelter: return shelterSprite;
                case SettlementBuildingType.Granary: return granarySprite;
                case SettlementBuildingType.Workshop: return workshopSprite;
                default: return shelterSprite;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.25f, 0.90f, 0.45f, 0.7f);
            Gizmos.DrawWireSphere(transform.position, buildRadius);
            if (allowBuildingUpgrades)
            {
                Gizmos.color = new Color(1f, 0.78f, 0.25f, 0.65f);
                Gizmos.DrawWireSphere(transform.position, upgradeRadius);
            }
        }
    }
}
