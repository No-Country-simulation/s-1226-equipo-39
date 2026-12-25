using UnityEngine;

namespace EcoSurvive
{
    /// <summary>
    /// Movimiento visual generico reutilizable en vegetacion, props, edificios y elementos del
    /// escenario. Conviene asignar un hijo visual para no mover colliders ni logica de mundo.
    /// </summary>
    public class EcoSpriteMotion : MonoBehaviour
    {
        public enum MotionStyle
        {
            None,
            GentleSway,
            Floating,
            Breathing,
            Pulse
        }

        [Header("Referencia visual")]
        [Tooltip("Asigna el hijo que contiene el SpriteRenderer. Si queda vacio, usa este Transform.")]
        public Transform visual;

        [Header("Animacion ambiental")]
        public MotionStyle style = MotionStyle.GentleSway;
        [Min(0f)] public float amplitude = 0.025f;
        [Min(0.01f)] public float frequency = 0.8f;
        [Range(0f, 1f)] public float windStrength = 0.35f;

        private Vector3 basePosition;
        private Vector3 baseScale;
        private Quaternion baseRotation;
        private float phase;
        private float impactTimer;
        private float pulseTimer;
        private MotionStyle styleBeforePulse;

        private void Awake()
        {
            if (visual == null)
                visual = transform;
            basePosition = visual.localPosition;
            baseScale = visual.localScale;
            baseRotation = visual.localRotation;
            phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (visual == null)
                return;

            phase += Time.deltaTime * frequency * Mathf.PI * 2f;
            visual.localPosition = basePosition;
            visual.localScale = baseScale;
            visual.localRotation = baseRotation;

            float wave = Mathf.Sin(phase);
            switch (style)
            {
                case MotionStyle.GentleSway:
                    visual.localRotation = baseRotation * Quaternion.Euler(0f, 0f, wave * amplitude * 100f * windStrength);
                    break;
                case MotionStyle.Floating:
                    visual.localPosition = basePosition + Vector3.up * wave * amplitude;
                    break;
                case MotionStyle.Breathing:
                    visual.localScale = new Vector3(baseScale.x * (1f + wave * amplitude), baseScale.y * (1f - wave * amplitude), baseScale.z);
                    break;
                case MotionStyle.Pulse:
                    if (pulseTimer > 0f)
                    {
                        pulseTimer -= Time.deltaTime;
                        float pulse = Mathf.Sin((1f - pulseTimer / 0.45f) * Mathf.PI);
                        visual.localScale = baseScale * (1f + pulse * amplitude * 2f);
                        if (pulseTimer <= 0f)
                            style = styleBeforePulse;
                    }
                    break;
            }

            if (impactTimer > 0f)
            {
                impactTimer -= Time.deltaTime;
                float strength = Mathf.Clamp01(impactTimer / 0.22f);
                visual.localPosition += new Vector3(Mathf.Sin(Time.time * 55f) * amplitude * strength, 0f, 0f);
            }
        }

        /// <summary>Pequena sacudida para impactos de viento, golpes o interacciones.</summary>
        public void PlayImpact()
        {
            impactTimer = 0.22f;
        }

        /// <summary>Pulso visual para indicar una mejora, activacion o evento.</summary>
        public void PlayPulse()
        {
            if (style != MotionStyle.Pulse)
                styleBeforePulse = style;
            pulseTimer = 0.45f;
            style = MotionStyle.Pulse;
        }

        public void SetWindStrength(float value)
        {
            windStrength = Mathf.Clamp01(value);
        }
    }
}
