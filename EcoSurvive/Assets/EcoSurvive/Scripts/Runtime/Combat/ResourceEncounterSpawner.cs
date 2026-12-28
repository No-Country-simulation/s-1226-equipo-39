using System.Collections.Generic;
using UnityEngine;
using EcoSurvive.Search;

namespace EcoSurvive.Combat
{
    /// <summary>
    /// Genera nodos de recursos a lo largo del mapa grande usando busqueda BFS sobre IsoGridMap
    /// y asigna un guardian interactivo (animal salvaje o ladron rebelde) a cada aparicion.
    /// </summary>
    public class ResourceEncounterSpawner : MonoBehaviour
    {
        [Header("Sprites de los 7 Recursos (orden de ResourceType)")]
        public Sprite[] resourceSprites = new Sprite[7];

        [Header("Sprites de Enemigos")]
        public Sprite wildAnimalSprite;
        public Sprite rebelThiefSprite;

        [Header("Reglas de Aparicion")]
        [Min(1)] public int initialEncounters = 10;
        [Min(1)] public int maxActiveEncounters = 16;
        [Min(2f)] public float spawnInterval = 6.5f;
        [Min(3)] public int minCellsFromCenter = 6;
        [Min(2f)] public float minWorldDistanceFromPlayer = 7.5f;

        private readonly List<ResourcePickup> activePickups = new List<ResourcePickup>();
        private IsoGridMap gridMap;
        private Transform playerTransform;
        private Transform pickupsParent;
        private Transform enemiesParent;
        private float spawnTimer;
        private int spawnSequence;
        private bool restoringFromSave;

        private void Start()
        {
            gridMap = FindAnyObjectByType<IsoGridMap>();
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                playerTransform = playerObj.transform;

            GameObject pickupsRoot = GameObject.Find("03 - Recursos dinamicos");
            if (pickupsRoot == null)
                pickupsRoot = new GameObject("03 - Recursos dinamicos");
            pickupsParent = pickupsRoot.transform;

            GameObject enemiesRoot = GameObject.Find("04 - Enemigos");
            if (enemiesRoot == null)
                enemiesRoot = new GameObject("04 - Enemigos");
            enemiesParent = enemiesRoot.transform;

            // Si se esta cargando una partida, GameSession reconstruira los encuentros
            // guardados. No generamos otros diez encuentros aleatorios encima.
            restoringFromSave = GameSession.Instance != null && GameSession.Instance.IsPendingRestore;
            if (restoringFromSave)
            {
                spawnTimer = spawnInterval;
                return;
            }

            // Primera oleada garantizando encuentros variados en el mapa amplio.
            for (int i = 0; i < initialEncounters; i++)
            {
                ResourceType type = ResourceCatalog.EncounterDropTypes[i % ResourceCatalog.EncounterDropTypes.Length];
                TrySpawnEncounter(type);
            }

            spawnTimer = spawnInterval;
        }

        private void Update()
        {
            if (restoringFromSave)
                return;

            CleanupCollected();

            if (activePickups.Count >= maxActiveEncounters)
                return;

            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                spawnTimer = spawnInterval;
                ResourceType nextType = ResourceCatalog.EncounterDropTypes[spawnSequence % ResourceCatalog.EncounterDropTypes.Length];
                TrySpawnEncounter(nextType);
            }
        }

        public Sprite GetResourceSprite(ResourceType type)
        {
            return GetSpriteForResource(type);
        }

        public Sprite GetEnemySprite(EnemyFaction faction)
        {
            return faction == EnemyFaction.WildAnimal ? wildAnimalSprite : rebelThiefSprite;
        }

        public void CapturePersistentState(GameLevelSnapshot snapshot)
        {
            if (snapshot == null) return;
            snapshot.hasEncounterSpawnerState = true;
            snapshot.encounterSpawnTimer = spawnTimer;
            snapshot.encounterSpawnSequence = spawnSequence;
        }

        public void RestorePersistentState(GameLevelSnapshot snapshot)
        {
            if (snapshot == null || !snapshot.hasEncounterSpawnerState)
            {
                restoringFromSave = false;
                return;
            }

            spawnTimer = Mathf.Max(0.1f, snapshot.encounterSpawnTimer);
            spawnSequence = Mathf.Max(0, snapshot.encounterSpawnSequence);
            RebuildActivePickupRegistry();
            restoringFromSave = false;
        }

        public void RegisterRestoredPickup(ResourcePickup pickup)
        {
            if (pickup == null) return;
            if (pickupsParent != null && pickup.transform.parent != pickupsParent)
                pickup.transform.SetParent(pickupsParent, true);
            if (!activePickups.Contains(pickup))
                activePickups.Add(pickup);
        }

        private void RebuildActivePickupRegistry()
        {
            activePickups.Clear();
            ResourcePickup[] allPickups = FindObjectsByType<ResourcePickup>();
            for (int i = 0; i < allPickups.Length; i++)
            {
                if (allPickups[i] != null && (pickupsParent == null || allPickups[i].transform.IsChildOf(pickupsParent)))
                    activePickups.Add(allPickups[i]);
            }
        }

        public int ActiveEncounterCount
        {
            get
            {
                CleanupCollected();
                return activePickups.Count;
            }
        }

        private void CleanupCollected()
        {
            for (int i = activePickups.Count - 1; i >= 0; i--)
            {
                if (activePickups[i] == null || activePickups[i].IsCollected)
                    activePickups.RemoveAt(i);
            }
        }

