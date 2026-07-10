using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// 自适应采样算法
    /// 对标 Rhino.Geometry.Curve/Surface 的自适应细分采样
    /// 基于曲率在曲率大的区域加密采样，曲率小的区域稀疏采样
    /// </summary>
    public static class AdaptiveSampling
    {
        /// <summary>
        /// 对曲线进行自适应采样
        /// 在曲率大的区域加密采样点，曲率小的区域稀疏采样
        /// </summary>
        /// <param name="curve">输入曲线</param>
        /// <param name="maxAngle">相邻采样点间最大角度（弧度），超过此角度则细分</param>
        /// <param name="maxChordLength">最大弦长，超过此长度则细分</param>
        /// <param name="minSamples">最少采样点数</param>
        /// <param name="maxSamples">最多采样点数（0=不限制）</param>
        /// <returns>采样参数列表</returns>
        public static List<double> SampleCurve(Curve curve, double maxAngle = 0.1, double maxChordLength = 0.0,
            int minSamples = 10, int maxSamples = 0)
        {
            ArgumentNullException.ThrowIfNull(curve);

            if (minSamples < 2)
                minSamples = 2;

            var domain = curve.Domain;
            var parameters = new List<double>();
            var paramSet = new HashSet<double>();

            // 1. 先生成 minSamples 个均匀采样参数
            for (int i = 0; i < minSamples; i++)
            {
                double normalizedT = (double)i / (minSamples - 1);
                double t = domain.ParameterAt(normalizedT);
                if (paramSet.Add(t))
                    parameters.Add(t);
            }

            // 2. 对每对相邻参数，递归检查是否需要细分
            const int maxDepth = 20;
            int i0 = 0;
            while (i0 < parameters.Count - 1)
            {
                double t0 = parameters[i0];
                double t1 = parameters[i0 + 1];

                // 检查是否达到最大采样数限制
                if (maxSamples > 0 && parameters.Count >= maxSamples)
                    break;

                if (NeedsSubdivision(curve, t0, t1, maxAngle, maxChordLength))
                {
                    double tMid = (t0 + t1) * 0.5;

                    // 避免无限细分：中点不能与端点重合
                    if (tMid <= t0 || tMid >= t1)
                    {
                        i0++;
                        continue;
                    }

                    // 递归细分左半区间
                    RefineCurveInterval(curve, t0, tMid, maxAngle, maxChordLength, parameters, paramSet, 1, maxDepth, maxSamples);

                    // 递归细分右半区间
                    RefineCurveInterval(curve, tMid, t1, maxAngle, maxChordLength, parameters, paramSet, 1, maxDepth, maxSamples);

                    // 插入中点后需要重新排序，重头检查
                    parameters.Sort();
                    // 去重
                    var uniqueParams = new List<double>(parameters.Count);
                    var uniqueSet = new HashSet<double>();
                    foreach (double p in parameters)
                    {
                        if (uniqueSet.Add(p))
                            uniqueParams.Add(p);
                    }
                    parameters = uniqueParams;
                    paramSet = uniqueSet;

                    // 从头重新检查（因为插入了新点，区间变了）
                    i0 = 0;
                    continue;
                }

                i0++;
            }

            // 最终排序并去重
            parameters.Sort();
            return parameters;
        }

        /// <summary>
        /// 对曲面进行自适应采样
        /// 在曲率大的区域加密采样点
        /// </summary>
        /// <param name="surface">输入曲面</param>
        /// <param name="maxAngle">相邻采样点间最大角度（弧度）</param>
        /// <param name="maxChordLength">最大弦长</param>
        /// <param name="minSamplesU">U方向最少采样数</param>
        /// <param name="minSamplesV">V方向最少采样数</param>
        /// <returns>采样参数列表（U参数列表, V参数列表）</returns>
        public static (List<double> uParams, List<double> vParams) SampleSurface(Surface surface,
            double maxAngle = 0.1, double maxChordLength = 0.0,
            int minSamplesU = 10, int minSamplesV = 10)
        {
            ArgumentNullException.ThrowIfNull(surface);

            var domainU = surface.DomainU;
            var domainV = surface.DomainV;

            // 固定V=Vmid，沿U方向自适应采样
            double vMid = domainV.Mid;
            var uParams = SampleSurfaceDirectionU(surface, vMid, domainU, maxAngle, maxChordLength, minSamplesU);

            // 固定U=Umid，沿V方向自适应采样
            double uMid = domainU.Mid;
            var vParams = SampleSurfaceDirectionV(surface, uMid, domainV, maxAngle, maxChordLength, minSamplesV);

            return (uParams, vParams);
        }

        /// <summary>
        /// 递归细分曲线区间
        /// </summary>
        private static void RefineCurveInterval(Curve curve, double t0, double t1, double maxAngle,
            double maxChordLength, List<double> parameters, HashSet<double> paramSet,
            int depth, int maxDepth, int maxSamples)
        {
            if (depth >= maxDepth)
                return;

            // 检查是否达到最大采样数限制
            if (maxSamples > 0 && parameters.Count >= maxSamples)
                return;

            double tMid = (t0 + t1) * 0.5;

            // 避免无限细分
            if (tMid <= t0 || tMid >= t1)
                return;

            // 添加中点参数
            if (paramSet.Add(tMid))
                parameters.Add(tMid);

            // 检查左半区间是否需要继续细分
            if (NeedsSubdivision(curve, t0, tMid, maxAngle, maxChordLength))
            {
                RefineCurveInterval(curve, t0, tMid, maxAngle, maxChordLength, parameters, paramSet, depth + 1, maxDepth, maxSamples);
            }

            // 检查右半区间是否需要继续细分
            if (NeedsSubdivision(curve, tMid, t1, maxAngle, maxChordLength))
            {
                RefineCurveInterval(curve, tMid, t1, maxAngle, maxChordLength, parameters, paramSet, depth + 1, maxDepth, maxSamples);
            }
        }

        /// <summary>
        /// 判断曲线区间是否需要细分
        /// 检查切线角度差、弦偏差、弦长三个条件
        /// </summary>
        private static bool NeedsSubdivision(Curve curve, double t0, double t1, double maxAngle, double maxChordLength)
        {
            // 计算端点和中点
            Point3d p0 = curve.PointAt(t0);
            Point3d p1 = curve.PointAt(t1);
            double tMid = (t0 + t1) * 0.5;
            Point3d pMid = curve.PointAt(tMid);

            // 无效点检查
            if (!p0.IsValid || !p1.IsValid || !pMid.IsValid)
                return false;

            // 检查1：弦长
            double chordLength = p0.DistanceTo(p1);
            if (maxChordLength > 0.0 && chordLength > maxChordLength)
                return true;

            // 检查2：弦偏差（弦中点到曲线中点的距离）
            Point3d chordMid = (p0 + p1) * 0.5;
            double deviation = chordMid.DistanceTo(pMid);
            if (maxChordLength > 0.0 && deviation > maxChordLength * 0.5)
                return true;

            // 检查3：切线角度差
            Vector3d tangent0 = curve.TangentAt(t0);
            Vector3d tangent1 = curve.TangentAt(t1);

            if (tangent0.IsValid && tangent1.IsValid && tangent0.Length > 1e-12 && tangent1.Length > 1e-12)
            {
                double angle = Vector3d.AngleBetween(tangent0, tangent1);
                if (!double.IsNaN(angle) && angle > maxAngle)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 沿U方向对曲面进行自适应采样（固定V参数）
        /// </summary>
        private static List<double> SampleSurfaceDirectionU(Surface surface, double vFixed, Interval domainU,
            double maxAngle, double maxChordLength, int minSamples)
        {
            if (minSamples < 2)
                minSamples = 2;

            var parameters = new List<double>();
            var paramSet = new HashSet<double>();

            // 生成初始均匀采样
            for (int i = 0; i < minSamples; i++)
            {
                double normalizedT = (double)i / (minSamples - 1);
                double u = domainU.ParameterAt(normalizedT);
                if (paramSet.Add(u))
                    parameters.Add(u);
            }

            // 递归细分
            const int maxDepth = 20;
            int i0 = 0;
            while (i0 < parameters.Count - 1)
            {
                double u0 = parameters[i0];
                double u1 = parameters[i0 + 1];

                if (NeedsSurfaceSubdivisionU(surface, u0, u1, vFixed, maxAngle, maxChordLength))
                {
                    double uMid = (u0 + u1) * 0.5;

                    if (uMid <= u0 || uMid >= u1)
                    {
                        i0++;
                        continue;
                    }

                    RefineSurfaceIntervalU(surface, u0, uMid, vFixed, maxAngle, maxChordLength,
                        parameters, paramSet, 1, maxDepth);
                    RefineSurfaceIntervalU(surface, uMid, u1, vFixed, maxAngle, maxChordLength,
                        parameters, paramSet, 1, maxDepth);

                    // 排序去重后重新检查
                    parameters.Sort();
                    var uniqueParams = new List<double>(parameters.Count);
                    var uniqueSet = new HashSet<double>();
                    foreach (double p in parameters)
                    {
                        if (uniqueSet.Add(p))
                            uniqueParams.Add(p);
                    }
                    parameters = uniqueParams;
                    paramSet = uniqueSet;

                    i0 = 0;
                    continue;
                }

                i0++;
            }

            parameters.Sort();
            return parameters;
        }

        /// <summary>
        /// 沿V方向对曲面进行自适应采样（固定U参数）
        /// </summary>
        private static List<double> SampleSurfaceDirectionV(Surface surface, double uFixed, Interval domainV,
            double maxAngle, double maxChordLength, int minSamples)
        {
            if (minSamples < 2)
                minSamples = 2;

            var parameters = new List<double>();
            var paramSet = new HashSet<double>();

            // 生成初始均匀采样
            for (int i = 0; i < minSamples; i++)
            {
                double normalizedT = (double)i / (minSamples - 1);
                double v = domainV.ParameterAt(normalizedT);
                if (paramSet.Add(v))
                    parameters.Add(v);
            }

            // 递归细分
            const int maxDepth = 20;
            int i0 = 0;
            while (i0 < parameters.Count - 1)
            {
                double v0 = parameters[i0];
                double v1 = parameters[i0 + 1];

                if (NeedsSurfaceSubdivisionV(surface, v0, v1, uFixed, maxAngle, maxChordLength))
                {
                    double vMid = (v0 + v1) * 0.5;

                    if (vMid <= v0 || vMid >= v1)
                    {
                        i0++;
                        continue;
                    }

                    RefineSurfaceIntervalV(surface, v0, vMid, uFixed, maxAngle, maxChordLength,
                        parameters, paramSet, 1, maxDepth);
                    RefineSurfaceIntervalV(surface, vMid, v1, uFixed, maxAngle, maxChordLength,
                        parameters, paramSet, 1, maxDepth);

                    // 排序去重后重新检查
                    parameters.Sort();
                    var uniqueParams = new List<double>(parameters.Count);
                    var uniqueSet = new HashSet<double>();
                    foreach (double p in parameters)
                    {
                        if (uniqueSet.Add(p))
                            uniqueParams.Add(p);
                    }
                    parameters = uniqueParams;
                    paramSet = uniqueSet;

                    i0 = 0;
                    continue;
                }

                i0++;
            }

            parameters.Sort();
            return parameters;
        }

        /// <summary>
        /// 递归细分曲面U方向区间（固定V参数）
        /// </summary>
        private static void RefineSurfaceIntervalU(Surface surface, double u0, double u1, double vFixed,
            double maxAngle, double maxChordLength, List<double> parameters, HashSet<double> paramSet,
            int depth, int maxDepth)
        {
            if (depth >= maxDepth)
                return;

            double uMid = (u0 + u1) * 0.5;

            if (uMid <= u0 || uMid >= u1)
                return;

            // 添加中点参数
            if (paramSet.Add(uMid))
                parameters.Add(uMid);

            // 检查左半区间
            if (NeedsSurfaceSubdivisionU(surface, u0, uMid, vFixed, maxAngle, maxChordLength))
            {
                RefineSurfaceIntervalU(surface, u0, uMid, vFixed, maxAngle, maxChordLength,
                    parameters, paramSet, depth + 1, maxDepth);
            }

            // 检查右半区间
            if (NeedsSurfaceSubdivisionU(surface, uMid, u1, vFixed, maxAngle, maxChordLength))
            {
                RefineSurfaceIntervalU(surface, uMid, u1, vFixed, maxAngle, maxChordLength,
                    parameters, paramSet, depth + 1, maxDepth);
            }
        }

        /// <summary>
        /// 递归细分曲面V方向区间（固定U参数）
        /// </summary>
        private static void RefineSurfaceIntervalV(Surface surface, double v0, double v1, double uFixed,
            double maxAngle, double maxChordLength, List<double> parameters, HashSet<double> paramSet,
            int depth, int maxDepth)
        {
            if (depth >= maxDepth)
                return;

            double vMid = (v0 + v1) * 0.5;

            if (vMid <= v0 || vMid >= v1)
                return;

            // 添加中点参数
            if (paramSet.Add(vMid))
                parameters.Add(vMid);

            // 检查上半区间
            if (NeedsSurfaceSubdivisionV(surface, v0, vMid, uFixed, maxAngle, maxChordLength))
            {
                RefineSurfaceIntervalV(surface, v0, vMid, uFixed, maxAngle, maxChordLength,
                    parameters, paramSet, depth + 1, maxDepth);
            }

            // 检查下半区间
            if (NeedsSurfaceSubdivisionV(surface, vMid, v1, uFixed, maxAngle, maxChordLength))
            {
                RefineSurfaceIntervalV(surface, vMid, v1, uFixed, maxAngle, maxChordLength,
                    parameters, paramSet, depth + 1, maxDepth);
            }
        }

        /// <summary>
        /// 判断曲面U方向区间是否需要细分（固定V参数）
        /// 通过法向量角度差和弦偏差判断
        /// </summary>
        private static bool NeedsSurfaceSubdivisionU(Surface surface, double u0, double u1, double vFixed,
            double maxAngle, double maxChordLength)
        {
            Point3d p0 = surface.PointAt(u0, vFixed);
            Point3d p1 = surface.PointAt(u1, vFixed);
            double uMid = (u0 + u1) * 0.5;
            Point3d pMid = surface.PointAt(uMid, vFixed);

            if (!p0.IsValid || !p1.IsValid || !pMid.IsValid)
                return false;

            // 检查弦长
            double chordLength = p0.DistanceTo(p1);
            if (maxChordLength > 0.0 && chordLength > maxChordLength)
                return true;

            // 检查弦偏差
            Point3d chordMid = (p0 + p1) * 0.5;
            double deviation = chordMid.DistanceTo(pMid);
            if (maxChordLength > 0.0 && deviation > maxChordLength * 0.5)
                return true;

            // 检查法向量角度差
            Vector3d normal0 = surface.NormalAt(u0, vFixed);
            Vector3d normal1 = surface.NormalAt(u1, vFixed);

            if (normal0.IsValid && normal1.IsValid && normal0.Length > 1e-12 && normal1.Length > 1e-12)
            {
                double angle = Vector3d.AngleBetween(normal0, normal1);
                if (!double.IsNaN(angle) && angle > maxAngle)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 判断曲面V方向区间是否需要细分（固定U参数）
        /// 通过法向量角度差和弦偏差判断
        /// </summary>
        private static bool NeedsSurfaceSubdivisionV(Surface surface, double v0, double v1, double uFixed,
            double maxAngle, double maxChordLength)
        {
            Point3d p0 = surface.PointAt(uFixed, v0);
            Point3d p1 = surface.PointAt(uFixed, v1);
            double vMid = (v0 + v1) * 0.5;
            Point3d pMid = surface.PointAt(uFixed, vMid);

            if (!p0.IsValid || !p1.IsValid || !pMid.IsValid)
                return false;

            // 检查弦长
            double chordLength = p0.DistanceTo(p1);
            if (maxChordLength > 0.0 && chordLength > maxChordLength)
                return true;

            // 检查弦偏差
            Point3d chordMid = (p0 + p1) * 0.5;
            double deviation = chordMid.DistanceTo(pMid);
            if (maxChordLength > 0.0 && deviation > maxChordLength * 0.5)
                return true;

            // 检查法向量角度差
            Vector3d normal0 = surface.NormalAt(uFixed, v0);
            Vector3d normal1 = surface.NormalAt(uFixed, v1);

            if (normal0.IsValid && normal1.IsValid && normal0.Length > 1e-12 && normal1.Length > 1e-12)
            {
                double angle = Vector3d.AngleBetween(normal0, normal1);
                if (!double.IsNaN(angle) && angle > maxAngle)
                    return true;
            }

            return false;
        }
    }
}
