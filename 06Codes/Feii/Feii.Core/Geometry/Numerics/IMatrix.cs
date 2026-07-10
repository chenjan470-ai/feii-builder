namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 矩阵接口定义
    /// </summary>
    public interface IMatrix
    {
        /// <summary>行数</summary>
        int Rows { get; }
        /// <summary>列数</summary>
        int Columns { get; }
        /// <summary>是否为方阵</summary>
        bool IsSquare { get; }
        /// <summary>访问矩阵元素</summary>
        double this[int row, int col] { get; set; }

        /// <summary>
        /// 转置矩阵
        /// </summary>
        /// <returns>转置后的新矩阵</returns>
        IMatrix Transpose();

        /// <summary>
        /// 深拷贝
        /// </summary>
        /// <returns>矩阵副本</returns>
        IMatrix Clone();
    }
}
