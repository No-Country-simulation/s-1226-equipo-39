using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EcoSurvive.Combat
{
    /// <summary>
    /// Combate cuerpo a cuerpo, salud y consumo rapido de recursos curativos del jugador.
    /// </summary>
    [RequireComponent(typeof(ResourceInventory))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Salud")]
        [Min(10)] public int maxHealth = 100;

        [Header("Ataque")]
        [Min(1)] public int attackDamage = 25;
        [Min(0.5f)] public float attackRange = 1.75f;
        [Min(0.1f)] public float attackCooldown = 0.42f;
        [Min(0f)] public float knockbackForce = 2.4f;

        private ResourceInventory inventory;
        private SpriteRenderer spriteRenderer;
        private IsoPlayerController controller;
        private SurvivorAnimationController animationController;
        private float cooldownTimer;
        private float flashTimer;

        public int CurrentHealth { get; private set; }
        public int EnemiesDefeated { get; private set; }
        public string CombatMessage { get; private set; }
        public float CombatMessageTimer { get; private set; }
        public bool IsAttacking { get { return cooldownTimer > attackCooldown * 0.55f; } }

        private void Awake()
        {
            inventory = GetComponent<ResourceInventory>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            controller = GetComponent<IsoPlayerController>();
            CurrentHealth = maxHealth;
        }

        private void Start()
        {
            animationController = GetComponent<SurvivorAnimationController>();
            if (animationController != null)
                spriteRenderer = animationController.MainRenderer;
        }

        private void Update()
        {
            if (cooldownTimer > 0f)
                cooldownTimer -= Time.deltaTime;

            if (CombatMessageTimer > 0f)
                CombatMessageTimer -= Time.deltaTime;

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && spriteRenderer != null)
                    spriteRenderer.color = Color.white;
            }

            if (WasAttackPressed() && cooldownTimer <= 0f)
                PerformAttack();

            if (WasUseMedicinePressed())
                TryHealWithResource(ResourceType.Medicine, 40);
            else if (WasUseFoodPressed())
            {
                if (!TryHealWithResource(ResourceType.Food, 15))
                    TryHealWithResource(ResourceType.Cereals, 12);
            }
        }

        public void RestorePersistentState(int health, int enemiesDefeated)
        {
            CurrentHealth = Mathf.Clamp(health, 1, maxHealth);
            EnemiesDefeated = Mathf.Max(0, enemiesDefeated);
            cooldownTimer = 0f;
            flashTimer = 0f;
            if (spriteRenderer != null)
                spriteRenderer.color = Color.white;
        }

        public void PerformAttack()
        {
            cooldownTimer = attackCooldown;
            if (animationController != null) animationController.PlayAttack();
            Vector2 origin = transform.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(origin, attackRange);

            EnemyEntity bestTarget = null;
            float bestDist = float.MaxValue;
            Vector2 facing = controller != null ? controller.FacingDirection : Vector2.right;

            for (int i = 0; i < hits.Length; i++)
            {
                EnemyEntity enemy = hits[i].GetComponent<EnemyEntity>();
                if (enemy == null || !enemy.IsAlive)
                    continue;

                Vector2 toEnemy = (Vector2)enemy.transform.position - origin;
                float dist = toEnemy.sqrMagnitude;
                // Prioriza ligeramente al enemigo frente a la direccion que mira el jugador.
                float alignment = Vector2.Dot(facing.normalized, toEnemy.normalized);
                float score = dist - alignment * 0.45f;

                if (score < bestDist)
                {
                    bestDist = score;
                    bestTarget = enemy;
                }
            }

            if (bestTarget != null)
            {
                Vector2 pushDir = ((Vector2)bestTarget.transform.position - origin).normalized;
                if (pushDir.sqrMagnitude < 0.01f)
                    pushDir = facing;

                bool killed = bestTarget.TakeDamage(attackDamage, pushDir * knockbackForce);
                if (killed)
                {
                    EnemiesDefeated++;
                    SetCombatMessage("Derrotaste a " + bestTarget.DisplayName + "!");
                }
                else
                {
                    SetCombatMessage("Golpe a " + bestTarget.DisplayName + " (-" + attackDamage + " HP)");
                }
            }
            else
            {
                SetCombatMessage("Ataque al aire (acercate mas al enemigo)");
            }
        }

        public void TakeDamage(int damage)
        {
            if (damage <= 0)
                return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            if (animationController != null)
                animationController.FlashDamage();
            else if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.4f, 0.4f, 1f);
                flashTimer = 0.18f;
            }

            if (CurrentHealth <= 0)
            {
                RespawnAtCamp();
            }
            else
            {
                SetCombatMessage("Recibiste -" + damage + " HP");
            }
        }

        private bool TryHealWithResource(ResourceType resource, int healAmount)
        {
            if (CurrentHealth >= maxHealth)
            {
                SetCombatMessage("Salud al maximo");
                return false;
            }

            if (inventory != null && inventory.TryConsume(resource, 1))
            {
                CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + healAmount);
                if (animationController != null) animationController.PlayHeal();
                SetCombatMessage("+" + healAmount + " HP (" + ResourceCatalog.GetDisplayName(resource) + ")");
                return true;
            }

            SetCombatMessage("Sin " + ResourceCatalog.GetDisplayName(resource) + " para curarte");
            return false;
        }

        private void RespawnAtCamp()
        {
            CurrentHealth = maxHealth;
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body != null)
                body.position = Vector2.zero;
            transform.position = Vector3.zero;
            SetCombatMessage("Caiste en combate: regresaste al campamento");
        }

        private void SetCombatMessage(string msg)
        {
            CombatMessage = msg;
            CombatMessageTimer = 2.4f;
        }

        private static bool WasAttackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            bool click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return space || click;
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0);
#endif
        }

        private static bool WasUseMedicinePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Q);
#endif
        }

        private static bool WasUseFoodPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.R);
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.35f, 0.3f, 0.65f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }
}
