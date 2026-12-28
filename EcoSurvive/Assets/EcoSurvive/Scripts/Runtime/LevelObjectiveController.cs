using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using EcoSurvive.Building;
using EcoSurvive.Combat;
using EcoSurvive.Search;

namespace EcoSurvive
{
    /// <summary>
    /// Objetivos provisionales de los cuatro niveles descritos en Niveles.txt.
    /// Nivel 1: 5 Madera + 5 Minerales y regresar al edificio.
    /// Nivel 2: reunir 10 Alimentos obtenidos de animales.
    /// Nivel 3: defender el asentamiento durante 3 minutos.
    /// Nivel 4: escenario de pruebas para el sistema de construcción.
    /// La pausa global de cada nivel se gestiona desde este componente (tecla P).
    /// </summary>
    public class LevelObjectiveController : MonoBehaviour
    {
        [Header("Nivel")]
        [Range(1, 4)] public int levelNumber = 1;
        public Transform player;
        public Transform settlement;
        public ResourceInventory inventory;
        public PlayerCombat playerCombat;
        public SettlementSite settlementSite;

        [Header("Objetivo de recoleccion")]
        [Min(1)] public int requiredWood = 5;
        [Min(1)] public int requiredMinerals = 5;
        [Min(1)] public int requiredFood = 10;
        [Min(0.5f)] public float returnRadius = 3.2f;

        [Header("Defensa del asentamiento")]
        [Min(10f)] public float defenseDurationSeconds = 180f;
        [Min(4f)] public float defenseRadius = 9f;
        [Min(8f)] public float defenseWaveInterval = 26f;
        [Min(1)] public int enemiesPerWave = 2;
        [Min(1)] public int maxActiveDefenseEnemies = 5;
        public Sprite wildAnimalSprite;
        public Sprite rebelThiefSprite;
        public Sprite foodSprite;

        private float defenseRemaining;
        private float waveTimer;
        private bool completed;
        private bool isPaused;
        private bool showMenuConfirmation;
        private bool showCompletionMenuConfirmation;
        private string saveFeedback;
        private bool playerInputStatesCached;
        private bool playerControllerWasEnabled;
        private bool playerCombatWasEnabled;
        private IsoGridMap gridMap;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle smallStyle;

        public bool IsCompleted { get { return completed; } }
        public int LevelNumber { get { return levelNumber; } }
        public string HudTitle { get { return "ECOSURVIVE | NIVEL " + levelNumber; } }
        public int BuildingsConstructed { get { return settlementSite != null ? settlementSite.BuildingsCount : 0; } }

        public void CapturePersistentState(GameLevelSnapshot snapshot)
        {
            if (snapshot == null) return;
            snapshot.levelNumber = levelNumber;
            snapshot.defenseRemaining = defenseRemaining;
            snapshot.waveTimer = waveTimer;
        }

        public void RestorePersistentState(GameLevelSnapshot snapshot)
        {
            if (snapshot == null || snapshot.levelNumber != levelNumber) return;
            if (snapshot.defenseRemaining >= 0f)
                defenseRemaining = Mathf.Clamp(snapshot.defenseRemaining, 0f, defenseDurationSeconds);
            if (snapshot.waveTimer >= 0f)
                waveTimer = Mathf.Max(0f, snapshot.waveTimer);

            completed = false;
            isPaused = false;
            showMenuConfirmation = false;
            showCompletionMenuConfirmation = false;
            saveFeedback = string.Empty;
            Time.timeScale = 1f;
        }

        public void RestoreSavedEnemies(GameLevelSnapshot snapshot, HashSet<string> defeatedIds)
        {
            if (snapshot == null) return;
            if (defeatedIds == null) defeatedIds = new HashSet<string>();

            EnemyEntity[] currentEnemies = FindObjectsByType<EnemyEntity>();
            Dictionary<string, EnemyEntity> currentById = new Dictionary<string, EnemyEntity>();
            for (int i = 0; i < currentEnemies.Length; i++)
            {
                EnemyEntity enemy = currentEnemies[i];
                if (enemy == null) continue;
                string id = enemy.PersistentId;
                if (defeatedIds.Contains(id))
                {
                    enemy.RemoveForRestoredDefeat();
                    continue;
                }
                currentById[id] = enemy;
            }

            if (snapshot.enemies == null) return;
            for (int i = 0; i < snapshot.enemies.Count; i++)
            {
                GameEnemySnapshot saved = snapshot.enemies[i];
                if (saved == null || string.IsNullOrEmpty(saved.persistentId) || defeatedIds.Contains(saved.persistentId))
                    continue;

                EnemyEntity existing;
                if (currentById.TryGetValue(saved.persistentId, out existing) && existing != null)
                {
                    existing.RestorePersistentState(saved);
                }
                else
                {
                    SpawnEnemyFromSnapshot(saved);
                }
            }
        }

