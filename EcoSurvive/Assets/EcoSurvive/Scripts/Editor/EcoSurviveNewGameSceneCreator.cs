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
    /// <summary>
    /// Genera Menu_nueva_partida con Canvas UI, campos de nombre y vista previa
    /// del unico avatar que actualmente dispone de animaciones completas.
    /// No modifica Menu_principal ni las escenas de los niveles.
    /// </summary>
    public static class EcoSurviveNewGameSceneCreator
    {
        private const string ScenePath = "Assets/EcoSurvive/Scenes/Menu_nueva_partida.unity";
        private const string BackgroundPath = "Assets/EcoSurvive/Art/UI/Menu_principal_background.png";
        private const string AvatarPath = "Assets/EcoSurvive/Art/survivor_idle.png";
        private const float BackgroundAspect = 2048f / 1456f;

        private static Font uiFont;

        [MenuItem("EcoSurvive/UX-UI/Crear Menu_nueva_partida")]
        public static void CreateMenuNuevaPartida()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Detene Play Mode antes de crear el menu.", "Aceptar");
                return;
            }

            if (!File.Exists(BackgroundPath) || !File.Exists(AvatarPath))
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "No se encontraron los recursos necesarios:\n" + BackgroundPath + "\n" + AvatarPath +
                    "\n\nVerifica que el parche anterior y el arte del personaje esten instalados.",
                    "Aceptar");
                return;
            }

            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("EcoSurvive",
                    "Ya existe Menu_nueva_partida.unity. ¿Querés reemplazarla?",
                    "Reemplazar", "Cancelar"))
                return;

            ConfigureSpriteImport(BackgroundPath);
            ConfigureSpriteImport(AvatarPath);
            AssetDatabase.Refresh();

            Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            Sprite avatar = AssetDatabase.LoadAssetAtPath<Sprite>(AvatarPath);
            if (background == null || avatar == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "Unity no pudo cargar el fondo o el sprite survivor_idle como Sprite. Revisa el Inspector de ambos archivos.",
                    "Aceptar");
                return;
            }

            // Unity 6 ya no incluye Arial.ttf como fuente integrada.
            // LegacyRuntime.ttf es la fuente integrada compatible.
            uiFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null)
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "Unity no pudo cargar una fuente UI integrada. No se creo la escena.", "Aceptar");
                return;
            }

            EnsureFolder("Assets/EcoSurvive/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject canvasObject = new GameObject(
                "Canvas - Nueva Partida",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440f, 1024f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            GameObject artworkObject = new GameObject(
                "Fondo - Ciudad recuperada", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            RectTransform artworkRect = artworkObject.GetComponent<RectTransform>();
            artworkRect.SetParent(canvasObject.transform, false);
            StretchToParent(artworkRect);

            Image artwork = artworkObject.GetComponent<Image>();
            artwork.sprite = background;
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;
            AspectRatioFitter aspect = artworkObject.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = BackgroundAspect;

            // Oscurece suavemente el arte de fondo para dar protagonismo al formulario.
            GameObject overlay = CreateImage(canvasObject.transform, "Sombra de fondo",
                new Color(0.015f, 0.035f, 0.025f, 0.48f), Vector2.zero, new Vector2(1440f, 1024f));
            StretchToParent(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().raycastTarget = false;

            GameObject panelObject = CreateImage(canvasObject.transform, "Panel - Datos de partida",
                new Color(0.045f, 0.085f, 0.065f, 0.97f), Vector2.zero, new Vector2(790f, 835f));
            RectTransform panel = panelObject.GetComponent<RectTransform>();
            Outline panelOutline = panelObject.AddComponent<Outline>();
            panelOutline.effectColor = new Color(0.42f, 0.72f, 0.43f, 0.85f);
            panelOutline.effectDistance = new Vector2(2f, -2f);

            CreateText(panel, "Titulo", "NUEVA PARTIDA", new Vector2(0f, 350f),
                new Vector2(700f, 65f), 40, new Color(0.76f, 0.94f, 0.70f), FontStyle.Bold, TextAnchor.MiddleCenter);
            CreateText(panel, "Subtitulo", "Prepará tu expedición y fundá una nueva aldea",
                new Vector2(0f, 302f), new Vector2(690f, 38f), 21,
                new Color(0.91f, 0.94f, 0.86f), FontStyle.Normal, TextAnchor.MiddleCenter);

            CreateText(panel, "Etiqueta - Jugador", "NOMBRE DEL JUGADOR",
                new Vector2(0f, 236f), new Vector2(620f, 34f), 20,
                new Color(0.82f, 0.92f, 0.78f), FontStyle.Bold, TextAnchor.MiddleLeft);
            InputField playerInput = CreateInputField(panel, "Campo - Jugador",
                new Vector2(0f, 190f), new Vector2(620f, 58f), "Escribí el nombre de tu personaje");

            CreateText(panel, "Etiqueta - Aldea", "NOMBRE DE LA ALDEA",
                new Vector2(0f, 105f), new Vector2(620f, 34f), 20,
                new Color(0.82f, 0.92f, 0.78f), FontStyle.Bold, TextAnchor.MiddleLeft);
            InputField villageInput = CreateInputField(panel, "Campo - Aldea",
                new Vector2(0f, 59f), new Vector2(620f, 58f), "Escribí el nombre de tu aldea");

            CreateText(panel, "Etiqueta - Avatar", "PERSONAJE",
                new Vector2(0f, -18f), new Vector2(620f, 34f), 20,
                new Color(0.82f, 0.92f, 0.78f), FontStyle.Bold, TextAnchor.MiddleLeft);

            GameObject avatarCard = CreateImage(panel, "Tarjeta - Avatar disponible",
                new Color(0.09f, 0.15f, 0.115f, 1f), new Vector2(0f, -134f), new Vector2(620f, 180f));
            RectTransform avatarCardRect = avatarCard.GetComponent<RectTransform>();
            GameObject avatarImageObject = new GameObject("Retrato del superviviente", typeof(RectTransform), typeof(Image));
            RectTransform avatarImageRect = avatarImageObject.GetComponent<RectTransform>();
            avatarImageRect.SetParent(avatarCardRect, false);
            SetCenteredRect(avatarImageRect, new Vector2(-225f, 0f), new Vector2(105f, 150f));
            Image avatarImage = avatarImageObject.GetComponent<Image>();
            avatarImage.sprite = avatar;
            avatarImage.preserveAspect = true;
            avatarImage.raycastTarget = false;

            CreateText(avatarCardRect, "Avatar - Nombre", "Superviviente",
                new Vector2(95f, 48f), new Vector2(370f, 38f), 24,
                new Color(0.91f, 0.96f, 0.86f), FontStyle.Bold, TextAnchor.MiddleLeft);
            CreateText(avatarCardRect, "Avatar - Estado", "Avatar actual · survivor_default",
                new Vector2(95f, 12f), new Vector2(370f, 30f), 17,
                new Color(0.63f, 0.84f, 0.62f), FontStyle.Bold, TextAnchor.MiddleLeft);
            CreateText(avatarCardRect, "Avatar - Nota",
                "Por ahora es el único personaje con el conjunto de animaciones completo.\nMás apariencias podrán agregarse después.",
                new Vector2(95f, -35f), new Vector2(370f, 65f), 16,
                new Color(0.83f, 0.88f, 0.80f), FontStyle.Normal, TextAnchor.MiddleLeft);

            Text validation = CreateText(panel, "Mensaje de validacion", string.Empty,
                new Vector2(0f, -250f), new Vector2(680f, 32f), 17,
                new Color(1f, 0.58f, 0.48f), FontStyle.Bold, TextAnchor.MiddleCenter);
            validation.enabled = false;

            MenuNuevaPartidaController controller = canvasObject.AddComponent<MenuNuevaPartidaController>();
            controller.playerNameInput = playerInput;
            controller.villageNameInput = villageInput;
            controller.validationMessage = validation;
            controller.selectedAvatarId = GameSession.DefaultAvatarId;

            Button backButton = CreateButton(panel, "BTN - Volver", "←  VOLVER",
                new Vector2(-160f, -350f), new Vector2(245f, 62f),
                new Color(0.85f, 0.89f, 0.83f, 1f), new Color(0.12f, 0.19f, 0.14f, 1f));
            Button startButton = CreateButton(panel, "BTN - Comenzar", "COMENZAR  →",
                new Vector2(160f, -350f), new Vector2(300f, 62f),
                new Color(0.34f, 0.72f, 0.30f, 1f), Color.white);

            UnityEventTools.AddPersistentListener(backButton.onClick, controller.GoBackToMainMenu);
            UnityEventTools.AddPersistentListener(startButton.onClick, controller.StartNewGame);

            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ConfigureBuildSettings();

            Selection.activeObject = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Debug.Log("EcoSurvive: se creó Menu_nueva_partida y se configuró la navegación del menú principal.");
            EditorUtility.DisplayDialog("EcoSurvive",
                "Menu_nueva_partida fue creada correctamente.\n\n" +
                "Nueva partida desde Menu_principal ahora abre este formulario.\n" +
                "Al comenzar se crea la sesión en memoria y se carga Level_1.\n\n" +
                "Los datos están preparados para JSON, pero todavía no se guarda ningún archivo.",
                "Aceptar");
        }

        private static InputField CreateInputField(Transform parent, string objectName,
            Vector2 position, Vector2 size, string placeholder)
        {
            GameObject fieldObject = CreateImage(parent, objectName,
                new Color(0.94f, 0.96f, 0.91f, 1f), position, size);
            InputField input = fieldObject.AddComponent<InputField>();
            input.transition = Selectable.Transition.ColorTint;
            input.targetGraphic = fieldObject.GetComponent<Image>();
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = InputField.ContentType.Standard;
            input.characterLimit = 24;

            Text valueText = CreateText(fieldObject.transform, "Texto", string.Empty,
                Vector2.zero, Vector2.zero, 22, new Color(0.10f, 0.16f, 0.12f),
                FontStyle.Normal, TextAnchor.MiddleLeft);
            RectTransform valueRect = valueText.rectTransform;
            StretchToParent(valueRect);
            valueRect.offsetMin = new Vector2(18f, 5f);
            valueRect.offsetMax = new Vector2(-18f, -5f);

            Text placeholderText = CreateText(fieldObject.transform, "Placeholder", placeholder,
                Vector2.zero, Vector2.zero, 21, new Color(0.39f, 0.46f, 0.40f),
                FontStyle.Italic, TextAnchor.MiddleLeft);
            RectTransform placeholderRect = placeholderText.rectTransform;
            StretchToParent(placeholderRect);
            placeholderRect.offsetMin = new Vector2(18f, 5f);
            placeholderRect.offsetMax = new Vector2(-18f, -5f);

            input.textComponent = valueText;
            input.placeholder = placeholderText;
            Navigation navigation = new Navigation { mode = Navigation.Mode.Automatic };
            input.navigation = navigation;

            ColorBlock colors = input.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.98f, 1f, 0.96f, 1f);
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.91f, 0.96f, 0.88f, 1f);
            colors.fadeDuration = 0.08f;
            input.colors = colors;
            return input;
        }

        private static Button CreateButton(Transform parent, string objectName, string label,
            Vector2 position, Vector2 size, Color background, Color textColor)
        {
            GameObject buttonObject = CreateImage(parent, objectName, background, position, size);
            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonObject.GetComponent<Image>();
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            ColorBlock colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = new Color(
                Mathf.Clamp01(background.r + 0.10f),
                Mathf.Clamp01(background.g + 0.10f),
                Mathf.Clamp01(background.b + 0.10f), background.a);
            colors.pressedColor = new Color(
                background.r * 0.82f, background.g * 0.82f,
                background.b * 0.82f, background.a);
            colors.selectedColor = background;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Text buttonText = CreateText(buttonObject.transform, "Texto del boton", label,
                Vector2.zero, Vector2.zero, 24, textColor, FontStyle.Bold, TextAnchor.MiddleCenter);
            StretchToParent(buttonText.rectTransform);
            buttonText.raycastTarget = false;
            return button;
        }

        private static Text CreateText(Transform parent, string objectName, string content,
            Vector2 position, Vector2 size, int fontSize, Color color, FontStyle style, TextAnchor alignment)
        {
            GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(Text));
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetCenteredRect(rect, position, size);

            Text text = textObject.GetComponent<Text>();
            text.font = uiFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static GameObject CreateImage(Transform parent, string objectName,
            Color color, Vector2 position, Vector2 size)
        {
            GameObject imageObject = new GameObject(objectName, typeof(RectTransform), typeof(Image));
            RectTransform rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            SetCenteredRect(rect, position, size);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return imageObject;
        }

        private static void SetCenteredRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void StretchToParent(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void ConfigureSpriteImport(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        private static void CreateEventSystem()
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            EventSystem eventSystem = eventSystemObject.GetComponent<EventSystem>();
            eventSystem.sendNavigationEvents = true;

            InputSystemUIInputModule inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            if (inputModule.actionsAsset == null)
                inputModule.AssignDefaultActions();
        }

        private static void ConfigureBuildSettings()
        {
            string[] priorityPaths =
            {
                "Assets/EcoSurvive/Scenes/Menu_principal.unity",
                ScenePath,
                "Assets/EcoSurvive/Scenes/Level_1.unity",
                "Assets/EcoSurvive/Scenes/Level_2.unity",
                "Assets/EcoSurvive/Scenes/Level_3.unity",
                "Assets/EcoSurvive/Scenes/Level_4.unity"
            };

            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            Dictionary<string, bool> enabledByPath = new Dictionary<string, bool>();
            for (int i = 0; i < existing.Length; i++)
                enabledByPath[existing[i].path] = existing[i].enabled;

            List<EditorBuildSettingsScene> ordered = new List<EditorBuildSettingsScene>();
            HashSet<string> included = new HashSet<string>();

            for (int i = 0; i < priorityPaths.Length; i++)
            {
                if (!File.Exists(priorityPaths[i]) || included.Contains(priorityPaths[i]))
                    continue;

                bool wasEnabled;
                if (!enabledByPath.TryGetValue(priorityPaths[i], out wasEnabled))
                    wasEnabled = true;

                ordered.Add(new EditorBuildSettingsScene(priorityPaths[i], wasEnabled || i < 6));
                included.Add(priorityPaths[i]);
            }

            for (int i = 0; i < existing.Length; i++)
            {
                if (included.Contains(existing[i].path))
                    continue;

                ordered.Add(existing[i]);
                included.Add(existing[i].path);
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
