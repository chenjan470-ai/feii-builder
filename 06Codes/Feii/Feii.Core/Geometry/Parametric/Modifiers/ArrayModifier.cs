using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.SubDs;

namespace Feii.Core.Geometry.Parametric.Modifiers
{
    /// <summary>
    /// 线性阵列修改器，沿指定方向以固定间距复制几何体
    /// 对标 Blender Array Modifier 和 Rhino ArrayLinear 命令
    /// </summary>
    public sealed class ArrayModifier : ModifierBase
    {
        private readonly IntParameter _countParam;
        private readonly FloatParameter _spacingParam;
        private readonly VectorParameter _directionParam;

        /// <summary>修改器名称</summary>
        public override string Name => "线性阵列";

        /// <summary>修改器类型名称</summary>
        public override string TypeName => "Array";

        /// <summary>参数只读列表</summary>
        public override IReadOnlyList<ModifierParameter> Parameters { get; }

        /// <summary>
        /// 创建线性阵列修改器实例
        /// </summary>
        public ArrayModifier()
        {
            _countParam = new IntParameter("Count", "数量", "阵列复制数量", 3)
            {
                MinValue = 1,
                MaxValue = 1000
            };
            _spacingParam = new FloatParameter("Spacing", "间距", "每个副本之间的间距", 1.0)
            {
                MinValue = 0.0,
                MaxValue = 10000.0
            };
            _directionParam = new VectorParameter("Direction", "方向", "阵列方向向量", Vector3d.XAxis);

            Parameters = [_countParam, _spacingParam, _directionParam];
        }

        /// <summary>
        /// 对输入几何体应用线性阵列变换
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>变换后的几何体，失败返回null</returns>
        public override GeometryBase? Apply(GeometryBase? input, ModifierContext context)
        {
            if (input is null) return null;

            int count = _countParam.Value;
            double spacing = _spacingParam.Value;
            Vector3d direction = _directionParam.Value;

            if (count <= 0) return null;
            if (spacing < 0) spacing = 0;
            if (!direction.IsValid || direction.IsZero) return input.Duplicate();

            if (!direction.Unitize())
            {
                context.LogCallback?.Invoke("阵列方向向量无法单位化");
                return null;
            }

            // 单个副本直接返回复制
            if (count == 1) return input.Duplicate();

            // 根据几何类型选择合并策略
            return input switch
            {
                Mesh mesh => ApplyArrayToMesh(mesh, count, spacing, direction, context),
                _ => ApplyArrayGeneric(input, count, spacing, direction, context)
            };
        }

        /// <summary>
        /// 深度克隆修改器
        /// </summary>
        /// <returns>克隆实例</returns>
        public override IModifier Clone()
        {
            var clone = new ArrayModifier();
            clone._countParam.Value = _countParam.Value;
            clone._spacingParam.Value = _spacingParam.Value;
            clone._directionParam.Value = _directionParam.Value;
            clone.IsEnabled = IsEnabled;
            return clone;
        }

        /// <summary>
        /// 对网格执行阵列变换，使用 Append 合并所有副本
        /// </summary>
        private static Mesh ApplyArrayToMesh(Mesh original, int count, double spacing, Vector3d direction, ModifierContext context)
        {
            var result = new Mesh();
            var originalCopy = (Mesh)original.Duplicate();

            for (int i = 0; i < count; i++)
            {
                if (context.IsCancelled) break;

                var copy = (i == 0) ? originalCopy : (Mesh)original.Duplicate();
                if (i > 0)
                {
                    double offset = spacing * i;
                    var translation = Transform.Translation(direction.X * offset, direction.Y * offset, direction.Z * offset);
                    copy.Transform(translation);
                }

                result.Append(copy);
                context.ProgressCallback?.Invoke((double)(i + 1) / count);
            }

            return result;
        }

        /// <summary>
        /// 对非网格几何体执行阵列变换，返回第一个副本
        /// 注意：非网格类型无法直接合并，仅返回第一个副本
        /// </summary>
        private static GeometryBase ApplyArrayGeneric(GeometryBase original, int count, double spacing, Vector3d direction, ModifierContext context)
        {
            // 对于非网格类型，返回第一个副本并记录警告
            // 完整合并需要转换为 Mesh 或使用 Brep.Join
            context.LogCallback?.Invoke($"非网格几何体阵列：仅返回第一个副本，共 {count} 个副本中的第 1 个");

            var copy = original.Duplicate();
            var translation = Transform.Translation(direction.X * spacing, direction.Y * spacing, direction.Z * spacing);
            copy.Transform(translation);
            context.ProgressCallback?.Invoke(1.0);
            return copy;
        }
    }
}
