#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using EcoSurvive;

namespace EcoSurvive.EditorTools
{
    public static class EcoSurviveSceneCreator
    {
        private const string Root = "Assets/EcoSurvive";
        private const string Art = Root + "/Art";
        private const string Scenes = Root + "/Scenes";
        private const string ScenePath = Scenes + "/EcoSurvive_Prototipo.unity";

        [MenuItem("EcoSurvive/Crear escena base", false, 1)]
        public static void CreateStarterScene()
        {
            if (!Directory.Exists(Art))
            {
                EditorUtility.DisplayDialog(
                    "EcoSurvive",
                    "No se encontro Assets/EcoSurvive/Art. Copia la carpeta completa del Starter Kit dentro de Assets.",
                    "Aceptar"
                );
                return;
            }

            Directory.CreateDirectory(Scenes);
            ConfigureArtImporters();
            AssetDatabase.Refresh();

            Sprite grass = LoadSprite("tile_grass.png");
            Sprite dry = LoadSprite("tile_dry.png");
            Sprite soil = LoadSprite("tile_soil.png");
            Sprite survivor = LoadSprite("survivor_idle.png");
            Sprite tree = LoadSprite("dead_tree.png");
            Sprite rock = LoadSprite("rock_pile.png");
            Sprite debris = LoadSprite("debris.png");
            Sprite water = LoadSprite("pickup_water.png");
            Sprite food = LoadSprite("pickup_food.png");
            Sprite materials = LoadSprite("pickup_materials.png");

            if (grass == null || dry == null || soil == null || survivor == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "No se pudieron importar algunos sprites. Revisa la carpeta Art y vuelve a ejecutar el comando.", "Aceptar");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            Transform worldRoot = new GameObject("World").transform;
            Transform floorRoot = CreateChild("01 - Suelo isometrico", worldRoot);
            Transform environmentRoot = CreateChild("02 - Entorno", worldRoot);
            Transform pickupsRoot = CreateChild("03 - Recursos recolectables", worldRoot);

            // Mapa de prueba de 17 x 17 celdas. Cada celda usa proyeccion isometrica 2:1.
            for (int x = -8; x <= 8; x++)
            {
                for (int y = -8; y <= 8; y++)
                {
                    int variation = Mathf.Abs((x * 31) + (y * 17)) % 12;
                    Sprite tile = variation < 2 ? dry : (variation == 5 || variation == 9 ? soil : grass);
                    Vector3 position = IsoToWorld(x, y);
                    GameObject tileObject = CreateSpriteObject("Suelo_" + x + "_" + y, tile, position, floorRoot);
                    SpriteRenderer renderer = tileObject.GetComponent<SpriteRenderer>();
                    // Los tiles quedan detras de personajes y objetos interactivos.
                    renderer.sortingOrder = -1000 - Mathf.RoundToInt(position.y * 10f);
                }
            }

            // Decoracion ambiental: arboles secos, rocas y restos de construcciones.
            AddObstacle("Arbol_seco_01", tree, -6, -3, environmentRoot, 0.24f);
            AddObstacle("Arbol_seco_02", tree, 6, 4, environmentRoot, 0.24f);
            AddObstacle("Arbol_seco_03", tree, -7, 1, environmentRoot, 0.24f);
            AddObstacle("Arbol_seco_04", tree, 7, -5, environmentRoot, 0.24f);
            AddObstacle("Rocas_01", rock, -5, 2, environmentRoot, 0.34f);
            AddObstacle("Rocas_02", rock, 5, -4, environmentRoot, 0.34f);
            AddObstacle("Rocas_03", rock, -7, -4, environmentRoot, 0.34f);
            AddObstacle("Rocas_04", rock, 7, 3, environmentRoot, 0.34f);
            AddDecoration("Escombros_01", debris, -4, 6, environmentRoot);
            AddDecoration("Escombros_02", debris, 4, -7, environmentRoot);
            AddDecoration("Escombros_03", debris, 2, 6, environmentRoot);

            // Personaje inicial en el centro del mapa.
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

            player.AddComponent<ResourceInventory>();
            IsoPlayerController controller = player.AddComponent<IsoPlayerController>();
            controller.moveSpeed = 4.5f;
            controller.interactionRadius = 1.05f;

            // Recursos de prueba para validar exploracion, interaccion e inventario.
            AddPickup("Agua_01", water, 2, 1, ResourceType.Water, 2, pickupsRoot);
            AddPickup("Agua_02", water, -5, -1, ResourceType.Water, 1, pickupsRoot);
            AddPickup("Alimentos_01", food, -3, 1, ResourceType.Food, 2, pickupsRoot);
            AddPickup("Alimentos_02", food, 5, 0, ResourceType.Food, 1, pickupsRoot);
            AddPickup("Materiales_01", materials, 1, -3, ResourceType.Materials, 3, pickupsRoot);
            AddPickup("Materiales_02", materials, -4, -3, ResourceType.Materials, 2, pickupsRoot);

            GameObject hud = new GameObject("HUD - Provisorio");
            EcoSurviveHUD hudComponent = hud.AddComponent<EcoSurviveHUD>();
            hudComponent.player = controller;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorUtility.DisplayDialog(
                "EcoSurvive",
                "Escena creada correctamente. Abre EcoSurvive_Prototipo y presiona Play.\n\nWASD / Flechas: mover\nE: recoger el recurso cercano",
                "Listo"
            );
            Debug.Log("[EcoSurvive] Escena base creada en " + ScenePath);
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 8.2f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.11f, 0.16f, 0.16f, 1f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;

            cameraObject.AddComponent<AudioListener>();

            // Iluminacion global para el Renderer 2D de URP.
            GameObject lightObject = new GameObject("Global Light 2D");
            Light2D globalLight = lightObject.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.1f;
            globalLight.color = Color.white;

            CameraFollow2D follow = cameraObject.AddComponent<CameraFollow2D>();
            follow.offset = new Vector3(0f, 0f, -10f);
            follow.smoothSpeed = 8f;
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

        private static void AddPickup(
            string name,
            Sprite sprite,
            int cellX,
            int cellY,
            ResourceType resourceType,
            int amount,
            Transform parent)
        {
            GameObject pickupObject = CreateSpriteObject(name, sprite, IsoToWorld(cellX, cellY), parent);
            pickupObject.AddComponent<SortByY>();

            CircleCollider2D collider = pickupObject.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.48f;
            collider.offset = new Vector2(0f, 0.25f);

            ResourcePickup pickup = pickupObject.AddComponent<ResourcePickup>();
            pickup.resourceType = resourceType;
            pickup.amount = amount;
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                    return;
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
#endif
