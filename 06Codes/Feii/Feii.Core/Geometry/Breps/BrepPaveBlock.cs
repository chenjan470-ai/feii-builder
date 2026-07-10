using System;
using System.Collections.Generic;
using System.Linq;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// 边上的分割点（对标OCCT BOPAlgo_Pave）
    /// 表示边参数域上的一个分割位置，关联到对应的顶点
    /// </summary>
    public struct BrepPave : IComparable<BrepPave>
    {
        /// <summary>分割点在边参数域上的参数值</summary>
        public double Parameter;

        /// <summary>对应的顶点索引（-1表示未关联顶点）</summary>
        public int VertexIndex;

        /// <summary>距离容差（用于参数比较时的容差判定）</summary>
        public double DistanceTolerance;

        /// <summary>
        /// 构造分割点
        /// </summary>
        /// <param name="parameter">参数值</param>
        /// <param name="vertexIndex">顶点索引，-1表示未关联</param>
        /// <param name="distanceTolerance">距离容差</param>
        public BrepPave(double parameter, int vertexIndex = -1, double distanceTolerance = 1e-10)
        {
            Parameter = parameter;
            VertexIndex = vertexIndex;
            DistanceTolerance = distanceTolerance;
        }

        /// <summary>
        /// 按Parameter排序（升序）
        /// </summary>
        public int CompareTo(BrepPave other)
        {
            return Parameter.CompareTo(other.Parameter);
        }

        /// <summary>
        /// 判断两个分割点在容差范围内是否相同
        /// </summary>
        public bool IsSameParameter(BrepPave other, double tolerance)
        {
            return Math.Abs(Parameter - other.Parameter) <= tolerance;
        }

        public static bool operator ==(BrepPave left, BrepPave right) => left.Parameter == right.Parameter;
        public static bool operator !=(BrepPave left, BrepPave right) => left.Parameter != right.Parameter;
        public static bool operator <(BrepPave left, BrepPave right) => left.Parameter < right.Parameter;
        public static bool operator <=(BrepPave left, BrepPave right) => left.Parameter <= right.Parameter;
        public static bool operator >(BrepPave left, BrepPave right) => left.Parameter > right.Parameter;
        public static bool operator >=(BrepPave left, BrepPave right) => left.Parameter >= right.Parameter;

        public override bool Equals(object? obj) => obj is BrepPave other && Parameter == other.Parameter;
        public override int GetHashCode() => Parameter.GetHashCode();
    }

    /// <summary>
    /// 边上的相交区间（对标OCCT BOPAlgo_PaveBlock）
    /// 由两个Pave界定的参数区间，记录区间内的相交事件
    /// </summary>
    public class BrepPaveBlock
    {
        /// <summary>所属边的索引</summary>
        public int EdgeIndex;

        /// <summary>区间起始分割点</summary>
        public BrepPave FirstPave;

        /// <summary>区间终止分割点</summary>
        public BrepPave LastPave;

        /// <summary>区间内的相交事件索引列表</summary>
        public List<int> IntersectionIndices = [];

        /// <summary>区间是否可分割（包含相交事件时为true）</summary>
        public bool IsSplittable => IntersectionIndices.Count > 0;

        /// <summary>参数范围（LastPave.Parameter - FirstPave.Parameter）</summary>
        public double ParameterRange => LastPave.Parameter - FirstPave.Parameter;

        /// <summary>
        /// 构造PaveBlock
        /// </summary>
        /// <param name="edgeIndex">所属边的索引</param>
        /// <param name="firstPave">起始分割点</param>
        /// <param name="lastPave">终止分割点</param>
        public BrepPaveBlock(int edgeIndex, BrepPave firstPave, BrepPave lastPave)
        {
            EdgeIndex = edgeIndex;
            FirstPave = firstPave;
            LastPave = lastPave;
        }

        /// <summary>
        /// 判断参数是否在区间内
        /// </summary>
        /// <param name="param">待判断的参数值</param>
        /// <param name="tolerance">容差</param>
        /// <returns>参数在区间内返回true</returns>
        public bool ContainsParameter(double param, double tolerance)
        {
            return param >= FirstPave.Parameter - tolerance
                && param <= LastPave.Parameter + tolerance;
        }

        /// <summary>
        /// 判断是否与另一区间相邻
        /// 两个区间相邻的条件：一个区间的LastPave与另一个区间的FirstPave在容差范围内相同
        /// </summary>
        /// <param name="other">另一区间</param>
        /// <param name="tolerance">容差</param>
        /// <returns>相邻返回true</returns>
        public bool IsAdjacentTo(BrepPaveBlock other, double tolerance)
        {
            // 本区间的终点与另一区间的起点相邻
            if (Math.Abs(LastPave.Parameter - other.FirstPave.Parameter) <= tolerance)
                return true;
            // 本区间的起点与另一区间的终点相邻
            if (Math.Abs(FirstPave.Parameter - other.LastPave.Parameter) <= tolerance)
                return true;
            return false;
        }
    }

    /// <summary>
    /// 边的PaveBlock集合（对标OCCT BOPDS_PaveBlockMap）
    /// 管理一条边上所有相交区间的有序集合，支持分割点的动态插入和区间自动分割
    /// </summary>
    public class BrepPaveBlockSet
    {
        /// <summary>所属边的索引</summary>
        public int EdgeIndex;

        /// <summary>有序的PaveBlock列表（按参数范围排列）</summary>
        public List<BrepPaveBlock> Blocks = [];

        /// <summary>
        /// 构造PaveBlock集合
        /// </summary>
        /// <param name="edgeIndex">所属边的索引</param>
        public BrepPaveBlockSet(int edgeIndex)
        {
            EdgeIndex = edgeIndex;
        }

        /// <summary>
        /// 添加分割点，自动分割现有区间
        /// 核心逻辑：新Pave落在哪个区间内，就将该区间分为两个子区间
        /// </summary>
        /// <param name="pave">待添加的分割点</param>
        public void AddPave(BrepPave pave)
        {
            // 查找新Pave所在的区间
            int blockIndex = -1;
            double tolerance = pave.DistanceTolerance;

            for (int i = 0; i < Blocks.Count; i++)
            {
                if (Blocks[i].ContainsParameter(pave.Parameter, tolerance))
                {
                    // 检查是否与已有Pave重合（容差范围内视为相同）
                    if (Blocks[i].FirstPave.IsSameParameter(pave, tolerance)
                        || Blocks[i].LastPave.IsSameParameter(pave, tolerance))
                    {
                        // 与边界Pave重合，不分割，仅更新顶点关联
                        UpdatePaveVertex(i, pave, tolerance);
                        return;
                    }
                    blockIndex = i;
                    break;
                }
            }

            // 新Pave不在任何现有区间内（不应发生在正常流程中）
            if (blockIndex < 0)
                return;

            // 将该区间一分为二
            BrepPaveBlock originalBlock = Blocks[blockIndex];
            BrepPaveBlock leftBlock = new(EdgeIndex, originalBlock.FirstPave, pave);
            BrepPaveBlock rightBlock = new(EdgeIndex, pave, originalBlock.LastPave);

            // 将原区间的相交事件分配到左右子区间
            foreach (int intersectionIdx in originalBlock.IntersectionIndices)
            {
                // 相交事件留在参数值较大的子区间（OCCT约定）
                // 这里无法获取相交事件的精确参数，保守策略：保留在右区间
                rightBlock.IntersectionIndices.Add(intersectionIdx);
            }

            // 替换原区间
            Blocks.RemoveAt(blockIndex);
            Blocks.Insert(blockIndex, leftBlock);
            Blocks.Insert(blockIndex + 1, rightBlock);
        }

        /// <summary>
        /// 将相交事件分配到对应的PaveBlock
        /// 根据相交参数值找到包含该参数的区间，将相交索引添加到该区间
        /// </summary>
        /// <param name="intersectionIndex">相交事件索引</param>
        /// <param name="parameter">相交参数值</param>
        /// <param name="tolerance">容差</param>
        public void AddIntersection(int intersectionIndex, double parameter, double tolerance)
        {
            BrepPaveBlock? block = FindBlockContaining(parameter, tolerance);
            if (block is not null)
            {
                block.IntersectionIndices.Add(intersectionIndex);
            }
        }

        /// <summary>
        /// 获取所有可分割的区间（包含相交事件的区间）
        /// </summary>
        public List<BrepPaveBlock> GetSplittableBlocks()
        {
            return Blocks.Where(b => b.IsSplittable).ToList();
        }

        /// <summary>
        /// 按参数范围排序（按FirstPave.Parameter升序）
        /// </summary>
        public void SortBlocks()
        {
            Blocks.Sort((a, b) => a.FirstPave.Parameter.CompareTo(b.FirstPave.Parameter));
        }

        /// <summary>
        /// 查找包含指定参数的区间
        /// </summary>
        /// <param name="parameter">参数值</param>
        /// <param name="tolerance">容差</param>
        /// <returns>包含该参数的区间，未找到返回null</returns>
        public BrepPaveBlock? FindBlockContaining(double parameter, double tolerance)
        {
            foreach (BrepPaveBlock block in Blocks)
            {
                if (block.ContainsParameter(parameter, tolerance))
                    return block;
            }
            return null;
        }

        /// <summary>
        /// 更新区间边界Pave的顶点关联
        /// 当新Pave与已有边界Pave参数重合时，更新顶点索引
        /// </summary>
        private void UpdatePaveVertex(int blockIndex, BrepPave pave, double tolerance)
        {
            BrepPaveBlock block = Blocks[blockIndex];

            if (block.FirstPave.IsSameParameter(pave, tolerance))
            {
                // 与起始Pave重合，更新顶点关联
                if (pave.VertexIndex >= 0)
                {
                    block.FirstPave.VertexIndex = pave.VertexIndex;
                }
                // 同时更新前一个区间的终点Pave（如果存在）
                if (blockIndex > 0)
                {
                    BrepPaveBlock prevBlock = Blocks[blockIndex - 1];
                    if (prevBlock.LastPave.IsSameParameter(pave, tolerance) && pave.VertexIndex >= 0)
                    {
                        prevBlock.LastPave.VertexIndex = pave.VertexIndex;
                    }
                }
            }

            if (block.LastPave.IsSameParameter(pave, tolerance))
            {
                // 与终止Pave重合，更新顶点关联
                if (pave.VertexIndex >= 0)
                {
                    block.LastPave.VertexIndex = pave.VertexIndex;
                }
                // 同时更新后一个区间的起点Pave（如果存在）
                if (blockIndex < Blocks.Count - 1)
                {
                    BrepPaveBlock nextBlock = Blocks[blockIndex + 1];
                    if (nextBlock.FirstPave.IsSameParameter(pave, tolerance) && pave.VertexIndex >= 0)
                    {
                        nextBlock.FirstPave.VertexIndex = pave.VertexIndex;
                    }
                }
            }
        }
    }

    /// <summary>
    /// PaveBlock填充器（对标OCCT BOPAlgo_PaveFiller的边分割部分）
    /// 用分割点填充边的PaveBlock集合，支持单边填充和批量填充
    /// </summary>
    public static class BrepPaveFiller
    {
        /// <summary>
        /// 用分割点填充单条边的PaveBlock集合
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="edgeIndex">边索引</param>
        /// <param name="splitPoints">分割点列表（参数值和顶点索引）</param>
        /// <returns>该边的PaveBlock集合</returns>
        public static BrepPaveBlockSet FillEdge(
            Brep brep,
            int edgeIndex,
            List<(double Parameter, int VertexIndex)> splitPoints)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentNullException.ThrowIfNull(splitPoints);

            BrepEdge edge = brep.Edges[edgeIndex];
            double edgeTolerance = edge.Tolerance;

            // 创建初始PaveBlock：覆盖整条边的参数域
            BrepPaveBlockSet paveSet = new(edgeIndex);
            BrepPave startPave = new(edge.Domain.T0, edge.StartVertex, edgeTolerance);
            BrepPave endPave = new(edge.Domain.T1, edge.EndVertex, edgeTolerance);
            paveSet.Blocks.Add(new BrepPaveBlock(edgeIndex, startPave, endPave));

            // 按参数值排序分割点，确保有序插入
            var sortedPoints = splitPoints
                .OrderBy(p => p.Parameter)
                .ToList();

            // 逐个添加分割点，自动分割区间
            foreach (var (parameter, vertexIndex) in sortedPoints)
            {
                BrepPave pave = new(parameter, vertexIndex, edgeTolerance);
                paveSet.AddPave(pave);
            }

            return paveSet;
        }

        /// <summary>
        /// 批量填充所有边的PaveBlock集合
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="edgeSplitPoints">各边的分割点字典（边索引 → 分割点列表）</param>
        /// <returns>各边的PaveBlock集合字典（边索引 → PaveBlockSet）</returns>
        public static Dictionary<int, BrepPaveBlockSet> FillAllEdges(
            Brep brep,
            Dictionary<int, List<(double Parameter, int VertexIndex)>> edgeSplitPoints)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentNullException.ThrowIfNull(edgeSplitPoints);

            Dictionary<int, BrepPaveBlockSet> result = [];

            foreach (var kvp in edgeSplitPoints)
            {
                int edgeIndex = kvp.Key;
                List<(double Parameter, int VertexIndex)> splitPoints = kvp.Value;

                BrepPaveBlockSet paveSet = FillEdge(brep, edgeIndex, splitPoints);
                result[edgeIndex] = paveSet;
            }

            return result;
        }
    }
}
