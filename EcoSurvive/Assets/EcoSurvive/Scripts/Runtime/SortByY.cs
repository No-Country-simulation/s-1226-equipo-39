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

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();

            spriteRenderer.sortingOrder = orderOffset - Mathf.RoundToInt(transform.position.y * 100f);
        }
    }
}
