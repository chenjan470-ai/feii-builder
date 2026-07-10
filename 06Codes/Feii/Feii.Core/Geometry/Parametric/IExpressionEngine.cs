using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Parametric
{
    /// <summary>
    /// 表达式求值引擎接口
    /// </summary>
    public interface IExpressionEngine
    {
        /// <summary>求值表达式</summary>
        Result<double> Evaluate(string expression, IReadOnlyDictionary<string, double> variables);
        /// <summary>验证表达式语法</summary>
        bool Validate(string expression);
        /// <summary>提取表达式中的变量名</summary>
        IReadOnlyList<string> ExtractVariables(string expression);
    }
}
