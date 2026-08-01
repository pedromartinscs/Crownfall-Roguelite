using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public enum ArenaCellType : byte
    {
        Floor,
        Blocked,
        Water
    }

    [Serializable]
    public sealed class ArenaDefinition
    {
        private readonly ArenaCellType[] cells;
        private readonly Vector2Int[] enemySpawns;
        private readonly Vector2Int[] objectiveSpawns;

        public int Width { get; }
        public int Height { get; }
        public int GenerationAttempt { get; internal set; }
        public Vector2Int PlayerSpawn { get; internal set; }
        public IReadOnlyList<Vector2Int> EnemySpawns => enemySpawns;
        public IReadOnlyList<Vector2Int> ObjectiveSpawns => objectiveSpawns;

        public ArenaDefinition(
            int width,
            int height,
            ArenaCellType[] cells,
            Vector2Int playerSpawn,
            Vector2Int[] enemySpawns,
            Vector2Int[] objectiveSpawns)
        {
            if (width < 8 || height < 8 || cells == null || cells.Length != width * height)
            {
                throw new ArgumentException("Arena dimensions or cell array are invalid.");
            }
            Width = width;
            Height = height;
            this.cells = (ArenaCellType[])cells.Clone();
            PlayerSpawn = playerSpawn;
            this.enemySpawns = enemySpawns ?? Array.Empty<Vector2Int>();
            this.objectiveSpawns = objectiveSpawns ?? Array.Empty<Vector2Int>();
        }

        public ArenaCellType GetCell(int x, int y) => cells[(y * Width) + x];
        public void SetCell(int x, int y, ArenaCellType value) => cells[(y * Width) + x] = value;
        public bool IsWalkable(Vector2Int point) => IsInside(point) && GetCell(point.x, point.y) == ArenaCellType.Floor;
        public bool IsInside(Vector2Int point) => point.x >= 0 && point.y >= 0 && point.x < Width && point.y < Height;

        public int DeterministicHash()
        {
            unchecked
            {
                int hash = 17;
                hash = (hash * 31) + Width;
                hash = (hash * 31) + Height;
                hash = (hash * 31) + PlayerSpawn.GetHashCode();
                foreach (ArenaCellType cell in cells)
                {
                    hash = (hash * 31) + (int)cell;
                }
                foreach (Vector2Int spawn in enemySpawns)
                {
                    hash = (hash * 31) + spawn.GetHashCode();
                }
                return hash;
            }
        }
    }

    public sealed class ArenaGenerator
    {
        public const int MaximumAttempts = 8;

        public ArenaDefinition Generate(int seed, CrownfallRegion region, int width = 24, int height = 14)
        {
            ArenaDefinition latest = null;
            for (int attempt = 0; attempt < MaximumAttempts; attempt++)
            {
                latest = BuildCandidate(DeterministicRandom.DeriveSeed(seed, attempt), region, width, height);
                latest.GenerationAttempt = attempt;
                if (Validate(latest, out _))
                {
                    return latest;
                }
            }

            RepairForConnectivity(latest);
            latest.GenerationAttempt = MaximumAttempts;
            if (!Validate(latest, out string reason))
            {
                throw new InvalidOperationException("Arena repair failed: " + reason);
            }
            return latest;
        }

        public bool Validate(ArenaDefinition arena, out string reason)
        {
            if (arena == null || !arena.IsWalkable(arena.PlayerSpawn))
            {
                reason = "Player spawn is invalid.";
                return false;
            }

            var reachable = FloodFill(arena, arena.PlayerSpawn);
            foreach (Vector2Int spawn in arena.EnemySpawns)
            {
                if (!arena.IsWalkable(spawn) || !reachable.Contains(spawn))
                {
                    reason = "Enemy spawn is blocked or unreachable.";
                    return false;
                }
            }
            foreach (Vector2Int spawn in arena.ObjectiveSpawns)
            {
                if (!arena.IsWalkable(spawn) || !reachable.Contains(spawn))
                {
                    reason = "Objective spawn is blocked or unreachable.";
                    return false;
                }
            }

            if (reachable.Count < (arena.Width * arena.Height) / 3)
            {
                reason = "Walkable combat area is too small.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public HashSet<Vector2Int> FloodFill(ArenaDefinition arena, Vector2Int start)
        {
            var visited = new HashSet<Vector2Int>();
            if (!arena.IsWalkable(start))
            {
                return visited;
            }
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            visited.Add(start);
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;
                    if (arena.IsWalkable(next) && visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
            return visited;
        }

        private static ArenaDefinition BuildCandidate(int seed, CrownfallRegion region, int width, int height)
        {
            var random = new DeterministicRandom(seed);
            var cells = new ArenaCellType[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool border = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                    cells[(y * width) + x] = border ? ArenaCellType.Blocked : ArenaCellType.Floor;
                }
            }

            Vector2Int player = new Vector2Int(width / 2, height / 2);
            Vector2Int[] enemies =
            {
                new Vector2Int(3, 3),
                new Vector2Int(width - 4, 3),
                new Vector2Int(3, height - 4),
                new Vector2Int(width - 4, height - 4),
                new Vector2Int(width / 2, height - 3),
                new Vector2Int(width / 2, 2)
            };
            Vector2Int[] objectives =
            {
                new Vector2Int(width / 2, height - 3),
                new Vector2Int(width - 4, height / 2)
            };
            var arena = new ArenaDefinition(width, height, cells, player, enemies, objectives);

            int clusterCount = region == CrownfallRegion.OccupiedMeadows ? 5 : region == CrownfallRegion.RiverFortifications ? 6 : 7;
            for (int cluster = 0; cluster < clusterCount; cluster++)
            {
                Vector2Int center = new Vector2Int(random.Range(2, width - 2), random.Range(2, height - 2));
                if (Vector2Int.Distance(center, player) < 3.5f)
                {
                    continue;
                }
                arena.SetCell(center.x, center.y, ArenaCellType.Blocked);
                Vector2Int[] offsets = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
                int companions = random.Range(1, 4);
                for (int index = 0; index < companions; index++)
                {
                    Vector2Int candidate = center + offsets[random.Range(0, offsets.Length)];
                    if (candidate.x > 1 && candidate.y > 1 && candidate.x < width - 2 && candidate.y < height - 2 &&
                        Vector2Int.Distance(candidate, player) >= 3f)
                    {
                        arena.SetCell(candidate.x, candidate.y, ArenaCellType.Blocked);
                    }
                }
            }

            ClearRadius(arena, player, 2);
            foreach (Vector2Int spawn in enemies)
            {
                ClearRadius(arena, spawn, 1);
                CarvePath(arena, player, spawn, random.Chance(0.5f));
            }
            foreach (Vector2Int spawn in objectives)
            {
                ClearRadius(arena, spawn, 1);
                CarvePath(arena, player, spawn, random.Chance(0.5f));
            }
            return arena;
        }

        public static void RepairForConnectivity(ArenaDefinition arena)
        {
            if (arena == null)
            {
                throw new ArgumentNullException(nameof(arena));
            }
            for (int y = 1; y < arena.Height - 1; y++)
            {
                arena.SetCell(arena.Width / 2, y, ArenaCellType.Floor);
            }
            for (int x = 1; x < arena.Width - 1; x++)
            {
                arena.SetCell(x, arena.Height / 2, ArenaCellType.Floor);
            }
            foreach (Vector2Int spawn in arena.EnemySpawns)
            {
                ClearRadius(arena, spawn, 1);
                CarvePath(arena, arena.PlayerSpawn, spawn, true);
            }
            foreach (Vector2Int spawn in arena.ObjectiveSpawns)
            {
                ClearRadius(arena, spawn, 1);
                CarvePath(arena, arena.PlayerSpawn, spawn, false);
            }

            int requiredWalkable = (arena.Width * arena.Height) / 3;
            int opened = FloodFillStatic(arena, arena.PlayerSpawn).Count;
            if (opened < requiredWalkable)
            {
                for (int y = 1; y < arena.Height - 1 && opened < requiredWalkable; y++)
                {
                    for (int x = 1; x < arena.Width - 1 && opened < requiredWalkable; x++)
                    {
                        if (arena.GetCell(x, y) != ArenaCellType.Floor)
                        {
                            arena.SetCell(x, y, ArenaCellType.Floor);
                            CarvePath(arena, arena.PlayerSpawn, new Vector2Int(x, y), (x + y) % 2 == 0);
                            opened = FloodFillStatic(arena, arena.PlayerSpawn).Count;
                        }
                    }
                }
            }
        }

        private static HashSet<Vector2Int> FloodFillStatic(ArenaDefinition arena, Vector2Int start)
        {
            var visited = new HashSet<Vector2Int>();
            if (!arena.IsWalkable(start))
            {
                return visited;
            }
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            visited.Add(start);
            Vector2Int[] directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                foreach (Vector2Int direction in directions)
                {
                    Vector2Int next = current + direction;
                    if (arena.IsWalkable(next) && visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
            return visited;
        }

        private static void ClearRadius(ArenaDefinition arena, Vector2Int center, int radius)
        {
            for (int y = center.y - radius; y <= center.y + radius; y++)
            {
                for (int x = center.x - radius; x <= center.x + radius; x++)
                {
                    if (x > 0 && y > 0 && x < arena.Width - 1 && y < arena.Height - 1)
                    {
                        arena.SetCell(x, y, ArenaCellType.Floor);
                    }
                }
            }
        }

        private static void CarvePath(ArenaDefinition arena, Vector2Int from, Vector2Int to, bool horizontalFirst)
        {
            Vector2Int cursor = from;
            if (horizontalFirst)
            {
                while (cursor.x != to.x)
                {
                    cursor.x += Math.Sign(to.x - cursor.x);
                    arena.SetCell(cursor.x, cursor.y, ArenaCellType.Floor);
                }
            }
            while (cursor.y != to.y)
            {
                cursor.y += Math.Sign(to.y - cursor.y);
                arena.SetCell(cursor.x, cursor.y, ArenaCellType.Floor);
            }
            while (cursor.x != to.x)
            {
                cursor.x += Math.Sign(to.x - cursor.x);
                arena.SetCell(cursor.x, cursor.y, ArenaCellType.Floor);
            }
        }
    }
}
