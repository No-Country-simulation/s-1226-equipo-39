using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace EcoSurvive
{
    /// <summary>Utilidades compartidas para construir las interfaces de EcoSurvive con Unity UI.</summary>
    public static class EcoSurviveUIFactory
    {
        public static readonly Color Ink = new Color(0.10f, 0.16f, 0.12f, 1f);
        public static readonly Color Muted = new Color(0.34f, 0.42f, 0.36f, 1f);
        public static readonly Color Cream = new Color(0.98f, 0.95f, 0.87f, 1f);
        public static readonly Color Header = new Color(0.92f, 0.86f, 0.69f, 1f);
        public static readonly Color Green = new Color(0.38f, 0.70f, 0.33f, 1f);
        public static readonly Color Orange = new Color(0.94f, 0.66f, 0.17f, 1f);
        public static readonly Color Red = new Color(0.79f, 0.31f, 0.25f, 1f);

        private static Font cachedFont;

        public static Font Font
        {
            get
            {
                if (cachedFont == null)
                {
                    try { cachedFont = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
                    catch { cachedFont = null; }
                }
                return cachedFont;
            }
        }

        public static Sprite Sprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            return UnityEngine.Resources.Load<Sprite>("UI/" + key);
        }

        public static Sprite ResourceIcon(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Water: return Sprite("Resources/agua");
                case ResourceType.Food: return Sprite("Resources/alimento");
                case ResourceType.Tools: return Sprite("Resources/herramienta");
                case ResourceType.Wood: return Sprite("Resources/madera");
                case ResourceType.Minerals: return Sprite("Resources/mineral");
                case ResourceType.Materials: return Sprite("Resources/materiales");
                case ResourceType.Energy: return Sprite("Resources/energia");
                case ResourceType.Medicine: return Sprite("Resources/medicina");
                case ResourceType.Fuel: return Sprite("Resources/combustible");
                case ResourceType.Cereals: return Sprite("Resources/cereales");
                default: return null;
            }
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem - EcoSurvive UI", typeof(EventSystem));
            EventSystem system = go.GetComponent<EventSystem>();
            system.sendNavigationEvents = true;
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
            if (module.actionsAsset == null) module.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static Canvas CreateCanvas(string name, int sortingOrder, Transform parent = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parent != null) go.transform.SetParent(parent, false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1536f, 1024f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            EnsureEventSystem();
            return canvas;
        }

        public static RectTransform Rect(
            Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform CenterRect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            return Rect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), position, size);
        }

        public static Image Image(
            Transform parent, string name, Sprite sprite, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size, bool raycast = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycast;
            if (sprite != null && sprite.name.StartsWith("panel_") || (sprite != null && sprite.name.StartsWith("button_")) || (sprite != null && sprite.name.StartsWith("slot")))
                image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static Image CenterImage(Transform parent, string name, Sprite sprite, Color color, Vector2 position, Vector2 size, bool raycast = false)
        {
            return Image(parent, name, sprite, color, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), position, size, raycast);
        }

        public static Image StretchImage(Transform parent, string name, Sprite sprite, Color color, Vector4 padding)
        {
            Image image = Image(parent, name, sprite, color, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
            RectTransform rect = image.rectTransform;
            rect.offsetMin = new Vector2(padding.x, padding.y);
            rect.offsetMax = new Vector2(-padding.z, -padding.w);
            return image;
        }

        public static Text Text(
            Transform parent, string name, string value,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size,
            int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal, bool wrap = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            Text text = go.GetComponent<Text>();
            text.font = Font;
            text.text = value;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = wrap ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
            text.resizeTextForBestFit = false;
            text.raycastTarget = false;
            return text;
        }

        public static Text CenterText(Transform parent, string name, string value, Vector2 position, Vector2 size,
            int fontSize, Color color, TextAnchor alignment = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, bool wrap = false)
        {
            return Text(parent, name, value, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), position, size, fontSize, color, alignment, style, wrap);
        }

        public static GameObject Panel(Transform parent, string name, Vector2 position, Vector2 size,
            Color tint, bool shadow = true)
        {
            Sprite panelSprite = Sprite("Skins/panel_cream");
            Image image = CenterImage(parent, name, panelSprite, tint, position, size, false);
            if (shadow)
            {
                Shadow s = image.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.05f, 0.08f, 0.05f, 0.24f);
                s.effectDistance = new Vector2(0f, -5f);
            }
            return image.gameObject;
        }

        public static Button Button(
            Transform parent, string name, string label, Vector2 position, Vector2 size,
            Color tint, Action onClick, int fontSize = 18, Sprite customSprite = null)
        {
            Sprite sprite = customSprite != null ? customSprite : Sprite(tint == Green ? "Skins/button_green" : (tint == Orange ? "Skins/button_orange" : "Skins/button_cream"));
            Image image = CenterImage(parent, name, sprite, Color.white, position, size, true);
            image.color = tint;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = tint;
            colors.highlightedColor = new Color(Mathf.Clamp01(tint.r + 0.08f), Mathf.Clamp01(tint.g + 0.08f), Mathf.Clamp01(tint.b + 0.08f), tint.a);
            colors.pressedColor = new Color(tint.r * 0.86f, tint.g * 0.86f, tint.b * 0.86f, tint.a);
            colors.selectedColor = tint;
            colors.disabledColor = new Color(0.74f, 0.74f, 0.70f, 0.85f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            Text text = CenterText(image.transform, "Texto", label, Vector2.zero, size - new Vector2(20f, 12f),
                fontSize, Ink, TextAnchor.MiddleCenter, FontStyle.Bold, true);
            text.raycastTarget = false;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        public static Button InvisibleButton(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPosition, Action onClick)
        {
            Image image = Image(parent, name, null, new Color(1f, 1f, 1f, 0f),
                anchorMin, anchorMax, new Vector2(0.5f, 0.5f), anchoredPosition, Vector2.zero, true);
            image.gameObject.AddComponent<Button>();
            Button button = image.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(1f, 1f, 1f, 0f);
            colors.highlightedColor = new Color(1f, 1f, 1f, 0.12f);
            colors.pressedColor = new Color(1f, 1f, 1f, 0.22f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(() => onClick());
            return button;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
        }

        public static GameObject CreateDimmer(Transform parent, string name)
        {
            Image dimmer = StretchImage(parent, name, null, new Color(0f, 0f, 0f, 0.58f), Vector4.zero);
            dimmer.raycastTarget = true;
            return dimmer.gameObject;
        }

        public static void SetBar(Image fill, float progress)
        {
            if (fill == null) return;
            RectTransform rect = fill.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            rect.offsetMin = new Vector2(2f, 2f);
            rect.offsetMax = new Vector2(-2f, -2f);
        }
    }
}