        public ResourcePickup CreatePickupFromSnapshot(GamePickupSnapshot snapshot)
        {
            if (snapshot == null) return null;
            ResourceType type = (ResourceType)Mathf.Clamp(snapshot.resourceType, 0, 9);
            Sprite pickupSprite = null;

            ResourcePickup[] existingPickups = FindObjectsByType<ResourcePickup>();
            for (int i = 0; i < existingPickups.Length; i++)
            {
                if (existingPickups[i] != null && existingPickups[i].resourceType == type)
                {
                    SpriteRenderer existingRenderer = existingPickups[i].GetComponent<SpriteRenderer>();
                    if (existingRenderer != null && existingRenderer.sprite != null)
                    {
                        pickupSprite = existingRenderer.sprite;
                        break;
                    }
                }
            }

            if (pickupSprite == null && type == ResourceType.Food)
                pickupSprite = foodSprite;
            if (pickupSprite == null)
            {
                ResourceEncounterSpawner spawner = FindAnyObjectByType<ResourceEncounterSpawner>();
                if (spawner != null)
                    pickupSprite = spawner.GetResourceSprite(type);
            }
            if (pickupSprite == null)
            {
                Debug.LogWarning("EcoSurvive: no se pudo restaurar el recurso " + type + " porque no se encontro su sprite.");
                return null;
            }

            GameObject drop = new GameObject(string.IsNullOrEmpty(snapshot.objectName) ? "Recurso_Restaurado" : snapshot.objectName);
            drop.transform.position = snapshot.position;
            SpriteRenderer renderer = drop.AddComponent<SpriteRenderer>();
            renderer.sprite = pickupSprite;
            drop.AddComponent<SortByY>();
            CircleCollider2D collider = drop.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.48f;
            collider.offset = new Vector2(0f, 0.25f);
            ResourcePickup pickup = drop.AddComponent<ResourcePickup>();
            pickup.resourceType = type;
            pickup.amount = Mathf.Max(1, snapshot.amount);
            pickup.SetPersistentId(snapshot.persistentId);
            return pickup;
        }

        private void SpawnEnemyFromSnapshot(GameEnemySnapshot snapshot)
        {
            EnemyFaction faction = (EnemyFaction)Mathf.Clamp(snapshot.faction, 0, 1);
            Sprite sprite = faction == EnemyFaction.RebelThief ? rebelThiefSprite : wildAnimalSprite;
            if (sprite == null)
            {
                ResourceEncounterSpawner spawner = FindAnyObjectByType<ResourceEncounterSpawner>();
                if (spawner != null)
                    sprite = spawner.GetEnemySprite(faction);
            }
            if (sprite == null)
                sprite = faction == EnemyFaction.RebelThief ? wildAnimalSprite : rebelThiefSprite;
            if (sprite == null)
            {
                Debug.LogWarning("EcoSurvive: no se pudo restaurar un enemigo porque falta su sprite.");
                return;
            }

            Transform enemyRoot = GameObject.Find("04 - Enemigos")?.transform;
            if (enemyRoot == null)
                enemyRoot = new GameObject("04 - Enemigos").transform;

            GameObject enemyObject = new GameObject(string.IsNullOrEmpty(snapshot.objectName) ? "Enemigo_Restaurado" : snapshot.objectName);
            enemyObject.transform.SetParent(enemyRoot, true);
            enemyObject.transform.position = snapshot.position;
            SpriteRenderer renderer = enemyObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            enemyObject.AddComponent<SortByY>();
            Rigidbody2D body = enemyObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            CircleCollider2D collider = enemyObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.34f;
            collider.offset = new Vector2(0f, 0.25f);

            EnemyEntity enemy = enemyObject.AddComponent<EnemyEntity>();
            enemy.ConfigureFaction(faction, snapshot.anchorPosition, null);
            enemy.bonusDropSprite = foodSprite;
            enemy.RestorePersistentState(snapshot);
        }

