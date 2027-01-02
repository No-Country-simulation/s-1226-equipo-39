using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSurvive.EditorTools
{
    /// <summary>
    /// Actualiza en la escena existente los iconos secundarios del menu principal.
    /// Nueva partida y Continuar partida no se modifican.
    /// </summary>
    public static class EcoSurviveMenuIconSetup
    {
        private const float IconX = -56f;
        private const float IconSize = 20f;
        private const float BackplateSize = 26f;

        [MenuItem("EcoSurvive/UX-UI/Actualizar iconos secundarios de Menu_principal")]
        public static void UpdateSecondaryMenuIcons()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("EcoSurvive", "Detené Play Mode antes de actualizar los iconos.", "Aceptar");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Menu_principal")
            {
                EditorUtility.DisplayDialog("EcoSurvive",
                    "Abrí Menu_principal en el Editor y volvé a ejecutar este comando.", "Aceptar");
                return;
            }

            int updated = 0;
            updated += UpdateButtonIcon("BTN - Configuracion", "Assets/EcoSurvive/Resources/UI/Icons/icon_settings.png");
            updated += UpdateButtonIcon("BTN - Como jugar", "Assets/EcoSurvive/Resources/UI/Icons/icon_help.png");
            updated += UpdateButtonIcon("BTN - Creditos", "Assets/EcoSurvive/Resources/UI/Icons/icon_credits.png");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("EcoSurvive: se actualizaron " + updated + " iconos secundarios del menú principal. Nueva partida y Continuar partida no fueron modificados.");
            EditorUtility.DisplayDialog("EcoSurvive",
                "Iconos de Configuración, Cómo jugar y Créditos actualizados.\n\n" +
                "Los iconos reemplazan visualmente los triángulos originales, sin superponerse al texto. Son visibles en Scene y Play.", "Aceptar");
        }

        private static int UpdateButtonIcon(string buttonName, string spritePath)
        {
            GameObject buttonObject = GameObject.Find(buttonName);
            if (buttonObject == null)
            {
                Debug.LogWarning("EcoSurvive: no se encontró " + buttonName + " en Menu_principal.");
                return 0;
            }

            Button button = buttonObject.GetComponent<Button>();
            if (button != null)
            {
                button.enabled = true;
                button.interactable = true;
                EditorUtility.SetDirty(button);
            }

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sprite == null)
            {
                Debug.LogWarning("EcoSurvive: no se pudo cargar el sprite " + spritePath);
                return 0;
            }

            Transform backplateTransform = buttonObject.transform.Find("UX Icon Backplate");
            GameObject backplateObject = backplateTransform != null ? backplateTransform.gameObject :
                new GameObject("UX Icon Backplate", typeof(RectTransform), typeof(Image));
            RectTransform backplateRect = backplateObject.GetComponent<RectTransform>();
            backplateRect.SetParent(buttonObject.transform, false);
            backplateRect.anchorMin = backplateRect.anchorMax = backplateRect.pivot = new Vector2(0.5f, 0.5f);
            backplateRect.anchoredPosition = new Vector2(IconX, 0f);
            backplateRect.sizeDelta = new Vector2(BackplateSize, BackplateSize);
            Image backplateImage = backplateObject.GetComponent<Image>();
            backplateImage.sprite = null;
            // Tono exacto del relleno claro del boton en la imagen base.
            // Sin sprite circular: solo cubre el triangulo del fondo.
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
            rect.anchoredPosition = new Vector2(IconX, 0f);
            rect.sizeDelta = new Vector2(IconSize, IconSize);

            Image image = iconObject.GetComponent<Image>();
            image.sprite = sprite;
            image.color = new Color(0.10f, 0.16f, 0.12f, 1f);
            image.preserveAspect = true;
            image.raycastTarget = false;
            iconObject.transform.SetAsLastSibling();

            EditorUtility.SetDirty(backplateObject);
            EditorUtility.SetDirty(iconObject);
            return 1;
        }

    }
}
