using Feii.Core.Geometry.MeshRefinements;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.SubDs;

namespace Feii.Core.Geometry.Parametric.Modifiers
{
    /// <summary>
    /// 细分曲面修改器，对网格执行 Catmull-Clark 或 Loop 细分
    /// 对标 Blender Subdivision Surface Modifier
    /// </summary>
    public sealed class SubdivisionModifier : ModifierBase
    {
        private readonly IntParameter _levelsParam;
        private readonly IntParameter _typeParam;

        /// <summary>修改器名称</summary>
        public override string Name => "细分曲面";

        /// <summary>修改器类型名称</summary>
        public override string TypeName => "Subdivision";

        /// <summary>参数只读列表</summary>
        public override IReadOnlyList<ModifierParameter> Parameters { get; }

        /// <summary>Catmull-Clark 细分类型标识</summary>
        public const int TypeCatmullClark = 0;

        /// <summary>Loop 细分类型标识</summary>
        public const int TypeLoop = 1;

        /// <summary>
        /// 创建细分曲面修改器实例
        /// </summary>
        public SubdivisionModifier()
        {
            _levelsParam = new IntParameter("Levels", "细分级别", "细分迭代次数", 2)
            {
                MinValue = 1,
                MaxValue = 6
            };
            _typeParam = new IntParameter("Type", "细分类型", "0=Catmull-Clark, 1=Loop", TypeCatmullClark)
            {
                MinValue = TypeCatmullClark,
                MaxValue = TypeLoop
            };

            Parameters = [_levelsParam, _typeParam];
        }

        /// <summary>
        /// 对输入几何体应用细分变换
        /// </summary>
        /// <param name="input">输入几何体</param>
        /// <param name="context">执行上下文</param>
        /// <returns>变换后的几何体，失败返回null</returns>
        public override GeometryBase? Apply(GeometryBase? input, ModifierContext context)
        {
            if (input is null) return null;

            int levels = _levelsParam.Value;
            int type = _typeParam.Value;

            if (levels <= 0) return input.Duplicate();

            return input switch
            {
                Mesh mesh => ApplyToMesh(mesh, levels, type, context),
                SubD subd => ApplyToSubD(subd, levels, context),
                _ => ApplyToUnsupported(input, context)
            };
        }

        /// <summary>
        /// 深度克隆修改器
        /// </summary>
        /// <returns>克隆实例</returns>
        public override IModifier Clone()
        {
            var clone = new SubdivisionModifier();
            clone._levelsParam.Value = _levelsParam.Value;
            clone._typeParam.Value = _typeParam.Value;
            clone.IsEnabled = IsEnabled;
            return clone;
        }

        /// <summary>
        /// 对网格执行细分
        /// </summary>
        private static Mesh ApplyToMesh(Mesh mesh, int levels, int type, ModifierContext context)
        {
            var workingCopy = (Mesh)mesh.Duplicate();

            for (int i = 0; i < levels; i++)
            {
                if (context.IsCancelled) break;

                workingCopy = type == TypeLoop
                    ? MeshSubdivision.LoopSubdivide(workingCopy, 1)
                    : MeshSubdivision.CatmullClarkSubdivide(workingCopy, 1);

                context.ProgressCallback?.Invoke((double)(i + 1) / levels);
            }

            return workingCopy;
        }

        /// <summary>
        /// 对 SubD 执行细分
        /// </summary>
        private static SubD ApplyToSubD(SubD subd, int levels, ModifierContext context)
        {
            var workingCopy = subd;
            for (int i = 0; i < levels; i++)
            {
                if (context.IsCancelled) break;

                var result = workingCopy.Subdivide();
                if (result.IsFailed || result.Value is null)
                {
                    context.LogCallback?.Invoke($"SubD 细分第 {i + 1} 级失败");
                    break;
                }

                workingCopy = result.Value;
                context.ProgressCallback?.Invoke((double)(i + 1) / levels);
            }
            return workingCopy;
        }

        /// <summary>
        /// 处理不支持的几何类型，返回原始几何体的副本
        /// </summary>
        private static GeometryBase ApplyToUnsupported(GeometryBase geometry, ModifierContext context)
        {
            context.LogCallback?.Invoke($"不支持的几何类型: {geometry.GetType().Name}，细分修改器仅支持 Mesh 和 SubD");
            return geometry.Duplicate();
        }
    }
}
