using System.Collections.Generic;
using UnityEngine;
using EcoSurvive.Building;
using EcoSurvive.Combat;
using EcoSurvive.Search;

namespace EcoSurvive.Population
{
    /// <summary>
    /// Administra a los 25 aldeanos de la aldea guiados por el personaje principal (lider).
    /// </summary>
    public class VillageManager : MonoBehaviour
    {
        [Header("Poblacion")]
        [Min(1)] public int villagerCount = 25;
        public Sprite villagerSprite;

        private readonly List<VillagerAgent> villagers = new List<VillagerAgent>();
        private EnemyEntity[] cachedEnemies = new EnemyEntity[0];
        private float enemyScanTimer;

        public IReadOnlyList<VillagerAgent> Villagers { get { return villagers; } }
        public EnemyEntity[] CachedEnemies { get { return cachedEnemies; } }
        public int VillagerCount { get { return villagers.Count; } }
        public int TotalPopulationWithLeader { get { return villagers.Count + 1; } }

        private void Start()
        {
            SpawnVillagePopulation();
        }

        private void Update()
        {
            enemyScanTimer -= Time.deltaTime;
            if (enemyScanTimer <= 0f)
            {
                enemyScanTimer = 0.4f;
                cachedEnemies = FindObjectsByType<EnemyEntity>();
            }
        }

        public int CountSettledVillagers()
        {
            int count = 0;
            for (int i = 0; i < villagers.Count; i++)
            {
                if (villagers[i] != null && villagers[i].HasReachedSettlement)
                    count++;
            }
            return count;
        }

        public int CountThreatenedVillagers()
        {
            int count = 0;
            for (int i = 0; i < villagers.Count; i++)
            {
                if (villagers[i] != null && villagers[i].IsThreatened)
                    count++;
            }
            return count;
        }

        private void SpawnVillagePopulation()
        {
            GameObject leaderObj = GameObject.FindGameObjectWithTag("Player");
            Transform leader = leaderObj != null ? leaderObj.transform : null;
            IsoGridMap map = FindAnyObjectByType<IsoGridMap>();
            SettlementSite site = FindAnyObjectByType<SettlementSite>();

            Transform container = new GameObject("05 - Aldea (25 Habitantes)").transform;
            VillagerRole[] roles =
            {
                VillagerRole.Builder,
                VillagerRole.Lumberjack,
                VillagerRole.Miner,
                VillagerRole.Farmer,
                VillagerRole.Scout
            };

            for (int i = 0; i < villagerCount; i++)
            {
                Vector3 spawnPos = FindSpawnPosition(i, leader, map);
                GameObject obj = new GameObject("Aldeano_" + (i + 1).ToString("00"));
                obj.transform.SetParent(container, true);
                obj.transform.position = spawnPos;

                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.sprite = villagerSprite;
                obj.AddComponent<SortByY>();

                VillagerAgent agent = obj.AddComponent<VillagerAgent>();
                agent.Initialize(i, roles[i % roles.Length], leader, site, map, this);
                villagers.Add(agent);
            }
        }

        private Vector3 FindSpawnPosition(int index, Transform leader, IsoGridMap map)
        {
            Vector3 origin = leader != null ? leader.position : Vector3.zero;
            float angle = (index / (float)Mathf.Max(1, villagerCount)) * Mathf.PI * 2f;
            float radius = 1.6f + (index % 3) * 0.9f;
            Vector3 rough = origin + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.65f, 0f);

            if (map != null)
            {
                Vector2Int candidate = map.WorldToCell(rough);
                if (GridSearchAlgorithms.TryFindClosestWalkableBFS(map, candidate, 4, out Vector2Int walkable))
                    return map.CellToWorld(walkable);
            }

            return rough;
        }
    }
}
