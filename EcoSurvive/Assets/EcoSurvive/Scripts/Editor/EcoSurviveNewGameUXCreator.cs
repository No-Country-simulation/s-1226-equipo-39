using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using EcoSurvive;

namespace EcoSurvive.EditorTools
{
    /// <summary>Aplica la nueva referencia UX/UI a Menu_nueva_partida sin modificar otros niveles.</summary>
    public static class EcoSurviveNewGameUXCreator
    {
        private const string ScenePath = "Assets/EcoSurvive/Scenes/Menu_nueva_partida.unity";
        private const string ArtPath = "Assets/EcoSurvive/Resources/UI/References/nueva_partida.png";
        private const string DefaultAvatarPath = "Assets/EcoSurvive/Resources/UI/Avatars/survivor_default.png";
        private const string FutureBoyAvatarPath = "Assets/EcoSurvive/Resources/UI/Avatars/survivor_boy.png";
        private const string FutureGirlAvatarPath = "Assets/EcoSurvive/Resources/UI/Avatars/survivor_girl.png";
        private static Font uiFont;

        [MenuItem("EcoSurvive/UX-UI/Aplicar diseño nuevo de Menu_nueva_partida")]
        public static void Create()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Detené Play Mode antes de actualizar el menú.", "Aceptar");
                return;
            }

