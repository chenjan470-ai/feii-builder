namespace Feii.Shared.Units
{
    /// <summary>
    /// 单位变更事件参数，携带旧单位和新单位信息
    /// </summary>
    public class UnitChangedEventArgs : EventArgs
    {
        /// <summary>
        /// 变更前的单位类型
        /// </summary>
        public UnitType OldUnit { get; }

        /// <summary>
        /// 变更后的单位类型
        /// </summary>
        public UnitType NewUnit { get; }

        public UnitChangedEventArgs(UnitType oldUnit, UnitType newUnit)
        {
            OldUnit = oldUnit;
            NewUnit = newUnit;
        }
    }
}
