namespace Feii.Core.Geometry.Spatial
{
    using Feii.Core.Geometry.Meshes;

    public class HashGrid3d<T>
    {
        private readonly double _cellSize;
        private readonly double _invCellSize;
        private readonly Dictionary<long, List<(Point3d Position, T Value)>> _cells;
        private int _count;

        public double CellSize => _cellSize;
        public int Count => _count;
        public int CellCount => _cells.Count;

        public HashGrid3d(double cellSize)
        {
            if (cellSize <= 0) throw new ArgumentException("Cell size must be positive", nameof(cellSize));
            _cellSize = cellSize;
            _invCellSize = 1.0 / cellSize;
            _cells = new();
            _count = 0;
        }

        public void Insert(Point3d position, T value)
        {
            long cellKey = ComputeCellKey(position);
            if (!_cells.TryGetValue(cellKey, out var list))
            {
                list = [];
                _cells[cellKey] = list;
            }
            list.Add((position, value));
            _count++;
        }

        public bool Remove(Point3d position, T value)
        {
            long cellKey = ComputeCellKey(position);
            if (!_cells.TryGetValue(cellKey, out var list))
                return false;

            for (int i = 0; i < list.Count; i++)
            {
                if (EqualityComparer<T>.Default.Equals(list[i].Value, value) &&
                    list[i].Position.DistanceTo(position) < GeometryMath.Epsilon)
                {
                    list.RemoveAt(i);
                    _count--;
                    if (list.Count == 0)
                        _cells.Remove(cellKey);
                    return true;
                }
            }
            return false;
        }

        public void Clear()
        {
            _cells.Clear();
            _count = 0;
        }

        public List<T> FindInRadius(Point3d center, double radius)
        {
            var result = new List<T>();
            if (radius <= 0) return result;

            double radiusSq = radius * radius;
            int cellRadius = (int)Math.Ceiling(radius * _invCellSize);

            ComputeCellCoords(center, out int cx, out int cy, out int cz);

            for (int dz = -cellRadius; dz <= cellRadius; dz++)
            {
                for (int dy = -cellRadius; dy <= cellRadius; dy++)
                {
                    for (int dx = -cellRadius; dx <= cellRadius; dx++)
                    {
                        long cellKey = EncodeCellKey(cx + dx, cy + dy, cz + dz);
                        if (!_cells.TryGetValue(cellKey, out var list))
                            continue;

                        foreach (var (pos, val) in list)
                        {
                            double distSq = center.DistanceToSquared(pos);
                            if (distSq <= radiusSq)
                                result.Add(val);
                        }
                    }
                }
            }

            return result;
        }

        public List<(T Value, double Distance)> FindInRadiusWithDistance(Point3d center, double radius)
        {
            var result = new List<(T, double)>();
            if (radius <= 0) return result;

            int cellRadius = (int)Math.Ceiling(radius * _invCellSize);
            int cx, cy, cz;
            ComputeCellCoords(center, out cx, out cy, out cz);

            for (int dz = -cellRadius; dz <= cellRadius; dz++)
            {
                for (int dy = -cellRadius; dy <= cellRadius; dy++)
                {
                    for (int dx = -cellRadius; dx <= cellRadius; dx++)
                    {
                        long cellKey = EncodeCellKey(cx + dx, cy + dy, cz + dz);
                        if (!_cells.TryGetValue(cellKey, out var list))
                            continue;

                        foreach (var (pos, val) in list)
                        {
                            double dist = center.DistanceTo(pos);
                            if (dist <= radius)
                                result.Add((val, dist));
                        }
                    }
                }
            }

            return result;
        }

        public (T Value, double Distance)? FindNearestInRadius(Point3d center, double radius)
        {
            if (radius <= 0) return null;

            T bestValue = default!;
            double bestDist = double.MaxValue;
            bool found = false;

            int cellRadius = (int)Math.Ceiling(radius * _invCellSize);
            int cx, cy, cz;
            ComputeCellCoords(center, out cx, out cy, out cz);

            for (int dz = -cellRadius; dz <= cellRadius; dz++)
            {
                for (int dy = -cellRadius; dy <= cellRadius; dy++)
                {
                    for (int dx = -cellRadius; dx <= cellRadius; dx++)
                    {
                        long cellKey = EncodeCellKey(cx + dx, cy + dy, cz + dz);
                        if (!_cells.TryGetValue(cellKey, out var list))
                            continue;

                        foreach (var (pos, val) in list)
                        {
                            double dist = center.DistanceTo(pos);
                            if (dist <= radius && dist < bestDist)
                            {
                                bestDist = dist;
                                bestValue = val;
                                found = true;
                            }
                        }
                    }
                }
            }

            return found ? (bestValue, bestDist) : null;
        }

        public (T Value, Point3d Position)? FindNearest(Point3d center)
        {
            T bestValue = default!;
            Point3d bestPos = Point3d.Unset;
            double bestDistSq = double.MaxValue;
            bool found = false;

            int cx, cy, cz;
            ComputeCellCoords(center, out cx, out cy, out cz);

            long centerKey = EncodeCellKey(cx, cy, cz);
            if (_cells.TryGetValue(centerKey, out var centerList))
            {
                foreach (var (pos, val) in centerList)
                {
                    double distSq = center.DistanceToSquared(pos);
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestValue = val;
                        bestPos = pos;
                        found = true;
                    }
                }
            }

