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
    /// Terreno apto para fundar el asentamiento de la aldea (25 aldeanos + lider).
    /// Requiere despejar enemigos cercanos y reunir Madera y Minerales para construir.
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

        private void Start()
        {
            gridMap = FindAnyObjectByType<IsoGridMap>();
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                leaderInventory = player.GetComponent<ResourceInventory>();
            passiveTimer = passiveTickSeconds;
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
                    leaderInventory.Add(ResourceType.Tools, 1);
                }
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

                SettlementBuildingType type = SettlementBuildingType.Shelter;
                if (building.name.IndexOf("Granary", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    type = SettlementBuildingType.Granary;
                else if (building.name.IndexOf("Workshop", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    type = SettlementBuildingType.Workshop;

                snapshot.buildings.Add(new GameBuildingSnapshot
                {
                    buildingType = (int)type,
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
                    if (gridMap != null)
                        gridMap.SetBlocked(gridMap.WorldToCell(saved.position), true);

                    SpawnBuildingObject(type, saved.position);
                    switch (type)
                    {
                        case SettlementBuildingType.Shelter: shelterCount++; break;
                        case SettlementBuildingType.Granary: granaryCount++; break;
                        case SettlementBuildingType.Workshop: workshopCount++; break;
                    }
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
            if (!IsPlayerInside(leaderPos))
            {
                feedback = "Lleva a la aldea al Sitio de Asentamiento para construir (tecla G para guiar)";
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

            Vector3 buildPos = FindBuildSlot(leaderPos);
            SpawnBuildingObject(type, buildPos);

            switch (type)
            {
                case SettlementBuildingType.Shelter: shelterCount++; break;
                case SettlementBuildingType.Granary: granaryCount++; break;
                case SettlementBuildingType.Workshop: workshopCount++; break;
            }

            feedback = shelterCount == 1 && BuildingsCount == 1
                ? "Asentamiento fundado! La aldea de 25 habitantes se instala aqui"
                : "Construido: " + type + " (Total edificios: " + BuildingsCount + ")";
            return true;
        }

        private static void GetCost(SettlementBuildingType type, out int woodCost, out int mineralCost)
        {
            switch (type)
            {
                case SettlementBuildingType.Shelter:
                    woodCost = 4;
                    mineralCost = 2;
                    break;
                case SettlementBuildingType.Granary:
                    woodCost = 3;
                    mineralCost = 1;
                    break;
                case SettlementBuildingType.Workshop:
                    woodCost = 3;
                    mineralCost = 3;
                    break;
                default:
                    woodCost = 3;
                    mineralCost = 2;
                    break;
            }
        }

        private Vector3 FindBuildSlot(Vector3 nearPos)
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();

            int index = constructedBuildings.Count;
            Vector2Int offset = new Vector2Int((index % 3 - 1) * 2, ((index / 3) % 3 - 1) * 2);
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

        private void SpawnBuildingObject(SettlementBuildingType type, Vector3 position)
        {
            GameObject building = new GameObject("Edificio_" + type + "_" + (constructedBuildings.Count + 1));
            building.transform.SetParent(transform, true);
            building.transform.position = position;

            SpriteRenderer sr = building.AddComponent<SpriteRenderer>();
            sr.sprite = GetSprite(type);
            building.AddComponent<SortByY>();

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
        }
    }
}
