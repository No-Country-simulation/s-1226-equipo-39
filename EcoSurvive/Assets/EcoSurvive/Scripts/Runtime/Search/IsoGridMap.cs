using System.Collections.Generic;
using UnityEngine;

namespace EcoSurvive.Search
{
    /// <summary>
    /// Mapa logico de grilla isometrica 2:1 utilizado por los algoritmos de busqueda A* y BFS.
    /// </summary>
    public class IsoGridMap : MonoBehaviour
    {
        [Min(4)] public int halfExtent = 16;

        private readonly HashSet<Vector2Int> blockedCells = new HashSet<Vector2Int>();

        private void Start()
        {
            RebuildObstaclesFromScene();
        }

        public void ClearBlocked()
        {
            blockedCells.Clear();
        }

        public void SetBlocked(Vector2Int cell, bool blocked)
        {
            if (blocked)
                blockedCells.Add(cell);
            else
                blockedCells.Remove(cell);
        }

        public bool IsInBounds(Vector2Int cell)
        {
            return Mathf.Abs(cell.x) <= halfExtent && Mathf.Abs(cell.y) <= halfExtent;
        }

        public bool IsWalkable(Vector2Int cell)
        {
            return IsInBounds(cell) && !blockedCells.Contains(cell);
        }

        public Vector3 CellToWorld(Vector2Int cell)
        {
            return new Vector3(cell.x - cell.y, (cell.x + cell.y) * 0.5f, 0f);
        }

        public Vector2Int WorldToCell(Vector3 worldPos)
        {
            float gx = worldPos.x * 0.5f + worldPos.y;
            float gy = worldPos.y - worldPos.x * 0.5f;
            return new Vector2Int(Mathf.RoundToInt(gx), Mathf.RoundToInt(gy));
        }

        /// <summary>
        /// Detecta colliders solidos (arboles, rocas, etc.) para marcar celdas bloqueadas en la grilla.
        /// </summary>
        public void RebuildObstaclesFromScene()
        {
            blockedCells.Clear();

            Collider2D[] allColliders = FindObjectsByType<Collider2D>();
            for (int i = 0; i < allColliders.Length; i++)
            {
                Collider2D col = allColliders[i];
                if (col == null || col.isTrigger)
                    continue;

                if (col.GetComponent<IsoPlayerController>() != null)
                    continue;

                if (col.GetComponent<Combat.EnemyEntity>() != null)
                    continue;

                if (col is EdgeCollider2D)
                    continue;

                Vector2Int cell = WorldToCell(col.transform.position);
                if (IsInBounds(cell))
                    blockedCells.Add(cell);
            }
        }

        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        private static readonly Vector2Int[] DiagonalDirs =
        {
            new Vector2Int(1, 1),
            new Vector2Int(1, -1),
            new Vector2Int(-1, 1),
            new Vector2Int(-1, -1)
        };

        public void GetWalkableNeighbors(Vector2Int cell, List<Vector2Int> results, bool allowDiagonals = true)
        {
            results.Clear();

            for (int i = 0; i < CardinalDirs.Length; i++)
            {
                Vector2Int next = cell + CardinalDirs[i];
                if (IsWalkable(next))
                    results.Add(next);
            }

            if (!allowDiagonals)
                return;

            for (int i = 0; i < DiagonalDirs.Length; i++)
            {
                Vector2Int d = DiagonalDirs[i];
                Vector2Int next = cell + d;
                if (!IsWalkable(next))
                    continue;

                // Evita atravesar esquinas entre dos obstaculos adyacentes.
                if (IsWalkable(new Vector2Int(cell.x + d.x, cell.y)) &&
                    IsWalkable(new Vector2Int(cell.x, cell.y + d.y)))
                {
                    results.Add(next);
                }
            }
        }
    }
}
