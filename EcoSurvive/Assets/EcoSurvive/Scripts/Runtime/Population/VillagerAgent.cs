using System.Collections.Generic;
using UnityEngine;
using EcoSurvive.Building;
using EcoSurvive.Combat;
using EcoSurvive.Search;

namespace EcoSurvive.Population
{
    public enum VillagerRole
    {
        Builder,
        Lumberjack,
        Miner,
        Farmer,
        Scout
    }

    /// <summary>
    /// Habitante perteneciente a la aldea liderada por el jugador.
    /// Navega sorteando obstaculos con A* hasta alcanzar y establecerse en el asentamiento.
    /// </summary>
    public class VillagerAgent : MonoBehaviour
    {
        [Header("Movimiento y Formacion")]
        [Min(1f)] public float moveSpeed = 3.65f;
        [Min(1f)] public float stopDistance = 1.6f;

        private int agentIndex;
        private VillagerRole role;
        private Transform leaderTransform;
        private SettlementSite settlement;
        private IsoGridMap gridMap;
        private SpriteRenderer spriteRenderer;
        private VillageManager manager;

        private readonly List<Vector2Int> path = new List<Vector2Int>();
        private int pathIndex;
        private Vector2 formationOffset;
        private bool isThreatened;

        public VillagerRole Role { get { return role; } }
        public bool IsThreatened { get { return isThreatened; } }
        public bool HasReachedSettlement
        {
            get
            {
                return settlement != null &&
                       Vector2.Distance(transform.position, settlement.transform.position) <= settlement.buildRadius + 1.5f;
            }
        }

        public void Initialize(
            int index,
            VillagerRole assignedRole,
            Transform leader,
            SettlementSite site,
            IsoGridMap map,
            VillageManager villageManager)
        {
            agentIndex = index;
            role = assignedRole;
            leaderTransform = leader;
            settlement = site;
            gridMap = map;
            manager = villageManager;

            float angle = (index / 25f) * Mathf.PI * 2f;
            float radius = 1.6f + (index % 4) * 0.75f;
            formationOffset = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.65f);

            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                // Ligera variacion de tono por rol para distinguir visualmente a los 25 aldeanos.
                switch (role)
                {
                    case VillagerRole.Builder: spriteRenderer.color = new Color(0.95f, 0.96f, 1f); break;
                    case VillagerRole.Lumberjack: spriteRenderer.color = new Color(0.86f, 1f, 0.88f); break;
                    case VillagerRole.Miner: spriteRenderer.color = new Color(0.86f, 0.92f, 1f); break;
                    case VillagerRole.Farmer: spriteRenderer.color = new Color(1f, 0.95f, 0.82f); break;
                    case VillagerRole.Scout: spriteRenderer.color = new Color(1f, 0.88f, 0.86f); break;
                }
            }
        }

        private void Update()
        {
            if (leaderTransform == null || gridMap == null)
                return;

            // Recalculo escalonado de rutas A* para que 25 aldeanos no saturen un mismo frame.
            if ((Time.frameCount + agentIndex) % 20 == 0)
            {
                EvaluateThreat();
                RecomputeGoalPath();
            }

            MoveAlongPath();
        }

        private void EvaluateThreat()
        {
            isThreatened = false;
            if (manager == null)
                return;

            var enemies = manager.CachedEnemies;
            if (enemies == null)
                return;

            Vector3 pos = transform.position;
            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyEntity enemy = enemies[i];
                if (enemy != null && enemy.IsAlive && (enemy.transform.position - pos).sqrMagnitude < 12.25f)
                {
                    isThreatened = true;
                    break;
                }
            }
        }

        private void RecomputeGoalPath()
        {
            Vector3 anchor = (settlement != null && settlement.IsFounded)
                ? settlement.transform.position
                : leaderTransform.position;

            Vector3 desiredWorld = anchor + (Vector3)formationOffset;
            float distToTarget = Vector2.Distance(transform.position, desiredWorld);
            if (distToTarget <= stopDistance)
            {
                path.Clear();
                return;
            }

            Vector2Int startCell = gridMap.WorldToCell(transform.position);
            Vector2Int goalCell = gridMap.WorldToCell(desiredWorld);
            if (GridSearchAlgorithms.FindPathAStar(gridMap, startCell, goalCell, path, 600))
                pathIndex = path.Count > 1 ? 1 : 0;
        }

        private void MoveAlongPath()
        {
            Vector2 desiredVelocity = Vector2.zero;

            if (path.Count > 0 && pathIndex < path.Count && gridMap != null)
            {
                Vector2 waypoint = gridMap.CellToWorld(path[pathIndex]);
                Vector2 toWaypoint = waypoint - (Vector2)transform.position;
                if (toWaypoint.sqrMagnitude < 0.08f)
                {
                    pathIndex++;
                }
                else
                {
                    float speedFactor = isThreatened ? 0.65f : 1f;
                    desiredVelocity = toWaypoint.normalized * (moveSpeed * speedFactor);
                }
            }

            desiredVelocity += ComputeSeparation();

            if (desiredVelocity.sqrMagnitude > 0.002f)
            {
                if (spriteRenderer != null && Mathf.Abs(desiredVelocity.x) > 0.05f)
                    spriteRenderer.flipX = desiredVelocity.x < 0f;

                transform.position += (Vector3)(desiredVelocity * Time.deltaTime);
            }
        }

        private Vector2 ComputeSeparation()
        {
            if (manager == null)
                return Vector2.zero;

            Vector2 push = Vector2.zero;
            var all = manager.Villagers;
            Vector2 myPos = transform.position;

            for (int i = 0; i < all.Count; i++)
            {
                VillagerAgent other = all[i];
                if (other == null || other == this)
                    continue;

                Vector2 diff = myPos - (Vector2)other.transform.position;
                float sqr = diff.sqrMagnitude;
                if (sqr > 0.0001f && sqr < 0.55f)
                    push += diff.normalized * (0.75f - Mathf.Sqrt(sqr));
            }

            return push * 1.4f;
        }
    }
}
