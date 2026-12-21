using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSurvive.Search
{
    /// <summary>
    /// Algoritmos de busqueda sobre la grilla isometrica:
    /// 1) A* (A-Star) con heuristica Octile para navegacion de enemigos y rutas al objetivo.
    /// 2) BFS (Breadth-First Search) para descubrir celdas transitables y localizar el recurso mas cercano.
    /// </summary>
    public static class GridSearchAlgorithms
    {
        private const float StraightCost = 1f;
        private const float DiagonalCost = 1.4142135f;

        private struct HeapNode
        {
            public Vector2Int Cell;
            public float FCost;
            public float HCost;
        }

        /// <summary>
        /// Calcula la ruta optima entre start y goal mediante A*.
        /// Si goal no es transitable, busca hacia la celda transitable mas cercana a goal.
        /// </summary>
        public static bool FindPathAStar(
            IsoGridMap map,
            Vector2Int start,
            Vector2Int goal,
            List<Vector2Int> outPath,
            int maxIterations = 2500)
        {
            outPath.Clear();
            if (map == null || !map.IsInBounds(start))
                return false;

            if (!map.IsWalkable(goal))
            {
                if (!TryFindClosestWalkableBFS(map, goal, 4, out goal))
                    return false;
            }

            if (start == goal)
            {
                outPath.Add(start);
                return true;
            }

            var openHeap = new List<HeapNode>(128);
            var gScores = new Dictionary<Vector2Int, float>(128);
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>(128);
            var closed = new HashSet<Vector2Int>();
            var neighbors = new List<Vector2Int>(8);

            gScores[start] = 0f;
            float startH = OctileHeuristic(start, goal);
            HeapPush(openHeap, new HeapNode { Cell = start, FCost = startH, HCost = startH });

            Vector2Int bestFallback = start;
            float bestFallbackH = startH;

            int iterations = 0;
            while (openHeap.Count > 0 && iterations < maxIterations)
            {
                iterations++;
                HeapNode current = HeapPop(openHeap);

                if (closed.Contains(current.Cell))
                    continue;

                if (current.Cell == goal)
                {
                    ReconstructPath(cameFrom, goal, outPath);
                    return true;
                }

                closed.Add(current.Cell);

                if (current.HCost < bestFallbackH)
                {
                    bestFallbackH = current.HCost;
                    bestFallback = current.Cell;
                }

                float currentG = gScores[current.Cell];
                map.GetWalkableNeighbors(current.Cell, neighbors, true);

                for (int i = 0; i < neighbors.Count; i++)
                {
                    Vector2Int neighbor = neighbors[i];
                    if (closed.Contains(neighbor))
                        continue;

                    bool isDiagonal = neighbor.x != current.Cell.x && neighbor.y != current.Cell.y;
                    float tentativeG = currentG + (isDiagonal ? DiagonalCost : StraightCost);

                    float previousG;
                    if (!gScores.TryGetValue(neighbor, out previousG) || tentativeG < previousG)
                    {
                        gScores[neighbor] = tentativeG;
                        cameFrom[neighbor] = current.Cell;
                        float h = OctileHeuristic(neighbor, goal);
                        HeapPush(openHeap, new HeapNode { Cell = neighbor, FCost = tentativeG + h, HCost = h });
                    }
                }
            }

            if (bestFallback != start)
            {
                ReconstructPath(cameFrom, bestFallback, outPath);
                return outPath.Count > 0;
            }

            return false;
        }

        /// <summary>
        /// Busqueda en anchura (BFS) para encontrar la celda transitable mas cercana a un origen.
        /// </summary>
        public static bool TryFindClosestWalkableBFS(
            IsoGridMap map,
            Vector2Int origin,
            int maxSteps,
            out Vector2Int walkableCell)
        {
            walkableCell = origin;
            if (map == null)
                return false;

            if (map.IsWalkable(origin))
                return true;

            var queue = new Queue<Vector2Int>();
            var visited = new HashSet<Vector2Int>();
            var depth = new Dictionary<Vector2Int, int>();

            queue.Enqueue(origin);
            visited.Add(origin);
            depth[origin] = 0;

            Vector2Int[] dirs =
            {
                new Vector2Int(1, 0), new Vector2Int(-1, 0),
                new Vector2Int(0, 1), new Vector2Int(0, -1)
            };

            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                int d = depth[cell];
                if (d >= maxSteps)
                    continue;

                for (int i = 0; i < dirs.Length; i++)
                {
                    Vector2Int next = cell + dirs[i];
                    if (!map.IsInBounds(next) || visited.Contains(next))
                        continue;

                    if (map.IsWalkable(next))
                    {
                        walkableCell = next;
                        return true;
                    }

                    visited.Add(next);
                    depth[next] = d + 1;
                    queue.Enqueue(next);
                }
            }

            return false;
        }

        /// <summary>
        /// Busqueda BFS desde la posicion del jugador para encontrar el recurso alcanzable
        /// mas cercano en el mapa y trazar su ruta optima con A*.
        /// </summary>
        public static bool FindNearestResourceByBFS(
            IsoGridMap map,
            Vector2Int origin,
            IReadOnlyList<ResourcePickup> candidates,
            out ResourcePickup nearestPickup,
            List<Vector2Int> outPath)
        {
            nearestPickup = null;
            outPath.Clear();

            if (map == null || candidates == null || candidates.Count == 0)
                return false;

            var pickupByCell = new Dictionary<Vector2Int, ResourcePickup>();
            for (int i = 0; i < candidates.Count; i++)
            {
                ResourcePickup p = candidates[i];
                if (p == null || p.IsCollected)
                    continue;

                Vector2Int cell = map.WorldToCell(p.transform.position);
                if (!pickupByCell.ContainsKey(cell))
                    pickupByCell[cell] = p;
            }

            if (pickupByCell.Count == 0)
                return false;

            var queue = new Queue<Vector2Int>();
            var visited = new HashSet<Vector2Int>();
            var neighbors = new List<Vector2Int>(8);

            Vector2Int start = origin;
            if (!map.IsWalkable(start) && !TryFindClosestWalkableBFS(map, origin, 3, out start))
                return false;

            queue.Enqueue(start);
            visited.Add(start);

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                ResourcePickup found;
                if (pickupByCell.TryGetValue(current, out found))
                {
                    nearestPickup = found;
                    return FindPathAStar(map, start, current, outPath);
                }

                map.GetWalkableNeighbors(current, neighbors, false);
                for (int i = 0; i < neighbors.Count; i++)
                {
                    Vector2Int next = neighbors[i];
                    if (visited.Add(next))
                        queue.Enqueue(next);
                }
            }

            return false;
        }

        private static float OctileHeuristic(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x);
            int dy = Mathf.Abs(a.y - b.y);
            int min = Mathf.Min(dx, dy);
            int max = Mathf.Max(dx, dy);
            return DiagonalCost * min + StraightCost * (max - min);
        }

        private static void ReconstructPath(
            Dictionary<Vector2Int, Vector2Int> cameFrom,
            Vector2Int goal,
            List<Vector2Int> outPath)
        {
            outPath.Clear();
            Vector2Int curr = goal;
            outPath.Add(curr);

            while (cameFrom.TryGetValue(curr, out curr))
                outPath.Add(curr);

            outPath.Reverse();
        }

        private static void HeapPush(List<HeapNode> heap, HeapNode node)
        {
            heap.Add(node);
            int i = heap.Count - 1;
            while (i > 0)
            {
                int parent = (i - 1) >> 1;
                if (heap[parent].FCost <= heap[i].FCost)
                    break;
                HeapNode tmp = heap[parent];
                heap[parent] = heap[i];
                heap[i] = tmp;
                i = parent;
            }
        }

        private static HeapNode HeapPop(List<HeapNode> heap)
        {
            HeapNode root = heap[0];
            int last = heap.Count - 1;
            heap[0] = heap[last];
            heap.RemoveAt(last);

            int count = heap.Count;
            int i = 0;
            while (true)
            {
                int left = (i << 1) + 1;
                int right = left + 1;
                if (left >= count)
                    break;

                int smallest = left;
                if (right < count && heap[right].FCost < heap[left].FCost)
                    smallest = right;

                if (heap[i].FCost <= heap[smallest].FCost)
                    break;

                HeapNode tmp = heap[i];
                heap[i] = heap[smallest];
                heap[smallest] = tmp;
                i = smallest;
            }

            return root;
        }
    }
}
