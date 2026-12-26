using UnityEngine;

namespace EcoSurvive
{
    /// <summary>
    /// Animacion procedural del superviviente. Usa el sprite base existente y overlays pixel-art
    /// para herramientas/objetos. Cuando haya spritesheets o rig, se puede reemplazar el render
    /// interno sin cambiar los puntos de entrada PlayChop/PlayAttack/etc.
    /// </summary>
    [DisallowMultipleComponent]
    public class SurvivorAnimationController : MonoBehaviour
    {
        private enum ActionState
        {
            None, Chop, Mine, Attack, Pickup, Drink, Heal, Build, Upgrade
        }

        [Header("Movimiento e idle")]
        [Min(0f)] public float walkBob = 0.035f;
        [Min(0f)] public float idleBreath = 0.010f;
        [Min(0.1f)] public float walkCyclesPerSecond = 4.2f;

        private SpriteRenderer originalRenderer;
        private SpriteRenderer bodyRenderer;
        private SpriteRenderer itemRenderer;
        private SpriteRenderer blinkRenderer;
        private Sprite idleSprite;
        private Sprite[] walkSprites = new Sprite[4];
        private Transform visualRoot;
        private Transform itemRoot;
        private Vector3 baseVisualPosition;
        private Vector3 baseVisualScale;
        private Vector3 baseItemPosition;
        private ActionState currentAction;
        private float actionElapsed;
        private float actionDuration;
        private float locomotionPhase;
        private float blinkCooldown;
        private float blinkRemaining;
        private float damageFlashRemaining;
        private bool moving;
        private bool walkFrameJustStarted;
        private bool facingLeft;

        public SpriteRenderer MainRenderer { get { return bodyRenderer != null ? bodyRenderer : originalRenderer; } }
        public bool IsPlayingAction { get { return currentAction != ActionState.None; } }

        private void Awake()
        {
            BuildVisualHierarchy();
            blinkCooldown = Random.Range(2.6f, 5.0f);
        }

        private void BuildVisualHierarchy()
        {
            originalRenderer = GetComponent<SpriteRenderer>();
            if (originalRenderer == null)
                return;

            Transform existing = transform.Find("Visual - Animado");
            if (existing != null)
            {
                visualRoot = existing;
                bodyRenderer = visualRoot.GetComponent<SpriteRenderer>();
            }
            else
            {
                GameObject visualObject = new GameObject("Visual - Animado");
                visualRoot = visualObject.transform;
                visualRoot.SetParent(transform, false);
                bodyRenderer = visualObject.AddComponent<SpriteRenderer>();
                CopyRendererSettings(originalRenderer, bodyRenderer);
                originalRenderer.enabled = false;
            }

            if (bodyRenderer == null)
                bodyRenderer = visualRoot.gameObject.AddComponent<SpriteRenderer>();

            baseVisualPosition = visualRoot.localPosition;
            baseVisualScale = visualRoot.localScale;
            idleSprite = bodyRenderer.sprite;
            for (int i = 0; i < walkSprites.Length; i++)
                walkSprites[i] = UnityEngine.Resources.Load<Sprite>("survivor_walk_" + i);

            GameObject itemObject = new GameObject("Objeto en mano - Animacion");
            itemRoot = itemObject.transform;
            itemRoot.SetParent(visualRoot, false);
            itemRoot.localPosition = new Vector3(0.22f, -0.16f, -0.02f);
            itemRoot.localScale = Vector3.one;
            baseItemPosition = itemRoot.localPosition;
            itemRenderer = itemObject.AddComponent<SpriteRenderer>();
            itemRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
            itemRenderer.sortingOrder = bodyRenderer.sortingOrder + 2;
            itemRenderer.enabled = false;

            GameObject blinkObject = new GameObject("Overlay - Parpadeo");
            blinkObject.transform.SetParent(visualRoot, false);
            blinkRenderer = blinkObject.AddComponent<SpriteRenderer>();
            blinkRenderer.sprite = UnityEngine.Resources.Load<Sprite>("survivor_blink_overlay");
            blinkRenderer.sortingLayerID = bodyRenderer.sortingLayerID;
            blinkRenderer.sortingOrder = bodyRenderer.sortingOrder + 1;
            blinkRenderer.enabled = false;

            UpdateFacingVisuals();
        }

