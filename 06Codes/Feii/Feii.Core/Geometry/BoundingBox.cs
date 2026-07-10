namespace Feii.Core.Geometry
{
    using Feii.Core.Geometry.Breps;
    using Feii.Core.Geometry.Curves;
    using Feii.Core.Geometry.Surfaces;
    /// <summary>
    /// 轴对齐包围盒
    /// 对标 Rhino.Geometry.BoundingBox
    /// 由最小点和最大点定义
    /// </summary>
    public struct BoundingBox : IEquatable<BoundingBox>
    {
        private Point3d _min;
        private Point3d _max;

        /// <summary>空包围盒</summary>
        public static BoundingBox Empty => new(new Point3d(double.MaxValue, double.MaxValue, double.MaxValue), new Point3d(double.MinValue, double.MinValue, double.MinValue));

        /// <summary>未设置值</summary>
        public static BoundingBox Unset => new(Point3d.Unset, Point3d.Unset);

        /// <summary>NaN包围盒</summary>
        public static BoundingBox NaN => Unset;

        /// <summary>最小点</summary>
        public Point3d Min { get => _min; set => _min = value; }

        /// <summary>最大点</summary>
        public Point3d Max { get => _max; set => _max = value; }

        /// <summary>包围盒是否有效</summary>
        public bool IsValid => _min.IsValid && _max.IsValid && _min.X <= _max.X && _min.Y <= _max.Y && _min.Z <= _max.Z;

        /// <summary>中心点</summary>
        public Point3d Center => new(0.5 * (_min.X + _max.X), 0.5 * (_min.Y + _max.Y), 0.5 * (_min.Z + _max.Z));

        /// <summary>对角向量</summary>
        public Vector3d Diagonal => _max - _min;

        /// <summary>表面积</summary>
        public double Area { get { var d = Diagonal; return 2.0 * (d.X * d.Y + d.Y * d.Z + d.Z * d.X); } }

        /// <summary>体积</summary>
        public double Volume { get { var d = Diagonal; return d.X * d.Y * d.Z; } }

        /// <summary>
        /// 从最小点和最大点构造包围盒
        /// </summary>
        /// <param name="min">最小点</param>
        /// <param name="max">最大点</param>
        public BoundingBox(Point3d min, Point3d max) { _min = min; _max = max; }

        /// <summary>
        /// 从点集Span构造包围盒（高性能，零拷贝）
        /// </summary>
        /// <param name="points">点集</param>
        /// <remarks>
        /// 如需从IEnumerable创建，请先转换为数组或List，再使用此构造函数：
        /// <code>
        /// var bbox = new BoundingBox(points.ToArray().AsSpan());
        /// var bbox = new BoundingBox(pointsList.ToArray().AsSpan());
        /// </code>
        /// </remarks>
        public BoundingBox(ReadOnlySpan<Point3d> points)
        {
            if (points.Length == 0)
            {
                _min = Point3d.Unset;
                _max = Point3d.Unset;
                return;
            }
            _min = new Point3d(double.MaxValue, double.MaxValue, double.MaxValue);
            _max = new Point3d(double.MinValue, double.MinValue, double.MinValue);
            bool hasValidPoint = false;
            for (int i = 0; i < points.Length; i++)
            {
                if (!IsValidPoint(points[i])) continue;
                hasValidPoint = true;
                if (points[i].X < _min.X) _min.X = points[i].X;
                if (points[i].Y < _min.Y) _min.Y = points[i].Y;
                if (points[i].Z < _min.Z) _min.Z = points[i].Z;
                if (points[i].X > _max.X) _max.X = points[i].X;
                if (points[i].Y > _max.Y) _max.Y = points[i].Y;
                if (points[i].Z > _max.Z) _max.Z = points[i].Z;
            }
            if (!hasValidPoint)
            {
                _min = Point3d.Unset;
                _max = Point3d.Unset;
            }
        }

        private static bool IsValidPoint(Point3d p)
        {
            return !double.IsNaN(p.X) && !double.IsInfinity(p.X) &&
                   !double.IsNaN(p.Y) && !double.IsInfinity(p.Y) &&
                   !double.IsNaN(p.Z) && !double.IsInfinity(p.Z);
        }

        /// <summary>
        /// 获取指定角点
        /// </summary>
        /// <param name="minX">0=最小X, 1=最大X</param>
        /// <param name="minY">0=最小Y, 1=最大Y</param>
        /// <param name="minZ">0=最小Z, 1=最大Z</param>
        /// <returns>角点</returns>
        public readonly Point3d Corner(int minX, int minY, int minZ) => new(minX == 0 ? _min.X : _max.X, minY == 0 ? _min.Y : _max.Y, minZ == 0 ? _min.Z : _max.Z);

        /// <summary>
        /// 判断点是否在包围盒内
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>是否包含</returns>
        public bool Contains(Point3d point) => point.X >= _min.X && point.X <= _max.X && point.Y >= _min.Y && point.Y <= _max.Y && point.Z >= _min.Z && point.Z <= _max.Z;

        public bool Contains(BoundingBox other) =>
            other.IsValid && IsValid &&
            _min.X <= other._min.X && _max.X >= other._max.X &&
            _min.Y <= other._min.Y && _max.Y >= other._max.Y &&
            _min.Z <= other._min.Z && _max.Z >= other._max.Z;

        /// <summary>
        /// 判断两个包围盒是否相交
        /// </summary>
        /// <param name="other">另一个包围盒</param>
        /// <returns>是否相交</returns>
        public bool Intersects(BoundingBox other) =>
            _min.X <= other._max.X && _max.X >= other._min.X &&
            _min.Y <= other._max.Y && _max.Y >= other._min.Y &&
            _min.Z <= other._max.Z && _max.Z >= other._min.Z;

        /// <summary>
        /// 合并两个包围盒
        /// </summary>
        /// <param name="other">另一个包围盒</param>
        /// <returns>合并后的包围盒</returns>
        public BoundingBox Union(BoundingBox other) => !IsValid ? other : !other.IsValid ? this : new(
            new Point3d(Math.Min(_min.X, other._min.X), Math.Min(_min.Y, other._min.Y), Math.Min(_min.Z, other._min.Z)),
            new Point3d(Math.Max(_max.X, other._max.X), Math.Max(_max.Y, other._max.Y), Math.Max(_max.Z, other._max.Z)));

        /// <summary>
        /// 将点扩展到包围盒中
        /// </summary>
        /// <param name="point">要扩展的点</param>
        /// <returns>扩展后的包围盒</returns>
        public BoundingBox Union(Point3d point)
        {
            if (!IsValidPoint(point)) return this;
            if (!IsValid) return new BoundingBox(point, point);
            return new BoundingBox(
                new Point3d(Math.Min(_min.X, point.X), Math.Min(_min.Y, point.Y), Math.Min(_min.Z, point.Z)),
                new Point3d(Math.Max(_max.X, point.X), Math.Max(_max.Y, point.Y), Math.Max(_max.Z, point.Z)));
        }

        /// <summary>
        /// 按指定量膨胀包围盒
        /// </summary>
        /// <param name="amount">膨胀量</param>
        /// <returns>膨胀后的包围盒</returns>
        public BoundingBox Inflate(double amount) => IsValid ? new(new Point3d(_min.X - amount, _min.Y - amount, _min.Z - amount), new Point3d(_max.X + amount, _max.Y + amount, _max.Z + amount)) : this;

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        /// <returns>变换后的包围盒</returns>
        public BoundingBox Transform(Transform xform)
        {
            if (!IsValid) return Unset;
            Point3d[] corners = new Point3d[8];
            for (int i = 0; i < 8; i++) { corners[i] = Corner(i & 1, (i >> 1) & 1, (i >> 2) & 1); corners[i].Transform(xform); }
            return new BoundingBox(corners.AsSpan());
        }

        /// <summary>
        /// 判断包围盒是否退化
        /// </summary>
        /// <param name="tolerance">容差</param>
        /// <returns>是否退化</returns>
        public bool IsDegenerate(double tolerance) => Diagonal.Length <= tolerance;

        /// <summary>
        /// 计算包围盒上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间中的任意点</param>
        /// <returns>包围盒表面上距离 point 最近的点；若点在包围盒内部则返回点本身</returns>
        public readonly Point3d ClosestPoint(Point3d point) => new(
            Math.Clamp(point.X, _min.X, _max.X),
            Math.Clamp(point.Y, _min.Y, _max.Y),
            Math.Clamp(point.Z, _min.Z, _max.Z));

        /// <summary>
        /// 计算包围盒上距离给定点最远的点
        /// </summary>
        /// <param name="point">空间中的任意点</param>
        /// <returns>包围盒顶点中距离 point 最远的角点</returns>
        public readonly Point3d FurthestPoint(Point3d point) => new(
            Math.Abs(point.X - _min.X) > Math.Abs(point.X - _max.X) ? _min.X : _max.X,
            Math.Abs(point.Y - _min.Y) > Math.Abs(point.Y - _max.Y) ? _min.Y : _max.Y,
            Math.Abs(point.Z - _min.Z) > Math.Abs(point.Z - _max.Z) ? _min.Z : _max.Z);

        /// <summary>
        /// 获取包围盒的8个顶点
        /// </summary>
        /// <returns>顶点数组，顺序为：(0,0,0),(1,0,0),(0,1,0),(1,1,0),(0,0,1),(1,0,1),(0,1,1),(1,1,1)</returns>
        public readonly Point3d[] GetCorners() =>
            [Corner(0, 0, 0), Corner(1, 0, 0), Corner(0, 1, 0), Corner(1, 1, 0),
             Corner(0, 0, 1), Corner(1, 0, 1), Corner(0, 1, 1), Corner(1, 1, 1)];

        /// <summary>
        /// 计算两个包围盒的交集
        /// </summary>
        /// <param name="other">另一个包围盒</param>
        /// <returns>交集包围盒；若无交集则返回 Empty</returns>
        public readonly BoundingBox Intersection(BoundingBox other)
        {
            var min = new Point3d(Math.Max(_min.X, other._min.X), Math.Max(_min.Y, other._min.Y), Math.Max(_min.Z, other._min.Z));
            var max = new Point3d(Math.Min(_max.X, other._max.X), Math.Min(_max.Y, other._max.Y), Math.Min(_max.Z, other._max.Z));
            return min.X <= max.X && min.Y <= max.Y && min.Z <= max.Z ? new BoundingBox(min, max) : Empty;
        }

        /// <summary>
        /// 修复无效包围盒：Min&gt;Max 时交换分量，含 NaN/Inf 时返回 Empty
        /// </summary>
        /// <returns>修复后的有效包围盒；若包含 NaN/Inf 则返回 Empty</returns>
        public BoundingBox MakeValid()
        {
            if (!_min.IsValid || !_max.IsValid) return Empty;

            double minX = _min.X, maxX = _max.X;
            double minY = _min.Y, maxY = _max.Y;
            double minZ = _min.Z, maxZ = _max.Z;

            if (minX > maxX) (minX, maxX) = (maxX, minX);
            if (minY > maxY) (minY, maxY) = (maxY, minY);
            if (minZ > maxZ) (minZ, maxZ) = (maxZ, minZ);

            _min = new Point3d(minX, minY, minZ);
            _max = new Point3d(maxX, maxY, maxZ);
            return this;
        }

        /// <summary>
        /// 获取包围盒的12条边
        /// 包围盒8个顶点按Corner索引排列：
        /// 0=(0,0,0), 1=(1,0,0), 2=(0,1,0), 3=(1,1,0),
        /// 4=(0,0,1), 5=(1,0,1), 6=(0,1,1), 7=(1,1,1)
        /// 12条边连接关系：
        /// 底面4条：0-1, 1-3, 3-2, 2-0
        /// 顶面4条：4-5, 5-7, 7-6, 6-4
        /// 竖直4条：0-4, 1-5, 3-7, 2-6
        /// </summary>
        /// <returns>12条边的数组</returns>
        public readonly Line[] GetEdges()
        {
            Point3d[] c = GetCorners();
            return
            [
                // 底面（Z=Min）
                new Line(c[0], c[1]), // 0→1
                new Line(c[1], c[3]), // 1→3
                new Line(c[3], c[2]), // 3→2
                new Line(c[2], c[0]), // 2→0
                // 顶面（Z=Max）
                new Line(c[4], c[5]), // 4→5
                new Line(c[5], c[7]), // 5→7
                new Line(c[7], c[6]), // 7→6
                new Line(c[6], c[4]), // 6→4
                // 竖直边
                new Line(c[0], c[4]), // 0→4
                new Line(c[1], c[5]), // 1→5
                new Line(c[3], c[7]), // 3→7
                new Line(c[2], c[6])  // 2→6
            ];
        }

        /// <summary>
        /// 将包围盒转换为Brep
        /// 生成6个面、12条边、8个顶点的完整Brep
        /// 参考BrepFactory.CreateBox的构造方式，直接操作Brep对象
        /// </summary>
        /// <returns>包围盒对应的Brep</returns>
        public readonly Brep ToBrep()
        {
            if (!(_min.IsValid && _max.IsValid && _min.X <= _max.X && _min.Y <= _max.Y && _min.Z <= _max.Z))
                throw new System.InvalidOperationException("无效的包围盒无法转换为Brep");

            double width = _max.X - _min.X;
            double height = _max.Y - _min.Y;
            double depth = _max.Z - _min.Z;

            if (width <= 0 || height <= 0 || depth <= 0)
                throw new System.InvalidOperationException("包围盒尺寸必须为正数");

            // 预计算中心点坐标，避免在readonly方法中调用非readonly属性
            double cx = 0.5 * (_min.X + _max.X);
            double cy = 0.5 * (_min.Y + _max.Y);
            double cz = 0.5 * (_min.Z + _max.Z);

            Brep brep = new();

            // 8个顶点
            var bv0 = brep.AddVertex(new Point3d(_min.X, _min.Y, _min.Z));
            var bv1 = brep.AddVertex(new Point3d(_max.X, _min.Y, _min.Z));
            var bv2 = brep.AddVertex(new Point3d(_max.X, _max.Y, _min.Z));
            var bv3 = brep.AddVertex(new Point3d(_min.X, _max.Y, _min.Z));
            var bv4 = brep.AddVertex(new Point3d(_min.X, _min.Y, _max.Z));
            var bv5 = brep.AddVertex(new Point3d(_max.X, _min.Y, _max.Z));
            var bv6 = brep.AddVertex(new Point3d(_max.X, _max.Y, _max.Z));
            var bv7 = brep.AddVertex(new Point3d(_min.X, _max.Y, _max.Z));

            // 12条边
            var e0  = brep.AddEdge(new LineCurve(bv0.Location, bv1.Location), bv0.VertexIndex, bv1.VertexIndex, new Interval(0, 1));
            var e1  = brep.AddEdge(new LineCurve(bv1.Location, bv2.Location), bv1.VertexIndex, bv2.VertexIndex, new Interval(0, 1));
            var e2  = brep.AddEdge(new LineCurve(bv2.Location, bv3.Location), bv2.VertexIndex, bv3.VertexIndex, new Interval(0, 1));
            var e3  = brep.AddEdge(new LineCurve(bv3.Location, bv0.Location), bv3.VertexIndex, bv0.VertexIndex, new Interval(0, 1));
            var e4  = brep.AddEdge(new LineCurve(bv4.Location, bv5.Location), bv4.VertexIndex, bv5.VertexIndex, new Interval(0, 1));
            var e5  = brep.AddEdge(new LineCurve(bv5.Location, bv6.Location), bv5.VertexIndex, bv6.VertexIndex, new Interval(0, 1));
            var e6  = brep.AddEdge(new LineCurve(bv6.Location, bv7.Location), bv6.VertexIndex, bv7.VertexIndex, new Interval(0, 1));
            var e7  = brep.AddEdge(new LineCurve(bv7.Location, bv4.Location), bv7.VertexIndex, bv4.VertexIndex, new Interval(0, 1));
            var e8  = brep.AddEdge(new LineCurve(bv0.Location, bv4.Location), bv0.VertexIndex, bv4.VertexIndex, new Interval(0, 1));
            var e9  = brep.AddEdge(new LineCurve(bv1.Location, bv5.Location), bv1.VertexIndex, bv5.VertexIndex, new Interval(0, 1));
            var e10 = brep.AddEdge(new LineCurve(bv2.Location, bv6.Location), bv2.VertexIndex, bv6.VertexIndex, new Interval(0, 1));
            var e11 = brep.AddEdge(new LineCurve(bv3.Location, bv7.Location), bv3.VertexIndex, bv7.VertexIndex, new Interval(0, 1));

            // 6个面，每个面使用PlaneSurface + 2D修剪曲线
            // 底面（Z=Min，法线朝-Z）
            AddBoxFaceToBrep(brep,
                new Point3d(cx, cy, _min.Z), new Vector3d(0, 0, -1),
                [e0, e1, e2, e3]);
            // 顶面（Z=Max，法线朝+Z）
            AddBoxFaceToBrep(brep,
                new Point3d(cx, cy, _max.Z), new Vector3d(0, 0, 1),
                [e4, e5, e6, e7]);
            // 前面（Y=Min，法线朝-Y）
            AddBoxFaceToBrep(brep,
                new Point3d(cx, _min.Y, cz), new Vector3d(0, -1, 0),
                [e0, e9, e4, e8]);
            // 后面（Y=Max，法线朝+Y）
            AddBoxFaceToBrep(brep,
                new Point3d(cx, _max.Y, cz), new Vector3d(0, 1, 0),
                [e2, e10, e6, e11]);
            // 左面（X=Min，法线朝-X）
            AddBoxFaceToBrep(brep,
                new Point3d(_min.X, cy, cz), new Vector3d(-1, 0, 0),
                [e3, e11, e7, e8]);
            // 右面（X=Max，法线朝+X）
            AddBoxFaceToBrep(brep,
                new Point3d(_max.X, cy, cz), new Vector3d(1, 0, 0),
                [e1, e9, e5, e10]);

            return brep;
        }

        /// <summary>
        /// 为包围盒Brep添加一个面
        /// 创建PlaneSurface、Loop和Trim，与BrepFactory.CreateBoxFace逻辑一致
        /// 将3D顶点投影到面的平面参数域，生成2D修剪曲线
        /// </summary>
        /// <param name="brep">Brep实例</param>
        /// <param name="center">面中心点</param>
        /// <param name="normal">面法向量</param>
        /// <param name="edges">面的4条边</param>
        private static void AddBoxFaceToBrep(Brep brep, Point3d center, Vector3d normal, BrepEdge[] edges)
        {
            Plane plane = new Plane(center, normal);
            PlaneSurface planeSurface = new PlaneSurface(plane, new Interval(-1, 1), new Interval(-1, 1));
            BrepFace face = brep.AddFace(planeSurface);
            BrepLoop loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            foreach (var edge in edges)
            {
                Point3d start3d = brep.Vertices[edge.StartVertex].Location;
                Point3d end3d = brep.Vertices[edge.EndVertex].Location;

                // 将3D顶点投影到面的平面UV参数空间
                Vector3d startOffset = start3d - plane.Origin;
                double startU = Vector3d.DotProduct(startOffset, plane.XAxis);
                double startV = Vector3d.DotProduct(startOffset, plane.YAxis);

                Vector3d endOffset = end3d - plane.Origin;
                double endU = Vector3d.DotProduct(endOffset, plane.XAxis);
                double endV = Vector3d.DotProduct(endOffset, plane.YAxis);

                LineCurve trimCurve2d = new LineCurve(
                    new Point3d(startU, startV, 0),
                    new Point3d(endU, endV, 0)
                );
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, trimCurve2d, false);
            }
        }

        public static bool operator ==(BoundingBox a, BoundingBox b) => a._min == b._min && a._max == b._max;
        public static bool operator !=(BoundingBox a, BoundingBox b) => !(a == b);

        public bool Equals(BoundingBox other) => this == other;
        public override bool Equals(object? obj) => obj is BoundingBox b && this == b;
        public override int GetHashCode() => HashCode.Combine(_min, _max);
        public override string ToString() => IsValid ? $"BoundingBox(Min={_min}, Max={_max})" : "BoundingBox(Invalid)";
    }
}