        public string ControlsLine1
        {
            get
            {
                switch (levelNumber)
                {
                    case 1: return "WASD/Flechas: mover  |  E: talar / minar";
                    case 2: return "WASD/Flechas: mover  |  Espacio/Click: atacar  |  E: recoger";
                    case 3: return "WASD/Flechas: mover  |  Espacio/Click: atacar  |  R: curarse con comida";
                    case 4: return "WASD/Flechas: mover  |  E: talar / minar";
                    default: return "WASD/Flechas: mover  |  E: interactuar";
                }
            }
        }

        public string ControlsLine2
        {
            get
            {
                switch (levelNumber)
                {
                    case 1: return "Reuni 5 Maderas y 5 Piedras y regresa al edificio del campamento.";
                    case 2: return "Derrota animales y recoge 10 Alimentos para completar el nivel.";
                    case 3: return "Defende el asentamiento durante 3 minutos. El reloj avanza dentro del campamento.";
                    case 4: return "Acercate al sitio: B/1 Refugio  |  2 Granero  |  3 Taller.";
                    default: return string.Empty;
                }
            }
        }

        private void Awake()
        {
            // Cada nivel comienza con el tiempo normal, incluso si se cargo
            // despues de volver desde otra escena pausada.
            Time.timeScale = 1f;
            defenseRemaining = defenseDurationSeconds;
            waveTimer = 4f;
        }

        private void Start()
        {
            if (player == null)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                if (playerObject != null)
                    player = playerObject.transform;
            }

            if (player != null)
            {
                if (inventory == null)
                    inventory = player.GetComponent<ResourceInventory>();
                if (playerCombat == null)
                    playerCombat = player.GetComponent<PlayerCombat>();
            }

            if (settlementSite == null)
                settlementSite = FindAnyObjectByType<SettlementSite>();
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();
        }

        private void Update()
        {
            // La pausa se procesa antes de los objetivos para que funcione
            // igual en los cuatro niveles y tambien mientras Time.timeScale = 0.
            if (!completed && WasPausePressed())
            {
                if (isPaused)
                    ResumeGame();
                else
                    PauseGame();

                return;
            }

            if (completed || isPaused || player == null)
                return;

            switch (levelNumber)
            {
                case 1:
                    UpdateForestObjective();
                    break;
                case 2:
                    UpdateFoodObjective();
                    break;
                case 3:
                    UpdateDefenseObjective();
                    break;
                case 4:
                    // Nivel de construccion abierto: el HUD refleja el progreso del SettlementSite.
                    break;
            }
        }

        private void UpdateForestObjective()
        {
            if (inventory == null || settlement == null)
                return;

            bool resourcesReady = inventory.Wood >= requiredWood && inventory.Minerals >= requiredMinerals;
            if (resourcesReady && Vector2.Distance(player.position, settlement.position) <= returnRadius)
                CompleteLevel();
        }

        private void UpdateFoodObjective()
        {
            if (inventory != null && inventory.Food >= requiredFood)
                CompleteLevel();
        }

        private void UpdateDefenseObjective()
        {
            if (settlement == null)
                return;

            bool playerAtCamp = Vector2.Distance(player.position, settlement.position) <= defenseRadius;
            if (!playerAtCamp)
                return;

            defenseRemaining = Mathf.Max(0f, defenseRemaining - Time.deltaTime);
            waveTimer -= Time.deltaTime;

            if (waveTimer <= 0f)
            {
                SpawnDefenseWave();
                waveTimer = defenseWaveInterval;
            }

            if (defenseRemaining <= 0f)
                CompleteLevel();
        }

        private void SpawnDefenseWave()
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();
            if (gridMap == null || settlement == null)
                return;

            EnemyEntity[] activeEnemies = FindObjectsByType<EnemyEntity>();
            int freeSlots = maxActiveDefenseEnemies - activeEnemies.Length;
            int amount = Mathf.Min(enemiesPerWave, freeSlots);
            if (amount <= 0)
                return;

            Vector2Int center = gridMap.WorldToCell(settlement.position);
            Vector2Int[] offsets =
            {
                new Vector2Int(6, 0), new Vector2Int(-6, 0),
                new Vector2Int(0, 6), new Vector2Int(0, -6),
                new Vector2Int(5, 4), new Vector2Int(-5, -4),
                new Vector2Int(4, -5), new Vector2Int(-4, 5)
            };