        private static void CopyRendererSettings(SpriteRenderer source, SpriteRenderer target)
        {
            target.sprite = source.sprite;
            target.color = source.color;
            target.sharedMaterial = source.sharedMaterial;
            target.sortingLayerID = source.sortingLayerID;
            target.sortingOrder = source.sortingOrder;
            target.flipX = source.flipX;
            target.flipY = source.flipY;
            target.drawMode = source.drawMode;
            target.size = source.size;
            target.maskInteraction = source.maskInteraction;
            target.spriteSortPoint = source.spriteSortPoint;
            target.renderingLayerMask = source.renderingLayerMask;
        }

        private void Update()
        {
            if (bodyRenderer == null || visualRoot == null)
                return;

            if (damageFlashRemaining > 0f)
            {
                damageFlashRemaining -= Time.deltaTime;
                bodyRenderer.color = damageFlashRemaining > 0f
                    ? new Color(1f, 0.50f, 0.48f, 1f)
                    : Color.white;
            }

            if (currentAction != ActionState.None)
            {
                UpdateActionAnimation();
                return;
            }

            if (moving)
            {
                blinkRenderer.enabled = false;
                blinkRemaining = 0f;

                // El primer frame de caminar debe conservar exactamente el anclaje y la
                // transformacion visual del estado quieto. El ciclo empieza a avanzar
                // en el siguiente frame, evitando un salto al pulsar una direccion.
                if (walkFrameJustStarted)
                {
                    walkFrameJustStarted = false;
                    if (walkSprites.Length > 0 && walkSprites[0] != null)
                        bodyRenderer.sprite = walkSprites[0];

                    visualRoot.localPosition = baseVisualPosition;
                    visualRoot.localRotation = Quaternion.identity;
                    visualRoot.localScale = baseVisualScale;
                }
                else
                {
                    locomotionPhase += Time.deltaTime * walkCyclesPerSecond * Mathf.PI * 2f;
                    if (walkSprites.Length > 0 && walkSprites[0] != null)
                    {
                        int frame = Mathf.FloorToInt(locomotionPhase / (Mathf.PI * 0.5f)) % walkSprites.Length;
                        if (walkSprites[frame] != null)
                            bodyRenderer.sprite = walkSprites[frame];
                    }
                    float bob = Mathf.Abs(Mathf.Sin(locomotionPhase)) * walkBob;
                    visualRoot.localPosition = baseVisualPosition + new Vector3(0f, bob, 0f);
                    visualRoot.localScale = new Vector3(
                        baseVisualScale.x * (1f + Mathf.Sin(locomotionPhase) * 0.008f),
                        baseVisualScale.y * (1f - Mathf.Sin(locomotionPhase) * 0.010f),
                        baseVisualScale.z);
                }
            }
            else
            {
                if (idleSprite != null)
                    bodyRenderer.sprite = idleSprite;
                locomotionPhase += Time.deltaTime * 1.8f;
                float breath = Mathf.Sin(locomotionPhase) * idleBreath;
                visualRoot.localPosition = baseVisualPosition + new Vector3(0f, breath * 0.25f, 0f);
                visualRoot.localScale = new Vector3(
                    baseVisualScale.x * (1f - breath * 0.20f),
                    baseVisualScale.y * (1f + breath),
                    baseVisualScale.z);
                UpdateBlink();
            }

            SyncSortingOrder();
        }

        private void UpdateBlink()
        {
            if (blinkRenderer == null || blinkRenderer.sprite == null)
                return;

            if (blinkRemaining > 0f)
            {
                blinkRemaining -= Time.deltaTime;
                blinkRenderer.enabled = blinkRemaining > 0f;
                if (blinkRemaining <= 0f)
                    blinkCooldown = Random.Range(2.6f, 5.2f);
                return;
            }

            blinkCooldown -= Time.deltaTime;
            if (blinkCooldown <= 0f)
            {
                blinkRemaining = 0.11f;
                blinkRenderer.enabled = true;
            }
            else
            {
                blinkRenderer.enabled = false;
            }
        }

