using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Advanced;

namespace Feii.Core.Geometry.Csg
{
    /// <summary>
    /// CSG操作类型
    /// 对标 OpenSCAD OpenSCADOperator
    /// </summary>
    public enum CsgOperationType
    {
        /// <summary>并集（Union）</summary>
        Union,
        /// <summary>交集（Intersection）</summary>
        Intersection,
        /// <summary>差集（Difference）</summary>
        Difference
    }

    /// <summary>
    /// CSG节点标志位
    /// 对标 OpenSCAD CSGNode::Flag
    /// </summary>
    [Flags]
    public enum CsgNodeFlags
    {
        None = 0x00,
        Background = 0x01,
        Highlight = 0x02,
        Transparent = 0x04
    }

    /// <summary>
    /// CSG节点抽象基类
    /// 对标 OpenSCAD CSGNode
    /// CSG树的基本构建单元，可以是叶子节点（几何体）或操作节点（布尔运算）
    /// </summary>
    public abstract class CsgNode
    {
        protected BoundingBox _boundingBox = BoundingBox.Unset;
        protected CsgNodeFlags _flags = CsgNodeFlags.None;
        protected string? _label;

        /// <summary>节点的包围盒</summary>
        public BoundingBox BoundingBox => _boundingBox;

        /// <summary>节点标志位</summary>
        public CsgNodeFlags Flags => _flags;

        /// <summary>节点标签（用于调试和可视化）</summary>
        public string? Label => _label;

        /// <summary>是否为空集（几何体为空或无效）</summary>
        public virtual bool IsEmptySet => false;

        /// <summary>是否为高亮节点</summary>
        public bool IsHighlight => _flags.HasFlag(CsgNodeFlags.Highlight);

        /// <summary>是否为背景节点</summary>
        public bool IsBackground => _flags.HasFlag(CsgNodeFlags.Background);

        /// <summary>是否为透明节点</summary>
        public bool IsTransparent => _flags.HasFlag(CsgNodeFlags.Transparent);

        /// <summary>
        /// 设置高亮标志
        /// </summary>
        public void SetHighlight(bool on)
        {
            if (on)
                _flags |= CsgNodeFlags.Highlight;
            else
                _flags &= ~CsgNodeFlags.Highlight;
        }

        /// <summary>
        /// 设置背景标志
        /// </summary>
        public void SetBackground(bool on)
        {
            if (on)
                _flags |= CsgNodeFlags.Background;
            else
                _flags &= ~CsgNodeFlags.Background;
        }

        /// <summary>
        /// 设置透明标志
        /// </summary>
        public void SetTransparent(bool on)
        {
            if (on)
                _flags |= CsgNodeFlags.Transparent;
            else
                _flags &= ~CsgNodeFlags.Transparent;
        }

        /// <summary>
        /// 初始化包围盒（子类必须实现）
        /// </summary>
        protected abstract void InitBoundingBox();

        /// <summary>
        /// 转换为字符串表示（用于调试）
        /// </summary>
        public abstract string Dump();

        /// <summary>
        /// 创建空集节点
        /// </summary>
        public static CsgLeaf CreateEmptySet()
        {
            return new CsgLeaf(null, "empty()");
        }
    }
}