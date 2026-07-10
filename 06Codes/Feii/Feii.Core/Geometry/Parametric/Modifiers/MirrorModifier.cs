using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Parametric.Modifiers
{
    /// <summary>
    /// 镜像修改器，将几何体沿指定平面进行镜像复制
    /// 对标 Blender Mirror Modifier 和 Rhino Mirror 命令
    /// </summary>
    public sealed class MirrorModifier : ModifierBase
    {
        private readonly VectorParameter _planeOriginParam;
        private readonly VectorParameter _planeNormalParam;
        private readonly BoolParameter _mergeParam;

        /// <summary>修改器名称</summary>
        public override string Name => "镜像";

        /// <summary>修改器类型名称</summary>
        public override string TypeName => "Mirror";

        /// <summary>参数只读列表</summary>
        public override IReadOnlyList<ModifierParameter> Parameters { get; }

        /// <summary>
        /// 创建镜像修改器实例
        /// </summary>
        public MirrorModifier()
        {
            _planeOriginParam = new VectorParameter("PlaneOrigin", "镜像原点", "镜像平面的原点坐标", Vector3d.Zero);
            _planeNormalParam = new VectorParameter("PlaneNormal", "镜像法向量", "镜像平面的法向量", Vector3d.XAxis);
            _mergeParam = new BoolParameter("Merge", "合并结果", "是否将镜像结果与原几何体合并", true);

            Parameters = [_planeOriginParam, _planeNormalParam, _mergeParam];
        }

        /// <summary>
        /// 对输入几何体应用镜像变换
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>变换后的几何体，失败返回null</returns>
        public override GeometryBase? Apply(GeometryBase? input, ModifierContext context)
        {
            if (input is null) return null;

            Vector3d origin = _planeOriginParam.Value;
            Vector3d normal = _planeNormalParam.Value;

            if (!normal.IsValid || normal.IsZero)
            {
                context.LogCallback?.Invoke("镜像法向量无效");
                return null;
            }

            if (!normal.Unitize())
            {
                context.LogCallback?.Invoke("镜像法向量无法单位化");
                return null;
            }

            // 构造镜像平面
            var planeOrigin = new Point3d(origin.X, origin.Y, origin.Z);
            var plane = new Plane(planeOrigin, normal);

            // 创建镜像变换矩阵
            var mirrorXform = Transform.Mirror(plane);

            // 复制几何体并应用镜像变换
            var mirrored = input.Duplicate();
            if (!mirrored.Transform(mirrorXform))
            {
                context.LogCallback?.Invoke("镜像变换失败");
                return null;
            }

            // 如果不合并，仅返回镜像副本
            if (!_mergeParam.Value) return mirrored;

            // 合并原几何体和镜像副本
            return input switch
            {
                Mesh originalMesh => MergeMeshes(originalMesh, (Mesh)mirrored),
                _ => mirrored // 非网格类型无法直接合并，返回镜像副本
            };
        }

        /// <summary>
        /// 深度克隆修改器
        /// </summary>
        /// <returns>克隆实例</returns>
        public override IModifier Clone()
        {
            var clone = new MirrorModifier();
            clone._planeOriginParam.Value = _planeOriginParam.Value;
            clone._planeNormalParam.Value = _planeNormalParam.Value;
            clone._mergeParam.Value = _mergeParam.Value;
            clone.IsEnabled = IsEnabled;
            return clone;
        }

        /// <summary>
        /// 合并两个网格为一个
        /// </summary>
        private static Mesh MergeMeshes(Mesh original, Mesh mirrored)
        {
            var result = new Mesh();
            result.Append((Mesh)original.Duplicate());
            result.Append(mirrored);
            return result;
        }
    }
}
