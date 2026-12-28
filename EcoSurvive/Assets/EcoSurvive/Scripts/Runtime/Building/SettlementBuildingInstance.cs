using UnityEngine;

namespace EcoSurvive.Building
{
    /// <summary>
    /// Estado individual de mejora de un edificio. Nivel 1 es el aspecto original;
    /// nivel 2 usa un ligero aumento de escala y tinte dorado hasta disponer de sprites mejorados.
    /// </summary>
    [DisallowMultipleComponent]
    public class SettlementBuildingInstance : MonoBehaviour
    {
        [SerializeField] private SettlementBuildingType buildingType = SettlementBuildingType.Shelter;
        [SerializeField, Range(1, 2)] private int upgradeLevel = 1;

        private Vector3 baseScale;
        private SpriteRenderer spriteRenderer;

        public SettlementBuildingType BuildingType { get { return buildingType; } }
        public int UpgradeLevel { get { return upgradeLevel; } }
        public bool IsUpgraded { get { return upgradeLevel >= 2; } }

        private void Awake()
        {
            baseScale = transform.localScale;
            spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyAppearance();
        }

        public void Configure(SettlementBuildingType type, int level)
        {
            buildingType = type;
            upgradeLevel = Mathf.Clamp(level, 1, 2);
            if (baseScale == Vector3.zero)
                baseScale = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
            ApplyAppearance();
        }

        public void SetUpgradeLevel(int level)
        {
            upgradeLevel = Mathf.Clamp(level, 1, 2);
            ApplyAppearance();
        }

        private void ApplyAppearance()
        {
            if (baseScale == Vector3.zero)
                baseScale = Vector3.one;
            transform.localScale = baseScale * (upgradeLevel >= 2 ? 1.08f : 1f);
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
                spriteRenderer.color = upgradeLevel >= 2
                    ? new Color(1f, 0.88f, 0.60f, 1f)
                    : Color.white;
        }
    }
}
