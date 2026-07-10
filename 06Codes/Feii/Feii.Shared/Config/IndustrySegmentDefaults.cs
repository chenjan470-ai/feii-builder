namespace Feii.Shared.Config
{
    /// <summary>
    /// 行业感知默认分段数
    /// 根据行业领域提供合理的曲面分段数默认值，平衡精度与性能
    /// 参考值来源：
    /// - 建筑/PCB/造船：AutoCAD/Rhino默认值，注重显示流畅
    /// - 机械/模具/珠宝：SolidWorks/Inventor默认值，注重圆度精度
    /// - 仿真/科研/航空航天：高精度细分，满足有限元/数值分析需求
    /// - 游戏：低面数优化，满足实时渲染需求
    /// </summary>
    public static class IndustrySegmentDefaults
    {
        /// <summary>
        /// 获取球体UV方向分段数
        /// </summary>
        public static int GetSphereSegments(IndustryDomain industry) => industry switch
        {
            IndustryDomain.Architecture => 24,
            IndustryDomain.Mechanical => 32,
            IndustryDomain.Mold => 32,
            IndustryDomain.Simulation => 64,
            IndustryDomain.Scientific => 64,
            IndustryDomain.Game => 16,
            IndustryDomain.PCB => 32,
            IndustryDomain.Shipbuilding => 24,
            IndustryDomain.Aerospace => 48,
            IndustryDomain.Jewelry => 32,
            _ => 32
        };

        /// <summary>
        /// 获取圆柱体周向分段数
        /// </summary>
        public static int GetCylinderSegments(IndustryDomain industry) => industry switch
        {
            IndustryDomain.Architecture => 24,
            IndustryDomain.Mechanical => 32,
            IndustryDomain.Mold => 32,
            IndustryDomain.Simulation => 64,
            IndustryDomain.Scientific => 64,
            IndustryDomain.Game => 12,
            IndustryDomain.PCB => 32,
            IndustryDomain.Shipbuilding => 24,
            IndustryDomain.Aerospace => 48,
            IndustryDomain.Jewelry => 32,
            _ => 32
        };

        /// <summary>
        /// 获取圆环体主圆/管截面分段数
        /// </summary>
        public static (int Major, int Minor) GetTorusSegments(IndustryDomain industry) => industry switch
        {
            IndustryDomain.Architecture => (32, 12),
            IndustryDomain.Mechanical => (48, 16),
            IndustryDomain.Mold => (48, 16),
            IndustryDomain.Simulation => (64, 24),
            IndustryDomain.Scientific => (64, 24),
            IndustryDomain.Game => (16, 8),
            IndustryDomain.PCB => (48, 16),
            IndustryDomain.Shipbuilding => (32, 12),
            IndustryDomain.Aerospace => (48, 16),
            IndustryDomain.Jewelry => (48, 16),
            _ => (48, 12)
        };

        /// <summary>
        /// 获取圆锥体周向分段数
        /// </summary>
        public static int GetConeSegments(IndustryDomain industry) => industry switch
        {
            IndustryDomain.Architecture => 24,
            IndustryDomain.Mechanical => 32,
            IndustryDomain.Mold => 32,
            IndustryDomain.Simulation => 64,
            IndustryDomain.Scientific => 64,
            IndustryDomain.Game => 12,
            IndustryDomain.PCB => 32,
            IndustryDomain.Shipbuilding => 24,
            IndustryDomain.Aerospace => 48,
            IndustryDomain.Jewelry => 32,
            _ => 32
        };
    }
}
