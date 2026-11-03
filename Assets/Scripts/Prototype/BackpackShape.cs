using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MallowSpellpack
{
    public sealed partial class EquipmentInventory
    {
        public const int MaximumCells = 81;
        public const int InitialCells = Width * Height;
        public const int BossExpansionReward = 2;
        private readonly HashSet<Vector2Int> unlockedCells = new HashSet<Vector2Int>();
        private static readonly Vector2Int[] GrowthDirections = { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };

        public int MinX { get; private set; }
        public int MinY { get; private set; }
        public int MaxX { get; private set; }
        public int MaxY { get; private set; }
        public int UnlockedCount => unlockedCells.Count;
        public int ExpansionCredits { get; private set; }
        public IEnumerable<Vector2Int> UnlockedCells => unlockedCells;
        public bool IsUnlocked(int x, int y) => unlockedCells.Contains(new Vector2Int(x, y));

        private void InitializeRectangle(int columns, int rows)
        {
            unlockedCells.Clear();
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                    unlockedCells.Add(new Vector2Int(x, y));
            RefreshBounds();
        }

        private void RefreshBounds()
        {
            MinX = MinY = int.MaxValue;
            MaxX = MaxY = int.MinValue;
            foreach (Vector2Int p in unlockedCells)
            {
                MinX = Math.Min(MinX, p.x);
                MinY = Math.Min(MinY, p.y);
                MaxX = Math.Max(MaxX, p.x);
                MaxY = Math.Max(MaxY, p.y);
            }
            Columns = MaxX - MinX + 1;
            Rows = MaxY - MinY + 1;
            Capacity = unlockedCells.Count;
        }

        public int GrantBossExpansion()
        {
            int reward = Math.Min(BossExpansionReward, MaximumCells - UnlockedCount - ExpansionCredits);
            if (reward <= 0)
                return 0;
            ExpansionCredits += reward;
            Changed();
            return reward;
        }

        public bool CanUnlock(Vector2Int position)
        {
            if (ExpansionCredits <= 0 || UnlockedCount >= MaximumCells || unlockedCells.Contains(position))
                return false;
            foreach (Vector2Int direction in GrowthDirections)
                if (unlockedCells.Contains(position + direction))
                    return true;
            return false;
        }

        public bool Unlock(Vector2Int position)
        {
            if (!CanUnlock(position))
                return false;
            unlockedCells.Add(position);
            ExpansionCredits--;
            RefreshBounds();
            Changed();
            return true;
        }

        public void CopyUnlockCandidates(HashSet<Vector2Int> output)
        {
            output.Clear();
            if (ExpansionCredits <= 0 || UnlockedCount >= MaximumCells)
                return;
            foreach (Vector2Int p in unlockedCells)
                foreach (Vector2Int direction in GrowthDirections)
                {
                    Vector2Int candidate = p + direction;
                    if (!unlockedCells.Contains(candidate))
                        output.Add(candidate);
                }
        }

        public GridCellDto[] CaptureShape()
        {
            var result = new GridCellDto[UnlockedCount];
            int index = 0;
            foreach (Vector2Int p in unlockedCells)
                result[index++] = new GridCellDto { X = p.x, Y = p.y };
            Array.Sort(result, (a, b) => a.Y == b.Y ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y));
            return result;
        }

        private void RestoreShape(GridCellDto[] shape, int credits, int columns, int rows)
        {
            if (shape == null || shape.Length < InitialCells || shape.Length > MaximumCells
                || credits < 0 || credits > MaximumCells - shape.Length)
                throw new InvalidDataException("배낭 해금 칸/확장 재화가 올바르지 않습니다.");
            unlockedCells.Clear();
            foreach (GridCellDto p in shape)
                if (p == null || p.X < -MaximumCells || p.X > MaximumCells || p.Y < -MaximumCells || p.Y > MaximumCells
                    || !unlockedCells.Add(new Vector2Int(p.X, p.Y)))
                    throw new InvalidDataException("배낭 칸 좌표가 중복되거나 범위를 벗어났습니다.");
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    if (!IsUnlocked(x, y))
                        throw new InvalidDataException("시작 배낭 칸이 없습니다.");
            var visited = new HashSet<Vector2Int> { Vector2Int.zero };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(Vector2Int.zero);
            while (queue.Count > 0)
            {
                Vector2Int p = queue.Dequeue();
                foreach (Vector2Int direction in GrowthDirections)
                {
                    Vector2Int neighbor = p + direction;
                    if (unlockedCells.Contains(neighbor) && visited.Add(neighbor))
                        queue.Enqueue(neighbor);
                }
            }
            if (visited.Count != unlockedCells.Count)
                throw new InvalidDataException("시작 배낭과 연결되지 않은 칸이 있습니다.");
            RefreshBounds();
            if (Columns != columns || Rows != rows)
                throw new InvalidDataException("배낭 외곽 크기와 해금 칸이 맞지 않습니다.");
            ExpansionCredits = credits;
        }
    }
}