            Transform enemyRoot = GameObject.Find("04 - Enemigos")?.transform;
            if (enemyRoot == null)
                enemyRoot = new GameObject("04 - Enemigos").transform;

            int startIndex = Random.Range(0, offsets.Length);
            int spawned = 0;
            for (int i = 0; i < offsets.Length && spawned < amount; i++)
            {
                Vector2Int candidate = center + offsets[(startIndex + i) % offsets.Length];
                Vector2Int walkable;
                if (!GridSearchAlgorithms.TryFindClosestWalkableBFS(gridMap, candidate, 4, out walkable))
                    continue;

                Vector3 spawnPosition = gridMap.CellToWorld(walkable);
                if (Vector2.Distance(spawnPosition, settlement.position) < 4.5f)
                    continue;

                EnemyFaction faction = spawned % 2 == 0 ? EnemyFaction.RebelThief : EnemyFaction.WildAnimal;
                Sprite enemySprite = faction == EnemyFaction.RebelThief ? rebelThiefSprite : wildAnimalSprite;
                if (enemySprite == null)
                    enemySprite = wildAnimalSprite != null ? wildAnimalSprite : rebelThiefSprite;
                if (enemySprite == null)
                    continue;

                GameObject enemyObject = new GameObject("Enemigo_Oleada_" + (Mathf.CeilToInt((defenseDurationSeconds - defenseRemaining) / defenseWaveInterval) + 1) + "_" + spawned);
                enemyObject.transform.SetParent(enemyRoot, true);
                enemyObject.transform.position = spawnPosition;

                SpriteRenderer renderer = enemyObject.AddComponent<SpriteRenderer>();
                renderer.sprite = enemySprite;
                enemyObject.AddComponent<SortByY>();

                Rigidbody2D body = enemyObject.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = 0f;
                body.freezeRotation = true;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;

                CircleCollider2D collider = enemyObject.AddComponent<CircleCollider2D>();
                collider.radius = 0.34f;
                collider.offset = new Vector2(0f, 0.25f);

                EnemyEntity enemy = enemyObject.AddComponent<EnemyEntity>();
                enemy.ConfigureFaction(faction, spawnPosition, null);
                enemy.attackDamage = faction == EnemyFaction.RebelThief ? 10 : 8;
                enemy.attackCooldown = 1.25f;
                enemy.moveSpeed = faction == EnemyFaction.RebelThief ? 2.7f : 2.9f;
                enemy.aggroRadius = 8f;
                enemy.leashRadius = 14f;
                enemy.bonusDropType = ResourceType.Food;
                enemy.bonusDropAmount = 2;
                enemy.bonusDropSprite = foodSprite;
                spawned++;
            }
        }

        private void CompleteLevel()
        {
            completed = true;
            isPaused = false;
            showMenuConfirmation = false;
            showCompletionMenuConfirmation = false;

            // Congela el nivel detrás del popup hasta que el jugador elija qué hacer.
            Time.timeScale = 0f;

            if (player != null)
            {
                IsoPlayerController controller = player.GetComponent<IsoPlayerController>();
                if (controller != null)
                    controller.enabled = false;

                if (playerCombat == null)
                    playerCombat = player.GetComponent<PlayerCombat>();
                if (playerCombat != null)
                    playerCombat.enabled = false;
            }
        }

        private void PauseGame()
        {
            if (completed || isPaused)
                return;

            CacheAndDisablePlayerInput();
            showMenuConfirmation = false;
            isPaused = true;
            Time.timeScale = 0f;
        }

        private void ResumeGame()
        {
            if (!isPaused)
                return;

            Time.timeScale = 1f;
            isPaused = false;
            showMenuConfirmation = false;
            RestorePlayerInput();
        }

        private void CacheAndDisablePlayerInput()
        {
            if (player == null)
                return;

            IsoPlayerController controller = player.GetComponent<IsoPlayerController>();
            if (controller != null)
            {
                playerControllerWasEnabled = controller.enabled;
                controller.ClearMovementInputForPause();
                controller.enabled = false;
            }

            if (playerCombat == null)
                playerCombat = player.GetComponent<PlayerCombat>();
            if (playerCombat != null)
            {
                playerCombatWasEnabled = playerCombat.enabled;
                playerCombat.enabled = false;
            }

            playerInputStatesCached = true;
        }

        private void RestorePlayerInput()
        {
            if (!playerInputStatesCached || player == null)
                return;

            IsoPlayerController controller = player.GetComponent<IsoPlayerController>();
            if (controller != null)
                controller.enabled = playerControllerWasEnabled;

            if (playerCombat == null)
                playerCombat = player.GetComponent<PlayerCombat>();
            if (playerCombat != null)
                playerCombat.enabled = playerCombatWasEnabled;

            playerInputStatesCached = false;
        }

        private static bool WasPausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.pKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.P);
