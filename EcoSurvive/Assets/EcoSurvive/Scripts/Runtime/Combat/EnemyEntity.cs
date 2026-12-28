using System.Collections.Generic;
using UnityEngine;
using EcoSurvive.Search;

namespace EcoSurvive.Combat
{
    public enum EnemyFaction
    {
        WildAnimal,
        RebelThief
    }

    /// <summary>
    /// Enemigo interactivo (animal salvaje o ladron de aldea rebelde) que usa A* sobre
    /// IsoGridMap para patrullar, rodear obstaculos y perseguir al jugador.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    public class EnemyEntity : MonoBehaviour
    {
        [Header("Faccion y Estadisticas")]
        public EnemyFaction faction = EnemyFaction.WildAnimal;
        [Min(10)] public int maxHealth = 50;
        [Min(1)] public int attackDamage = 12;
        [Min(0.5f)] public float moveSpeed = 3.0f;
        [Min(1f)] public float aggroRadius = 6.5f;
        [Min(0.5f)] public float attackRange = 1.1f;
        [Min(0.3f)] public float attackCooldown = 1.15f;
        [Min(2f)] public float leashRadius = 11f;

        [Header("Custodia y Botin")]
        public ResourcePickup guardedPickup;
        public ResourceType bonusDropType = ResourceType.Food;
        public int bonusDropAmount = 1;
        public Sprite bonusDropSprite;

        private Rigidbody2D body;
        private SpriteRenderer spriteRenderer;
        private Transform playerTransform;
        private PlayerCombat playerCombat;
        private IsoGridMap gridMap;

        private Vector3 anchorPosition;
        private Vector2 knockbackVelocity;
        private float attackTimer;
        private float repathTimer;
        private float flashTimer;
        private float patrolTimer;

        private readonly List<Vector2Int> currentPath = new List<Vector2Int>();
        private int pathIndex;
        private Vector2Int patrolTargetCell;
        private bool hasPatrolTarget;
        [SerializeField] private string persistentIdOverride;

        public int CurrentHealth { get; private set; }
        public bool IsAlive { get; private set; }
        public string PersistentId
        {
            get { return !string.IsNullOrEmpty(persistentIdOverride) ? persistentIdOverride : GameSession.GetPersistentObjectId(transform); }
        }
        public IReadOnlyList<Vector2Int> CurrentPath { get { return currentPath; } }

        public void SetPersistentId(string id)
        {
            persistentIdOverride = id;
        }

        public void SetGuardedPickup(ResourcePickup pickup)
        {
            guardedPickup = pickup;
        }

        public GameEnemySnapshot CapturePersistentState()
        {
            return new GameEnemySnapshot
            {
                persistentId = PersistentId,
                objectName = gameObject.name,
                faction = (int)faction,
                position = transform.position,
                anchorPosition = anchorPosition,
                currentHealth = CurrentHealth,
                maxHealth = maxHealth,
                attackDamage = attackDamage,
                moveSpeed = moveSpeed,
                aggroRadius = aggroRadius,
                attackRange = attackRange,
                attackCooldown = attackCooldown,
                leashRadius = leashRadius,
                attackTimer = attackTimer,
                bonusDropType = (int)bonusDropType,
                bonusDropAmount = bonusDropAmount
            };
        }

        public void RestorePersistentState(GameEnemySnapshot snapshot)
        {
            if (snapshot == null) return;
            persistentIdOverride = snapshot.persistentId;
            faction = (EnemyFaction)Mathf.Clamp(snapshot.faction, 0, 1);
            maxHealth = Mathf.Max(1, snapshot.maxHealth);
            attackDamage = Mathf.Max(1, snapshot.attackDamage);
            moveSpeed = Mathf.Max(0.5f, snapshot.moveSpeed);
            aggroRadius = Mathf.Max(1f, snapshot.aggroRadius);
            attackRange = Mathf.Max(0.5f, snapshot.attackRange);
            attackCooldown = Mathf.Max(0.3f, snapshot.attackCooldown);
            leashRadius = Mathf.Max(2f, snapshot.leashRadius);
            bonusDropType = (ResourceType)Mathf.Clamp(snapshot.bonusDropType, 0, 9);
            bonusDropAmount = Mathf.Max(0, snapshot.bonusDropAmount);
            anchorPosition = snapshot.anchorPosition;
            CurrentHealth = Mathf.Clamp(snapshot.currentHealth, 1, maxHealth);
            IsAlive = true;
            attackTimer = Mathf.Max(0f, snapshot.attackTimer);
            repathTimer = 0f;
            flashTimer = 0f;
            knockbackVelocity = Vector2.zero;
            currentPath.Clear();
            pathIndex = 0;

            transform.position = snapshot.position;
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = snapshot.position;
                body.linearVelocity = Vector2.zero;
            }
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) spriteRenderer.color = Color.white;
        }

        public void RemoveForRestoredDefeat()
        {
            if (guardedPickup != null)
                guardedPickup.SetGuardian(null);
            Destroy(gameObject);
        }

        public string DisplayName
        {
            get
            {
                return faction == EnemyFaction.WildAnimal
                    ? "Animal Salvaje"
                    : "Ladron Rebelde";
            }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            CurrentHealth = maxHealth;
            IsAlive = true;
            anchorPosition = transform.position;
        }

        private void Start()
        {
            gridMap = FindAnyObjectByType<IsoGridMap>();
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
                playerCombat = playerObj.GetComponent<PlayerCombat>();
            }
        }

        public void ConfigureFaction(EnemyFaction targetFaction, Vector3 homePosition, ResourcePickup pickupToGuard)
        {
            faction = targetFaction;
            anchorPosition = homePosition;
            guardedPickup = pickupToGuard;

            if (faction == EnemyFaction.WildAnimal)
            {
                maxHealth = 65;
                attackDamage = 15;
                moveSpeed = 3.45f;
                aggroRadius = 7.5f;
                attackCooldown = 0.90f;
                leashRadius = 13f;
            }
            else
            {
                maxHealth = 95;
                attackDamage = 20;
                moveSpeed = 3.05f;
                aggroRadius = 8.5f;
                attackCooldown = 1.05f;
                leashRadius = 14f;
            }

            CurrentHealth = maxHealth;
            IsAlive = true;
        }

        private void Update()
        {
            if (!IsAlive)
                return;

            if (attackTimer > 0f)
                attackTimer -= Time.deltaTime;

            if (repathTimer > 0f)
                repathTimer -= Time.deltaTime;

            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && spriteRenderer != null)
                    spriteRenderer.color = Color.white;
            }

            if (playerTransform == null)
                return;

            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            float distFromAnchor = Vector2.Distance(transform.position, anchorPosition);

            bool shouldChase = distToPlayer <= aggroRadius && distFromAnchor <= leashRadius;

            if (shouldChase && distToPlayer <= attackRange)
            {
                currentPath.Clear();
                if (attackTimer <= 0f && playerCombat != null)
                {
                    attackTimer = attackCooldown;
                    playerCombat.TakeDamage(attackDamage);
                }
                return;
            }

            if (repathTimer <= 0f)
            {
                repathTimer = 0.45f;
                if (shouldChase)
                {
                    ComputeAStarPathTo(playerTransform.position);
                }
                else if (distFromAnchor > 2.2f)
                {
                    ComputeAStarPathTo(anchorPosition);
                }
                else
                {
                    UpdatePatrolTarget();
                }
            }
        }

        private void FixedUpdate()
        {
            if (!IsAlive)
                return;

            Vector2 moveStep = Vector2.zero;

            if (currentPath.Count > 0 && pathIndex < currentPath.Count && gridMap != null)
            {
                Vector2 waypoint = gridMap.CellToWorld(currentPath[pathIndex]);
                Vector2 toWaypoint = waypoint - body.position;
                if (toWaypoint.sqrMagnitude < 0.08f)
                {
                    pathIndex++;
                }
                else
                {
                    moveStep = toWaypoint.normalized * moveSpeed;
                }
            }

            if (knockbackVelocity.sqrMagnitude > 0.01f)
            {
                moveStep += knockbackVelocity;
                knockbackVelocity = Vector2.Lerp(knockbackVelocity, Vector2.zero, 10f * Time.fixedDeltaTime);
            }

            if (moveStep.sqrMagnitude > 0.001f)
            {
                if (spriteRenderer != null && Mathf.Abs(moveStep.x) > 0.05f)
                    spriteRenderer.flipX = moveStep.x < 0f;

                body.MovePosition(body.position + moveStep * Time.fixedDeltaTime);
            }
        }

        public bool TakeDamage(int damage, Vector2 impulse)
        {
            if (!IsAlive || damage <= 0)
                return false;

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            knockbackVelocity = impulse;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(1f, 0.45f, 0.45f, 1f);
                flashTimer = 0.16f;
            }

            if (CurrentHealth <= 0)
            {
                Die();
                return true;
            }

            return false;
        }

        private void Die()
        {
            IsAlive = false;
            GameSession.RegisterEnemyDefeated(PersistentId);

            LevelObjectiveController levelObjective = FindAnyObjectByType<LevelObjectiveController>();
            if (levelObjective != null)
                levelObjective.RegisterLevelFiveEnemyKilled();

            if (guardedPickup != null)
            {
                guardedPickup.SetGuardian(null);
            }
            else if (bonusDropSprite != null)
            {
                SpawnBonusPickup();
            }

            Destroy(gameObject);
        }

        private void SpawnBonusPickup()
        {
            GameObject drop = new GameObject("Botin_" + bonusDropType);
            drop.transform.position = transform.position;

            SpriteRenderer sr = drop.AddComponent<SpriteRenderer>();
            sr.sprite = bonusDropSprite;

            drop.AddComponent<SortByY>();

            CircleCollider2D col = drop.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.48f;
            col.offset = new Vector2(0f, 0.25f);

            ResourcePickup pickup = drop.AddComponent<ResourcePickup>();
            pickup.resourceType = bonusDropType;
            pickup.amount = Mathf.Max(1, bonusDropAmount);
        }

        private void ComputeAStarPathTo(Vector3 worldGoal)
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();
            if (gridMap == null)
                return;

            Vector2Int start = gridMap.WorldToCell(transform.position);
            Vector2Int goal = gridMap.WorldToCell(worldGoal);
            if (GridSearchAlgorithms.FindPathAStar(gridMap, start, goal, currentPath))
            {
                pathIndex = currentPath.Count > 1 ? 1 : 0;
            }
        }

        private void UpdatePatrolTarget()
        {
            if (gridMap == null)
                gridMap = FindAnyObjectByType<IsoGridMap>();
            if (gridMap == null)
                return;

            patrolTimer -= 0.45f;
            if (hasPatrolTarget && patrolTimer > 0f)
            {
                ComputeAStarPathTo(gridMap.CellToWorld(patrolTargetCell));
                return;
            }

            Vector2Int anchorCell = gridMap.WorldToCell(anchorPosition);
            Vector2Int candidate = anchorCell + new Vector2Int(Random.Range(-2, 3), Random.Range(-2, 3));
            if (GridSearchAlgorithms.TryFindClosestWalkableBFS(gridMap, candidate, 3, out patrolTargetCell))
            {
                hasPatrolTarget = true;
                patrolTimer = 2.8f;
                ComputeAStarPathTo(gridMap.CellToWorld(patrolTargetCell));
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.95f, 0.7f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, aggroRadius);

            if (currentPath == null || currentPath.Count < 2 || gridMap == null)
                return;

            Gizmos.color = Color.red;
            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                Gizmos.DrawLine(
                    gridMap.CellToWorld(currentPath[i]),
                    gridMap.CellToWorld(currentPath[i + 1])
                );
            }
        }
    }
}
