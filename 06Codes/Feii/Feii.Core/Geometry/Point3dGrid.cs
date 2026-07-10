namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维点网格
    /// 对标 Rhino.Geometry.Point3dGrid
    /// </summary>
    public class Point3dGrid
    {
        private readonly int _countX;
        private readonly int _countY;
        private readonly int _countZ;
        private readonly Point3d[,,] _points;

        /// <summary>X方向点数</summary>
        public int CountX => _countX;

        /// <summary>Y方向点数</summary>
        public int CountY => _countY;

        /// <summary>Z方向点数</summary>
        public int CountZ => _countZ;

        /// <summary>总点数</summary>
        public int Count => _countX * _countY * _countZ;

        /// <summary>按三维索引访问点</summary>
        public Point3d this[int x, int y, int z]
        {
            get
            {
                if (x < 0 || x >= _countX || y < 0 || y >= _countY || z < 0 || z >= _countZ)
                    throw new ArgumentOutOfRangeException(nameof(x));
                return _points[x, y, z];
            }
            set
            {
                if (x < 0 || x >= _countX || y < 0 || y >= _countY || z < 0 || z >= _countZ)
                    throw new ArgumentOutOfRangeException(nameof(x));
                _points[x, y, z] = value;
            }
        }

        public Point3dGrid(int countX, int countY, int countZ)
        {
            _countX = Math.Max(1, countX);
            _countY = Math.Max(1, countY);
            _countZ = Math.Max(1, countZ);
            _points = new Point3d[_countX, _countY, _countZ];
        }

        public Point3dGrid(int countX, int countY, int countZ, Func<int, int, int, Point3d> generator)
        {
            _countX = Math.Max(1, countX);
            _countY = Math.Max(1, countY);
            _countZ = Math.Max(1, countZ);
            _points = new Point3d[_countX, _countY, _countZ];
            for (int x = 0; x < _countX; x++)
                for (int y = 0; y < _countY; y++)
                    for (int z = 0; z < _countZ; z++)
                        _points[x, y, z] = generator(x, y, z);
        }
    }
}
