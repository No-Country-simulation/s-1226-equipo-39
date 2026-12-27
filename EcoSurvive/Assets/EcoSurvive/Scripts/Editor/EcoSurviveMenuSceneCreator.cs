using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using EcoSurvive;

namespace EcoSurvive.EditorTools
{
    /// <summary>
    /// Genera Menu_principal a partir de la referencia visual de Doc. Extras.
    /// El fondo conserva el diseno; los botones son componentes UI independientes
    /// colocados como zonas interactivas encima de los botones dibujados.
    /// </summary>
    public static class EcoSurviveMenuSceneCreator
    {
        private const string ScenePath = "Assets/EcoSurvive/Scenes/Menu_principal.unity";
        private const string BackgroundPath = "Assets/EcoSurvive/Art/UI/Menu_principal_background.png";
        private const float BackgroundAspect = 2048f / 1456f;

        [MenuItem("EcoSurvive/UX-UI/Crear Menu_principal")]
        public static void CreateMenuPrincipal()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Detene Play Mode antes de crear el menu.", "Aceptar");
                return;
            }

            if (!File.Exists(BackgroundPath))
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "No se encontro la imagen de fondo:\n" + BackgroundPath +
                    "\n\nVerifica que hayas copiado el parche dentro del proyecto.",
                    "Aceptar");
                return;
            }

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("EcoSurvive",
                    "Ya existe Menu_principal.unity. ¿Querés reemplazarla?",
                    "Reemplazar", "Cancelar"))
                return;

            ConfigureBackgroundImport();
            AssetDatabase.Refresh();

            Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            if (background == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "Unity no pudo importar Menu_principal_background.png como Sprite.",
                    "Aceptar");
                return;
            }

            EnsureFolder("Assets/EcoSurvive/Scenes");

            // Se crea una escena nueva; ninguna de las cuatro escenas de nivel
            // ni EcoSurvive_Prototipo se modifica.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject canvasObject = new GameObject(
                "Canvas - Menu Principal",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;
            canvas.sortingOrder = 0;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 1024f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;

            MenuPrincipalController controller = canvasObject.AddComponent<MenuPrincipalController>();

            // Imagen de referencia completa: ya contiene el arte, el panel y los textos.
            // AspectRatioFitter conserva sus proporciones y recorta solo los bordes
            // cuando la pantalla no tiene la misma relacion de aspecto.
            GameObject artworkObject = new GameObject(
                "Fondo y diseño del menú",
                typeof(RectTransform),
                typeof(Image),
                typeof(AspectRatioFitter));

            RectTransform artworkRect = artworkObject.GetComponent<RectTransform>();
            artworkRect.SetParent(canvasObject.transform, false);
            artworkRect.anchorMin = Vector2.zero;
            artworkRect.anchorMax = Vector2.one;
            artworkRect.offsetMin = Vector2.zero;
            artworkRect.offsetMax = Vector2.zero;

            Image artwork = artworkObject.GetComponent<Image>();
            artwork.sprite = background;
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;

            AspectRatioFitter aspect = artworkObject.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = BackgroundAspect;

            // Las coordenadas están expresadas como fracción de la imagen original.
            // El arte de los botones y sus rótulos está en el fondo; estas zonas
            // transparentes añaden interacción real mediante Unity UI.
            Button newGame = CreateHotspot(
                artworkRect, "BTN - Nueva partida",
                new Vector2(0.377f, 0.482f), new Vector2(0.625f, 0.534f), true);

            Button continueGame = CreateHotspot(
                artworkRect, "BTN - Continuar partida",
                new Vector2(0.377f, 0.429f), new Vector2(0.498f, 0.468f), false);

            CreateHotspot(
                artworkRect, "BTN - Configuracion",
                new Vector2(0.502f, 0.429f), new Vector2(0.625f, 0.468f), false);

            CreateHotspot(
                artworkRect, "BTN - Como jugar",
                new Vector2(0.377f, 0.370f), new Vector2(0.498f, 0.410f), false);

            CreateHotspot(
                artworkRect, "BTN - Creditos",
                new Vector2(0.502f, 0.370f), new Vector2(0.625f, 0.410f), false);

            UnityEventTools.AddPersistentListener(newGame.onClick, controller.StartNewGame);

            // Continuar, Configuración, Cómo jugar y Créditos quedan visibles en
            // el diseño, pero desactivados hasta que implementemos esas pantallas.
            continueGame.interactable = false;

            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ConfigureBuildSettings();

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Debug.Log("EcoSurvive: se creó Menu_principal y se agregó como primera escena de Build Settings.");
            EditorUtility.DisplayDialog("EcoSurvive",
                "Menu_principal fue creada correctamente.\n\n" +
                "La escena quedó abierta y está primera en Build Settings.\n" +
                "Nueva partida carga Level_1. Continuar partida queda desactivado por ahora.",
                "Aceptar");
        }

        private static void ConfigureBackgroundImport()
        {
            TextureImporter importer = AssetImporter.GetAtPath(BackgroundPath) as TextureImporter;
            if (importer == null)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        private static Button CreateHotspot(
            RectTransform parent,
            string objectName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            bool interactable)
        {
            GameObject buttonObject = new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(Image),
                typeof(Button));

            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image hitImage = buttonObject.GetComponent<Image>();
            hitImage.color = Color.white;
            hitImage.raycastTarget = true;

            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = hitImage;
            button.interactable = interactable;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.13f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.24f);
            colors.selectedColor = new Color(1f, 1f, 1f, 0.10f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            return button;
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            EventSystem eventSystem = eventSystemObject.GetComponent<EventSystem>();
            eventSystem.sendNavigationEvents = true;

            InputSystemUIInputModule inputModule =
                eventSystemObject.AddComponent<InputSystemUIInputModule>();
            if (inputModule.actionsAsset == null)
                inputModule.AssignDefaultActions();
        }

        private static void ConfigureBuildSettings()
        {
            List<EditorBuildSettingsScene> ordered = new List<EditorBuildSettingsScene>();
            ordered.Add(new EditorBuildSettingsScene(ScenePath, true));

            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i].path == ScenePath)
                    continue;

                ordered.Add(existing[i]);
            }

            // Asegura que la navegacion secuencial funcione incluso si algun nivel
            // no estaba agregado previamente a Build Settings.
            string[] requiredLevels =
            {
                "Assets/EcoSurvive/Scenes/Level_1.unity",
                "Assets/EcoSurvive/Scenes/Level_2.unity",
                "Assets/EcoSurvive/Scenes/Level_3.unity",
                "Assets/EcoSurvive/Scenes/Level_4.unity"
            };

            for (int i = 0; i < requiredLevels.Length; i++)
            {
                bool alreadyIncluded = false;
                for (int j = 0; j < ordered.Count; j++)
                {
                    if (ordered[j].path == requiredLevels[i])
                    {
                        alreadyIncluded = true;
                        break;
                    }
                }

                if (!alreadyIncluded && File.Exists(requiredLevels[i]))
                    ordered.Add(new EditorBuildSettingsScene(requiredLevels[i], true));
            }

            EditorBuildSettings.scenes = ordered.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