        private bool TrySpawnEncounter(ResourceType resourceType)
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();
            if (gridMap == null)
                return false;

            int range = Mathf.Max(minCellsFromCenter + 1, gridMap.halfExtent - 1);

            for (int attempt = 0; attempt < 24; attempt++)
            {
                int gx = Random.Range(-range, range + 1);
                int gy = Random.Range(-range, range + 1);
                if (Mathf.Abs(gx) < minCellsFromCenter && Mathf.Abs(gy) < minCellsFromCenter)
                    continue;

                Vector2Int cell;
                if (!GridSearchAlgorithms.TryFindClosestWalkableBFS(gridMap, new Vector2Int(gx, gy), 5, out cell))
                    continue;

                Vector3 worldPos = gridMap.CellToWorld(cell);
                if (playerTransform != null && Vector2.Distance(worldPos, playerTransform.position) < minWorldDistanceFromPlayer)
                    continue;

                if (IsNearExistingPickup(worldPos, 3.2f))
                    continue;

                SpawnEncounterAt(cell, worldPos, resourceType);
                spawnSequence++;
                return true;
            }

            return false;
        }

        private bool IsNearExistingPickup(Vector3 pos, float minDist)
        {
            float sqr = minDist * minDist;
            for (int i = 0; i < activePickups.Count; i++)
            {
                if (activePickups[i] != null && (activePickups[i].transform.position - pos).sqrMagnitude < sqr)
                    return true;
            }
            return false;
        }

        private void SpawnEncounterAt(Vector2Int cell, Vector3 worldPos, ResourceType resourceType)
        {
            Sprite resourceSprite = GetSpriteForResource(resourceType);
            int amount = resourceType == ResourceType.Materials ? Random.Range(2, 5) : Random.Range(1, 4);

            GameObject pickupObj = new GameObject(ResourceCatalog.GetDisplayName(resourceType) + "_" + (spawnSequence + 1));
            pickupObj.transform.SetParent(pickupsParent, true);
            pickupObj.transform.position = worldPos;

            SpriteRenderer sr = pickupObj.AddComponent<SpriteRenderer>();
            sr.sprite = resourceSprite;
            pickupObj.AddComponent<SortByY>();

            CircleCollider2D trigger = pickupObj.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 0.48f;
            trigger.offset = new Vector2(0f, 0.25f);

            ResourcePickup pickup = pickupObj.AddComponent<ResourcePickup>();
            pickup.resourceType = resourceType;
            pickup.amount = amount;

            EnemyFaction faction = SelectFactionForResource(resourceType);
            Vector3 guardianPos = FindGuardianPosition(cell, worldPos);
            EnemyEntity guardian = SpawnGuardian(faction, guardianPos, pickup);
            pickup.SetGuardian(guardian);

            activePickups.Add(pickup);
        }

        private EnemyFaction SelectFactionForResource(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food:
                case ResourceType.Water:
                case ResourceType.Medicine:
                    return Random.value < 0.72f ? EnemyFaction.WildAnimal : EnemyFaction.RebelThief;
                default:
                    return Random.value < 0.75f ? EnemyFaction.RebelThief : EnemyFaction.WildAnimal;
            }
        }

        private Vector3 FindGuardianPosition(Vector2Int resourceCell, Vector3 fallbackWorld)
        {
            if (gridMap == null)
                return fallbackWorld + new Vector3(0.9f, 0.2f, 0f);

            Vector2Int offset = new Vector2Int(Random.value < 0.5f ? 1 : -1, Random.value < 0.5f ? 0 : 1);
            Vector2Int guardianCell;
            if (GridSearchAlgorithms.TryFindClosestWalkableBFS(gridMap, resourceCell + offset, 3, out guardianCell))
                return gridMap.CellToWorld(guardianCell);

            return fallbackWorld + new Vector3(0.85f, 0f, 0f);
        }

        private EnemyEntity SpawnGuardian(EnemyFaction faction, Vector3 position, ResourcePickup pickup)
        {
            string label = faction == EnemyFaction.WildAnimal ? "AnimalSalvaje" : "LadronRebelde";
            GameObject enemyObj = new GameObject(label + "_" + (spawnSequence + 1));
            enemyObj.transform.SetParent(enemiesParent, true);
            enemyObj.transform.position = position;

            SpriteRenderer sr = enemyObj.AddComponent<SpriteRenderer>();
            sr.sprite = faction == EnemyFaction.WildAnimal ? wildAnimalSprite : rebelThiefSprite;
            enemyObj.AddComponent<SortByY>();

            Rigidbody2D body = enemyObj.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D col = enemyObj.AddComponent<CircleCollider2D>();
            col.radius = 0.34f;
            col.offset = new Vector2(0f, 0.25f);

            EnemyEntity enemy = enemyObj.AddComponent<EnemyEntity>();
            enemy.ConfigureFaction(faction, position, pickup);
            return enemy;
        }

        private Sprite GetSpriteForResource(ResourceType type)
        {
            int idx = (int)type;
            if (resourceSprites != null && idx >= 0 && idx < resourceSprites.Length && resourceSprites[idx] != null)
                return resourceSprites[idx];

            if (resourceSprites != null && resourceSprites.Length > 0)
                return resourceSprites[0];

            return null;
        }
    }
}
