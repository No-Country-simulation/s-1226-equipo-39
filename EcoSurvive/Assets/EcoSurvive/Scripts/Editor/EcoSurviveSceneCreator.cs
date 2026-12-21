#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using EcoSurvive;
using EcoSurvive.Building;
using EcoSurvive.Combat;
using EcoSurvive.Population;
using EcoSurvive.Resources;
using EcoSurvive.Search;

namespace EcoSurvive.EditorTools
{
    public static class EcoSurviveSceneCreator
    {
        private const string Root = "Assets/EcoSurvive";
        private const string Art = Root + "/Art";
        private const string Scenes = Root + "/Scenes";
        private const string ScenePath = Scenes + "/EcoSurvive_Prototipo.unity";
        private const int MapHalfExtent = 22;

        [MenuItem("EcoSurvive/Crear escena base", false, 1)]
        public static void CreateStarterScene()
        {
            if (!Directory.Exists(Art))
            {
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(
                        "EcoSurvive",
                        "No se encontro Assets/EcoSurvive/Art. Copia la carpeta completa del Starter Kit dentro de Assets.",
                        "Aceptar"
                    );
                }
                return;
            }

            Directory.CreateDirectory(Scenes);
            ConfigureArtImporters();
            AssetDatabase.Refresh();

            Sprite grass = LoadSprite("tile_grass.png");
            Sprite dry = LoadSprite("tile_dry.png");
            Sprite soil = LoadSprite("tile_soil.png");
            Sprite survivor = LoadSprite("survivor_idle.png");
            Sprite villager = LoadSprite("villager_idle.png");
            Sprite tree = LoadSprite("dead_tree.png");
            Sprite lumberTree = LoadSprite("node_lumber_tree.png");
            Sprite mineSprite = LoadSprite("node_mine.png");
            Sprite cropSprite = LoadSprite("node_crop_cereals.png");
            Sprite rock = LoadSprite("rock_pile.png");
            Sprite debris = LoadSprite("debris.png");

            Sprite water = LoadSprite("pickup_water.png");
            Sprite food = LoadSprite("pickup_food.png");
            Sprite materials = LoadSprite("pickup_materials.png");
            Sprite energy = LoadSprite("pickup_energy.png");
            Sprite tools = LoadSprite("pickup_tools.png");
            Sprite medicine = LoadSprite("pickup_medicine.png");
            Sprite fuel = LoadSprite("pickup_fuel.png");

            Sprite wildAnimal = LoadSprite("enemy_wild_animal.png");
            Sprite rebelThief = LoadSprite("enemy_rebel_thief.png");

            Sprite settlementMarker = LoadSprite("settlement_marker.png");
            Sprite shelterSprite = LoadSprite("building_shelter.png");
            Sprite granarySprite = LoadSprite("building_granary.png");
            Sprite workshopSprite = LoadSprite("building_workshop.png");

