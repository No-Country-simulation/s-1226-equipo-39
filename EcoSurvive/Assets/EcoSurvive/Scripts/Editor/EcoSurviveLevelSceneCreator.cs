#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using EcoSurvive;
using EcoSurvive.Building;
using EcoSurvive.Combat;
using EcoSurvive.Resources;
using EcoSurvive.Search;

namespace EcoSurvive.EditorTools
{
    /// <summary>
    /// Crea Level_1 a Level_4 como escenas independientes y permite crear Level_5 por separado.
    /// No abre, modifica ni sobrescribe EcoSurvive_Prototipo.unity.
    /// </summary>
    public static class EcoSurviveLevelSceneCreator
    {
        private const string Root = "Assets/EcoSurvive";
        private const string Art = Root + "/Art";
        private const string Scenes = Root + "/Scenes";
        private const string Level1Path = Scenes + "/Level_1.unity";
        private const string Level2Path = Scenes + "/Level_2.unity";
        private const string Level3Path = Scenes + "/Level_3.unity";
        private const string Level4Path = Scenes + "/Level_4.unity";
        private const string Level5Path = Scenes + "/Level_5.unity";

        private static Sprite grass;
        private static Sprite dry;
        private static Sprite soil;
        private static Sprite survivor;
        private static Sprite deadTree;
        private static Sprite lumberTree;
        private static Sprite rock;
        private static Sprite debris;
        private static Sprite wildAnimal;
        private static Sprite rebelThief;
        private static Sprite food;
        private static Sprite settlementMarker;
        private static Sprite shelter;
        private static Sprite granary;
        private static Sprite workshop;

        [MenuItem("EcoSurvive/Niveles/Crear las 4 escenas", false, 2)]
        public static void CreateAllLevels()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Detene Play Mode antes de generar las escenas.", "Aceptar");
                return;
            }

            if (!Directory.Exists(Art))
            {
                EditorUtility.DisplayDialog("EcoSurvive", "No se encontro Assets/EcoSurvive/Art. Revisa que la carpeta del proyecto este completa.", "Aceptar");
                return;
            }

            bool levelsExist = File.Exists(Level1Path) || File.Exists(Level2Path) || File.Exists(Level3Path) || File.Exists(Level4Path);
            if (levelsExist && !EditorUtility.DisplayDialog(
                    "Regenerar escenas",
                    "Ya existe al menos una escena Level_1 a Level_4. Se reemplazaran esas cuatro escenas. EcoSurvive_Prototipo no se modifica.",
                    "Regenerar", "Cancelar"))
                return;

            // Cierra unicamente niveles anteriores que el usuario acepto regenerar.
            // Nunca cierra, abre en modo Single ni guarda EcoSurvive_Prototipo.
            CloseLoadedLevelScene(Level1Path);
            CloseLoadedLevelScene(Level2Path);
            CloseLoadedLevelScene(Level3Path);
            CloseLoadedLevelScene(Level4Path);

            LoadSprites();
            if (grass == null || dry == null || soil == null || survivor == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Faltan sprites necesarios en Assets/EcoSurvive/Art.", "Aceptar");
                return;
            }

            Directory.CreateDirectory(Scenes);
            AssetDatabase.Refresh();

            CreateLevel1();
            CreateLevel2();
            CreateLevel3();
            CreateLevel4();

            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            // Selecciona Level_1 en Project, pero no la carga junto a la escena que el usuario ya tenia abierta.
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(Level1Path);

