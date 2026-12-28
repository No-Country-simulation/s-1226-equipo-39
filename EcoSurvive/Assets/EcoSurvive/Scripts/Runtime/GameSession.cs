using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using EcoSurvive.Building;
using EcoSurvive.Combat;
using EcoSurvive.Population;
using EcoSurvive.Resources;

namespace EcoSurvive
{
    [Serializable]
    public class GameSessionData
    {
        public int saveVersion = GameSession.CurrentSaveVersion;
        public string playerName = "Superviviente";
        public string villageName = "Nueva aldea";
        public string avatarId = GameSession.DefaultAvatarId;
        public int currentLevel = 1;
        public string createdAtUtc;
        public string savedAtUtc;
        public string applicationVersion;
        public GameResourceSnapshot resources = new GameResourceSnapshot();

        // JsonUtility no conserva referencias null de clases serializables.
        // Este marcador indica explícitamente si levelState contiene una captura real.
        public int levelStateFormatVersion;
        public bool hasLevelState;
        public GameLevelSnapshot levelState = new GameLevelSnapshot();

        public List<int> completedLevels = new List<int>();
    }

    [Serializable]
    public class GameResourceSnapshot
    {
        public int water;
        public int food;
        public int materials;
        public int energy;
        public int tools;
        public int medicine;
        public int fuel;
        public int wood;
        public int minerals;
        public int cereals;

        public void CopyFrom(ResourceInventory inventory)
        {
            if (inventory == null) return;
            water = inventory.Water;
            food = inventory.Food;
            materials = inventory.Materials;
            energy = inventory.Energy;
            tools = inventory.Tools;
            medicine = inventory.Medicine;
            fuel = inventory.Fuel;
            wood = inventory.Wood;
            minerals = inventory.Minerals;
            cereals = inventory.Cereals;
        }
    }

    [Serializable]
    public class GameLevelSnapshot
    {
        public int levelNumber = 1;
        public bool hasPlayerPosition;
        public Vector3 playerPosition;
        public Vector2 playerFacing = Vector2.right;
        public int playerHealth = 100;
        public int enemiesDefeated;
        public float cameraOrthographicSize = -1f;
        public float defenseRemaining = -1f;
        public float waveTimer = -1f;
        public float settlementPassiveTimer = -1f;
        public bool hasEncounterSpawnerState;
        public float encounterSpawnTimer;
        public int encounterSpawnSequence;
        public int levelFiveEnemiesKilled;
        public float levelFiveSpawnTimer = -1f;
        public int levelFiveSpawnSequence;
        public List<GameHarvestNodeSnapshot> harvestNodes = new List<GameHarvestNodeSnapshot>();
        public List<GamePickupSnapshot> pickups = new List<GamePickupSnapshot>();
        public List<string> collectedPickupIds = new List<string>();
        public List<GameEnemySnapshot> enemies = new List<GameEnemySnapshot>();
        public List<string> defeatedEnemyIds = new List<string>();
        public List<GameBuildingSnapshot> buildings = new List<GameBuildingSnapshot>();
        public List<GameTransformSnapshot> villagers = new List<GameTransformSnapshot>();
    }

    [Serializable]
    public class GameHarvestNodeSnapshot
    {
        public string persistentId;
        public int remainingCharges;
        public bool depleted;
        public float respawnTimer;
    }

    [Serializable]
    public class GamePickupSnapshot
    {
        public string persistentId;
        public string objectName;
        public int resourceType;
        public int amount;
        public Vector3 position;
        public string guardianId;
        public bool isDynamicEncounter;
    }

    [Serializable]
    public class GameEnemySnapshot
    {
        public string persistentId;
        public string objectName;
        public int faction;
        public Vector3 position;
        public Vector3 anchorPosition;
        public int currentHealth;
        public int maxHealth;
        public int attackDamage;
        public float moveSpeed;
        public float aggroRadius;
        public float attackRange;
        public float attackCooldown;
        public float leashRadius;
        public float attackTimer;
        public int bonusDropType;
        public int bonusDropAmount;
    }

