namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 面分类枚举
    /// 定义在Advanced命名空间，用于布尔运算中的面位置判断
    /// </summary>
    public enum FaceClassification
    {
        Inside,
        Outside,
        Same,
        /// <summary>面在参考Brep的边界上（部分采样点在内、部分在外）</summary>
        OnBoundary,
        Uncertain,
        Degenerate
    }

    /// <summary>
    /// 分类结果类
    /// 包含分类类型、置信度和投票详情
    /// </summary>
    public class ClassificationResult
    {
        public FaceClassification Classification;
        public double Confidence;
        public List<(FaceClassification Vote, double Weight, string Strategy)> Votes = new();

        public ClassificationResult(FaceClassification cls, double confidence = 1.0)
        {
            Classification = cls;
            Confidence = confidence;
        }
    }
}