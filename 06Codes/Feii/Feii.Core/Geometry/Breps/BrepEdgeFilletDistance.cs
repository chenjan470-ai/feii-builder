namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep边倒角距离
    /// 描述对指定边进行倒角操作时的距离参数
    /// </summary>
    public struct BrepEdgeFilletDistance
    {
        /// <summary>边的索引</summary>
        public int EdgeIndex;

        /// <summary>倒角距离</summary>
        public double Distance;

        /// <summary>
        /// 构造边倒角距离
        /// </summary>
        /// <param name="edgeIndex">边的索引</param>
        /// <param name="distance">倒角距离</param>
        public BrepEdgeFilletDistance(int edgeIndex, double distance)
        {
            EdgeIndex = edgeIndex;
            Distance = distance;
        }
    }
}
