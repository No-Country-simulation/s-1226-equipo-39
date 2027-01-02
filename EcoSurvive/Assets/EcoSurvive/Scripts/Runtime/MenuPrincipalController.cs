using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSurvive
{
    /// <summary>Controla la navegación y los modales del menú principal de EcoSurvive.</summary>
    public class MenuPrincipalController : MonoBehaviour
    {
        private Button continueButton;
        private Image continueStateOverlay;
        private GameObject modalRoot;
        private Text settingsMusicLabel;
        private Text settingsEffectsLabel;

        private void Start()
        {
            BindButton("BTN - Nueva partida", StartNewGame);
            BindButton("BTN - Continuar partida", ContinueGame);
            BindButton("BTN - Configuracion", OpenSettings);
            BindButton("BTN - Como jugar", OpenHowToPlay);
            BindButton("BTN - Creditos", OpenCredits);
            AddMenuButtonIcon("BTN - Configuracion", "Icons/icon_settings");
            AddMenuButtonIcon("BTN - Como jugar", "Icons/icon_help");
            AddMenuButtonIcon("BTN - Creditos", "Icons/icon_credits");
            RefreshContinueButton();
        }

        private void BindButton(string objectName, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = GameObject.Find(objectName);
            if (buttonObject == null)
            {
                Debug.LogWarning("EcoSurvive: no se encontró el botón '" + objectName + "'.");
                return;
            }

            Button button = buttonObject.GetComponent<Button>();
            if (button == null) return;

            // Estos tres hotspots se crearon inicialmente deshabilitados en la escena.
            // Ahora sus modales están implementados, por lo que deben aceptar clics.
            if (objectName == "BTN - Configuracion" ||
                objectName == "BTN - Como jugar" ||
                objectName == "BTN - Creditos")
                button.interactable = true;

            // Nueva partida ya tiene un listener persistente creado por el generador del menú.
            // Evitamos registrar una segunda carga de escena.
            if (!(objectName == "BTN - Nueva partida" && button.onClick.GetPersistentEventCount() > 0))
            {
                button.onClick.RemoveListener(action);
                button.onClick.AddListener(action);
            }
            if (objectName == "BTN - Continuar partida")
            {
                continueButton = button;
                ConfigureContinueStateOverlay(button);
            }
        }

        private void AddMenuButtonIcon(string objectName, string resourceKey)
        {
            GameObject buttonObject = GameObject.Find(objectName);
            if (buttonObject == null) return;
            Sprite iconSprite = EcoSurviveUIFactory.Sprite(resourceKey);
            if (iconSprite == null) return;

            // La imagen base contiene un triangulo de play. Colocamos el icono funcional
            // sobre ese mismo punto y una pequena placa clara para ocultar por completo el triangulo.
            const float iconX = -56f;
            Transform backplateTransform = buttonObject.transform.Find("UX Icon Backplate");
            GameObject backplateObject = backplateTransform != null ? backplateTransform.gameObject :
                new GameObject("UX Icon Backplate", typeof(RectTransform), typeof(Image));
            RectTransform backplateRect = backplateObject.GetComponent<RectTransform>();
            backplateRect.SetParent(buttonObject.transform, false);
            backplateRect.anchorMin = backplateRect.anchorMax = backplateRect.pivot = new Vector2(0.5f, 0.5f);
            backplateRect.anchoredPosition = new Vector2(iconX, 0f);
            backplateRect.sizeDelta = new Vector2(26f, 26f);
            Image backplateImage = backplateObject.GetComponent<Image>();
            backplateImage.sprite = null;
            // Color muestreado del relleno del boton en Menu_principal_background.png.
            // La placa cuadrada tapa solo el triangulo rasterizado, sin agregar un circulo.
            backplateImage.color = new Color(240f / 255f, 244f / 255f, 239f / 255f, 1f);
            backplateImage.type = Image.Type.Simple;
            backplateImage.preserveAspect = false;
            backplateImage.raycastTarget = false;
            backplateObject.transform.SetAsFirstSibling();

            Transform existing = buttonObject.transform.Find("UX Icon");
            GameObject iconObject = existing != null ? existing.gameObject :
                new GameObject("UX Icon", typeof(RectTransform), typeof(Image));
            RectTransform rect = iconObject.GetComponent<RectTransform>();
            rect.SetParent(buttonObject.transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(iconX, 0f);
            rect.sizeDelta = new Vector2(20f, 20f);
            Image image = iconObject.GetComponent<Image>();
            image.sprite = iconSprite;
            image.color = EcoSurviveUIFactory.Ink;
            image.preserveAspect = true;
            image.raycastTarget = false;
            iconObject.transform.SetAsLastSibling();
        }

        private void ConfigureContinueStateOverlay(Button button)
        {
            if (button == null) return;
            Transform existing = button.transform.Find("Continue State Overlay");
            if (existing != null)
            {
                continueStateOverlay = existing.GetComponent<Image>();
            }
            else
            {
                GameObject overlayObject = new GameObject("Continue State Overlay", typeof(RectTransform), typeof(Image));
                RectTransform rect = overlayObject.GetComponent<RectTransform>();
                rect.SetParent(button.transform, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
                rect.SetAsFirstSibling();
                continueStateOverlay = overlayObject.GetComponent<Image>();
                continueStateOverlay.raycastTarget = false;
            }

            // El hotspot original es transparente: el tinte del Button por sí solo no se ve.
            // Este hijo visible colorea el área del botón sin interferir con el clic.
            button.targetGraphic = continueStateOverlay;
        }

        private void RefreshContinueButton()
        {
            bool validSave = GameSession.HasValidSaveFile();
            if (continueButton == null) return;
            if (continueStateOverlay == null) ConfigureContinueStateOverlay(continueButton);

            continueButton.interactable = validSave;
            ColorBlock colors = continueButton.colors;
            colors.normalColor = validSave ? new Color(1f, 0.70f, 0.12f, 0.34f) : new Color(0.50f, 0.54f, 0.49f, 0.43f);
            colors.highlightedColor = validSave ? new Color(1f, 0.79f, 0.28f, 0.48f) : new Color(0.56f, 0.59f, 0.54f, 0.50f);
            colors.pressedColor = validSave ? new Color(0.92f, 0.53f, 0.06f, 0.56f) : new Color(0.45f, 0.48f, 0.44f, 0.48f);
            colors.selectedColor = colors.normalColor;
            colors.disabledColor = new Color(0.52f, 0.55f, 0.50f, 0.46f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.12f;
            continueButton.colors = colors;
        }

        public void StartNewGame()
        {
            Time.timeScale = 1f;
            if (!Application.CanStreamedLevelBeLoaded("Menu_nueva_partida"))
            {
                Debug.LogError("No se encuentra Menu_nueva_partida en Build Settings.");
                return;
            }
            SceneManager.LoadScene("Menu_nueva_partida");
        }

        public void ContinueGame()
        {
            GameSession session;
            string error;
            if (!GameSession.TryLoadSavedGame(out session, out error))
            {
                Debug.LogError("EcoSurvive: " + error);
                RefreshContinueButton();
                return;
            }

            string destination = "Level_" + session.Data.currentLevel;
            if (!Application.CanStreamedLevelBeLoaded(destination))
            {
                Debug.LogError("EcoSurvive: el nivel guardado '" + destination + "' no está incluido en Build Settings.");
                return;
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(destination);
        }

        private void OpenHowToPlay()
        {
            OpenModal("CÓMO JUGAR", new Vector2(700f, 680f));
            string[] lines =
            {
                "W / A / S / D o Flechas — Moverse",
                "E — Recoger / talar / minar / cosechar",
                "Espacio o clic izquierdo — Atacar",
                "F — Buscar el recurso más cercano",
                "G — Guiar hacia el asentamiento",
                "1 o B — Construir refugio",
                "2 — Construir granero",
                "3 — Construir taller",
                "U — Mejorar el edificio cercano (Nivel 5)",
                "Q — Usar botiquín / medicina",
                "R — Consumir alimento o cereales",
                "T — Animación de beber (por ahora visual)",
                "P — Pausar / reanudar",
                "+ / - o rueda del ratón — Zoom de cámara"
            };
            AddBulletLines(lines, 235f, 31f, 560f);
        }

        private void OpenCredits()
        {
            OpenModal("CRÉDITOS", new Vector2(660f, 550f));
            EcoSurviveUIFactory.CenterText(modalRoot.transform, "CreditsSubtitle", "Sobre EcoSurvive",
                new Vector2(0f, 145f), new Vector2(560f, 30f), 18, EcoSurviveUIFactory.Muted, TextAnchor.MiddleCenter);
            string[] lines =
            {
                "EcoSurvive — videojuego de supervivencia y gestión.",

                "--------------------------------",

                "Primary Game Developer: Luciano Baroni.",
                " Temporary and Secondary Game Developer: Ángel Vega.",
                "UX/UI Design: Lucero Rey.",
                "QA & Testing: Gabriela Rubio.",

                "--------------------------------",

                "Gracias por jugar y a NoCountry por hacer esto posible."
            };
            AddBulletLines(lines, 75f, 44f, 560f);
        }

        private void OpenSettings()
        {
            OpenModal("CONFIGURACIÓN", new Vector2(620f, 470f));
            EcoSurviveUIFactory.CenterText(modalRoot.transform, "SettingsNote",
                "Los ajustes se guardan para cuando incorporemos audio al juego.",
                new Vector2(0f, 115f), new Vector2(520f, 48f), 14, EcoSurviveUIFactory.Muted,
                TextAnchor.MiddleCenter, FontStyle.Normal, true);

            settingsMusicLabel = EcoSurviveUIFactory.CenterText(modalRoot.transform, "MusicaEstado", "",
                new Vector2(0f, 55f), new Vector2(390f, 34f), 17, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            settingsEffectsLabel = EcoSurviveUIFactory.CenterText(modalRoot.transform, "EfectosEstado", "",
                new Vector2(0f, -58f), new Vector2(390f, 34f), 17, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            EcoSurviveUIFactory.Button(modalRoot.transform, "BTN - Toggle Musica", "CAMBIAR MÚSICA",
                new Vector2(0f, 12f), new Vector2(310f, 46f), EcoSurviveUIFactory.Header, ToggleMusic, 13);
            EcoSurviveUIFactory.Button(modalRoot.transform, "BTN - Toggle Efectos", "CAMBIAR EFECTOS",
                new Vector2(0f, -101f), new Vector2(310f, 46f), EcoSurviveUIFactory.Header, ToggleEffects, 13);
            RefreshSettingsLabels();
        }

        private void ToggleMusic()
        {
            PlayerPrefs.SetInt("EcoSurvive_MusicEnabled", PlayerPrefs.GetInt("EcoSurvive_MusicEnabled", 1) == 1 ? 0 : 1);
            PlayerPrefs.Save();
            RefreshSettingsLabels();
        }

        private void ToggleEffects()
        {
            PlayerPrefs.SetInt("EcoSurvive_EffectsEnabled", PlayerPrefs.GetInt("EcoSurvive_EffectsEnabled", 1) == 1 ? 0 : 1);
            PlayerPrefs.Save();
            RefreshSettingsLabels();
        }

        private void RefreshSettingsLabels()
        {
            if (settingsMusicLabel != null)
                settingsMusicLabel.text = "Música: " + (PlayerPrefs.GetInt("EcoSurvive_MusicEnabled", 1) == 1 ? "Activada" : "Desactivada");
            if (settingsEffectsLabel != null)
                settingsEffectsLabel.text = "Efectos: " + (PlayerPrefs.GetInt("EcoSurvive_EffectsEnabled", 1) == 1 ? "Activados" : "Desactivados");
        }

        private void OpenModal(string title, Vector2 size)
        {
            CloseModal();
            modalRoot = EcoSurviveUIFactory.CreateDimmer(transform, "Modal - " + title);
            modalRoot.name = "Modal - " + title;
            GameObject panel = EcoSurviveUIFactory.Panel(modalRoot.transform, "Panel", Vector2.zero, size, Color.white, true);
            EcoSurviveUIFactory.CenterText(panel.transform, "Titulo", title,
                new Vector2(0f, size.y * 0.5f - 43f), new Vector2(size.x - 80f, 46f),
                26, EcoSurviveUIFactory.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
            EcoSurviveUIFactory.Button(panel.transform, "BTN - Cerrar modal", "X",
                new Vector2(size.x * 0.5f - 38f, size.y * 0.5f - 37f), new Vector2(48f, 42f),
                EcoSurviveUIFactory.Header, CloseModal, 16);
        }

        private void AddBulletLines(string[] lines, float startY, float spacing, float width)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                EcoSurviveUIFactory.Text(modalRoot.transform, "Linea " + i, "•  " + lines[i],
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, startY - i * spacing), new Vector2(width, spacing), 14,
                    EcoSurviveUIFactory.Ink, TextAnchor.MiddleLeft, FontStyle.Normal, true);
            }
        }

        private void CloseModal()
        {
            if (modalRoot != null) Destroy(modalRoot);
            modalRoot = null;
            settingsMusicLabel = null;
            settingsEffectsLabel = null;
        }
    }
}