            int ring = 1;
            int maxRings = 100;
            while (!found && ring <= maxRings)
            {
                bool anyCell = false;
                for (int dz = -ring; dz <= ring; dz++)
                {
                    for (int dy = -ring; dy <= ring; dy++)
                    {
                        for (int dx = -ring; dx <= ring; dx++)
                        {
                            if (Math.Abs(dx) != ring && Math.Abs(dy) != ring && Math.Abs(dz) != ring)
                                continue;

                            long cellKey = EncodeCellKey(cx + dx, cy + dy, cz + dz);
                            if (!_cells.TryGetValue(cellKey, out var list))
                                continue;

                            anyCell = true;
                            foreach (var (pos, val) in list)
                            {
                                double distSq = center.DistanceToSquared(pos);
                                if (distSq < bestDistSq)
                                {
                                    bestDistSq = distSq;
                                    bestValue = val;
                                    bestPos = pos;
                                    found = true;
                                }
                            }
                        }
                    }
                }

                if (!anyCell) break;
                double minPossibleDist = (ring - 1) * _cellSize;
                if (found && bestDistSq < minPossibleDist * minPossibleDist)
                    break;

                ring++;
            }

            return found ? (bestValue, bestPos) : null;
        }

        public List<T> FindInBox(BoundingBox box)
        {
            var result = new List<T>();
            if (!box.IsValid) return result;

            int minX = (int)Math.Floor(box.Min.X * _invCellSize);
            int minY = (int)Math.Floor(box.Min.Y * _invCellSize);
            int minZ = (int)Math.Floor(box.Min.Z * _invCellSize);
            int maxX = (int)Math.Ceiling(box.Max.X * _invCellSize);
            int maxY = (int)Math.Ceiling(box.Max.Y * _invCellSize);
            int maxZ = (int)Math.Ceiling(box.Max.Z * _invCellSize);

            for (int z = minZ; z <= maxZ; z++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        long cellKey = EncodeCellKey(x, y, z);
                        if (_cells.TryGetValue(cellKey, out var list))
                        {
                            foreach (var (pos, val) in list)
                            {
                                if (box.Contains(pos))
                                    result.Add(val);
                            }
                        }
                    }
                }
            }

            return result;
        }

        private long ComputeCellKey(Point3d p)
        {
            int cx = (int)Math.Floor(p.X * _invCellSize);
            int cy = (int)Math.Floor(p.Y * _invCellSize);
            int cz = (int)Math.Floor(p.Z * _invCellSize);
            return EncodeCellKey(cx, cy, cz);
        }

        private void ComputeCellCoords(Point3d p, out int cx, out int cy, out int cz)
        {
            cx = (int)Math.Floor(p.X * _invCellSize);
            cy = (int)Math.Floor(p.Y * _invCellSize);
            cz = (int)Math.Floor(p.Z * _invCellSize);
        }

        private static long EncodeCellKey(int x, int y, int z)
        {
            uint ux = (uint)(x + 0x80000000);
            uint uy = (uint)(y + 0x80000000);
            uint uz = (uint)(z + 0x80000000);
            return ((long)ux << 40) | ((long)uy << 20) | uz;
        }

        /// <summary>
        /// 检查指定半径内是否存在任意元素（不分配List，用于高频去重场景）
        /// </summary>
        /// <param name="center">查询中心</param>
        /// <param name="radius">搜索半径</param>
        /// <returns>半径内是否存在元素</returns>
        public bool HasNearby(Point3d center, double radius)
        {
            if (radius <= 0 || _count == 0) return false;

            double radiusSq = radius * radius;
            int cellRadius = (int)Math.Ceiling(radius * _invCellSize);

            ComputeCellCoords(center, out int cx, out int cy, out int cz);

            for (int dz = -cellRadius; dz <= cellRadius; dz++)
            {
                for (int dy = -cellRadius; dy <= cellRadius; dy++)
                {
                    for (int dx = -cellRadius; dx <= cellRadius; dx++)
                    {
                        long cellKey = EncodeCellKey(cx + dx, cy + dy, cz + dz);
                        if (!_cells.TryGetValue(cellKey, out var list))
                            continue;

                        foreach (var (pos, _) in list)
                        {
                            if (center.DistanceToSquared(pos) <= radiusSq)
                                return true;
                        }
                    }
                }
            }

            return false;
        }

        public static HashGrid3d<int> FromPoints(IReadOnlyList<Point3d> points, double cellSize)
        {
            var grid = new HashGrid3d<int>(cellSize);
            for (int i = 0; i < points.Count; i++)
                grid.Insert(points[i], i);
            return grid;
        }

        public static HashGrid3d<int> FromMeshVertices(Mesh mesh, double cellSize)
        {
            var grid = new HashGrid3d<int>(cellSize);
            for (int i = 0; i < mesh.Vertices.Count; i++)
                grid.Insert(mesh.Vertices[i], i);
            return grid;
        }
    }
}