        private void UpdateActionAnimation()
        {
            actionElapsed += Time.deltaTime;
            float p = Mathf.Clamp01(actionElapsed / Mathf.Max(0.01f, actionDuration));
            float pulse = Mathf.Sin(p * Mathf.PI);
            float bodyLean = 0f;
            float bodyDrop = 0f;
            float bodyScaleY = 1f;
            float itemAngle = 0f;
            Vector3 itemPosition = baseItemPosition;

            switch (currentAction)
            {
                case ActionState.Chop:
                    bodyLean = -5f * pulse;
                    itemAngle = SwingAngle(p, -78f, 58f);
                    itemPosition.y += pulse * 0.065f;
                    break;
                case ActionState.Mine:
                    bodyLean = -6f * pulse;
                    itemAngle = SwingAngle(p, -92f, 68f);
                    itemPosition.y += pulse * 0.075f;
                    break;
                case ActionState.Attack:
                    bodyLean = -8f * pulse;
                    itemAngle = Mathf.Lerp(-105f, 52f, EaseOut(p));
                    itemPosition.x += (facingLeft ? -1f : 1f) * pulse * 0.06f;
                    itemPosition.y += pulse * 0.035f;
                    break;
                case ActionState.Pickup:
                    bodyDrop = -0.065f * pulse;
                    bodyScaleY = 1f - 0.075f * pulse;
                    itemAngle = Mathf.Lerp(15f, -12f, p);
                    itemPosition.y -= pulse * 0.07f;
                    break;
                case ActionState.Drink:
                    bodyLean = 4f * pulse;
                    itemAngle = p > 0.25f && p < 0.82f ? -35f : 0f;
                    itemPosition = new Vector3(facingLeft ? -0.13f : 0.13f, 0.28f + pulse * 0.04f, -0.02f);
                    break;
                case ActionState.Heal:
                    bodyDrop = -0.018f * pulse;
                    itemAngle = Mathf.Sin(p * Mathf.PI * 2f) * 12f;
                    itemPosition = new Vector3(facingLeft ? -0.18f : 0.18f, 0.02f + pulse * 0.13f, -0.02f);
                    break;
                case ActionState.Build:
                    bodyLean = -3f * pulse;
                    itemAngle = 35f + Mathf.Sin(p * Mathf.PI * 4f) * 37f;
                    itemPosition.y += 0.08f + Mathf.Abs(Mathf.Sin(p * Mathf.PI * 2f)) * 0.035f;
                    break;
                case ActionState.Upgrade:
                    bodyLean = -2f * pulse;
                    itemAngle = -20f + Mathf.Sin(p * Mathf.PI * 3f) * 28f;
                    itemPosition.y += 0.09f + pulse * 0.025f;
                    break;
            }

            visualRoot.localPosition = baseVisualPosition + new Vector3(0f, bodyDrop, 0f);
            visualRoot.localRotation = Quaternion.Euler(0f, 0f, facingLeft ? -bodyLean : bodyLean);
            visualRoot.localScale = new Vector3(baseVisualScale.x, baseVisualScale.y * bodyScaleY, baseVisualScale.z);
            itemRoot.localPosition = itemPosition;
            itemRoot.localRotation = Quaternion.Euler(0f, 0f, facingLeft ? -itemAngle : itemAngle);

            if (p >= 1f)
                EndAction();

            SyncSortingOrder();
        }

        private static float SwingAngle(float p, float start, float impact)
        {
            if (p < 0.34f)
                return Mathf.Lerp(start, start * 0.35f, EaseIn(p / 0.34f));
            if (p < 0.54f)
                return Mathf.Lerp(start * 0.35f, impact, EaseOut((p - 0.34f) / 0.20f));
            return Mathf.Lerp(impact, 0f, EaseOut((p - 0.54f) / 0.46f));
        }

