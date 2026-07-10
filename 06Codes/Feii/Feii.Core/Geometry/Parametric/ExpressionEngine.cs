using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Parametric
{
    /// <summary>
    /// 表达式求值引擎实现
    /// 使用递归下降解析器，支持算术运算、数学函数、变量替换和常量
    /// </summary>
    public class ExpressionEngine : IExpressionEngine
    {
        public Result<double> Evaluate(string expression, IReadOnlyDictionary<string, double> variables)
        {
            if (string.IsNullOrWhiteSpace(expression))
                return Result<double>.Failure(ErrorCodes.Geom.InvalidGeometry, "表达式为空");

            try
            {
                var parser = new ParametricExprParser(expression.Trim(), variables);
                double result = parser.Parse();
                return Result<double>.Success(result);
            }
            catch (Exception ex)
            {
                return Result<double>.Failure(ErrorCodes.Geom.InvalidGeometry, $"表达式求值失败: {ex.Message}");
            }
        }

        public bool Validate(string expression)
        {
            if (string.IsNullOrWhiteSpace(expression)) return false;
            try
            {
                var parser = new ParametricExprParser(expression.Trim(), new Dictionary<string, double>());
                parser.Parse();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public IReadOnlyList<string> ExtractVariables(string expression)
        {
            var vars = new List<string>();
            if (string.IsNullOrWhiteSpace(expression)) return vars;

            var knownNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "sin", "cos", "tan", "asin", "acos", "atan",
                "sqrt", "abs", "floor", "ceil", "round",
                "log", "ln", "exp", "min", "max",
                "PI", "E", "True", "False"
            };

            foreach (Match m in Regex.Matches(expression, @"[a-zA-Z_]\w*"))
            {
                if (!knownNames.Contains(m.Value) && !vars.Contains(m.Value))
                    vars.Add(m.Value);
            }
            return vars;
        }
    }

    /// <summary>
    /// 参数化表达式递归下降解析器
    /// 支持 +, -, *, /, ^, () 括号, 数学函数, 变量, 常量(PI, E)
    /// </summary>
    internal sealed class ParametricExprParser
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

        public ParametricExprParser(string expr, IReadOnlyDictionary<string, double> variables)
        {
            _expr = expr;
            _variables = variables;
            _pos = 0;
        }

        public double Parse()
        {
            double result = ParseAddSub();
            SkipWhitespace();
            if (_pos < _expr.Length)
                throw new FormatException($"位置 {_pos} 处有未识别的字符");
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
                        throw new DivideByZeroException("除以零");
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
                double right = ParsePower();
                return Math.Pow(left, right);
            }
            return left;
        }

        private double ParseUnary()
        {
            SkipWhitespace();
            if (_pos < _expr.Length)
            {
                if (_expr[_pos] == '-') { _pos++; return -ParseUnary(); }
                if (_expr[_pos] == '+') { _pos++; return ParseUnary(); }
            }
            return ParsePrimary();
        }

        private double ParsePrimary()
        {
            SkipWhitespace();
            if (_pos >= _expr.Length)
                throw new FormatException("意外的表达式结尾");

            if (_expr[_pos] == '(')
            {
                _pos++;
                double result = ParseAddSub();
                SkipWhitespace();
                if (_pos >= _expr.Length || _expr[_pos] != ')')
                    throw new FormatException("缺少右括号");
                _pos++;
                return result;
            }

            if (char.IsDigit(_expr[_pos]) || _expr[_pos] == '.')
                return ParseNumber();

            if (char.IsLetter(_expr[_pos]) || _expr[_pos] == '_')
                return ParseIdentifier();

            throw new FormatException($"未识别的字符 '{_expr[_pos]}'");
        }

        private double ParseNumber()
        {
            var sb = new StringBuilder();
            while (_pos < _expr.Length && (char.IsDigit(_expr[_pos]) || _expr[_pos] == '.' || _expr[_pos] == 'e' || _expr[_pos] == 'E'))
            {
                sb.Append(_expr[_pos]);
                _pos++;
            }
            // 处理科学计数法中的正负号
            if (_pos < _expr.Length && (_expr[_pos] == '+' || _expr[_pos] == '-') && sb.Length > 0 && (sb[^1] == 'e' || sb[^1] == 'E'))
            {
                sb.Append(_expr[_pos]);
                _pos++;
                while (_pos < _expr.Length && char.IsDigit(_expr[_pos]))
                {
                    sb.Append(_expr[_pos]);
                    _pos++;
                }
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

            if (name.Equals("PI", StringComparison.OrdinalIgnoreCase))
                return Math.PI;
            if (name.Equals("E", StringComparison.OrdinalIgnoreCase) && name.Length == 1)
                return Math.E;

            if (MathFunctions.Contains(name.ToLowerInvariant()))
            {
                SkipWhitespace();
                if (_pos >= _expr.Length || _expr[_pos] != '(')
                    throw new FormatException($"函数 '{name}' 后缺少括号");
                _pos++;

                if (name.Equals("min", StringComparison.OrdinalIgnoreCase) || name.Equals("max", StringComparison.OrdinalIgnoreCase))
                {
                    double first = ParseAddSub();
                    SkipWhitespace();
                    if (_pos >= _expr.Length || _expr[_pos] != ',')
                        throw new FormatException($"函数 '{name}' 需要两个参数");
                    _pos++;
                    double second = ParseAddSub();
                    SkipWhitespace();
                    if (_pos >= _expr.Length || _expr[_pos] != ')')
                        throw new FormatException("缺少右括号");
                    _pos++;
                    return name.Equals("min", StringComparison.OrdinalIgnoreCase) ? Math.Min(first, second) : Math.Max(first, second);
                }

                double arg = ParseAddSub();
                SkipWhitespace();
                if (_pos >= _expr.Length || _expr[_pos] != ')')
                    throw new FormatException("缺少右括号");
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
                    _ => throw new FormatException($"未知函数: {name}")
                };
            }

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
