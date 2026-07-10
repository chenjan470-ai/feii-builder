using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry;

namespace Feii.Core.Geometry.Csg
{
    /// <summary>
    /// CSG叶子节点
    /// 对标 OpenSCAD CSGLeaf
    /// 表示包含实际几何体（Brep）的叶子节点
    /// </summary>
    public class CsgLeaf : CsgNode
    {
        private readonly Brep? _geometry;
        private readonly Transform? _transform;

        /// <summary>几何体（Brep）</summary>
        public Brep? Geometry => _geometry;

        /// <summary>变换矩阵（可选）</summary>
        public Transform? Transform => _transform;

        /// <summary>
        /// 构造CSG叶子节点
        /// </summary>
        /// <param name="geometry">几何体（Brep）</param>
        /// <param name="label">节点标签</param>
        /// <param name="transform">变换矩阵（可选）</param>
        public CsgLeaf(Brep? geometry, string? label = null, Transform? transform = null)
        {
            _geometry = geometry;
            _transform = transform;
            _label = label ?? (geometry is not null ? "geometry" : "empty");
            InitBoundingBox();
        }

        /// <summary>
        /// 初始化包围盒
        /// </summary>
        protected override void InitBoundingBox()
        {
            if (_geometry is null)
            {
                _boundingBox = BoundingBox.Unset;
                return;
            }

            var bbox = _geometry.GetBoundingBox(false);
            
            // 应用变换（如果有）
            if (_transform is not null && bbox.IsValid)
            {
                bbox = TransformBoundingBox(bbox, _transform.Value);
            }

            _boundingBox = bbox;
        }

        /// <summary>
        /// 变换包围盒
        /// </summary>
        private static BoundingBox TransformBoundingBox(BoundingBox bbox, Transform transform)
        {
            if (!bbox.IsValid)
                return bbox;

            // 变换包围盒的8个顶点
            var corners = new[]
            {
                bbox.Min,
                new Point3d(bbox.Max.X, bbox.Min.Y, bbox.Min.Z),
                new Point3d(bbox.Min.X, bbox.Max.Y, bbox.Min.Z),
                new Point3d(bbox.Max.X, bbox.Max.Y, bbox.Min.Z),
                new Point3d(bbox.Min.X, bbox.Min.Y, bbox.Max.Z),
                new Point3d(bbox.Max.X, bbox.Min.Y, bbox.Max.Z),
                new Point3d(bbox.Min.X, bbox.Max.Y, bbox.Max.Z),
                bbox.Max
            };

            var transformedCorners = corners.Select(c => { c.Transform(transform); return c; }).ToArray();
            
            var min = transformedCorners[0];
            var max = transformedCorners[0];
            
            foreach (var corner in transformedCorners)
            {
                min = new Point3d(
                    Math.Min(min.X, corner.X),
                    Math.Min(min.Y, corner.Y),
                    Math.Min(min.Z, corner.Z));
                max = new Point3d(
                    Math.Max(max.X, corner.X),
                    Math.Max(max.Y, corner.Y),
                    Math.Max(max.Z, corner.Z));
            }

            return new BoundingBox(min, max);
        }

        /// <summary>
        /// 是否为空集
        /// </summary>
        public override bool IsEmptySet => _geometry is null;

        /// <summary>
        /// 转换为字符串表示
        /// </summary>
        public override string Dump()
        {
            if (_geometry is null)
                return "empty()";

            var geomStr = $"brep({_geometry.FaceCount} faces)";
            
            if (_transform is not null)
                geomStr += $" * transform";

            return geomStr;
        }

        /// <summary>
        /// 获取应用变换后的几何体
        /// </summary>
        /// <returns>变换后的几何体（如果无变换则返回原几何体）</returns>
        public Brep? GetTransformedGeometry()
        {
            if (_geometry is null)
                return null;

            if (_transform is null)
                return _geometry;

            // 深拷贝并应用变换
            var transformed = _geometry.Duplicate() as Brep;
            if (transformed is not null)
                transformed.Transform(_transform.Value);

            return transformed;
        }
    }
}