    [Serializable]
    public class GameBuildingSnapshot
    {
        public int buildingType;
        // Nivel 1 = edificio original; nivel 2 = edificio mejorado.
        // El valor 1 conserva compatibilidad con partidas anteriores.
        public int buildingLevel = 1;
        public Vector3 position;
    }

    [Serializable]
    public class GameTransformSnapshot
    {
        public string persistentId;
        public Vector3 position;
        public bool flipX;
    }

    /// <summary>
    /// Mantiene la sesión entre escenas y gestiona el guardado JSON portable.
    /// El archivo se almacena en Application.persistentDataPath/Saves.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public const int CurrentSaveVersion = 1;
        public const string DefaultAvatarId = "survivor_default";
        public const string SaveFileName = "EcoSurvive_Save.json";

        public static GameSession Instance { get; private set; }

        [SerializeField] private GameSessionData data = new GameSessionData();
        public GameSessionData Data { get { return data; } }
        public bool IsPendingRestore { get { return pendingRestore; } }
        public static string SaveDirectoryPath { get { return Path.Combine(Application.persistentDataPath, "Saves"); } }
        public static string SaveFilePath { get { return Path.Combine(SaveDirectoryPath, SaveFileName); } }

        private readonly HashSet<string> collectedPickupIds = new HashSet<string>();
        private readonly HashSet<string> defeatedEnemyIds = new HashSet<string>();
        private ResourceInventory subscribedInventory;
        private bool pendingRestore;
        private bool gameplaySceneActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (data == null) data = new GameSessionData();
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeInventory();
            Instance = null;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && gameplaySceneActive)
            {
                string ignored;
                SaveCurrentGame(out ignored);
            }
        }

        private void OnApplicationQuit()
        {
            if (gameplaySceneActive)
            {
                string ignored;
                SaveCurrentGame(out ignored);
            }
        }

        public static GameSession BeginNewGame(string playerName, string villageName, string avatarId)
        {
            GameSession session = Instance;
            if (session == null)
            {
                GameObject sessionObject = new GameObject("GameSession");
                session = sessionObject.AddComponent<GameSession>();
            }

            DeleteSaveFile();
            session.data = new GameSessionData
            {
                saveVersion = CurrentSaveVersion,
                playerName = string.IsNullOrWhiteSpace(playerName) ? "Superviviente" : playerName.Trim(),
                villageName = string.IsNullOrWhiteSpace(villageName) ? "Nueva aldea" : villageName.Trim(),
                avatarId = string.IsNullOrWhiteSpace(avatarId) ? DefaultAvatarId : avatarId,
                currentLevel = 1,
                createdAtUtc = DateTime.UtcNow.ToString("o"),
                savedAtUtc = string.Empty,
                applicationVersion = Application.version,
                resources = new GameResourceSnapshot(),
                levelStateFormatVersion = 1,
                hasLevelState = false,
                levelState = new GameLevelSnapshot { levelNumber = 1 },
                completedLevels = new List<int>()
            };

            session.collectedPickupIds.Clear();
            session.defeatedEnemyIds.Clear();
            session.pendingRestore = false;
            session.gameplaySceneActive = false;
            session.UnsubscribeInventory();
            return session;
        }

        public static bool HasValidSaveFile()
        {
            GameSessionData loaded;
            string error;
            return TryReadSaveFile(out loaded, out error);
        }

        public static bool TryLoadSavedGame(out GameSession session, out string error)
        {
            session = null;
            GameSessionData loaded;
            if (!TryReadSaveFile(out loaded, out error))
                return false;

            session = Instance;
            if (session == null)
            {
                GameObject sessionObject = new GameObject("GameSession");
                session = sessionObject.AddComponent<GameSession>();
            }

            session.data = loaded;
            session.collectedPickupIds.Clear();
            session.defeatedEnemyIds.Clear();
            if (loaded.hasLevelState && loaded.levelState != null)
            {
                if (loaded.levelState.collectedPickupIds != null)
                {
                    for (int i = 0; i < loaded.levelState.collectedPickupIds.Count; i++)
                        if (!string.IsNullOrEmpty(loaded.levelState.collectedPickupIds[i]))
                            session.collectedPickupIds.Add(loaded.levelState.collectedPickupIds[i]);
                }

                if (loaded.levelState.defeatedEnemyIds != null)
                {
                    for (int i = 0; i < loaded.levelState.defeatedEnemyIds.Count; i++)
                        if (!string.IsNullOrEmpty(loaded.levelState.defeatedEnemyIds[i]))
                            session.defeatedEnemyIds.Add(loaded.levelState.defeatedEnemyIds[i]);
                }
            }

            session.pendingRestore = true;
            error = string.Empty;
            return true;
        }

        private static bool TryReadSaveFile(out GameSessionData loaded, out string error)
        {
            if (TryReadAndValidateSaveFile(SaveFilePath, out loaded, out error))
                return true;

            string primaryError = error;
            string backupPath = SaveFilePath + ".bak";
            if (File.Exists(backupPath))
            {
                string backupError;
                if (TryReadAndValidateSaveFile(backupPath, out loaded, out backupError))
                {
                    Debug.LogWarning("EcoSurvive: el guardado principal no supero la lectura/validacion (" +
                        primaryError + "); se recupero la copia .bak.");
                    error = string.Empty;
                    return true;
                }

                error = primaryError + " La copia de seguridad tampoco pudo leerse: " + backupError;
            }

            loaded = null;
            return false;
        }

        private static bool TryReadAndValidateSaveFile(string path, out GameSessionData loaded, out string error)
        {
            loaded = null;
            error = string.Empty;

            try
            {
                if (!File.Exists(path))
                {
                    error = "No existe el archivo de partida guardada.";
                    return false;
                }

                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    error = "El archivo de guardado esta vacio.";
                    return false;
                }

                loaded = JsonUtility.FromJson<GameSessionData>(json);
                if (loaded == null)
                {
                    error = "Unity no pudo leer los datos del archivo de guardado.";
                    return false;
                }

                if (loaded.saveVersion != CurrentSaveVersion)
                {
                    error = "La version del guardado no es compatible con esta version del juego.";
                    loaded = null;
                    return false;
                }

                if (loaded.currentLevel < 1 || loaded.currentLevel > 5)
                {
                    error = "El archivo contiene un nivel no valido.";
                    loaded = null;
                    return false;
                }

                if (loaded.resources == null)
                    loaded.resources = new GameResourceSnapshot();
                if (loaded.completedLevels == null)
                    loaded.completedLevels = new List<int>();

                // Compatibilidad con los guardados anteriores al marcador explicito.
                // En esos archivos, Unity puede haber convertido levelState=null en un
                // objeto vacio cuyo levelNumber queda en su valor predeterminado (1).
                if (loaded.levelStateFormatVersion < 1)
                {
                    loaded.hasLevelState = loaded.levelState != null &&
                                           loaded.levelState.levelNumber == loaded.currentLevel;
                    loaded.levelStateFormatVersion = 1;
                }

                if (loaded.hasLevelState)
                {
                    if (loaded.levelState == null || loaded.levelState.levelNumber != loaded.currentLevel)
                    {
                        error = "El nivel activo no coincide con el estado guardado.";
                        loaded = null;
                        return false;
                    }

                    if (loaded.levelState.harvestNodes == null) loaded.levelState.harvestNodes = new List<GameHarvestNodeSnapshot>();
                    if (loaded.levelState.pickups == null) loaded.levelState.pickups = new List<GamePickupSnapshot>();
                    if (loaded.levelState.collectedPickupIds == null) loaded.levelState.collectedPickupIds = new List<string>();
                    if (loaded.levelState.enemies == null) loaded.levelState.enemies = new List<GameEnemySnapshot>();
                    if (loaded.levelState.defeatedEnemyIds == null) loaded.levelState.defeatedEnemyIds = new List<string>();
                    if (loaded.levelState.buildings == null) loaded.levelState.buildings = new List<GameBuildingSnapshot>();
                    if (loaded.levelState.villagers == null) loaded.levelState.villagers = new List<GameTransformSnapshot>();
                }
                else
                {
                    // Guardado de progreso posterior a completar un nivel: no se restaura
                    // el mapa anterior, se inicia el siguiente nivel con los recursos.
                    // Mantenemos un objeto placeholder para no depender de null en JsonUtility.
                    if (loaded.levelState == null)
                        loaded.levelState = new GameLevelSnapshot();
                    loaded.levelState.levelNumber = loaded.currentLevel;
                }

                error = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                loaded = null;
                error = "No se pudo leer la partida: " + ex.Message;
                return false;
            }
        }

        public bool SaveCurrentGame(out string error)
        {
            error = string.Empty;
            int levelNumber;
            if (!TryGetLevelNumber(SceneManager.GetActiveScene().name, out levelNumber))
            {
                error = "Solo se puede guardar una partida desde un nivel jugable.";
                return false;
            }

            CaptureCurrentResources();
            GameLevelSnapshot snapshot = new GameLevelSnapshot();
            snapshot.levelNumber = levelNumber;

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                snapshot.hasPlayerPosition = true;
                snapshot.playerPosition = playerObject.transform.position;

                IsoPlayerController playerController = playerObject.GetComponent<IsoPlayerController>();
                if (playerController != null)
                    snapshot.playerFacing = playerController.FacingDirection;

                PlayerCombat combat = playerObject.GetComponent<PlayerCombat>();
                if (combat != null)
                {
                    snapshot.playerHealth = combat.CurrentHealth;
                    snapshot.enemiesDefeated = combat.EnemiesDefeated;
                }
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.orthographic)
                snapshot.cameraOrthographicSize = mainCamera.orthographicSize;

            LevelObjectiveController objective = FindAnyObjectByType<LevelObjectiveController>();
            if (objective != null)
                objective.CapturePersistentState(snapshot);

            Combat.ResourceEncounterSpawner encounterSpawner = FindAnyObjectByType<Combat.ResourceEncounterSpawner>();
            if (encounterSpawner != null)
                encounterSpawner.CapturePersistentState(snapshot);

            HarvestableNode[] nodes = FindObjectsByType<HarvestableNode>();
            for (int i = 0; i < nodes.Length; i++)
                if (nodes[i] != null)
                    snapshot.harvestNodes.Add(nodes[i].CapturePersistentState());

            ResourcePickup[] pickups = FindObjectsByType<ResourcePickup>();
            for (int i = 0; i < pickups.Length; i++)
                if (pickups[i] != null && !pickups[i].IsCollected)
                    snapshot.pickups.Add(pickups[i].CapturePersistentState());

            EnemyEntity[] enemies = FindObjectsByType<EnemyEntity>();
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i] != null && enemies[i].IsAlive)
                    snapshot.enemies.Add(enemies[i].CapturePersistentState());

            SettlementSite settlement = FindAnyObjectByType<SettlementSite>();
            if (settlement != null)
                settlement.CapturePersistentState(snapshot);

            VillagerAgent[] villagers = FindObjectsByType<VillagerAgent>();
            for (int i = 0; i < villagers.Length; i++)
            {
                if (villagers[i] == null) continue;
                GameTransformSnapshot villager = new GameTransformSnapshot
                {
                    persistentId = GetPersistentObjectId(villagers[i].transform),
                    position = villagers[i].transform.position,
                    flipX = villagers[i].GetComponent<SpriteRenderer>() != null && villagers[i].GetComponent<SpriteRenderer>().flipX
                };
                snapshot.villagers.Add(villager);
            }

            snapshot.collectedPickupIds = new List<string>(collectedPickupIds);
            snapshot.defeatedEnemyIds = new List<string>(defeatedEnemyIds);

            data.currentLevel = levelNumber;
            data.levelStateFormatVersion = 1;
            data.hasLevelState = true;
            data.levelState = snapshot;
            return WriteSaveFile(out error);
        }

        public void MarkLevelCompletedAndAdvance(int completedLevel)
        {
            CaptureCurrentResources();
            if (data.completedLevels == null)
                data.completedLevels = new List<int>();
            if (!data.completedLevels.Contains(completedLevel))
                data.completedLevels.Add(completedLevel);

            data.currentLevel = completedLevel >= 5 ? 5 : Mathf.Clamp(completedLevel + 1, 1, 5);
            data.levelStateFormatVersion = 1;
            data.hasLevelState = false;
            data.levelState = new GameLevelSnapshot { levelNumber = data.currentLevel };
            collectedPickupIds.Clear();
            defeatedEnemyIds.Clear();
        }

        public bool SaveProgressOnly(out string error)
        {
            data.savedAtUtc = DateTime.UtcNow.ToString("o");
            data.applicationVersion = Application.version;
            return WriteSaveFile(out error);
        }

        private bool WriteSaveFile(out string error)
        {
            error = string.Empty;
            try
            {
                data.saveVersion = CurrentSaveVersion;
                data.savedAtUtc = DateTime.UtcNow.ToString("o");
                data.applicationVersion = Application.version;
                if (data.resources == null)
                    data.resources = new GameResourceSnapshot();
                if (data.levelState == null)
                    data.levelState = new GameLevelSnapshot { levelNumber = data.currentLevel };
                data.levelStateFormatVersion = 1;

                Directory.CreateDirectory(SaveDirectoryPath);
                string temporaryPath = SaveFilePath + ".tmp";
                string backupPath = SaveFilePath + ".bak";
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(temporaryPath, json);

                if (File.Exists(SaveFilePath))
                {
                    try
                    {
                        File.Replace(temporaryPath, SaveFilePath, backupPath);
                    }
                    catch
                    {
                        File.Copy(SaveFilePath, backupPath, true);
                        File.Delete(SaveFilePath);
                        File.Move(temporaryPath, SaveFilePath);
                    }
                }
                else
                {
                    File.Move(temporaryPath, SaveFilePath);
                }

                Debug.Log("EcoSurvive: partida guardada correctamente en: " + SaveFilePath);
                return true;
            }
            catch (Exception ex)
            {
                error = "No se pudo guardar la partida: " + ex.Message;
                Debug.LogError("EcoSurvive: " + error);
                return false;
            }
        }

        private void CaptureCurrentResources()
        {
            if (data == null) data = new GameSessionData();
            if (data.resources == null) data.resources = new GameResourceSnapshot();

            ResourceInventory inventory = subscribedInventory;
            if (inventory == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                    inventory = player.GetComponent<ResourceInventory>();
            }

            if (inventory != null)
                data.resources.CopyFrom(inventory);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            int levelNumber;
            if (TryGetLevelNumber(scene.name, out levelNumber))
            {
                data.currentLevel = levelNumber;
                gameplaySceneActive = true;
                if (pendingRestore && data.hasLevelState && data.levelState != null && data.levelState.levelNumber == levelNumber)
                {
                    StartCoroutine(RestoreAfterSceneSetup(data.levelState));
                }
                else
                {
                    // Un guardado posterior a completar un nivel tiene hasLevelState=false:
                    // se carga el siguiente nivel desde cero, pero se conservan los recursos.
                    pendingRestore = false;
                    StartCoroutine(SubscribeAfterSceneSetup());
                }
            }
            else
            {
                gameplaySceneActive = false;
                UnsubscribeInventory();
            }
        }

        private IEnumerator SubscribeAfterSceneSetup()
        {
            yield return null;

            // Los inventarios son componentes de cada escena y Awake() los reinicia.
            // Reaplicamos el total de la sesion al entrar a cualquier nivel nuevo.
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                ResourceInventory inventory = player.GetComponent<ResourceInventory>();
                if (inventory != null)
                    inventory.RestoreFromSnapshot(data.resources);
            }

            SubscribeToActivePlayerInventory();
        }

        private IEnumerator RestoreAfterSceneSetup(GameLevelSnapshot snapshot)
        {
            // Los Start() de los sistemas del nivel crean aldeanos, vinculan la
            // camara, el inventario, los nodos y el asentamiento. Restauramos despues.
            yield return null;
            yield return null;

            RestoreLevelSnapshot(snapshot);
            pendingRestore = false;
            SubscribeToActivePlayerInventory();
            Debug.Log("EcoSurvive: se restauro la partida del nivel " + data.currentLevel + ".");
        }

        private void RestoreLevelSnapshot(GameLevelSnapshot snapshot)
        {
            if (snapshot == null) return;

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                ResourceInventory inventory = playerObject.GetComponent<ResourceInventory>();
                if (inventory != null)
                    inventory.RestoreFromSnapshot(data.resources);

                if (snapshot.hasPlayerPosition)
                {
                    playerObject.transform.position = snapshot.playerPosition;
                    Rigidbody2D body = playerObject.GetComponent<Rigidbody2D>();
                    if (body != null)
                    {
                        body.position = snapshot.playerPosition;
                        body.linearVelocity = Vector2.zero;
                    }
                }

                IsoPlayerController controller = playerObject.GetComponent<IsoPlayerController>();
                if (controller != null)
                    controller.RestoreFacingDirection(snapshot.playerFacing);

                PlayerCombat combat = playerObject.GetComponent<PlayerCombat>();
                if (combat != null)
                    combat.RestorePersistentState(snapshot.playerHealth, snapshot.enemiesDefeated);
            }
            else
            {
                ResourceInventory inventory = FindAnyObjectByType<ResourceInventory>();
                if (inventory != null)
                    inventory.RestoreFromSnapshot(data.resources);
            }

            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.orthographic && snapshot.cameraOrthographicSize > 0f)
            {
                CameraFollow2D follow = mainCamera.GetComponent<CameraFollow2D>();
                if (follow != null)
                    follow.SetZoom(snapshot.cameraOrthographicSize);
                else
                    mainCamera.orthographicSize = snapshot.cameraOrthographicSize;
            }

            HarvestableNode[] nodes = FindObjectsByType<HarvestableNode>();
            Dictionary<string, GameHarvestNodeSnapshot> nodeStates = new Dictionary<string, GameHarvestNodeSnapshot>();
            for (int i = 0; i < snapshot.harvestNodes.Count; i++)
                if (!string.IsNullOrEmpty(snapshot.harvestNodes[i].persistentId))
                    nodeStates[snapshot.harvestNodes[i].persistentId] = snapshot.harvestNodes[i];
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] == null) continue;
                GameHarvestNodeSnapshot nodeState;
                if (nodeStates.TryGetValue(nodes[i].PersistentId, out nodeState))
                    nodes[i].RestorePersistentState(nodeState);
            }

            LevelObjectiveController objective = FindAnyObjectByType<LevelObjectiveController>();
            if (objective != null)
            {
                objective.RestorePersistentState(snapshot);
                objective.RestoreSavedEnemies(snapshot, defeatedEnemyIds);
            }

            SettlementSite settlement = FindAnyObjectByType<SettlementSite>();
            if (settlement != null)
                settlement.RestorePersistentState(snapshot);

            RestoreCollectedPickupsAndWorldPickups(snapshot, objective);
            RestoreVillagers(snapshot);

            Combat.ResourceEncounterSpawner encounterSpawner = FindAnyObjectByType<Combat.ResourceEncounterSpawner>();
            if (encounterSpawner != null)
                encounterSpawner.RestorePersistentState(snapshot);
        }

        private void RestoreCollectedPickupsAndWorldPickups(GameLevelSnapshot snapshot, LevelObjectiveController objective)
        {
            ResourcePickup[] existingPickups = FindObjectsByType<ResourcePickup>();
            Dictionary<string, ResourcePickup> byId = new Dictionary<string, ResourcePickup>();
            for (int i = 0; i < existingPickups.Length; i++)
            {
                ResourcePickup pickup = existingPickups[i];
                if (pickup == null) continue;
                string id = pickup.PersistentId;
                if (collectedPickupIds.Contains(id))
                {
                    Destroy(pickup.gameObject);
                    continue;
                }
                byId[id] = pickup;
            }

            Dictionary<string, EnemyEntity> enemies = new Dictionary<string, EnemyEntity>();
            EnemyEntity[] allEnemies = FindObjectsByType<EnemyEntity>();
            for (int i = 0; i < allEnemies.Length; i++)
                if (allEnemies[i] != null)
                    enemies[allEnemies[i].PersistentId] = allEnemies[i];

            for (int i = 0; i < snapshot.pickups.Count; i++)
            {
                GamePickupSnapshot pickupState = snapshot.pickups[i];
                if (string.IsNullOrEmpty(pickupState.persistentId) || collectedPickupIds.Contains(pickupState.persistentId))
                    continue;

                ResourcePickup pickup;
                if (!byId.TryGetValue(pickupState.persistentId, out pickup) || pickup == null)
                {
                    pickup = objective != null ? objective.CreatePickupFromSnapshot(pickupState) : null;
                    if (pickup == null) continue;
                    pickup.SetPersistentId(pickupState.persistentId);
                }

                pickup.RestorePersistentState(pickupState);
                Combat.ResourceEncounterSpawner encounterSpawner = FindAnyObjectByType<Combat.ResourceEncounterSpawner>();
                if (encounterSpawner != null && pickupState.isDynamicEncounter)
                    encounterSpawner.RegisterRestoredPickup(pickup);
                if (!string.IsNullOrEmpty(pickupState.guardianId))
                {
                    EnemyEntity guardian;
                    pickup.SetGuardian(enemies.TryGetValue(pickupState.guardianId, out guardian) ? guardian : null);
                    if (guardian != null)
                        guardian.SetGuardedPickup(pickup);
                }
            }
        }

        private void RestoreVillagers(GameLevelSnapshot snapshot)
        {
            VillagerAgent[] villagers = FindObjectsByType<VillagerAgent>();
            Dictionary<string, GameTransformSnapshot> states = new Dictionary<string, GameTransformSnapshot>();
            for (int i = 0; i < snapshot.villagers.Count; i++)
                if (!string.IsNullOrEmpty(snapshot.villagers[i].persistentId))
                    states[snapshot.villagers[i].persistentId] = snapshot.villagers[i];

            for (int i = 0; i < villagers.Length; i++)
            {
                if (villagers[i] == null) continue;
                GameTransformSnapshot state;
                if (!states.TryGetValue(GetPersistentObjectId(villagers[i].transform), out state))
                    continue;

                villagers[i].transform.position = state.position;
                SpriteRenderer renderer = villagers[i].GetComponent<SpriteRenderer>();
                if (renderer != null) renderer.flipX = state.flipX;
            }
        }

        private void SubscribeToActivePlayerInventory()
        {
            UnsubscribeInventory();
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) return;
            subscribedInventory = player.GetComponent<ResourceInventory>();
            if (subscribedInventory == null) return;
            subscribedInventory.Changed += HandleInventoryChanged;
            CaptureCurrentResources();
        }

        private void HandleInventoryChanged()
        {
            CaptureCurrentResources();
        }

        private void UnsubscribeInventory()
        {
            if (subscribedInventory != null)
                subscribedInventory.Changed -= HandleInventoryChanged;
            subscribedInventory = null;
        }

        public static void RegisterCollectedPickup(string persistentId)
        {
            if (Instance == null || string.IsNullOrEmpty(persistentId)) return;
            Instance.collectedPickupIds.Add(persistentId);
        }

        public static void RegisterEnemyDefeated(string persistentId)
        {
            if (Instance == null || string.IsNullOrEmpty(persistentId)) return;
            Instance.defeatedEnemyIds.Add(persistentId);
        }

        public static string GetPersistentObjectId(Transform target)
        {
            if (target == null) return string.Empty;
            List<string> segments = new List<string>();
            Transform current = target;
            while (current != null)
            {
                // Los nombres del recorrido son estables aunque otros objetos hermanos
                // se destruyan durante la partida y cambien los siblingIndex.
                segments.Add(current.name);
                current = current.parent;
            }
            segments.Reverse();
            return target.gameObject.scene.name + "/" + string.Join("/", segments.ToArray());
        }

        private static bool TryGetLevelNumber(string sceneName, out int levelNumber)
        {
            levelNumber = 0;
            const string prefix = "Level_";
            if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith(prefix, StringComparison.Ordinal))
                return false;
            return int.TryParse(sceneName.Substring(prefix.Length), out levelNumber) && levelNumber >= 1 && levelNumber <= 5;
        }

        public static void DeleteSaveFile()
        {
            try
            {
                if (File.Exists(SaveFilePath)) File.Delete(SaveFilePath);
                if (File.Exists(SaveFilePath + ".tmp")) File.Delete(SaveFilePath + ".tmp");
                if (File.Exists(SaveFilePath + ".bak")) File.Delete(SaveFilePath + ".bak");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("EcoSurvive: no se pudo eliminar el guardado anterior: " + ex.Message);
            }
        }
    }
}
