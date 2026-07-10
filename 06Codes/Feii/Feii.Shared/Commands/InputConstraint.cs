namespace Feii.Shared.Commands
{
    /// <summary>
    /// 交互输入约束状态
    /// <para>参考 Rhino Tab 键约束机制：在交互过程中锁定距离或角度</para>
    /// <para>参考 AutoCAD 直接距离输入：输入数字锁定距离，输入 &lt;角度 锁定方向</para>
    /// </summary>
    public class InputConstraint
    {
        /// <summary>是否锁定距离</summary>
        public bool IsDistanceLocked { get; set; }

        /// <summary>锁定的距离值</summary>
        public double LockedDistance { get; set; }

        /// <summary>是否锁定角度</summary>
        public bool IsAngleLocked { get; set; }

        /// <summary>锁定的角度值（度数，0-360）</summary>
        public double LockedAngle { get; set; }

        /// <summary>当前约束模式</summary>
        public ConstraintMode Mode { get; set; }

        /// <summary>
        /// 清除所有约束
        /// </summary>
        public void Clear()
        {
            IsDistanceLocked = false;
            LockedDistance = 0;
            IsAngleLocked = false;
            LockedAngle = 0;
            Mode = ConstraintMode.None;
        }

        /// <summary>
        /// 应用距离约束
        /// </summary>
        /// <param name="distance">要锁定的距离值</param>
        public void LockDistance(double distance)
        {
            IsDistanceLocked = true;
            LockedDistance = distance;
            Mode = ConstraintMode.Distance;
        }

        /// <summary>
        /// 应用角度约束
        /// </summary>
        /// <param name="angleDegrees">要锁定的角度值（度数）</param>
        public void LockAngle(double angleDegrees)
        {
            IsAngleLocked = true;
            LockedAngle = angleDegrees;
            Mode = ConstraintMode.Angle;
        }

        /// <summary>
        /// 获取约束状态的显示文本
        /// </summary>
        /// <returns>约束状态文本，无约束时返回空字符串</returns>
        public string GetDisplayText()
        {
            return Mode switch
            {
                ConstraintMode.Distance when IsDistanceLocked => $"距离={LockedDistance:F4}",
                ConstraintMode.Angle when IsAngleLocked => $"角度={LockedAngle:F1}°",
                ConstraintMode.DistanceAndAngle when IsDistanceLocked && IsAngleLocked
                    => $"距离={LockedDistance:F4} 角度={LockedAngle:F1}°",
                _ => string.Empty
            };
        }
    }

    /// <summary>
    /// 约束模式枚举
    /// </summary>
    public enum ConstraintMode
    {
        /// <summary>无约束</summary>
        None,

        /// <summary>距离约束</summary>
        Distance,

        /// <summary>角度约束</summary>
        Angle,

        /// <summary>距离和角度双重约束</summary>
        DistanceAndAngle
    }
}