            if (grass == null || dry == null || soil == null || survivor == null)
            {
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog("EcoSurvive", "No se pudieron importar algunos sprites. Revisa la carpeta Art y vuelve a ejecutar el comando.", "Aceptar");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CameraFollow2D cameraFollow = CreateCamera();

            Transform systemsRoot = new GameObject("00 - Sistemas").transform;
            IsoGridMap gridMap = systemsRoot.gameObject.AddComponent<IsoGridMap>();
            gridMap.halfExtent = MapHalfExtent;

            ResourceEncounterSpawner spawner = systemsRoot.gameObject.AddComponent<ResourceEncounterSpawner>();
            spawner.resourceSprites = new[]
            {
                water,
                food,
                materials,
                energy != null ? energy : materials,
                tools != null ? tools : materials,
                medicine != null ? medicine : food,
                fuel != null ? fuel : materials
            };
            spawner.wildAnimalSprite = wildAnimal != null ? wildAnimal : survivor;
            spawner.rebelThiefSprite = rebelThief != null ? rebelThief : survivor;
            spawner.initialEncounters = 10;
            spawner.maxActiveEncounters = 16;
            spawner.spawnInterval = 6.5f;
            spawner.minCellsFromCenter = 6;
            spawner.minWorldDistanceFromPlayer = 7.5f;

            VillageManager villageManager = systemsRoot.gameObject.AddComponent<VillageManager>();
            villageManager.villagerCount = 25;
            villageManager.villagerSprite = villager != null ? villager : survivor;

            Transform worldRoot = new GameObject("World").transform;
            Transform floorRoot = CreateChild("01 - Suelo isometrico", worldRoot);
            Transform environmentRoot = CreateChild("02 - Entorno y Nodos", worldRoot);

            Vector2Int settlementCell = new Vector2Int(14, 14);

            // Mapa completo de 45 x 45 celdas con biomas zonificados.
            for (int x = -MapHalfExtent; x <= MapHalfExtent; x++)
            {
                for (int y = -MapHalfExtent; y <= MapHalfExtent; y++)
                {
                    Sprite tile = SelectBiomeTile(x, y, settlementCell, grass, dry, soil);
                    Vector3 position = IsoToWorld(x, y);
                    GameObject tileObject = CreateSpriteObject("Suelo_" + x + "_" + y, tile, position, floorRoot);
                    SpriteRenderer renderer = tileObject.GetComponent<SpriteRenderer>();
                    renderer.sortingOrder = -1000 - Mathf.RoundToInt(position.y * 10f);
                }
            }

            // Sitio de asentamiento al norte (alejado, rodeado de obstaculos y guardianes).
            GameObject settlementObj = CreateSpriteObject(
                "Sitio_Asentamiento",
                settlementMarker != null ? settlementMarker : debris,
                IsoToWorld(settlementCell.x, settlementCell.y),
                worldRoot
            );
            settlementObj.AddComponent<SortByY>();
            SettlementSite settlementSite = settlementObj.AddComponent<SettlementSite>();
            settlementSite.shelterSprite = shelterSprite != null ? shelterSprite : debris;
            settlementSite.granarySprite = granarySprite != null ? granarySprite : debris;
            settlementSite.workshopSprite = workshopSprite != null ? workshopSprite : debris;

            // Zonas de bosque (Madera), minas (Minerales), cultivos (Cereales) y obstaculos.
            PopulateWorldEnvironment(
                environmentRoot,
                settlementCell,
                tree,
                lumberTree != null ? lumberTree : tree,
                mineSprite != null ? mineSprite : rock,
                cropSprite != null ? cropSprite : food,
                rock,
                debris,
                wildAnimal != null ? wildAnimal : survivor,
                rebelThief != null ? rebelThief : survivor,
                materials,
                tools != null ? tools : materials,
                food
            );

            // Jugador (Lider de la aldea) en el centro con 0 recursos iniciales.
            GameObject player = CreateSpriteObject("Player - Superviviente", survivor, Vector3.zero, worldRoot);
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

            PlayerCombat combat = player.AddComponent<PlayerCombat>();

            IsoPlayerController controller = player.AddComponent<IsoPlayerController>();
            controller.moveSpeed = 4.5f;
            controller.interactionRadius = 1.35f;
            controller.clampToIsoBounds = true;
            controller.isoHalfExtent = MapHalfExtent + 0.3f;

            if (cameraFollow != null)
                cameraFollow.target = player.transform;

            AddMapBounds(worldRoot, MapHalfExtent + 0.3f);

            GameObject hud = new GameObject("HUD - Provisorio");
            EcoSurviveHUD hudComponent = hud.AddComponent<EcoSurviveHUD>();
            hudComponent.player = controller;
            hudComponent.combat = combat;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (!Application.isBatchMode)
            {
                EditorUtility.DisplayDialog(
                    "EcoSurvive",
                    "Escena completa (45x45) creada!\n\n- Lider + 25 aldeanos guiados por A* y BFS\n- Arboles talables (Madera), Minas (Minerales), Cultivos (Cereales)\n- Sitio de Asentamiento al norte para construir Refugio, Granero y Taller\n- Enemigos mas dificiles y barra de salud sobre el Lider",
                    "Listo"
                );
            }
            Debug.Log("[EcoSurvive] Escena 45x45 con aldea de 25 habitantes creada en " + ScenePath);
        }