            if (!File.Exists(ArtPath) || !File.Exists(DefaultAvatarPath))
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "Faltan los recursos de UX/UI. Comprobá que exista:\n" + ArtPath + "\n" + DefaultAvatarPath,
                    "Aceptar");
                return;
            }

            if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("EcoSurvive",
                "Se reemplazará únicamente Menu_nueva_partida.unity. ¿Continuar?", "Reemplazar", "Cancelar"))
                return;

            ConfigureSprite(ArtPath);
            ConfigureSprite(DefaultAvatarPath);
            if (File.Exists(FutureBoyAvatarPath)) ConfigureSprite(FutureBoyAvatarPath);
            if (File.Exists(FutureGirlAvatarPath)) ConfigureSprite(FutureGirlAvatarPath);
            AssetDatabase.Refresh();

            Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath);
            Sprite avatar = AssetDatabase.LoadAssetAtPath<Sprite>(DefaultAvatarPath);
            Sprite futureBoy = AssetDatabase.LoadAssetAtPath<Sprite>(FutureBoyAvatarPath);
            Sprite futureGirl = AssetDatabase.LoadAssetAtPath<Sprite>(FutureGirlAvatarPath);
            if (art == null || avatar == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Unity no pudo importar el diseño o el avatar como Sprite.", "Aceptar");
                return;
            }

            uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "No se pudo cargar LegacyRuntime.ttf.", "Aceptar");
                return;
            }

            EnsureFolder("Assets/EcoSurvive/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject canvasObject = new GameObject("Canvas - Nueva Partida UX", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(818f, 898f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            Image background = CreateImage(canvasObject.transform, "Fondo crema", new Color(0.97f, 0.94f, 0.85f, 1f), Vector2.zero, Vector2.zero);
            Stretch(background.rectTransform);
            background.raycastTarget = false;

            GameObject artObject = new GameObject("Diseño - Nueva partida", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            RectTransform artRect = artObject.GetComponent<RectTransform>();
            artRect.SetParent(canvasObject.transform, false);
            Center(artRect, Vector2.zero, new Vector2(818f, 898f));
            Image artImage = artObject.GetComponent<Image>();
            artImage.sprite = art;
            artImage.preserveAspect = true;
            artImage.raycastTarget = false;
            AspectRatioFitter fitter = artObject.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 818f / 898f;

            // Retrato actual dentro de la primera tarjeta.
            Image currentAvatar = CreateImage(artRect, "Avatar disponible - survivor_default", Color.white,
                new Vector2(-190f, 26f), new Vector2(150f, 230f));
            currentAvatar.sprite = avatar;
            currentAvatar.preserveAspect = true;
            currentAvatar.raycastTarget = false;

            // Las dos apariencias adicionales se muestran como próximas, no seleccionables.
            if (futureBoy != null)
            {
                Image future = CreateImage(artRect, "Avatar futuro - survivor_boy", new Color(0.66f, 0.66f, 0.62f, 0.78f),
                    new Vector2(132f, 26f), new Vector2(112f, 212f));
                future.sprite = futureBoy;
                future.preserveAspect = true;
                future.raycastTarget = false;
            }
            if (futureGirl != null)
            {
                Image future = CreateImage(artRect, "Avatar futuro - survivor_girl", new Color(0.66f, 0.66f, 0.62f, 0.78f),
                    new Vector2(244f, 26f), new Vector2(112f, 212f));
                future.sprite = futureGirl;
                future.preserveAspect = true;
                future.raycastTarget = false;
            }
            Text defaultLabel = CreateText(artRect, "Estado avatar actual", "DISPONIBLE",
                new Vector2(-190f, -124f), new Vector2(270f, 28f), 13, new Color(0.14f, 0.38f, 0.20f), FontStyle.Bold, TextAnchor.MiddleCenter);
            Text futureLabel = CreateText(artRect, "Estado avatar futuro", "PRÓXIMAMENTE",
                new Vector2(188f, -124f), new Vector2(270f, 28f), 13, new Color(0.38f, 0.38f, 0.34f), FontStyle.Bold, TextAnchor.MiddleCenter);

            InputField playerInput = CreateInputField(artRect, "Campo - Jugador", new Vector2(-187f, -221f), new Vector2(340f, 52f), "Líder");
            InputField villageInput = CreateInputField(artRect, "Campo - Aldea", new Vector2(187f, -221f), new Vector2(340f, 52f), "Refugio brote");

            Text validation = CreateText(artRect, "Validación", string.Empty, new Vector2(0f, -285f), new Vector2(650f, 28f),
                13, new Color(0.70f, 0.18f, 0.14f), FontStyle.Bold, TextAnchor.MiddleCenter);
            validation.enabled = false;

            MenuNuevaPartidaController controller = canvasObject.AddComponent<MenuNuevaPartidaController>();
            controller.playerNameInput = playerInput;
            controller.villageNameInput = villageInput;
            controller.validationMessage = validation;
            controller.selectedAvatarId = GameSession.DefaultAvatarId;

            Button startButton = CreateHotspot(artRect, "BTN - Comenzar", new Vector2(0f, -342f), new Vector2(714f, 108f));
            UnityEventTools.AddPersistentListener(startButton.onClick, controller.StartNewGame);

            Button backButton = CreateButton(artRect, "BTN - Volver", "←", new Vector2(365f, 420f), new Vector2(54f, 46f));
            UnityEventTools.AddPersistentListener(backButton.onClick, controller.GoBackToMainMenu);

            CreateEventSystem();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            ConfigureBuildSettings();
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            EditorUtility.DisplayDialog("EcoSurvive",
                "Menu_nueva_partida fue actualizada con la nueva referencia UX/UI.\n\n" +
                "El avatar activo sigue siendo survivor_default. Las apariencias adicionales se muestran como próximamente y no son seleccionables.",
                "Aceptar");
        }

        private static InputField CreateInputField(Transform parent, string name, Vector2 position, Vector2 size, string placeholder)
        {
            Image image = CreateImage(parent, name, new Color(0.99f, 0.97f, 0.90f, 0.98f), position, size);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.10f, 0.18f, 0.13f, 1f);
            outline.effectDistance = new Vector2(1.3f, -1.3f);
            InputField input = image.gameObject.AddComponent<InputField>();
            input.targetGraphic = image;
            input.lineType = InputField.LineType.SingleLine;
            input.characterLimit = 24;
            Text text = CreateText(image.transform, "Texto", "", Vector2.zero, Vector2.zero, 21,
                new Color(0.10f, 0.16f, 0.12f), FontStyle.Normal, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(18f, 4f);
            text.rectTransform.offsetMax = new Vector2(-18f, -4f);
            Text place = CreateText(image.transform, "Placeholder", placeholder, Vector2.zero, Vector2.zero, 20,
                new Color(0.43f, 0.49f, 0.43f), FontStyle.Italic, TextAnchor.MiddleLeft);
            Stretch(place.rectTransform);
            place.rectTransform.offsetMin = new Vector2(18f, 4f);
            place.rectTransform.offsetMax = new Vector2(-18f, -4f);
            input.textComponent = text;
            input.placeholder = place;
            return input;
        }

        private static Button CreateHotspot(Transform parent, string name, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(parent, name, new Color(1f, 1f, 1f, 0.015f), position, size);
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
        {
            Image image = CreateImage(parent, name, new Color(0.97f, 0.94f, 0.85f, 0.96f), position, size);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.18f, 0.13f, 1f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Text text = CreateText(image.transform, "Texto", label, Vector2.zero, Vector2.zero, 22,
                new Color(0.10f, 0.18f, 0.13f), FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            return button;
        }

        private static Image CreateImage(Transform parent, string name, Color color, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Center(rect, position, size);
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size,
            int fontSize, Color color, FontStyle style, TextAnchor align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Center(rect, position, size);
            Text text = go.GetComponent<Text>();
            text.font = uiFont;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.fontStyle = style;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static void Center(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void ConfigureSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void CreateEventSystem()
        {
            GameObject go = new GameObject("EventSystem", typeof(EventSystem));
            EventSystem eventSystem = go.GetComponent<EventSystem>();
            eventSystem.sendNavigationEvents = true;
            InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null) module.AssignDefaultActions();
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            List<EditorBuildSettingsScene> output = new List<EditorBuildSettingsScene>();
            HashSet<string> included = new HashSet<string>();
            string[] priority = {
                "Assets/EcoSurvive/Scenes/Menu_principal.unity",
                ScenePath,
                "Assets/EcoSurvive/Scenes/Level_1.unity",
                "Assets/EcoSurvive/Scenes/Level_2.unity",
                "Assets/EcoSurvive/Scenes/Level_3.unity",
                "Assets/EcoSurvive/Scenes/Level_4.unity",
                "Assets/EcoSurvive/Scenes/Level_5.unity"
            };
            for (int i = 0; i < priority.Length; i++)
            {
                bool oldEnabled = true;
                for (int j = 0; j < existing.Length; j++)
                    if (existing[j].path == priority[i]) oldEnabled = existing[j].enabled;
                if (File.Exists(priority[i]) && included.Add(priority[i]))
                    output.Add(new EditorBuildSettingsScene(priority[i], oldEnabled));
            }
            for (int i = 0; i < existing.Length; i++)
                if (included.Add(existing[i].path)) output.Add(existing[i]);
            EditorBuildSettings.scenes = output.ToArray();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
