using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Crownfall
{
    public sealed class ArenaObstacle : MonoBehaviour
    {
    }

    public sealed class ArenaRuntime : MonoBehaviour
    {
        public const float BoundaryThickness = 1.5f;
        private const float ContainmentEpsilon = 0.02f;
        private static readonly Vector2Int[] CardinalDirections = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        private readonly List<GameObject> decorations = new List<GameObject>();
        private readonly Queue<Vector2Int> navigationQueue = new Queue<Vector2Int>(384);
        private int[] navigationPrevious;
        private bool[] navigationVisited;
        private Vector2 origin;

        public ArenaDefinition Definition { get; private set; }
        public Bounds WorldBounds { get; private set; }
        public Vector2 PlayerSpawn => CellToWorld(Definition.PlayerSpawn);

        public static ArenaRuntime Create(TinySwordsCatalog catalog, RunNode node)
        {
            ArenaDefinition definition = new ArenaGenerator().Generate(node.ArenaSeed, node.Region);
            var root = new GameObject($"Arena - {node.Region}");
            ArenaRuntime runtime = root.AddComponent<ArenaRuntime>();
            runtime.Build(catalog, definition, node);
            return runtime;
        }

        public Vector2 EnemySpawn(int index)
        {
            IReadOnlyList<Vector2Int> spawns = Definition.EnemySpawns;
            return CellToWorld(spawns[Math.Abs(index) % spawns.Count]);
        }

        public Vector2 ObjectiveSpawn(int index)
        {
            IReadOnlyList<Vector2Int> spawns = Definition.ObjectiveSpawns;
            return CellToWorld(spawns[Math.Abs(index) % spawns.Count]);
        }

        public bool IsInside(Vector2 position, float margin = 0.65f)
        {
            Bounds bounds = WorldBounds;
            bounds.Expand(-margin * 2f);
            return bounds.Contains(new Vector3(position.x, position.y, bounds.center.z));
        }

        public Vector2 Clamp(Vector2 position, float margin = 0.65f)
        {
            return new Vector2(
                Mathf.Clamp(position.x, WorldBounds.min.x + margin, WorldBounds.max.x - margin),
                Mathf.Clamp(position.y, WorldBounds.min.y + margin, WorldBounds.max.y - margin));
        }

        public bool IsActorSafelyInside(Vector2 position, float actorRadius)
        {
            Bounds safeBounds = GetActorSafeBounds(actorRadius);
            return safeBounds.Contains(new Vector3(position.x, position.y, safeBounds.center.z));
        }

        public Vector2 ConstrainActorPosition(Vector2 candidatePosition, float actorRadius)
        {
            Bounds safeBounds = GetActorSafeBounds(actorRadius);
            return new Vector2(
                Mathf.Clamp(candidatePosition.x, safeBounds.min.x, safeBounds.max.x),
                Mathf.Clamp(candidatePosition.y, safeBounds.min.y, safeBounds.max.y));
        }

        public Vector2 RecoverActorPosition(Vector2 currentPosition, float actorRadius)
        {
            Vector2 constrained = ConstrainActorPosition(currentPosition, actorRadius);
            Vector2 best = PlayerSpawn;
            float bestDistance = float.PositiveInfinity;
            bool found = false;
            for (int y = 0; y < Definition.Height; y++)
            {
                for (int x = 0; x < Definition.Width; x++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    if (!Definition.IsWalkable(cell))
                    {
                        continue;
                    }
                    Vector2 candidate = CellToWorld(cell);
                    if (!IsActorSafelyInside(candidate, actorRadius))
                    {
                        continue;
                    }
                    float distance = (candidate - constrained).sqrMagnitude;
                    if (!found || distance < bestDistance)
                    {
                        best = candidate;
                        bestDistance = distance;
                        found = true;
                    }
                }
            }
            return ConstrainActorPosition(found ? best : PlayerSpawn, actorRadius);
        }

        public Vector2 FindNearbyWalkable(Vector2 position)
        {
            Vector2Int center = WorldToCell(position);
            for (int radius = 0; radius < 7; radius++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    for (int x = -radius; x <= radius; x++)
                    {
                        Vector2Int candidate = center + new Vector2Int(x, y);
                        if (Definition.IsWalkable(candidate))
                        {
                            return CellToWorld(candidate);
                        }
                    }
                }
            }
            return PlayerSpawn;
        }

        public bool IsWalkablePosition(Vector2 position) => Definition.IsWalkable(WorldToCell(position));

        public Vector2 NavigationDirection(Vector2 from, Vector2 destination)
        {
            Vector2Int start = WorldToCell(from);
            Vector2Int goal = WorldToCell(FindNearbyWalkable(destination));
            if (!Definition.IsWalkable(start))
            {
                start = WorldToCell(FindNearbyWalkable(from));
            }
            if (start == goal)
            {
                return (destination - from).normalized;
            }

            Array.Fill(navigationPrevious, -1);
            Array.Clear(navigationVisited, 0, navigationVisited.Length);
            navigationQueue.Clear();
            navigationQueue.Enqueue(start);
            navigationVisited[(start.y * Definition.Width) + start.x] = true;
            bool found = false;
            while (navigationQueue.Count > 0 && !found)
            {
                Vector2Int current = navigationQueue.Dequeue();
                foreach (Vector2Int direction in CardinalDirections)
                {
                    Vector2Int next = current + direction;
                    if (!Definition.IsWalkable(next)) continue;
                    int nextIndex = (next.y * Definition.Width) + next.x;
                    if (navigationVisited[nextIndex]) continue;
                    navigationVisited[nextIndex] = true;
                    navigationPrevious[nextIndex] = (current.y * Definition.Width) + current.x;
                    if (next == goal)
                    {
                        found = true;
                        break;
                    }
                    navigationQueue.Enqueue(next);
                }
            }
            if (!found)
            {
                return Vector2.zero;
            }

            int startIndex = (start.y * Definition.Width) + start.x;
            int cursor = (goal.y * Definition.Width) + goal.x;
            while (navigationPrevious[cursor] >= 0 && navigationPrevious[cursor] != startIndex)
            {
                cursor = navigationPrevious[cursor];
            }
            Vector2Int nextCell = new Vector2Int(cursor % Definition.Width, cursor / Definition.Width);
            return (CellToWorld(nextCell) - from).normalized;
        }

        private void Build(TinySwordsCatalog catalog, ArenaDefinition definition, RunNode node)
        {
            Definition = definition;
            navigationPrevious = new int[definition.Width * definition.Height];
            navigationVisited = new bool[definition.Width * definition.Height];
            origin = new Vector2(-(definition.Width - 1) * 0.5f, -(definition.Height - 1) * 0.5f);
            WorldBounds = new Bounds(Vector3.zero, new Vector3(definition.Width, definition.Height, 1f));
            Sprite floor = SpriteForRegion(catalog, node.Region);
            Sprite rock = GetSprite(catalog, TinySwordsSpriteId.DecorationRock, floor);
            Sprite tree = GetSprite(catalog, TinySwordsSpriteId.DecorationTree, rock);
            Sprite bush = GetSprite(catalog, TinySwordsSpriteId.DecorationBush, rock);
            var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(node.ArenaSeed, 191));

            var groundRoot = new GameObject("Ground").transform;
            groundRoot.SetParent(transform, false);
            var obstacleRoot = new GameObject("Obstacles").transform;
            obstacleRoot.SetParent(transform, false);
            CreatePhysicalPerimeter();

            for (int y = 0; y < definition.Height; y++)
            {
                for (int x = 0; x < definition.Width; x++)
                {
                    Vector2 position = CellToWorld(new Vector2Int(x, y));
                    Color groundTint = ColorForRegion(node.Region) * random.Range(0.94f, 1.04f);
                    groundTint.a = 1f;
                    GameObject ground = CreateSprite("Ground", floor, position, groundRoot, -1000, groundTint);
                    SpriteRenderer groundRenderer = ground.GetComponent<SpriteRenderer>();
                    groundRenderer.flipX = random.Chance(0.5f);
                    groundRenderer.flipY = random.Chance(0.5f);
                    ArenaCellType cell = definition.GetCell(x, y);
                    if (cell == ArenaCellType.Floor)
                    {
                        if (HasBlockedNeighbor(definition, x, y) && random.Chance(0.18f) && Vector2.Distance(position, PlayerSpawn) > 3f)
                        {
                            Sprite decoration = random.Chance(0.55f) ? bush : GetSprite(catalog, TinySwordsSpriteId.ResourceWood, bush);
                            GameObject decor = CreateSprite("Decoration", decoration, position + new Vector2(random.Range(-0.22f, 0.22f), random.Range(-0.22f, 0.22f)), obstacleRoot, -10, new Color(1f, 1f, 1f, 0.88f));
                            decor.transform.localScale = Vector3.one * random.Range(0.38f, 0.58f);
                            decorations.Add(decor);
                        }
                        continue;
                    }

                    Sprite obstacleSprite = random.Chance(0.48f) ? tree : rock;
                    GameObject obstacle = CreateSprite(cell.ToString(), obstacleSprite, position, obstacleRoot, 0, Color.white);
                    obstacle.AddComponent<ArenaObstacle>();
                    BoxCollider2D collider = obstacle.AddComponent<BoxCollider2D>();
                    collider.size = new Vector2(0.72f, 0.58f);
                    obstacle.transform.localScale = Vector3.one * (random.Chance(0.28f) ? 0.58f : 0.72f);
                }
            }
            SpawnAmbientSheep(catalog, definition, random, obstacleRoot);
        }

        private Bounds GetActorSafeBounds(float actorRadius)
        {
            float safeInset = (BoundaryThickness * 0.5f) + Mathf.Max(0f, actorRadius) + ContainmentEpsilon;
            Vector3 minimum = WorldBounds.min + new Vector3(safeInset, safeInset, 0f);
            Vector3 maximum = WorldBounds.max - new Vector3(safeInset, safeInset, 0f);
            return new Bounds((minimum + maximum) * 0.5f, maximum - minimum);
        }

        private void CreatePhysicalPerimeter()
        {
            Transform boundaryRoot = new GameObject("Arena Boundaries").transform;
            boundaryRoot.SetParent(transform, false);
            CreateBoundary("North Boundary", new Vector2(WorldBounds.center.x, WorldBounds.max.y),
                new Vector2(WorldBounds.size.x + (BoundaryThickness * 2f), BoundaryThickness), boundaryRoot);
            CreateBoundary("South Boundary", new Vector2(WorldBounds.center.x, WorldBounds.min.y),
                new Vector2(WorldBounds.size.x + (BoundaryThickness * 2f), BoundaryThickness), boundaryRoot);
            CreateBoundary("East Boundary", new Vector2(WorldBounds.max.x, WorldBounds.center.y),
                new Vector2(BoundaryThickness, WorldBounds.size.y + (BoundaryThickness * 2f)), boundaryRoot);
            CreateBoundary("West Boundary", new Vector2(WorldBounds.min.x, WorldBounds.center.y),
                new Vector2(BoundaryThickness, WorldBounds.size.y + (BoundaryThickness * 2f)), boundaryRoot);
        }

        private static void CreateBoundary(string name, Vector2 position, Vector2 size, Transform parent)
        {
            var boundary = new GameObject(name, typeof(BoxCollider2D));
            boundary.transform.SetParent(parent, false);
            boundary.transform.position = position;
            boundary.GetComponent<BoxCollider2D>().size = size;
        }

        private void SpawnAmbientSheep(TinySwordsCatalog catalog, ArenaDefinition definition, IDeterministicRandom random, Transform parent)
        {
            if (catalog == null || !catalog.TryGetAmbient(TinySwordsAmbientId.Sheep, out TinySwordsAmbientEntry entry) || entry.Prefab == null)
            {
                return;
            }
            int created = 0;
            for (int attempt = 0; attempt < 36 && created < 3; attempt++)
            {
                Vector2Int cell = new Vector2Int(random.Range(2, definition.Width - 2), random.Range(2, definition.Height - 2));
                Vector2 position = CellToWorld(cell);
                if (!definition.IsWalkable(cell) || Vector2.Distance(position, PlayerSpawn) < 4.5f ||
                    definition.EnemySpawns.Contains(cell) || definition.ObjectiveSpawns.Contains(cell))
                {
                    continue;
                }
                GameObject sheep = Instantiate(entry.Prefab, position, Quaternion.identity, parent);
                sheep.name = "Ambient Sheep";
                foreach (Collider2D collider in sheep.GetComponentsInChildren<Collider2D>())
                {
                    Destroy(collider);
                }
                sheep.AddComponent<AmbientSheep>().Initialize(created);
                decorations.Add(sheep);
                created++;
            }
        }

        private static bool HasBlockedNeighbor(ArenaDefinition definition, int x, int y)
        {
            foreach (Vector2Int direction in CardinalDirections)
            {
                Vector2Int candidate = new Vector2Int(x, y) + direction;
                if (definition.IsInside(candidate) && definition.GetCell(candidate.x, candidate.y) == ArenaCellType.Blocked)
                {
                    return true;
                }
            }
            return false;
        }

        private Vector2 CellToWorld(Vector2Int cell) => origin + new Vector2(cell.x, cell.y);

        private Vector2Int WorldToCell(Vector2 position)
        {
            Vector2 local = position - origin;
            return new Vector2Int(
                Mathf.Clamp(Mathf.RoundToInt(local.x), 0, Definition.Width - 1),
                Mathf.Clamp(Mathf.RoundToInt(local.y), 0, Definition.Height - 1));
        }

        private static Sprite SpriteForRegion(TinySwordsCatalog catalog, CrownfallRegion region)
        {
            TinySwordsSpriteId id = region switch
            {
                CrownfallRegion.OccupiedMeadows => TinySwordsSpriteId.TerrainMeadow,
                CrownfallRegion.RiverFortifications => TinySwordsSpriteId.TerrainRiver,
                _ => TinySwordsSpriteId.TerrainKeep
            };
            return GetSprite(catalog, id, GetSprite(catalog, TinySwordsSpriteId.TerrainGrass, null));
        }

        private static Color ColorForRegion(CrownfallRegion region)
        {
            return region switch
            {
                CrownfallRegion.OccupiedMeadows => new Color(0.96f, 1f, 0.91f),
                CrownfallRegion.RiverFortifications => new Color(0.82f, 0.93f, 0.98f),
                _ => new Color(0.66f, 0.72f, 0.82f)
            };
        }

        private static Sprite GetSprite(TinySwordsCatalog catalog, TinySwordsSpriteId id, Sprite fallback)
        {
            return catalog != null && catalog.TryGetSprite(id, out Sprite sprite) ? sprite : fallback;
        }

        private static GameObject CreateSprite(string name, Sprite sprite, Vector2 position, Transform parent, int baseOrder, Color tint)
        {
            var gameObject = new GameObject(name, typeof(SpriteRenderer));
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = position;
            SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = tint;
            renderer.sortingOrder = baseOrder == -1000 ? baseOrder : baseOrder + 400 - Mathf.RoundToInt(position.y * 10f);
            return gameObject;
        }
    }
}
