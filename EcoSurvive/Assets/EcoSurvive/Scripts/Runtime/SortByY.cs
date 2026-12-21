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
            UpdateSortingOrder();
        }

        private void LateUpdate()
        {
            UpdateSortingOrder();
        }

        private void UpdateSortingOrder()
        {
            float currentY = transform.position.y;
            if (!float.IsNaN(lastY) && Mathf.Approximately(currentY, lastY) && orderOffset == lastOffset)
                return;

            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            lastY = currentY;
            lastOffset = orderOffset;
            spriteRenderer.sortingOrder = orderOffset - Mathf.RoundToInt(currentY * 100f);
        }
    }
}