        private static Sprite SelectBiomeTile(int x, int y, Vector2Int settlementCell, Sprite grass, Sprite dry, Sprite soil)
        {
            if (Vector2Int.Distance(new Vector2Int(x, y), settlementCell) <= 4.5f)
                return grass;

            // Zona minera al sur
            if (y <= -8)
                return ((x + y) & 1) == 0 ? dry : soil;

            // Zona agricola al este
            if (x >= 8 && y >= -6 && y <= 6)
                return soil;

            int variation = Mathf.Abs((x * 31) + (y * 17)) % 12;
            return variation < 3 ? dry : (variation == 5 || variation == 9 ? soil : grass);
        }

        private static void PopulateWorldEnvironment(
            Transform parent,
            Vector2Int settlementCell,
            Sprite deadTree,
            Sprite lumberTree,
            Sprite mineSprite,
            Sprite cropSprite,
            Sprite rock,
            Sprite debris,
            Sprite wildAnimal,
            Sprite rebelThief,
            Sprite materials,
            Sprite tools,
            Sprite food)
        {
            int treeCount = 1;
            int mineCount = 1;
            int cropCount = 1;
            int obsCount = 1;

            // 1) Bosque maderero (Oeste / Noroeste)
            for (int x = -19; x <= -6; x += 3)
            {
                for (int y = -6; y <= 14; y += 3)
                {
                    if ((Mathf.Abs(x + y) % 2) == 0)
                    {
                        AddHarvestNode("Arbol_Madera_" + treeCount.ToString("00"), lumberTree, x, y, parent,
                            HarvestNodeKind.Tree, ResourceType.Wood, 1, 3, 0.28f, false);
                        treeCount++;
                    }
                    else if ((Mathf.Abs(x * 7 + y * 5) % 5) == 0)
                    {
                        AddObstacle("Arbol_Seco_" + obsCount.ToString("00"), deadTree, x, y, parent, 0.24f);
                        obsCount++;
                    }
                }
            }

            // 2) Zona de minas (Sur / Suroeste)
            for (int x = -14; x <= 10; x += 6)
            {
                for (int y = -19; y <= -9; y += 5)
                {
                    AddHarvestNode("Mina_" + mineCount.ToString("00"), mineSprite, x, y, parent,
                        HarvestNodeKind.Mine, ResourceType.Minerals, 1, 4, 0.42f, false);
                    mineCount++;

                    if (x + 2 <= 18)
                    {
                        AddObstacle("Rocas_" + obsCount.ToString("00"), rock, x + 2, y + 1, parent, 0.34f);
                        obsCount++;
                    }
                }
            }

            // 3) Parcelas de cultivos de cereales (Este)
            for (int x = 9; x <= 18; x += 3)
            {
                for (int y = -4; y <= 5; y += 3)
                {
                    AddHarvestNode("Cultivo_Cereal_" + cropCount.ToString("00"), cropSprite, x, y, parent,
                        HarvestNodeKind.Crop, ResourceType.Cereals, 1, 3, 0.42f, true);
                    cropCount++;
                }
            }

            // 4) Barrera de obstaculos y arboles en ruta hacia el Sitio de Asentamiento
            for (int i = 4; i <= 11; i += 2)
            {
                AddObstacle("Roca_Ruta_" + obsCount.ToString("00"), rock, i, i - 1, parent, 0.34f);
                obsCount++;
                AddHarvestNode("Arbol_Ruta_" + treeCount.ToString("00"), lumberTree, i - 1, i + 1, parent,
                    HarvestNodeKind.Tree, ResourceType.Wood, 1, 3, 0.28f, false);
                treeCount++;
            }

            // 5) Escombros y rocas dispersas en el resto del mapa
            for (int x = -18; x <= 18; x += 6)
            {
                for (int y = -6; y <= 18; y += 6)
                {
                    if (Mathf.Abs(x) <= 3 && Mathf.Abs(y) <= 3)
                        continue;
                    if (Vector2Int.Distance(new Vector2Int(x, y), settlementCell) <= 4.5f)
                        continue;
                    if (x <= -6 && y <= 14)
                        continue;
                    if (x >= 8 && y <= 6)
                        continue;

                    int hash = Mathf.Abs(x * 13 + y * 29) % 3;
                    if (hash == 0)
                    {
                        AddObstacle("Roca_Disp_" + obsCount.ToString("00"), rock, x, y, parent, 0.34f);
                        obsCount++;
                    }
                    else if (hash == 1)
                    {
                        AddDecoration("Escombros_" + obsCount.ToString("00"), debris, x, y, parent);
                        obsCount++;
                    }
                }
            }

            // 6) Guardianes defendiendo el acceso al Sitio de Asentamiento (dificultad aumentada)
            AddSettlementGuard("Ladron_Asentamiento_01", rebelThief, EnemyFaction.RebelThief,
                settlementCell.x - 2, settlementCell.y - 2, parent, ResourceType.Materials, materials);
            AddSettlementGuard("Ladron_Asentamiento_02", rebelThief, EnemyFaction.RebelThief,
                settlementCell.x + 2, settlementCell.y - 1, parent, ResourceType.Tools, tools != null ? tools : materials);
            AddSettlementGuard("Bestia_Asentamiento_01", wildAnimal, EnemyFaction.WildAnimal,
                settlementCell.x - 1, settlementCell.y + 2, parent, ResourceType.Food, food);
        }