        private static float EaseIn(float t) { return t * t; }
        private static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }

        private void BeginAction(ActionState state, string resourceSprite, float duration)
        {
            if (bodyRenderer == null)
                return;

            currentAction = state;
            if (idleSprite != null)
                bodyRenderer.sprite = idleSprite;
            actionElapsed = 0f;
            actionDuration = duration;
            moving = false;
            blinkRenderer.enabled = false;
            itemRenderer.sprite = UnityEngine.Resources.Load<Sprite>(resourceSprite);
            itemRenderer.enabled = itemRenderer.sprite != null;
            itemRoot.localPosition = baseItemPosition;
            itemRoot.localRotation = Quaternion.identity;
            UpdateFacingVisuals();
        }

        private void EndAction()
        {
            currentAction = ActionState.None;
            if (idleSprite != null)
                bodyRenderer.sprite = idleSprite;
            actionElapsed = 0f;
            visualRoot.localPosition = baseVisualPosition;
            visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = baseVisualScale;
            itemRoot.localPosition = baseItemPosition;
            itemRoot.localRotation = Quaternion.identity;
            itemRenderer.enabled = false;
            itemRenderer.sprite = null;
        }

        private void SyncSortingOrder()
        {
            if (bodyRenderer == null)
                return;
            if (itemRenderer != null)
                itemRenderer.sortingOrder = bodyRenderer.sortingOrder + 2;
            if (blinkRenderer != null)
                blinkRenderer.sortingOrder = bodyRenderer.sortingOrder + 1;
        }

        public void SetMoving(bool value)
        {
            if (moving == value)
                return;

            moving = value;

            if (moving)
            {
                // No reutilizar la fase de respiracion del idle al iniciar la marcha.
                locomotionPhase = 0f;
                walkFrameJustStarted = true;
            }
            else
            {
                walkFrameJustStarted = false;
                locomotionPhase = 0f;

                if (bodyRenderer != null && idleSprite != null)
                    bodyRenderer.sprite = idleSprite;

                if (visualRoot != null)
                {
                    visualRoot.localPosition = baseVisualPosition;
                    visualRoot.localRotation = Quaternion.identity;
                    visualRoot.localScale = baseVisualScale;
                }
            }
        }

        public void SetFacing(bool left)
        {
            facingLeft = left;
            UpdateFacingVisuals();
        }

        private void UpdateFacingVisuals()
        {
            if (bodyRenderer != null)
                bodyRenderer.flipX = facingLeft;
            if (itemRenderer != null)
                itemRenderer.flipX = facingLeft;
            if (itemRoot != null)
                itemRoot.localPosition = new Vector3(facingLeft ? -Mathf.Abs(baseItemPosition.x) : Mathf.Abs(baseItemPosition.x), baseItemPosition.y, baseItemPosition.z);
        }

        public void PlayChop() { BeginAction(ActionState.Chop, "anim_axe", 0.72f); }
        public void PlayMine() { BeginAction(ActionState.Mine, "anim_pickaxe", 0.82f); }
        public void PlayAttack() { BeginAction(ActionState.Attack, "anim_weapon", 0.42f); }
        public void PlayPickup() { BeginAction(ActionState.Pickup, "anim_bag", 0.48f); }
        public void PlayDrink() { BeginAction(ActionState.Drink, "anim_flask", 1.05f); }
        public void PlayHeal() { BeginAction(ActionState.Heal, "anim_medkit", 0.82f); }
        public void PlayBuild() { BeginAction(ActionState.Build, "anim_hammer", 0.98f); }
        public void PlayUpgrade() { BeginAction(ActionState.Upgrade, "anim_wrench", 0.88f); }

        public void FlashDamage()
        {
            if (bodyRenderer == null)
                return;
            damageFlashRemaining = 0.18f;
            bodyRenderer.color = new Color(1f, 0.50f, 0.48f, 1f);
        }
    }
}