#endif
        }

        private void ReturnToMainMenu()
        {
            const string menuScene = "Menu_principal";
            if (!Application.CanStreamedLevelBeLoaded(menuScene))
            {
                saveFeedback = "No se encontro Menu_principal en Build Settings.";
                Debug.LogError("No se puede cargar Menu_principal. Verifica que la escena este incluida en Build Settings.");
                return;
            }

            GameSession session = GameSession.Instance;
            if (session == null)
            {
                saveFeedback = "No hay una sesion activa para guardar.";
                Debug.LogError("EcoSurvive: no existe GameSession al intentar guardar desde la pausa.");
                return;
            }

            string error;
            if (!session.SaveCurrentGame(out error))
            {
                saveFeedback = error;
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(menuScene);
        }

        public string GetContextualStatus()
        {
            if (completed)
                return "Objetivo cumplido. Nivel completado!";

            if (playerCombat != null && playerCombat.CombatMessageTimer > 0f && !string.IsNullOrEmpty(playerCombat.CombatMessage))
                return playerCombat.CombatMessage;

            if (player != null && player.GetComponent<IsoPlayerController>() != null)
            {
                IsoPlayerController controller = player.GetComponent<IsoPlayerController>();
                if (controller.HasRecentMessage && !string.IsNullOrEmpty(controller.LastMessage))
                    return controller.LastMessage;
            }

            switch (levelNumber)
            {
                case 1:
                    if (inventory == null)
                        return "Reuni madera y piedra para el campamento.";
                    if (inventory.Wood < requiredWood)
                        return "Tala los arboles con E. Madera: " + inventory.Wood + "/" + requiredWood + ".";
                    if (inventory.Minerals < requiredMinerals)
                        return "Pica las rocas con E. Piedra: " + inventory.Minerals + "/" + requiredMinerals + ".";
                    if (settlement != null && Vector2.Distance(player.position, settlement.position) > returnRadius)
                        return "Ya tenes los recursos. Regresa al edificio del campamento.";
                    return "Regresa al edificio del campamento.";

                case 2:
                    if (player != null)
                    {
                        IsoPlayerController controller = player.GetComponent<IsoPlayerController>();
                        if (controller != null && controller.NearbyPickup != null)
                            return "Presiona E para recoger " + controller.NearbyPickup.DisplayName + " (" + inventory.Food + "/" + requiredFood + ")";
                    }
                    return "Derrota a los animales con Espacio o Click y recoge la comida con E. Alimentos: " + (inventory != null ? inventory.Food : 0) + "/" + requiredFood + ".";

                case 3:
                    if (settlement != null && player != null && Vector2.Distance(player.position, settlement.position) > defenseRadius)
                        return "Regresa al area del asentamiento: el reloj de defensa esta pausado.";
                    return "Defende el asentamiento. Elimina las oleadas y mantenete cerca del campamento.";

                case 4:
                    if (settlementSite == null)
                        return "Reuni madera y piedra para construir en el asentamiento.";
                    if (!settlementSite.IsPlayerInside(player.position))
                        return "Reuni recursos y acercate al sitio de construccion.";
                    return "En el sitio: B/1 Refugio (4 Madera, 2 Piedra), 2 Granero (3 Madera, 1 Piedra), 3 Taller (3 Madera, 3 Piedra).";

                default:
                    return string.Empty;
            }
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.91f, 0.94f, 0.82f) }
            };
            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true,
                normal = { textColor = new Color(0.86f, 0.91f, 0.82f) }
            };
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                wordWrap = true,
                normal = { textColor = new Color(0.72f, 0.82f, 0.71f) }
            };
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (isPaused)
            {
                DrawPauseOverlay();
                return;
            }

            float panelWidth = Mathf.Min(330f, Screen.width - 24f);
            float x = Screen.width - panelWidth - 12f;
            float y = 12f;
            if (x < 680f)
            {
                x = 12f;
                y = 224f;
            }

            Rect panel = new Rect(x, y, panelWidth, levelNumber == 3 ? 128f : 112f);
            Color previous = GUI.color;
            GUI.color = new Color(0.055f, 0.09f, 0.075f, 0.94f);
            GUI.Box(panel, GUIContent.none);
            GUI.color = previous;

            GUI.Label(new Rect(panel.x + 13f, panel.y + 8f, panel.width - 26f, 22f), "OBJETIVO DEL NIVEL " + levelNumber, titleStyle);

            if (completed)
            {
                GUI.Label(new Rect(panel.x + 13f, panel.y + 38f, panel.width - 26f, 58f), "NIVEL COMPLETADO!", titleStyle);
                DrawCompletionOverlay();
                return;
            }

            if (levelNumber == 1)
            {
                int wood = inventory != null ? inventory.Wood : 0;
                int stone = inventory != null ? inventory.Minerals : 0;
                GUI.Label(new Rect(panel.x + 13f, panel.y + 36f, panel.width - 26f, 22f), "Madera: " + wood + "/" + requiredWood, bodyStyle);
                GUI.Label(new Rect(panel.x + 13f, panel.y + 59f, panel.width - 26f, 22f), "Piedra: " + stone + "/" + requiredMinerals, bodyStyle);
                GUI.Label(new Rect(panel.x + 13f, panel.y + 83f, panel.width - 26f, 22f), wood >= requiredWood && stone >= requiredMinerals ? "Regresa al edificio del campamento." : "Busca arboles y rocas en el bosque.", smallStyle);
            }
            else if (levelNumber == 2)
            {
                int food = inventory != null ? inventory.Food : 0;
                GUI.Label(new Rect(panel.x + 13f, panel.y + 38f, panel.width - 26f, 24f), "Alimentos: " + food + "/" + requiredFood, bodyStyle);
                GUI.Label(new Rect(panel.x + 13f, panel.y + 68f, panel.width - 26f, 34f), "Derrota animales para obtener comida.", smallStyle);
            }
            else if (levelNumber == 3)
            {
                int elapsed = Mathf.CeilToInt(defenseRemaining);
                GUI.Label(new Rect(panel.x + 13f, panel.y + 36f, panel.width - 26f, 22f), "Tiempo restante: " + FormatTime(elapsed), bodyStyle);
                Rect bar = new Rect(panel.x + 13f, panel.y + 64f, panel.width - 26f, 12f);
                DrawRect(bar, new Color(0.19f, 0.22f, 0.17f, 1f));
                float progress = 1f - Mathf.Clamp01(defenseRemaining / Mathf.Max(1f, defenseDurationSeconds));
                DrawRect(new Rect(bar.x, bar.y, bar.width * progress, bar.height), new Color(0.38f, 0.69f, 0.39f, 1f));
                string state = player != null && settlement != null && Vector2.Distance(player.position, settlement.position) <= defenseRadius
                    ? "Asentamiento bajo ataque: resiste las oleadas."
                    : "Regresa al asentamiento para continuar.";
                GUI.Label(new Rect(panel.x + 13f, panel.y + 84f, panel.width - 26f, 34f), state, smallStyle);
            }
            else if (levelNumber == 4)
            {
                int wood = inventory != null ? inventory.Wood : 0;
                int stone = inventory != null ? inventory.Minerals : 0;
                GUI.Label(new Rect(panel.x + 13f, panel.y + 36f, panel.width - 26f, 22f), "Edificios construidos: " + BuildingsConstructed, bodyStyle);
                GUI.Label(new Rect(panel.x + 13f, panel.y + 59f, panel.width - 26f, 22f), "Madera: " + wood + "  |  Piedra: " + stone, bodyStyle);
                GUI.Label(new Rect(panel.x + 13f, panel.y + 83f, panel.width - 26f, 24f), "Reuni materiales y construye en el sitio.", smallStyle);
            }
        }

        private void DrawPauseOverlay()
        {
            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;

            // Oscurece el nivel para centrar la atencion en el panel de pausa.
            GUI.color = new Color(0f, 0f, 0f, 0.68f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previousColor;

            float width = Mathf.Min(520f, Screen.width - 32f);
            float height = showMenuConfirmation ? 224f : 196f;
            Rect overlay = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);

            GUI.color = new Color(0.035f, 0.07f, 0.055f, 0.98f);
            GUI.Box(overlay, GUIContent.none);
            GUI.color = previousColor;

            GUIStyle heading = new GUIStyle(titleStyle)
            {
                fontSize = 25,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.79f, 0.93f, 0.70f) }
            };
            GUIStyle sub = new GUIStyle(bodyStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14
            };
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                fixedHeight = 42f,
                wordWrap = true
            };

            if (!showMenuConfirmation)
            {
                GUI.Label(
                    new Rect(overlay.x + 16f, overlay.y + 22f, overlay.width - 32f, 42f),
                    "PAUSA",
                    heading);
                GUI.Label(
                    new Rect(overlay.x + 20f, overlay.y + 70f, overlay.width - 40f, 32f),
                    "La partida esta pausada. Presiona P o Continuar para reanudar.",
                    sub);

                float gap = 14f;
                float buttonWidth = (overlay.width - 44f - gap) * 0.5f;
                float buttonY = overlay.y + 128f;
                Rect menuButton = new Rect(overlay.x + 22f, buttonY, buttonWidth, 42f);
                Rect continueButton = new Rect(menuButton.xMax + gap, buttonY, buttonWidth, 42f);

                GUI.backgroundColor = new Color(0.90f, 0.94f, 0.88f);
                bool menuPressed = GUI.Button(menuButton, "←  Volver al menu", buttonStyle);

                GUI.backgroundColor = new Color(0.40f, 0.76f, 0.34f);
                bool continuePressed = GUI.Button(continueButton, "Continuar  →", buttonStyle);

                if (menuPressed)
                    showMenuConfirmation = true;
                else if (continuePressed)
                    ResumeGame();
            }
            else
            {
                GUI.Label(
                    new Rect(overlay.x + 16f, overlay.y + 18f, overlay.width - 32f, 48f),
                    "¿VOLVER AL MENU PRINCIPAL?",
                    heading);
                GUI.Label(
                    new Rect(overlay.x + 24f, overlay.y + 72f, overlay.width - 48f, 48f),
                    "Tu progreso se guardara automaticamente y podras continuar la partida desde el menu principal. ¿Estas seguro?",
                    sub);
                if (!string.IsNullOrEmpty(saveFeedback))
                    GUI.Label(new Rect(overlay.x + 24f, overlay.y + 119f, overlay.width - 48f, 25f), saveFeedback, smallStyle);

                float gap = 14f;
                float buttonWidth = (overlay.width - 44f - gap) * 0.5f;
                float buttonY = overlay.y + 148f;
                Rect cancelButton = new Rect(overlay.x + 22f, buttonY, buttonWidth, 42f);
                Rect confirmButton = new Rect(cancelButton.xMax + gap, buttonY, buttonWidth, 42f);

                GUI.backgroundColor = new Color(0.90f, 0.94f, 0.88f);
                bool cancelPressed = GUI.Button(cancelButton, "Cancelar", buttonStyle);

                GUI.backgroundColor = new Color(0.72f, 0.34f, 0.29f);
                bool confirmPressed = GUI.Button(confirmButton, "Si, volver al menu", buttonStyle);

                if (cancelPressed)
                    showMenuConfirmation = false;
                else if (confirmPressed)
                    ReturnToMainMenu();
            }

            GUI.backgroundColor = previousBackground;
            GUI.color = previousColor;
        }

        private void DrawCompletionOverlay()
        {
            if (showCompletionMenuConfirmation)
            {
                DrawCompletionMenuConfirmation();
                return;
            }

            float width = Mathf.Min(520f, Screen.width - 40f);
            const float height = 194f;
            Rect overlay = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;

            GUI.color = new Color(0.035f, 0.07f, 0.055f, 0.97f);
            GUI.Box(overlay, GUIContent.none);
            GUI.color = previousColor;

            GUIStyle heading = new GUIStyle(titleStyle)
            {
                fontSize = 25,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.79f, 0.93f, 0.70f) }
            };
            GUIStyle sub = new GUIStyle(bodyStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 14
            };
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                fixedHeight = 40f,
                wordWrap = true
            };

            GUI.Label(new Rect(overlay.x + 16f, overlay.y + 18f, overlay.width - 32f, 42f),
                "NIVEL " + levelNumber + " COMPLETADO", heading);

            GUI.Label(new Rect(overlay.x + 20f, overlay.y + 65f, overlay.width - 40f, 35f),
                "El objetivo se cumplio. ¿Que queres hacer ahora?", sub);

            float gap = 14f;
            float buttonWidth = (overlay.width - 44f - gap) * 0.5f;
            float buttonY = overlay.y + 127f;
            Rect backButton = new Rect(overlay.x + 22f, buttonY, buttonWidth, 40f);
            Rect nextButton = new Rect(backButton.xMax + gap, buttonY, buttonWidth, 40f);

            GUI.backgroundColor = new Color(0.90f, 0.94f, 0.88f);
            bool returnToMenu = GUI.Button(backButton, "←  Menú principal", buttonStyle);

            GUI.backgroundColor = new Color(0.40f, 0.76f, 0.34f);
            string nextLabel = levelNumber < 4 ? "Continuar  →" : "Repetir nivel";
            bool continuePressed = GUI.Button(nextButton, nextLabel, buttonStyle);

            GUI.backgroundColor = previousBackground;
            GUI.color = previousColor;

            if (returnToMenu)
                showCompletionMenuConfirmation = true;

            else if (continuePressed)
            {
                string destination = levelNumber < 4 ? "Level_" + (levelNumber + 1) : "Level_4";

                LoadSceneFromCompletion(destination);
            }
        }

        private void DrawCompletionMenuConfirmation()
        {
            float width = Mathf.Min(540f, Screen.width - 40f);
            const float height = 226f;
            Rect overlay = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
            Color previousColor = GUI.color;
            Color previousBackground = GUI.backgroundColor;
            GUI.color = new Color(0.035f, 0.07f, 0.055f, 0.98f);
            GUI.Box(overlay, GUIContent.none);
            GUI.color = previousColor;

            GUIStyle heading = new GUIStyle(titleStyle)
            {
                fontSize = 22,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.79f, 0.93f, 0.70f) }
            };
            GUIStyle sub = new GUIStyle(bodyStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 14, wordWrap = true };
            GUIStyle buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                fixedHeight = 42f,
                wordWrap = true
            };

            GUI.Label(new Rect(overlay.x + 18f, overlay.y + 20f, overlay.width - 36f, 42f),
                "GUARDAR Y VOLVER AL MENU", heading);
            GUI.Label(new Rect(overlay.x + 28f, overlay.y + 72f, overlay.width - 56f, 64f),
                "Tu progreso se guardara automaticamente. Al elegir Continuar partida, retomaras desde el nivel " +
                (levelNumber < 4 ? (levelNumber + 1).ToString() : "4") + " con tus recursos.", sub);

            float gap = 14f;
            float buttonWidth = (overlay.width - 44f - gap) * 0.5f;
            float buttonY = overlay.y + 157f;
            Rect cancelButton = new Rect(overlay.x + 22f, buttonY, buttonWidth, 42f);
            Rect saveButton = new Rect(cancelButton.xMax + gap, buttonY, buttonWidth, 42f);

            GUI.backgroundColor = new Color(0.90f, 0.94f, 0.88f);
            bool cancel = GUI.Button(cancelButton, "Cancelar", buttonStyle);
            GUI.backgroundColor = new Color(0.40f, 0.76f, 0.34f);
            bool saveAndReturn = GUI.Button(saveButton, "Guardar y volver", buttonStyle);
            GUI.backgroundColor = previousBackground;
            GUI.color = previousColor;

            if (cancel)
                showCompletionMenuConfirmation = false;
            else if (saveAndReturn)
                LoadSceneFromCompletion("Menu_principal");
        }

        private void LoadSceneFromCompletion(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("No se puede cargar la escena '" + sceneName + "'. Verifica que esté incluida en Build Settings.");
                return;
            }

            GameSession session = GameSession.Instance;
            if (session != null)
            {
                session.MarkLevelCompletedAndAdvance(levelNumber);
                string error;
                if (!session.SaveProgressOnly(out error))
                {
                    saveFeedback = error;
                    Debug.LogError("EcoSurvive: " + error);
                    return;
                }
            }
            else
            {
                Debug.LogError("EcoSurvive: no existe GameSession. No se puede guardar la progresion del nivel completado.");
                return;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        private static string FormatTime(int seconds)
        {
            seconds = Mathf.Max(0, seconds);
            return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }

        private static void DrawRect(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