            EditorUtility.DisplayDialog(
                "EcoSurvive - Escenas creadas",
                "Se crearon las cuatro escenas:\n\nLevel_1 - Bosque / recoleccion\nLevel_2 - Animales / alimentos\nLevel_3 - Defensa / 3 minutos\nLevel_4 - Construccion\n\nEcoSurvive_Prototipo quedo intacta y sigue abierta. Level_1 quedo seleccionada en Project: abrila con doble clic cuando quieras probarla.",
                "Listo");
        }

        [MenuItem("EcoSurvive/Niveles/Crear Level_5 - Mejoras y supervivencia", false, 3)]
        public static void CreateLevel5Only()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Detene Play Mode antes de generar Level_5.", "Aceptar");
                return;
            }

            if (File.Exists(Level5Path) && !EditorUtility.DisplayDialog(
                    "Reemplazar Level_5",
                    "Level_5 ya existe. Solo se reemplazara Level_5; Level_1 a Level_4 y EcoSurvive_Prototipo quedaran intactas.",
                    "Reemplazar", "Cancelar"))
                return;

            LoadSprites();
            if (grass == null || dry == null || soil == null || survivor == null ||
                settlementMarker == null || shelter == null || granary == null || workshop == null ||
                wildAnimal == null || rebelThief == null || food == null || lumberTree == null || rock == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Faltan sprites necesarios para crear Level_5. Revisa Assets/EcoSurvive/Art.", "Aceptar");
                return;
            }

            Directory.CreateDirectory(Scenes);
            CloseLoadedLevelScene(Level5Path);
            CreateLevel5();
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(Level5Path);

            EditorUtility.DisplayDialog(
                "EcoSurvive - Level_5 creado",
                "Se creo Level_5 sin modificar las otras escenas.\n\n" +
                "Comienza con 2 refugios, 2 graneros y 2 talleres.\n" +
                "Mejora los seis edificios (U), derrota 5 enemigos y regresa a la bandera.\n\n" +
                "Level_5 fue agregado a Build Settings.",
                "Listo");
        }

        private static void LoadSprites()
        {
            grass = LoadSprite("tile_grass.png");
            dry = LoadSprite("tile_dry.png");
            soil = LoadSprite("tile_soil.png");
            survivor = LoadSprite("survivor_idle.png");
            deadTree = LoadSprite("dead_tree.png");
            lumberTree = LoadSprite("node_lumber_tree.png");
            rock = LoadSprite("rock_pile.png");
            debris = LoadSprite("debris.png");
            wildAnimal = LoadSprite("enemy_wild_animal.png");
            rebelThief = LoadSprite("enemy_rebel_thief.png");
            food = LoadSprite("pickup_food.png");
            settlementMarker = LoadSprite("settlement_marker.png");
            shelter = LoadSprite("building_shelter.png");
            granary = LoadSprite("building_granary.png");
            workshop = LoadSprite("building_workshop.png");
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + fileName);
        }

        // NIVEL 1 -------------------------------------------------------------
        // Bosque completamente verde, campamento ya construido, sin NPC ni enemigos.
        private static void CreateLevel1()
        {
            Scene scene = BeginScene("Level_1");
            int halfExtent = 14; // 29 x 29 celdas: recorrido considerable sin usar el mapa enorme del prototipo.
            CameraFollow2D camera = CreateCamera(new Color(0.10f, 0.17f, 0.12f, 1f), 8.0f);
            Transform systems = CreateRoot("00 - Sistemas");
            IsoGridMap grid = systems.gameObject.AddComponent<IsoGridMap>();
            grid.halfExtent = halfExtent;

            Transform world = CreateRoot("World");
            CreateFloor(world, halfExtent, 1);
            Transform environment = CreateChild("02 - Bosque y Recursos", world);

            GameObject camp = CreateSpriteObject("Edificio_Campamento", shelter, IsoToWorld(0, 0), environment);
            camp.AddComponent<SortByY>();
            AddDecoration("Bandera_Campamento", settlementMarker, 2, 0, environment);

            // Seis nodos por tipo: hay margen para alcanzar el objetivo de cinco unidades.
            Vector2Int[] woodCells =
            {
                new Vector2Int(-7, 2), new Vector2Int(-6, -4), new Vector2Int(-2, 8),
                new Vector2Int(7, 5), new Vector2Int(9, 0), new Vector2Int(6, -7)
            };
            Vector2Int[] stoneCells =
            {
                new Vector2Int(-9, -2), new Vector2Int(-6, 7), new Vector2Int(-3, -9),
                new Vector2Int(3, -10), new Vector2Int(9, 3), new Vector2Int(10, -5)
            };

            for (int i = 0; i < woodCells.Length; i++)
                AddHarvestNode("Arbol_Madera_" + (i + 1).ToString("00"), lumberTree, woodCells[i], environment,
                    HarvestNodeKind.Tree, ResourceType.Wood, 1, 1, false, 0.28f);

            for (int i = 0; i < stoneCells.Length; i++)
                AddHarvestNode("Piedra_" + (i + 1).ToString("00"), rock, stoneCells[i], environment,
                    HarvestNodeKind.Mine, ResourceType.Minerals, 1, 1, false, 0.34f);

            AddObstacle("Arbol_Seco_01", deadTree, new Vector2Int(-12, 4), environment, 0.28f);
            AddObstacle("Arbol_Seco_02", deadTree, new Vector2Int(12, 7), environment, 0.28f);
            AddDecoration("Escombros_01", debris, 11, -10, environment);
            AddDecoration("Escombros_02", debris, -11, -9, environment);

            GameObject player = CreatePlayer(world, camera, halfExtent, new Vector2Int(0, -4), false);
            EcoSurviveHUD hud = CreateHud(player, null);
            LevelObjectiveController objective = systems.gameObject.AddComponent<LevelObjectiveController>();
            objective.levelNumber = 1;
            objective.player = player.transform;
            objective.inventory = player.GetComponent<ResourceInventory>();
            objective.settlement = camp.transform;
            objective.requiredWood = 5;
            objective.requiredMinerals = 5;
            objective.returnRadius = 3.0f;

            AddMapBounds(world, halfExtent + 0.25f);
            SaveLevel(scene, Level1Path);
        }

        // NIVEL 2 -------------------------------------------------------------
        // El documento solo indica "Ambiente 2"; se usa el tile seco/tierra disponible.
        private static void CreateLevel2()
        {
            Scene scene = BeginScene("Level_2");
            int halfExtent = 15;
            CameraFollow2D camera = CreateCamera(new Color(0.19f, 0.16f, 0.11f, 1f), 8.3f);
            Transform systems = CreateRoot("00 - Sistemas");
            IsoGridMap grid = systems.gameObject.AddComponent<IsoGridMap>();
            grid.halfExtent = halfExtent;

            Transform world = CreateRoot("World");
            CreateFloor(world, halfExtent, 2);
            Transform environment = CreateChild("02 - Ambiente y Animales", world);
            Transform enemies = CreateChild("04 - Enemigos", world);

            AddObstacle("Arbol_Seco_01", deadTree, new Vector2Int(-10, 7), environment, 0.28f);
            AddObstacle("Arbol_Seco_02", deadTree, new Vector2Int(10, -8), environment, 0.28f);
            AddObstacle("Rocas_01", rock, new Vector2Int(-9, -8), environment, 0.34f);
            AddObstacle("Rocas_02", rock, new Vector2Int(9, 8), environment, 0.34f);
            AddDecoration("Escombros_01", debris, -12, -2, environment);
            AddDecoration("Escombros_02", debris, 12, 1, environment);

            GameObject player = CreatePlayer(world, camera, halfExtent, Vector2Int.zero, true);
            EcoSurviveHUD hud = CreateHud(player, player.GetComponent<PlayerCombat>());

            Vector2Int[] animalCells =
            {
                new Vector2Int(5, 0), new Vector2Int(-5, 0),
                new Vector2Int(0, 5), new Vector2Int(0, -5)
            };
            for (int i = 0; i < animalCells.Length; i++)
                CreateEnemy("Animal_Salvaje_" + (i + 1).ToString("00"), wildAnimal, EnemyFaction.WildAnimal,
                    IsoToWorld(animalCells[i].x, animalCells[i].y), enemies, ResourceType.Food, 4, food);

            LevelObjectiveController objective = systems.gameObject.AddComponent<LevelObjectiveController>();
            objective.levelNumber = 2;
            objective.player = player.transform;
            objective.inventory = player.GetComponent<ResourceInventory>();
            objective.playerCombat = player.GetComponent<PlayerCombat>();
            objective.requiredFood = 10;
            // Referencias necesarias para reconstruir comida, animales y enemigos al cargar una partida.
            objective.wildAnimalSprite = wildAnimal;
            objective.rebelThiefSprite = rebelThief;
            objective.foodSprite = food;
            SaveLevel(scene, Level2Path);
        }

        // NIVEL 3 -------------------------------------------------------------
        // Ambiente de suelo/ruinas; el objetivo documentado es resistir 3 minutos.
        private static void CreateLevel3()
        {
            Scene scene = BeginScene("Level_3");
            int halfExtent = 16;
            CameraFollow2D camera = CreateCamera(new Color(0.12f, 0.12f, 0.10f, 1f), 8.5f);
            Transform systems = CreateRoot("00 - Sistemas");
            IsoGridMap grid = systems.gameObject.AddComponent<IsoGridMap>();
            grid.halfExtent = halfExtent;

            Transform world = CreateRoot("World");
            CreateFloor(world, halfExtent, 3);
            Transform environment = CreateChild("02 - Asentamiento y Ruinas", world);
            Transform enemies = CreateChild("04 - Enemigos", world);

            GameObject camp = CreateSpriteObject("Edificio_Asentamiento", shelter, IsoToWorld(0, 0), environment);
            camp.AddComponent<SortByY>();
            AddDecoration("Bandera_Asentamiento", settlementMarker, 2, 0, environment);

            AddObstacle("Arbol_Seco_01", deadTree, new Vector2Int(-11, 8), environment, 0.28f);
            AddObstacle("Arbol_Seco_02", deadTree, new Vector2Int(12, -9), environment, 0.28f);
            AddObstacle("Rocas_01", rock, new Vector2Int(-10, -6), environment, 0.34f);
            AddObstacle("Rocas_02", rock, new Vector2Int(10, 7), environment, 0.34f);
            AddDecoration("Ruinas_01", debris, -12, -2, environment);
            AddDecoration("Ruinas_02", debris, 12, 2, environment);
            AddDecoration("Ruinas_03", debris, -3, 12, environment);
            AddDecoration("Ruinas_04", debris, 4, -12, environment);

            GameObject player = CreatePlayer(world, camera, halfExtent, new Vector2Int(0, -2), true);
            CreateHud(player, player.GetComponent<PlayerCombat>());

            LevelObjectiveController objective = systems.gameObject.AddComponent<LevelObjectiveController>();
            objective.levelNumber = 3;
            objective.player = player.transform;
            objective.inventory = player.GetComponent<ResourceInventory>();
            objective.playerCombat = player.GetComponent<PlayerCombat>();
            objective.settlement = camp.transform;
            objective.defenseDurationSeconds = 180f;
            objective.defenseRadius = 9f;
            objective.defenseWaveInterval = 26f;
            objective.enemiesPerWave = 2;
            objective.maxActiveDefenseEnemies = 5;
            objective.wildAnimalSprite = wildAnimal;
            objective.rebelThiefSprite = rebelThief;
            objective.foodSprite = food;

            AddMapBounds(world, halfExtent + 0.25f);
            SaveLevel(scene, Level3Path);
        }

        // NIVEL 4 -------------------------------------------------------------
        // Area abierta con el sistema SettlementSite ya conectado para construir.
        private static void CreateLevel4()
        {
            Scene scene = BeginScene("Level_4");
            int halfExtent = 15;
            CameraFollow2D camera = CreateCamera(new Color(0.16f, 0.14f, 0.11f, 1f), 8.3f);
            Transform systems = CreateRoot("00 - Sistemas");
            IsoGridMap grid = systems.gameObject.AddComponent<IsoGridMap>();
            grid.halfExtent = halfExtent;

            Transform world = CreateRoot("World");
            CreateFloor(world, halfExtent, 4);
            Transform environment = CreateChild("02 - Zona de Construccion y Recursos", world);

            GameObject siteObject = CreateSpriteObject("Sitio_Construccion", settlementMarker, IsoToWorld(0, 0), environment);
            siteObject.AddComponent<SortByY>();
            SettlementSite site = siteObject.AddComponent<SettlementSite>();
            site.shelterSprite = shelter;
            site.granarySprite = granary;
            site.workshopSprite = workshop;
            site.buildRadius = 7.0f;
            site.enemyBlockRadius = 7.5f;
            site.passiveTickSeconds = 12f;

            Vector2Int[] woodCells =
            {
                new Vector2Int(-8, 2), new Vector2Int(-6, -6), new Vector2Int(7, 6), new Vector2Int(9, -3)
            };
            Vector2Int[] stoneCells =
            {
                new Vector2Int(-9, -5), new Vector2Int(-2, 10), new Vector2Int(8, -8)
            };
            for (int i = 0; i < woodCells.Length; i++)
                AddHarvestNode("Arbol_Madera_" + (i + 1).ToString("00"), lumberTree, woodCells[i], environment,
                    HarvestNodeKind.Tree, ResourceType.Wood, 1, 3, true, 0.28f);
            for (int i = 0; i < stoneCells.Length; i++)
                AddHarvestNode("Piedra_Mina_" + (i + 1).ToString("00"), rock, stoneCells[i], environment,
                    HarvestNodeKind.Mine, ResourceType.Minerals, 1, 3, true, 0.34f);

            AddDecoration("Escombros_01", debris, 11, 9, environment);
            AddDecoration("Escombros_02", debris, -11, -9, environment);
            AddObstacle("Arbol_Seco_01", deadTree, new Vector2Int(12, -10), environment, 0.28f);

            GameObject player = CreatePlayer(world, camera, halfExtent, new Vector2Int(0, -2), false);
            CreateHud(player, null);

            LevelObjectiveController objective = systems.gameObject.AddComponent<LevelObjectiveController>();
            objective.levelNumber = 4;
            objective.player = player.transform;
            objective.inventory = player.GetComponent<ResourceInventory>();
            objective.settlement = siteObject.transform;
            objective.settlementSite = site;

            AddMapBounds(world, halfExtent + 0.25f);
            SaveLevel(scene, Level4Path);
        }

        // NIVEL 5 -------------------------------------------------------------
        // Seis edificios ya fundados; mejorar todos y derrotar cinco amenazas simultaneas.
        private static void CreateLevel5()
        {
            Scene scene = BeginScene("Level_5");
            int halfExtent = 18;
            CameraFollow2D camera = CreateCamera(new Color(0.14f, 0.14f, 0.11f, 1f), 8.6f);
            Transform systems = CreateRoot("00 - Sistemas");
            IsoGridMap grid = systems.gameObject.AddComponent<IsoGridMap>();
            grid.halfExtent = halfExtent;

            Transform world = CreateRoot("World");
            CreateFloor(world, halfExtent, 4);
            Transform environment = CreateChild("02 - Aldea y Recursos", world);
            CreateChild("04 - Enemigos", world);

            GameObject flag = CreateSpriteObject("Bandera_Poblado", settlementMarker, IsoToWorld(0, 0), environment);
            flag.AddComponent<SortByY>();
            SettlementSite site = flag.AddComponent<SettlementSite>();
            site.shelterSprite = shelter;
            site.granarySprite = granary;
            site.workshopSprite = workshop;
            site.buildRadius = 8.5f;
            site.enemyBlockRadius = 5.0f;
            site.passiveTickSeconds = 10f;
            site.allowBuildingConstruction = false;
            site.spawnInitialBuildingsOnStart = true;
            site.initialShelterCount = 2;
            site.initialGranaryCount = 2;
            site.initialWorkshopCount = 2;
            site.allowBuildingUpgrades = true;
            site.upgradeRadius = 2.35f;
            site.upgradeWoodCost = 2;
            site.upgradeMineralCost = 2;
            site.upgradeToolsCost = 1;

            Vector2Int[] woodCells =
            {
                new Vector2Int(-12, 4), new Vector2Int(-10, -5), new Vector2Int(-7, 12),
                new Vector2Int(-2, 15), new Vector2Int(7, 13), new Vector2Int(12, 5),
                new Vector2Int(14, -4), new Vector2Int(8, -13)
            };
            Vector2Int[] mineralCells =
            {
                new Vector2Int(-14, -4), new Vector2Int(-11, 10), new Vector2Int(-5, -13),
                new Vector2Int(1, 14), new Vector2Int(5, -15), new Vector2Int(13, 10),
                new Vector2Int(15, -8), new Vector2Int(-2, 7)
            };

            for (int i = 0; i < woodCells.Length; i++)
                AddHarvestNode("N5_Arbol_Madera_" + (i + 1).ToString("00"), lumberTree, woodCells[i], environment,
                    HarvestNodeKind.Tree, ResourceType.Wood, 1, 3, true, 0.28f);
            for (int i = 0; i < mineralCells.Length; i++)
                AddHarvestNode("N5_Mina_Minerales_" + (i + 1).ToString("00"), rock, mineralCells[i], environment,
                    HarvestNodeKind.Mine, ResourceType.Minerals, 1, 3, true, 0.34f);

            AddObstacle("N5_Arbol_Seco_01", deadTree, new Vector2Int(-16, 1), environment, 0.28f);
            AddObstacle("N5_Arbol_Seco_02", deadTree, new Vector2Int(16, 2), environment, 0.28f);
            AddDecoration("N5_Escombros_01", debris, -15, -12, environment);
            AddDecoration("N5_Escombros_02", debris, 15, 13, environment);
            AddDecoration("N5_Escombros_03", debris, -3, -16, environment);

            GameObject player = CreatePlayer(world, camera, halfExtent, new Vector2Int(0, -6), true);
            CreateHud(player, player.GetComponent<PlayerCombat>());

            LevelObjectiveController objective = systems.gameObject.AddComponent<LevelObjectiveController>();
            objective.levelNumber = 5;
            objective.player = player.transform;
            objective.inventory = player.GetComponent<ResourceInventory>();
            objective.playerCombat = player.GetComponent<PlayerCombat>();
            objective.settlement = flag.transform;
            objective.settlementSite = site;
            objective.returnRadius = 3.0f;
            objective.requiredUpgradedBuildings = 6;
            objective.requiredLevelFiveKills = 5;
            objective.levelFiveInitialSpawnDelay = 12f;
            objective.levelFiveEnemySpawnInterval = 22f;
            objective.levelFiveMaxActiveEnemies = 5;
            objective.levelFiveMinSpawnDistanceFromPlayer = 7.5f;
            objective.wildAnimalSprite = wildAnimal;
            objective.rebelThiefSprite = rebelThief;
            objective.foodSprite = food;

            AddMapBounds(world, halfExtent + 0.25f);
            SaveLevel(scene, Level5Path);
        }

        // COMMON SCENE SETUP --------------------------------------------------
        private static Scene BeginScene(string sceneName)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            return scene;
        }

        private static void CloseLoadedLevelScene(string scenePath)
        {
            Scene loaded = SceneManager.GetSceneByPath(scenePath);
            if (loaded.IsValid() && loaded.isLoaded)
                EditorSceneManager.CloseScene(loaded, true);
        }

        private static CameraFollow2D CreateCamera(Color background, float orthoSize)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthoSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            cameraObject.AddComponent<AudioListener>();

            GameObject lightObject = new GameObject("Global Light 2D");
            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1.1f;
            light.color = Color.white;

            CameraFollow2D follow = cameraObject.AddComponent<CameraFollow2D>();
            follow.offset = new Vector3(0f, 0f, -10f);
            follow.smoothSpeed = 8f;
            return follow;
        }

        private static void CreateFloor(Transform world, int halfExtent, int levelStyle)
        {
            Transform floor = CreateChild("01 - Suelo Isometrico", world);
            for (int x = -halfExtent; x <= halfExtent; x++)
            {
                for (int y = -halfExtent; y <= halfExtent; y++)
                {
                    Sprite tile = SelectTile(x, y, levelStyle);
                    Vector3 position = IsoToWorld(x, y);
                    GameObject tileObject = CreateSpriteObject("Suelo_" + x + "_" + y, tile, position, floor);
                    SpriteRenderer renderer = tileObject.GetComponent<SpriteRenderer>();
                    renderer.sortingOrder = -1000 - Mathf.RoundToInt(position.y * 10f);
                }
            }
        }

        private static Sprite SelectTile(int x, int y, int style)
        {
            // Nivel 1: todos los tiles verdes, tal como se pidio para el bosque.
            if (style == 1)
                return grass;

            int pattern = Mathf.Abs(x * 17 + y * 31 + x * y * 3) % 7;
            if (style == 2) // Ambiente 2: paleta seca y suelo.
                return pattern < 5 ? dry : soil;
            if (style == 3) // Nivel 3: ruinas, predomina el suelo marron.
                return pattern < 5 ? soil : dry;

            // Nivel 4: zona de trabajo con suelo expuesto en torno al punto de construccion.
            if (Mathf.Abs(x) + Mathf.Abs(y) <= 7)
                return soil;
            return pattern < 4 ? dry : soil;
        }

        private static GameObject CreatePlayer(Transform world, CameraFollow2D camera, int halfExtent, Vector2Int startCell, bool addCombat)
        {
            GameObject player = CreateSpriteObject("Player - Superviviente", survivor, IsoToWorld(startCell.x, startCell.y), world);
            player.tag = "Player";
            player.AddComponent<SortByY>();

            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D playerCollider = player.AddComponent<CapsuleCollider2D>();
            playerCollider.direction = CapsuleDirection2D.Vertical;
            playerCollider.size = new Vector2(0.42f, 0.62f);
            playerCollider.offset = new Vector2(0f, 0.28f);

            ResourceInventory inventory = player.AddComponent<ResourceInventory>();
            inventory.ResetToZero();

            if (addCombat)
                player.AddComponent<PlayerCombat>();

            IsoPlayerController controller = player.AddComponent<IsoPlayerController>();
            controller.moveSpeed = 4.5f;
            controller.interactionRadius = 1.35f;
            controller.clampToIsoBounds = true;
            controller.isoHalfExtent = halfExtent + 0.3f;

            if (camera != null)
                camera.target = player.transform;
            return player;
        }

        private static EcoSurviveHUD CreateHud(GameObject player, PlayerCombat combat)
        {
            GameObject hudObject = new GameObject("HUD - Provisorio");
            EcoSurviveHUD hud = hudObject.AddComponent<EcoSurviveHUD>();
            hud.player = player.GetComponent<IsoPlayerController>();
            hud.combat = combat;
            return hud;
        }

        private static void CreateEnemy(string name, Sprite sprite, EnemyFaction faction, Vector3 position,
            Transform parent, ResourceType dropType, int dropAmount, Sprite dropSprite)
        {
            GameObject enemyObject = new GameObject(name);
            enemyObject.transform.SetParent(parent, true);
            enemyObject.transform.position = position;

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
            enemy.ConfigureFaction(faction, position, null);
            enemy.bonusDropType = dropType;
            enemy.bonusDropAmount = dropAmount;
            enemy.bonusDropSprite = dropSprite;
        }

        private static void AddHarvestNode(string name, Sprite sprite, Vector2Int cell, Transform parent,
            HarvestNodeKind kind, ResourceType resource, int amount, int charges, bool respawns, float radius)
        {
            GameObject nodeObject = CreateSpriteObject(name, sprite, IsoToWorld(cell.x, cell.y), parent);
            nodeObject.AddComponent<SortByY>();

            CircleCollider2D collider = nodeObject.AddComponent<CircleCollider2D>();
            collider.radius = radius;
            collider.offset = new Vector2(0f, radius * 0.5f);

            HarvestableNode node = nodeObject.AddComponent<HarvestableNode>();
            node.nodeKind = kind;
            node.yieldType = resource;
            node.yieldPerHit = amount;
            node.maxCharges = charges;
            node.respawns = respawns;
        }

        private static void AddObstacle(string name, Sprite sprite, Vector2Int cell, Transform parent, float radius)
        {
            GameObject obstacle = CreateSpriteObject(name, sprite, IsoToWorld(cell.x, cell.y), parent);
            obstacle.AddComponent<SortByY>();
            CircleCollider2D collider = obstacle.AddComponent<CircleCollider2D>();
            collider.radius = radius;
            collider.offset = new Vector2(0f, radius * 0.55f);
        }

        private static void AddDecoration(string name, Sprite sprite, int cellX, int cellY, Transform parent)
        {
            GameObject decoration = CreateSpriteObject(name, sprite, IsoToWorld(cellX, cellY), parent);
            decoration.AddComponent<SortByY>();
        }

        private static void AddMapBounds(Transform parent, float halfGridExtent)
        {
            GameObject boundsObject = new GameObject("Limites_Mapa");
            boundsObject.transform.SetParent(parent, false);
            EdgeCollider2D edge = boundsObject.AddComponent<EdgeCollider2D>();
            float halfWidth = halfGridExtent * 2f;
            edge.points = new Vector2[]
            {
                new Vector2(0f, halfGridExtent),
                new Vector2(halfWidth, 0f),
                new Vector2(0f, -halfGridExtent),
                new Vector2(-halfWidth, 0f),
                new Vector2(0f, halfGridExtent)
            };
        }

        private static GameObject CreateSpriteObject(string name, Sprite sprite, Vector3 position, Transform parent)
        {
            GameObject gameObject = new GameObject(name);
            if (parent != null)
                gameObject.transform.SetParent(parent, true);
            gameObject.transform.position = position;
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 0;
            return gameObject;
        }

        private static Transform CreateRoot(string name)
        {
            return new GameObject(name).transform;
        }

        private static Transform CreateChild(string name, Transform parent)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static Vector3 IsoToWorld(int x, int y)
        {
            return new Vector3(x - y, (x + y) * 0.5f, 0f);
        }

        private static void SaveLevel(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static void UpdateBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            // Preserve the existing order so Menu_principal remains the startup scene.
            scenes.Clear();
            scenes.AddRange(EditorBuildSettings.scenes);
            string[] requiredLevels = { Level1Path, Level2Path, Level3Path, Level4Path, Level5Path };
            foreach (string path in requiredLevels)

            {
                if (path == Level5Path && !File.Exists(Level5Path))

                    continue;

                int existingIndex = scenes.FindIndex(item => item.path == path);
                if (existingIndex >= 0)
                    scenes[existingIndex] = new EditorBuildSettingsScene(path, true);
                else if (File.Exists(path))
                    scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
