using System.Globalization;
using System.Text;

namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 驱动器表达式
    /// 对标 Blender 驱动器表达式求值
    /// 支持基本算术运算、数学函数和变量替换
    /// </summary>
    public class DriverExpression
    {
        /// <summary>表达式字符串</summary>
        public string Expression { get; set; } = string.Empty;

        /// <summary>
        /// 在给定变量字典下求值
        /// 使用递归下降解析器实现表达式求值
        /// </summary>
        /// <param name="variables">变量名到值的映射</param>
        /// <returns>求值结果</returns>
        public double Evaluate(IReadOnlyDictionary<string, double> variables)
        {
            if (string.IsNullOrWhiteSpace(Expression))
                return 0.0;

            try
            {
                var parser = new ExpressionParser(Expression, variables);
                return parser.Parse();
            }
            catch
            {
                return 0.0;
            }
        }
    }

    /// <summary>
    /// 递归下降表达式解析器
    /// 支持 +, -, *, /, ^, () 括号, 数学函数, 变量, 常量
    /// </summary>
    internal sealed class ExpressionParser
    {
        private readonly string _expr;
        private readonly IReadOnlyDictionary<string, double> _variables;
        private int _pos;

        private static readonly HashSet<string> MathFunctions =
        [
            "sin", "cos", "tan", "asin", "acos", "atan",
            "sqrt", "abs", "floor", "ceil", "round",
            "log", "ln", "exp", "min", "max"
        ];

        public ExpressionParser(string expr, IReadOnlyDictionary<string, double> variables)
        {
            _expr = expr.Trim();
            _variables = variables;
            _pos = 0;
        }

        public double Parse()
        {
            double result = ParseAddSub();
            SkipWhitespace();
            if (_pos < _expr.Length)
                throw new FormatException($"表达式解析错误：位置 {_pos} 处有未识别的字符");
            return result;
        }

        private double ParseAddSub()
        {
            double left = ParseMulDiv();
            while (true)
            {
                SkipWhitespace();
                if (_pos >= _expr.Length) break;
                char op = _expr[_pos];
                if (op != '+' && op != '-') break;
                _pos++;
                double right = ParseMulDiv();
                left = op == '+' ? left + right : left - right;
            }
            return left;
        }

        private double ParseMulDiv()
        {
            double left = ParsePower();
            while (true)
            {
                SkipWhitespace();
                if (_pos >= _expr.Length) break;
                char op = _expr[_pos];
                if (op != '*' && op != '/') break;
                _pos++;
                double right = ParsePower();
                if (op == '*')
                    left *= right;
                else
                {
                    if (Math.Abs(right) < 1e-15)
                        throw new DivideByZeroException("表达式求值错误：除以零");
                    left /= right;
                }
            }
            return left;
        }

        private double ParsePower()
        {
            double left = ParseUnary();
            SkipWhitespace();
            if (_pos < _expr.Length && _expr[_pos] == '^')
            {
                _pos++;
                double right = ParsePower(); // 右结合
                return Math.Pow(left, right);
            }
            return left;
        }

        private double ParseUnary()
        {
            SkipWhitespace();
            if (_pos < _expr.Length)
            {
                if (_expr[_pos] == '-')
                {
                    _pos++;
                    return -ParseUnary();
                }
                if (_expr[_pos] == '+')
                {
                    _pos++;
                    return ParseUnary();
                }
            }
            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            SkipWhitespace();

            if (_pos >= _expr.Length)
                throw new FormatException("表达式解析错误：意外的结尾");

            // 括号
            if (_expr[_pos] == '(')
            {
                _pos++;
                double result = ParseAddSub();
                SkipWhitespace();
                if (_pos >= _expr.Length || _expr[_pos] != ')')
                    throw new FormatException("表达式解析错误：缺少右括号");
                _pos++;
                return result;
            }

            // 数字
            if (char.IsDigit(_expr[_pos]) || _expr[_pos] == '.')
            {
                return ParseNumber();
            }

            // 标识符（变量、函数、常量）
            if (char.IsLetter(_expr[_pos]) || _expr[_pos] == '_')
            {
                return ParseIdentifier();
            }

            throw new FormatException($"表达式解析错误：位置 {_pos} 处有未识别的字符 '{_expr[_pos]}'");
        }

        private double ParseNumber()
        {
            var sb = new StringBuilder();
            while (_pos < _expr.Length && (char.IsDigit(_expr[_pos]) || _expr[_pos] == '.' || _expr[_pos] == 'e' || _expr[_pos] == 'E' || (_pos > 0 && (_expr[_pos] == '+' || _expr[_pos] == '-') && (_expr[_pos - 1] == 'e' || _expr[_pos - 1] == 'E'))))
            {
                sb.Append(_expr[_pos]);
                _pos++;
            }
            return double.Parse(sb.ToString(), CultureInfo.InvariantCulture);
        }

        private double ParseIdentifier()
        {
            var sb = new StringBuilder();
            while (_pos < _expr.Length && (char.IsLetterOrDigit(_expr[_pos]) || _expr[_pos] == '_'))
            {
                sb.Append(_expr[_pos]);
                _pos++;
            }
            string name = sb.ToString();

            // 常量
            if (name.Equals("PI", StringComparison.OrdinalIgnoreCase))
                return Math.PI;
            if (name.Equals("E", StringComparison.OrdinalIgnoreCase) && !name.Equals("exp", StringComparison.OrdinalIgnoreCase))
                return Math.E;
            if (name.Equals("True", StringComparison.OrdinalIgnoreCase))
                return 1.0;
            if (name.Equals("False", StringComparison.OrdinalIgnoreCase))
                return 0.0;

            // 数学函数
            if (MathFunctions.Contains(name.ToLowerInvariant()))
            {
                SkipWhitespace();
                if (_pos >= _expr.Length || _expr[_pos] != '(')
                    throw new FormatException($"表达式解析错误：函数 '{name}' 后缺少括号");
                _pos++; // 跳过 '('

                if (name.Equals("min", StringComparison.OrdinalIgnoreCase) || name.Equals("max", StringComparison.OrdinalIgnoreCase))
                {
                    double first = ParseAddSub();
                    SkipWhitespace();
                    if (_pos >= _expr.Length || _expr[_pos] != ',')
                        throw new FormatException($"表达式解析错误：函数 '{name}' 需要两个参数");
                    _pos++; // 跳过 ','
                    double second = ParseAddSub();
                    SkipWhitespace();
                    if (_pos >= _expr.Length || _expr[_pos] != ')')
                        throw new FormatException("表达式解析错误：缺少右括号");
                    _pos++;
                    return name.Equals("min", StringComparison.OrdinalIgnoreCase) ? Math.Min(first, second) : Math.Max(first, second);
                }

                double arg = ParseAddSub();
                SkipWhitespace();
                if (_pos >= _expr.Length || _expr[_pos] != ')')
                    throw new FormatException("表达式解析错误：缺少右括号");
                _pos++;

                return name.ToLowerInvariant() switch
                {
                    "sin" => Math.Sin(arg),
                    "cos" => Math.Cos(arg),
                    "tan" => Math.Tan(arg),
                    "asin" => Math.Asin(arg),
                    "acos" => Math.Acos(arg),
                    "atan" => Math.Atan(arg),
                    "sqrt" => Math.Sqrt(arg),
                    "abs" => Math.Abs(arg),
                    "floor" => Math.Floor(arg),
                    "ceil" => Math.Ceiling(arg),
                    "round" => Math.Round(arg),
                    "log" or "ln" => Math.Log(arg),
                    "exp" => Math.Exp(arg),
                    _ => throw new FormatException($"未知的数学函数: {name}")
                };
            }

            // 变量
            if (_variables.TryGetValue(name, out double value))
                return value;

            throw new FormatException($"未定义的变量: {name}");
        }

        private void SkipWhitespace()
        {
            while (_pos < _expr.Length && char.IsWhiteSpace(_expr[_pos]))
                _pos++;
        }
    }
}
