namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 倒角半径控制点
    /// 定义沿边的半径变化：在指定参数位置设置半径值
    /// 相邻控制点之间使用线性插值
    /// 对标 OCCT ChFi3d_Fillet 和 RhinoCommon FilletEdge.RadiusList
    /// </summary>
    public class FilletRadiusPoint
    {
        /// <summary>边上的参数位置（0=起点，1=终点）</summary>
        public double Parameter { get; set; }

        /// <summary>该位置的倒角半径</summary>
        public double Radius { get; set; }

        /// <summary>
        /// 构造半径控制点
        /// </summary>
        /// <param name="parameter">参数位置 [0,1]</param>
        /// <param name="radius">半径值</param>
        public FilletRadiusPoint(double parameter, double radius)
        {
            Parameter = Math.Clamp(parameter, 0.0, 1.0);
            Radius = Math.Max(0.0, radius);
        }
    }
}
