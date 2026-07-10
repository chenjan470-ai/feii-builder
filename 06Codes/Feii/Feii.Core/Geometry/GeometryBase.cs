namespace Feii.Core.Geometry
{
    using Xform = Transform;
    using System.Text.Json.Serialization;
    using Feii.Core.Geometry.Curves;
    using Feii.Core.Geometry.Surfaces;
    using Feii.Core.Geometry.Breps;
    using Feii.Core.Geometry.Meshes;
    using Feii.Core.Geometry.Attributes;
    using SubDObject = Feii.Core.Geometry.SubDs.SubD;

    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(Curve), "Curve")]
    [JsonDerivedType(typeof(Surface), "Surface")]
    [JsonDerivedType(typeof(Brep), "Brep")]
    [JsonDerivedType(typeof(Mesh), "Mesh")]
    [JsonDerivedType(typeof(PointCloud), "PointCloud")]
    [JsonDerivedType(typeof(SubDObject), "SubD")]
    public abstract class GeometryBase : CommonObject, IValidable
    {
        private int _dimension = 3;
        private Guid _id = Guid.NewGuid();
        private int? _documentIndex;
        private int? _parentIndex;
        private int? _localIndex;
        private AttributeCollection _attributes = new();
        private AttributeAccessor? _attributeAccessor;

        /// <summary>几何对象唯一标识符</summary>
        public Guid Id => _id;

        /// <summary>文档索引（文档内唯一整数索引，null表示未分配）</summary>
        public int? DocumentIndex { get => _documentIndex; set => _documentIndex = value; }

        /// <summary>父级索引（层级结构中的位置，null表示无父级）</summary>
        public int? ParentIndex { get => _parentIndex; set => _parentIndex = value; }

        /// <summary>本地索引（在父对象下的位置，null表示未设置）</summary>
        public int? LocalIndex { get => _localIndex; set => _localIndex = value; }

        /// <summary>几何维度（0=点, 1=曲线, 2=曲面, 3=体）</summary>
        public int Dimension { get => _dimension; protected set => _dimension = value; }

        /// <summary>几何对象类型</summary>
        public abstract ObjectType ObjectType { get; }

        /// <summary>是否可变形</summary>
        public virtual bool IsDeformable => false;

        /// <summary>是否有Brep表示</summary>
        public virtual bool HasBrepForm => false;

        /// <summary>是否只读</summary>
        public bool IsReadOnly { get; private set; }

        /// <summary>
        /// 几何属性集合
        /// 存储在几何体元素上的数据（如顶点颜色、UV坐标、权重等）
        /// 对标 Blender的Attribute系统
        /// </summary>
        public AttributeCollection Attributes => _attributes;

        /// <summary>
        /// 属性访问器
        /// 提供读写属性的统一接口，支持Field场系统
        /// </summary>
        public AttributeAccessor AttributeAccessor => _attributeAccessor ??= new AttributeAccessor(_attributes);

        protected GeometryBase() { }
        protected GeometryBase(int dimension) { _dimension = dimension; }

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        /// <returns>是否成功</returns>
        public abstract bool Transform(Transform xform);

        /// <summary>
        /// 平移几何对象
        /// </summary>
        /// <param name="translationVector">平移向量</param>
        /// <returns>是否成功</returns>
        public virtual bool Translate(Vector3d translationVector)
        {
            var xform = Xform.Translation(translationVector);
            return Transform(xform);
        }

        /// <summary>
        /// 平移几何对象
        /// </summary>
        /// <param name="x">X方向平移量</param>
        /// <param name="y">Y方向平移量</param>
        /// <param name="z">Z方向平移量</param>
        /// <returns>是否成功</returns>
        public bool Translate(double x, double y, double z) => Translate(new Vector3d(x, y, z));

        /// <summary>
        /// 缩放几何对象
        /// </summary>
        /// <param name="scaleFactor">缩放因子</param>
        /// <returns>是否成功</returns>
        public virtual bool Scale(double scaleFactor)
        {
            var xform = Xform.Scale(Point3d.Origin, scaleFactor);
            return Transform(xform);
        }

        /// <summary>
        /// 旋转几何对象
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="rotationAxis">旋转轴</param>
        /// <param name="rotationCenter">旋转中心</param>
        /// <returns>是否成功</returns>
        public virtual bool Rotate(double angleRadians, Vector3d rotationAxis, Point3d rotationCenter)
        {
            var xform = Xform.Rotation(angleRadians, rotationAxis, rotationCenter);
            return Transform(xform);
        }

        /// <summary>
        /// 获取轴对齐包围盒
        /// </summary>
        /// <param name="accurate">是否精确计算</param>
        /// <returns>轴对齐包围盒</returns>
        public abstract BoundingBox GetBoundingBox(bool accurate);

        /// <summary>
        /// 获取变换后的包围盒
        /// </summary>
        /// <param name="xform">变换矩阵</param>
        /// <returns>变换后的包围盒</returns>
        public virtual BoundingBox GetBoundingBox(Transform xform)
        {
            var bbox = GetBoundingBox(true);
            return bbox.Transform(xform);
        }

        /// <summary>
        /// 获取在指定平面坐标系下的包围盒
        /// </summary>
        /// <param name="plane">参考平面</param>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox(Plane plane)
        {
            if (!plane.IsValid) return BoundingBox.Unset;
            var xform = Xform.ChangeBasis(Plane.WorldXY, plane);
            return GetBoundingBox(xform);
        }

        /// <summary>
        /// 获取在指定平面坐标系下的包围盒，同时返回世界坐标Box
        /// </summary>
        /// <param name="plane">参考平面</param>
        /// <param name="worldBox">世界坐标下的Box</param>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox(Plane plane, out Box worldBox)
        {
            worldBox = Box.Unset;
            if (!plane.IsValid) return BoundingBox.Unset;
            var xform = Xform.ChangeBasis(Plane.WorldXY, plane);
            var bbox = GetBoundingBox(xform);
            worldBox = new Box(plane, bbox);
            return bbox;
        }

        /// <summary>
        /// 深度复制几何对象
        /// </summary>
        /// <returns>复制的几何对象</returns>
        public abstract GeometryBase Duplicate();

        /// <summary>
        /// 浅复制几何对象
        /// </summary>
        /// <returns>复制的几何对象</returns>
        public virtual GeometryBase DuplicateShallow() => Duplicate();

        /// <summary>
        /// 使几何对象可变形
        /// </summary>
        /// <returns>是否成功</returns>
        public virtual bool MakeDeformable() => IsDeformable;

        /// <summary>
        /// 获取组件索引
        /// </summary>
        /// <returns>组件索引</returns>
        public virtual ComponentIndex ComponentIndex() => new();

        /// <summary>
        /// 估算内存占用（字节）
        /// </summary>
        /// <returns>内存占用字节数</returns>
        public virtual uint MemoryEstimate()
        {
            uint size = 0;
            size += 16; // Guid _id
            size += sizeof(int); // _dimension
            size += 3 * sizeof(int); // _documentIndex, _parentIndex, _localIndex（nullable近似）
            size += (uint)(2 * IntPtr.Size); // _userStrings, _userData 字典引用
            size += sizeof(bool); // _disposed
            size += (uint)(_attributes.Count * 64); // 属性集合估算（每个属性约64字节头部）
            foreach (var attr in _attributes)
                size += (uint)(attr.ElementCount * GetDataTypeSize(attr.DataType));
            return size;
        }

        /// <summary>
        /// 获取属性数据类型的字节大小
        /// </summary>
        private static int GetDataTypeSize(AttributeDataType dataType)
        {
            return dataType switch
            {
                AttributeDataType.Float => sizeof(float),
                AttributeDataType.Int => sizeof(int),
                AttributeDataType.Bool => sizeof(bool),
                AttributeDataType.Vector => sizeof(double) * 3,
                AttributeDataType.Color => sizeof(float) * 4,
                AttributeDataType.String => 64, // 字符串估算
                AttributeDataType.Vector2 => sizeof(double) * 2,
                AttributeDataType.Quaternion => sizeof(double) * 4,
                AttributeDataType.Matrix => sizeof(double) * 16,
                AttributeDataType.Int8 => sizeof(byte),
                AttributeDataType.ByteColor => sizeof(byte) * 4,
                _ => sizeof(double)
            };
        }
    }
}
