using System.Numerics;
using Feii.Shared.Enums;

namespace Feii.Core.Cameras
{
    /// <summary>
    /// 相机状态接口
    /// <para>★ [2026-07-03新增] 架构手册 2.6：作为 Core 层的相机状态接口定义。</para>
    /// <para>定义相机的位置、方向、投影参数。</para>
    /// <para>参考 RhinoCommon ViewInfo + Stride CameraComponent。</para>
    /// <para>此接口是视口相机的唯一状态源，禁止多处存储相机参数。</para>
    /// <para>下沉到 Core 层（L2）以允许 Project 层使用，避免架构违规（Project→Render反向依赖）。</para>
    /// </summary>
    public interface ICameraState
    {
        /// <summary>相机位置（世界空间）</summary>
        Vector3 Position { get; set; }

        /// <summary>观察目标点（世界空间）</summary>
        Vector3 Target { get; set; }

        /// <summary>上方向（世界空间，单位向量）</summary>
        Vector3 Up { get; set; }

        /// <summary>投影模式（透视/正交）</summary>
        ProjectionType Projection { get; set; }

        /// <summary>视野角度（度，透视模式有效）</summary>
        double FieldOfView { get; set; }

        /// <summary>正交尺寸（世界单位，正交模式有效）</summary>
        double OrthographicSize { get; set; }

        /// <summary>近裁剪面距离</summary>
        double NearClipPlane { get; set; }

        /// <summary>远裁剪面距离</summary>
        double FarClipPlane { get; set; }

        /// <summary>宽高比（Width/Height）</summary>
        double AspectRatio { get; set; }

        /// <summary>位置是否锁定</summary>
        bool IsPositionLocked { get; set; }

        /// <summary>方向是否锁定</summary>
        bool IsDirectionLocked { get; set; }

        /// <summary>是否两点透视</summary>
        bool IsTwoPointPerspective { get; set; }

        /// <summary>
        /// 视图矩阵（从世界空间到相机空间）
        /// <para>由 Position/Target/Up 计算得出。</para>
        /// </summary>
        Matrix4x4 ViewMatrix { get; }

        /// <summary>
        /// 投影矩阵（从相机空间到裁剪空间）
        /// <para>由 Projection/FieldOfView/OrthographicSize/AspectRatio/NearClipPlane/FarClipPlane 计算得出。</para>
        /// </summary>
        Matrix4x4 ProjectionMatrix { get; }

        /// <summary>
        /// 从另一相机状态复制全部参数
        /// </summary>
        /// <param name="source">源相机状态</param>
        void CopyFrom(ICameraState source);
    }
}