using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface IFilletOperator
    {
        Result<Curve> FilletCurve(Curve curve0, Curve curve1, double radius, double tolerance);

        /// <summary>
        /// 两曲线间倒角
        /// 在两条曲线最近端点处，沿各自切线方向截取指定距离，连接截取点形成倒角线段
        /// </summary>
        /// <param name="curve0">第一条曲线</param>
        /// <param name="curve1">第二条曲线</param>
        /// <param name="distance">倒角距离</param>
        /// <param name="tolerance">容差</param>
        /// <returns>倒角线段曲线</returns>
        Result<Curve> ChamferCurve(Curve curve0, Curve curve1, double distance, double tolerance);

        Result<Brep> FilletEdge(Brep brep, int edgeIndex, double radius, double tolerance);
        Result<Brep> ChamferEdge(Brep brep, int edgeIndex, double distance, double tolerance);
        Result<Brep> FilletEdgeVariableRadius(Brep brep, int edgeIndex, List<FilletRadiusPoint> radiusPoints, double tolerance = 1e-6);
        Result<Brep> FilletEdgeLinearRadius(Brep brep, int edgeIndex, double startRadius, double endRadius, double tolerance = 1e-6);

        /// <summary>
        /// 面-面倒圆角
        /// 在两个面之间创建等半径圆角曲面
        /// 参考OCCT ChFi3d算法：计算两面交线→法线采样→圆弧截面→扫掠生成圆角曲面
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="faceIndexA">面A索引</param>
        /// <param name="faceIndexB">面B索引</param>
        /// <param name="radius">圆角半径</param>
        /// <param name="tolerance">容差</param>
        /// <returns>倒角后的Brep</returns>
        Result<Brep> FilletFace(Brep brep, int faceIndexA, int faceIndexB, double radius, double tolerance);
    }
}