        private static void AddHarvestNode(
            string name,
            Sprite sprite,
            int cellX,
            int cellY,
            Transform parent,
            HarvestNodeKind kind,
            ResourceType yieldType,
            int yieldPerHit,
            int maxCharges,
            float colliderRadius,
            bool isTrigger)
        {
            GameObject nodeObj = CreateSpriteObject(name, sprite, IsoToWorld(cellX, cellY), parent);
            nodeObj.AddComponent<SortByY>();

            CircleCollider2D col = nodeObj.AddComponent<CircleCollider2D>();
            col.radius = colliderRadius;
            col.isTrigger = isTrigger;
            col.offset = new Vector2(0f, colliderRadius * 0.5f);

            HarvestableNode node = nodeObj.AddComponent<HarvestableNode>();
            node.nodeKind = kind;
            node.yieldType = yieldType;
            node.yieldPerHit = yieldPerHit;
            node.maxCharges = maxCharges;
        }

        private static void AddSettlementGuard(
            string name,
            Sprite sprite,
            EnemyFaction faction,
            int cellX,
            int cellY,
            Transform parent,
            ResourceType bonusDrop,
            Sprite bonusDropSprite)
        {
            Vector3 worldPos = IsoToWorld(cellX, cellY);
            GameObject enemyObj = CreateSpriteObject(name, sprite, worldPos, parent);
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
            enemy.ConfigureFaction(faction, worldPos, null);
            enemy.bonusDropType = bonusDrop;
            enemy.bonusDropAmount = 2;
            enemy.bonusDropSprite = bonusDropSprite;
        }

        private static CameraFollow2D CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8.8f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.11f, 0.16f, 0.16f, 1f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            cameraObject.AddComponent<AudioListener>();

            GameObject lightObject = new GameObject("Global Light 2D");
            Light2D globalLight = lightObject.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.1f;
            globalLight.color = Color.white;

            CameraFollow2D follow = cameraObject.AddComponent<CameraFollow2D>();
            follow.offset = new Vector3(0f, 0f, -10f);
            follow.smoothSpeed = 8f;
            return follow;
        }

        private static void ConfigureArtImporters()
        {
            string[] files = Directory.GetFiles(Art, "*.png", SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++)
            {
                string assetPath = files[i].Replace('\\', '/');
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null)
                    continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 64f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                TextureImporterSettings spriteSettings = new TextureImporterSettings();

                importer.ReadTextureSettings(spriteSettings);

                spriteSettings.spriteAlignment = Path.GetFileName(assetPath).StartsWith("tile_")
                    ? (int)SpriteAlignment.Center
                    : (int)SpriteAlignment.BottomCenter;

                importer.SetTextureSettings(spriteSettings);
                importer.SaveAndReimport();
            }
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + fileName);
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

        private static GameObject CreateSpriteObject(string name, Sprite sprite, Vector3 position, Transform parent)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, true);
            gameObject.transform.position = position;

            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 0;
            return gameObject;
        }

        private static void AddObstacle(string name, Sprite sprite, int cellX, int cellY, Transform parent, float radius)
        {
            GameObject obstacle = CreateSpriteObject(name, sprite, IsoToWorld(cellX, cellY), parent);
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

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == scenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
