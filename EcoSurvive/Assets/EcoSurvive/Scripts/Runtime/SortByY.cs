using UnityEngine;

namespace EcoSurvive
{
    /// <summary>
    /// Ordena sprites por su coordenada Y para simular profundidad en la vista isometrica.
    /// Los objetos ubicados mas abajo en pantalla se dibujan por delante.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SortByY : MonoBehaviour
    {
        public int orderOffset;
        private SpriteRenderer spriteRenderer;
        private float lastY = float.NaN;
        private int lastOffset = int.MinValue;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null || !spriteRenderer.enabled)
                spriteRenderer = FindVisibleChildRenderer();
            UpdateSortingOrder();
        }

        private void LateUpdate()
        {
            UpdateSortingOrder();
        }

        private SpriteRenderer FindVisibleChildRenderer()
        {
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].enabled)
                    return renderers[i];
            }
            return null;
        }

        private void UpdateSortingOrder()
        {
            float currentY = transform.position.y;
            bool rendererNeedsRefresh = spriteRenderer == null || !spriteRenderer.enabled;
            if (!rendererNeedsRefresh && !float.IsNaN(lastY) && Mathf.Approximately(currentY, lastY) && orderOffset == lastOffset)
                return;

            if (rendererNeedsRefresh)
            {
                SpriteRenderer rootRenderer = GetComponent<SpriteRenderer>();
                spriteRenderer = rootRenderer != null && rootRenderer.enabled ? rootRenderer : FindVisibleChildRenderer();
            }

            if (spriteRenderer == null)
                return;

            lastY = currentY;
            lastOffset = orderOffset;
            spriteRenderer.sortingOrder = orderOffset - Mathf.RoundToInt(currentY * 100f);
        }
    }
}
