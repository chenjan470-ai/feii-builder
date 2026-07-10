namespace Feii.Core.Geometry
{
    /// <summary>
    /// 折线
    /// 对标 Rhino.Geometry.Polyline
    /// 由有序点列组成的分段线性曲线
    /// </summary>
    public class Polyline : List<Point3d>, IValidable
    {
        /// <summary>构造空折线</summary>
        public Polyline() { }

        /// <summary>构造指定容量的折线</summary>
        /// <param name="capacity">初始容量</param>
        public Polyline(int capacity) : base(capacity) { }

        /// <summary>从点集构造折线</summary>
        /// <param name="points">点集</param>
        public Polyline(IEnumerable<Point3d> points) : base(points) { }

        /// <summary>折线是否有效（至少2个有效点）</summary>
        public bool IsValid => Count >= 2 && this.All(p => p.IsValid);

        /// <summary>折线是否闭合（首尾点距离小于容差）</summary>
        public bool IsClosed => Count >= 3 && this[0].DistanceTo(this[Count - 1]) < GeometryMath.DistanceEpsilon;

        /// <summary>折线总长度</summary>
        public double Length
        {
            get
            {
                double len = 0;
                for (int i = 1; i < Count; i++) len += this[i].DistanceTo(this[i - 1]);
                return len;
            }
        }

        /// <summary>线段数量</summary>
        public int SegmentCount => Math.Max(0, Count - 1);

        /// <summary>起点</summary>
        public Point3d StartPoint => Count > 0 ? this[0] : Point3d.Unset;

        /// <summary>终点</summary>
        public Point3d EndPoint => Count > 0 ? this[Count - 1] : Point3d.Unset;

        /// <summary>中心点（所有点的平均值）</summary>
        public Point3d Center
        {
            get
            {
                if (Count == 0) return Point3d.Unset;
                double sx = 0, sy = 0, sz = 0;
                foreach (var p in this) { sx += p.X; sy += p.Y; sz += p.Z; }
                return new Point3d(sx / Count, sy / Count, sz / Count);
            }
        }

        /// <summary>轴对齐包围盒</summary>
        public BoundingBox BoundingBox => new(this.ToArray().AsSpan());

        /// <summary>
        /// 获取指定索引的线段
        /// </summary>
        /// <param name="index">线段索引（0~SegmentCount-1）</param>
        /// <returns>线段</returns>
        public Line SegmentAt(int index)
        {
            if (index < 0 || index >= SegmentCount) return Line.Unset;
            return new Line(this[index], this[index + 1]);
        }

        /// <summary>
        /// 在参数t处求点（t为浮点段索引，0=第一个点）
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>参数处的点</returns>
        public Point3d PointAt(double t)
        {
            if (Count < 2) return Point3d.Unset;
            int seg = (int)Math.Floor(t);
            double localT = t - seg;
            if (seg < 0) return this[0];
            if (seg >= Count - 1) return this[Count - 1];
            return this[seg] + localT * (this[seg + 1] - this[seg]);
        }

        /// <summary>
        /// 计算距离给定点最近的参数值
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近参数值</returns>
        public double ClosestParameter(Point3d point)
        {
            double minDist = double.MaxValue;
            double closestT = 0;
            for (int i = 0; i < SegmentCount; i++)
            {
                Line seg = SegmentAt(i);
                double t = seg.ClosestParameter(point);
                t = Math.Clamp(t, 0.0, 1.0);
                double d = seg.PointAt(t).DistanceTo(point);
                if (d < minDist)
                {
                    minDist = d;
                    closestT = i + t;
                }
            }
            return closestT;
        }

        /// <summary>
        /// 计算距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point) => PointAt(ClosestParameter(point));

        /// <summary>
        /// 计算点到折线的最短距离
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最短距离</returns>
        public double DistanceTo(Point3d point) => ClosestPoint(point).DistanceTo(point);

        /// <summary>
        /// 应用变换矩阵到所有点
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        public void Transform(Transform xform)
        {
            for (int i = 0; i < Count; i++)
                this[i].Transform(xform);
        }

        /// <summary>
        /// 删除长度小于指定容差的短线段
        /// </summary>
        /// <param name="tolerance">长度容差</param>
        /// <returns>删除的线段数量</returns>
        public int DeleteShortSegments(double tolerance)
        {
            int removed = 0;
            for (int i = Count - 2; i >= 0; i--)
            {
                if (this[i].DistanceTo(this[i + 1]) < tolerance)
                {
                    RemoveAt(i + 1);
                    removed++;
                }
            }
            return removed;
        }

        /// <summary>
        /// 简化折线（合并共线的相邻线段）
        /// </summary>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        /// <returns>删除的点数量</returns>
        public int ReduceSegments(double angleTolerance = Math.PI / 180.0)
        {
            if (Count < 3) return 0;
            int removed = 0;
            for (int i = Count - 2; i >= 1; i--)
            {
                Vector3d v1 = this[i] - this[i - 1];
                Vector3d v2 = this[i + 1] - this[i];
                if (v1.IsParallelTo(v2, angleTolerance) != 0)
                {
                    RemoveAt(i);
                    removed++;
                }
            }
            return removed;
        }

        /// <summary>
        /// 尝试获取折线所在的平面
        /// </summary>
        /// <param name="plane">输出平面</param>
        /// <returns>是否成功</returns>
        public bool TryGetPlane(out Plane plane)
        {
            plane = default;
            if (Count < 3) return false;
            Vector3d normal = Vector3d.Zero;
            Point3d origin = this[0];
            for (int i = 1; i < Count - 1; i++)
            {
                Vector3d cross = Vector3d.CrossProduct(this[i] - origin, this[i + 1] - origin);
                normal += cross;
            }
            if (normal.Length < GeometryMath.Epsilon) return false;
            normal.Unitize();
            plane = new Plane(origin, normal);
            return true;
        }

        /// <summary>
        /// 在参数t处求切向量
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>切向量</returns>
        public Vector3d TangentAt(double t)
        {
            if (Count < 2) return Vector3d.Unset;
            int seg = Math.Clamp((int)Math.Floor(t), 0, Count - 2);
            var dir = this[seg + 1] - this[seg];
            dir.Unitize();
            return dir;
        }

        public override string ToString() => Count > 0 ? $"Polyline({Count} points, L={Length:F6})" : "Polyline(empty)";
    }
}
