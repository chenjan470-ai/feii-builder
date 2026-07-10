namespace Feii.Core.Geometry.Parametric
{
    public class UnaryExpression : Expression
    {
        public enum UnaryOp
        {
            Negate,
            Not,
            Positive
        }

        public UnaryOp Operator { get; }
        public Expression Operand { get; }

        public UnaryExpression(UnaryOp op, Expression operand, string? ownerObjectName = null)
            : base(ownerObjectName)
        {
            Operator = op;
            Operand = operand ?? throw new ArgumentNullException(nameof(operand));
        }

        public override int Priority => 3;

        public override Expression Eval()
        {
            var operandVal = Operand.Eval();
            return Operator switch
            {
                UnaryOp.Negate when operandVal is NumberExpression n => new NumberExpression(-n.Value, OwnerObjectName),
                UnaryOp.Positive when operandVal is NumberExpression n => new NumberExpression(n.Value, OwnerObjectName),
                UnaryOp.Not when operandVal is BooleanExpression b => new BooleanExpression(!b.Value, OwnerObjectName),
                _ => new UnaryExpression(Operator, operandVal, OwnerObjectName)
            };
        }

        public override Expression Simplify()
        {
            var simplified = Operand.Simplify();
            if (simplified is NumberExpression n)
            {
                return Operator switch
                {
                    UnaryOp.Negate => new NumberExpression(-n.Value, OwnerObjectName),
                    UnaryOp.Positive => new NumberExpression(n.Value, OwnerObjectName),
                    _ => new UnaryExpression(Operator, simplified, OwnerObjectName)
                };
            }
            if (simplified is BooleanExpression b && Operator == UnaryOp.Not)
                return new BooleanExpression(!b.Value, OwnerObjectName);
            return new UnaryExpression(Operator, simplified, OwnerObjectName);
        }

        public override Expression Copy() => new UnaryExpression(Operator, Operand.Copy(), OwnerObjectName) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0)
        {
            var opStr = Operator switch
            {
                UnaryOp.Negate => "-",
                UnaryOp.Not => "not ",
                UnaryOp.Positive => "+",
                _ => "?"
            };
            var operandStr = Operand.ToString(persistent, true);
            if (checkPriority && Operand.Priority > Priority)
                operandStr = $"({operandStr})";
            return $"{opStr}{operandStr}";
        }

        public override bool IsTouched() => Operand.IsTouched();

        public override IEnumerable<Expression> GetChildren() => new[] { Operand };

        public override void GetDeps(ExpressionDeps deps, DependencyOption option = DependencyOption.Normal)
        {
            Operand.GetDeps(deps, option);
        }

        internal override void CollectIdentifiers(Dictionary<ObjectIdentifier, bool> ids)
        {
            Operand.CollectIdentifiers(ids);
        }

        protected override bool IsSameCore(Expression other)
        {
            return other is UnaryExpression u && Operator == u.Operator && Operand.IsSame(u.Operand, false);
        }
    }

    public class BinaryExpression : Expression
    {
        public enum BinaryOp
        {
            Add, Sub, Mul, Div, Mod, Pow,
            Eq, Neq, Lt, Gt, Le, Ge,
            And, Or
        }

        public BinaryOp Operator { get; }
        public Expression Left { get; }
        public Expression Right { get; }

        private static readonly Dictionary<BinaryOp, string> OpSymbols = new()
        {
            { BinaryOp.Add, "+" }, { BinaryOp.Sub, "-" }, { BinaryOp.Mul, "*" },
            { BinaryOp.Div, "/" }, { BinaryOp.Mod, "%" }, { BinaryOp.Pow, "^" },
            { BinaryOp.Eq, "==" }, { BinaryOp.Neq, "!=" }, { BinaryOp.Lt, "<" },
            { BinaryOp.Gt, ">" }, { BinaryOp.Le, "<=" }, { BinaryOp.Ge, ">=" },
            { BinaryOp.And, "and" }, { BinaryOp.Or, "or" }
        };

        private static readonly Dictionary<BinaryOp, int> OpPriorities = new()
        {
            { BinaryOp.Or, 1 }, { BinaryOp.And, 2 },
            { BinaryOp.Eq, 3 }, { BinaryOp.Neq, 3 }, { BinaryOp.Lt, 3 },
            { BinaryOp.Gt, 3 }, { BinaryOp.Le, 3 }, { BinaryOp.Ge, 3 },
            { BinaryOp.Add, 4 }, { BinaryOp.Sub, 4 },
            { BinaryOp.Mul, 5 }, { BinaryOp.Div, 5 }, { BinaryOp.Mod, 5 },
            { BinaryOp.Pow, 6 }
        };

        public BinaryExpression(BinaryOp op, Expression left, Expression right, string? ownerObjectName = null)
            : base(ownerObjectName)
        {
            Operator = op;
            Left = left ?? throw new ArgumentNullException(nameof(left));
            Right = right ?? throw new ArgumentNullException(nameof(right));
        }

        public override int Priority => OpPriorities.GetValueOrDefault(Operator, 0);

        public override Expression Eval()
        {
            var leftVal = Left.Eval();
            var rightVal = Right.Eval();

            if (leftVal is NumberExpression ln && rightVal is NumberExpression rn)
            {
                return Operator switch
                {
                    BinaryOp.Add => new NumberExpression(ln.Value + rn.Value, OwnerObjectName),
                    BinaryOp.Sub => new NumberExpression(ln.Value - rn.Value, OwnerObjectName),
                    BinaryOp.Mul => new NumberExpression(ln.Value * rn.Value, OwnerObjectName),
                    BinaryOp.Div => rn.Value != 0 ? new NumberExpression(ln.Value / rn.Value, OwnerObjectName) : new NumberExpression(double.NaN, OwnerObjectName),
                    BinaryOp.Mod => rn.Value != 0 ? new NumberExpression(ln.Value % rn.Value, OwnerObjectName) : new NumberExpression(double.NaN, OwnerObjectName),
                    BinaryOp.Pow => new NumberExpression(Math.Pow(ln.Value, rn.Value), OwnerObjectName),
                    BinaryOp.Eq => new BooleanExpression(Math.Abs(ln.Value - rn.Value) < double.Epsilon, OwnerObjectName),
                    BinaryOp.Neq => new BooleanExpression(Math.Abs(ln.Value - rn.Value) >= double.Epsilon, OwnerObjectName),
                    BinaryOp.Lt => new BooleanExpression(ln.Value < rn.Value, OwnerObjectName),
                    BinaryOp.Gt => new BooleanExpression(ln.Value > rn.Value, OwnerObjectName),
                    BinaryOp.Le => new BooleanExpression(ln.Value <= rn.Value, OwnerObjectName),
                    BinaryOp.Ge => new BooleanExpression(ln.Value >= rn.Value, OwnerObjectName),
                    _ => new BinaryExpression(Operator, leftVal, rightVal, OwnerObjectName)
                };
            }

            if (leftVal is BooleanExpression lb && rightVal is BooleanExpression rb)
            {
                return Operator switch
                {
                    BinaryOp.And => new BooleanExpression(lb.Value && rb.Value, OwnerObjectName),
                    BinaryOp.Or => new BooleanExpression(lb.Value || rb.Value, OwnerObjectName),
                    BinaryOp.Eq => new BooleanExpression(lb.Value == rb.Value, OwnerObjectName),
                    BinaryOp.Neq => new BooleanExpression(lb.Value != rb.Value, OwnerObjectName),
                    _ => new BinaryExpression(Operator, leftVal, rightVal, OwnerObjectName)
                };
            }

            if (leftVal is StringExpression ls && rightVal is StringExpression rs)
            {
                return Operator switch
                {
                    BinaryOp.Add => new StringExpression(ls.Value + rs.Value, OwnerObjectName),
                    BinaryOp.Eq => new BooleanExpression(ls.Value == rs.Value, OwnerObjectName),
                    BinaryOp.Neq => new BooleanExpression(ls.Value != rs.Value, OwnerObjectName),
                    _ => new BinaryExpression(Operator, leftVal, rightVal, OwnerObjectName)
                };
            }

            return new BinaryExpression(Operator, leftVal, rightVal, OwnerObjectName);
        }

        public override Expression Simplify()
        {
            var leftSimplified = Left.Simplify();
            var rightSimplified = Right.Simplify();

            if (leftSimplified is NumberExpression ln && rightSimplified is NumberExpression rn)
            {
                return Operator switch
                {
                    BinaryOp.Add => new NumberExpression(ln.Value + rn.Value, OwnerObjectName),
                    BinaryOp.Sub => new NumberExpression(ln.Value - rn.Value, OwnerObjectName),
                    BinaryOp.Mul => new NumberExpression(ln.Value * rn.Value, OwnerObjectName),
                    BinaryOp.Div => rn.Value != 0 ? new NumberExpression(ln.Value / rn.Value, OwnerObjectName) : new NumberExpression(double.NaN, OwnerObjectName),
                    BinaryOp.Mod => rn.Value != 0 ? new NumberExpression(ln.Value % rn.Value, OwnerObjectName) : new NumberExpression(double.NaN, OwnerObjectName),
                    BinaryOp.Pow => new NumberExpression(Math.Pow(ln.Value, rn.Value), OwnerObjectName),
                    _ => new BinaryExpression(Operator, leftSimplified, rightSimplified, OwnerObjectName)
                };
            }

            if (leftSimplified is NumberExpression zeroL && zeroL.Value == 0)
            {
                if (Operator == BinaryOp.Add) return rightSimplified;
                if (Operator == BinaryOp.Mul) return new NumberExpression(0, OwnerObjectName);
            }

            if (rightSimplified is NumberExpression zeroR && zeroR.Value == 0)
            {
                if (Operator == BinaryOp.Add) return leftSimplified;
                if (Operator == BinaryOp.Sub) return leftSimplified;
            }

            if (rightSimplified is NumberExpression oneR && oneR.Value == 1)
            {
                if (Operator == BinaryOp.Mul) return leftSimplified;
                if (Operator == BinaryOp.Div) return leftSimplified;
            }

            if (leftSimplified is NumberExpression oneL && oneL.Value == 1 && Operator == BinaryOp.Mul)
                return rightSimplified;

            if (leftSimplified is BooleanExpression lb && rightSimplified is BooleanExpression rb)
            {
                return Operator switch
                {
                    BinaryOp.And => new BooleanExpression(lb.Value && rb.Value, OwnerObjectName),
                    BinaryOp.Or => new BooleanExpression(lb.Value || rb.Value, OwnerObjectName),
                    _ => new BinaryExpression(Operator, leftSimplified, rightSimplified, OwnerObjectName)
                };
            }

            return new BinaryExpression(Operator, leftSimplified, rightSimplified, OwnerObjectName);
        }

        public override Expression Copy() => new BinaryExpression(Operator, Left.Copy(), Right.Copy(), OwnerObjectName) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0)
        {
            var opStr = OpSymbols.GetValueOrDefault(Operator, "?");
            var leftStr = Left.ToString(persistent, true);
            var rightStr = Right.ToString(persistent, true);

            if (checkPriority)
            {
                if (Left.Priority > 0 && Left.Priority < Priority)
                    leftStr = $"({leftStr})";
                if (Right.Priority > 0 && Right.Priority < Priority)
                    rightStr = $"({rightStr})";
                if (Right.Priority == Priority && (Operator == BinaryOp.Sub || Operator == BinaryOp.Div))
                    rightStr = $"({rightStr})";
            }

            return $"{leftStr} {opStr} {rightStr}";
        }

        public override bool IsTouched() => Left.IsTouched() || Right.IsTouched();

        public override IEnumerable<Expression> GetChildren() => new[] { Left, Right };

        public override void GetDeps(ExpressionDeps deps, DependencyOption option = DependencyOption.Normal)
        {
            Left.GetDeps(deps, option);
            Right.GetDeps(deps, option);
        }

        internal override void CollectIdentifiers(Dictionary<ObjectIdentifier, bool> ids)
        {
            Left.CollectIdentifiers(ids);
            Right.CollectIdentifiers(ids);
        }

        protected override bool IsSameCore(Expression other)
        {
            return other is BinaryExpression b
                && Operator == b.Operator
                && Left.IsSame(b.Left, false)
                && Right.IsSame(b.Right, false);
        }
    }

    public class FunctionExpression : Expression
    {
        public string FunctionName { get; }
        public IReadOnlyList<Expression> Arguments { get; }

        private static readonly Dictionary<string, Func<double[], double>> MathFunctions = new()
        {
            { "abs", args => Math.Abs(args[0]) },
            { "acos", args => Math.Acos(args[0]) },
            { "asin", args => Math.Asin(args[0]) },
            { "atan", args => Math.Atan(args[0]) },
            { "atan2", args => Math.Atan2(args[0], args[1]) },
            { "ceil", args => Math.Ceiling(args[0]) },
            { "cos", args => Math.Cos(args[0]) },
            { "exp", args => Math.Exp(args[0]) },
            { "floor", args => Math.Floor(args[0]) },
            { "log", args => args.Length > 1 ? Math.Log(args[0], args[1]) : Math.Log(args[0]) },
            { "log10", args => Math.Log10(args[0]) },
            { "max", args => Math.Max(args[0], args[1]) },
            { "min", args => Math.Min(args[0], args[1]) },
            { "pow", args => Math.Pow(args[0], args[1]) },
            { "round", args => args.Length > 1 ? Math.Round(args[0], (int)args[1]) : Math.Round(args[0]) },
            { "sin", args => Math.Sin(args[0]) },
            { "sqrt", args => Math.Sqrt(args[0]) },
            { "tan", args => Math.Tan(args[0]) },
            { "trunc", args => Math.Truncate(args[0]) },
            { "hypot", args => Math.Sqrt(args[0] * args[0] + args[1] * args[1]) },
            { "copysign", args => Math.CopySign(args[0], args[1]) },
            { "fmod", args => args[1] != 0 ? args[0] % args[1] : double.NaN },
            { "sign", args => Math.Sign(args[0]) },
            { "clamp", args => Math.Clamp(args[0], args[1], args[2]) },
            { "lerp", args => args[0] + (args[1] - args[0]) * args[2] },
            { "deg", args => args[0] * 180.0 / Math.PI },
            { "rad", args => args[0] * Math.PI / 180.0 },
        };

        public FunctionExpression(string functionName, IEnumerable<Expression> arguments, string? ownerObjectName = null)
            : base(ownerObjectName)
        {
            FunctionName = functionName ?? throw new ArgumentNullException(nameof(functionName));
            Arguments = arguments.ToList().AsReadOnly();
        }

        public override int Priority => 0;

        public override Expression Eval()
        {
            var evaluatedArgs = Arguments.Select(a => a.Eval()).ToList();

            if (MathFunctions.TryGetValue(FunctionName.ToLowerInvariant(), out var mathFunc))
            {
                var numericArgs = new List<double>();
                foreach (var arg in evaluatedArgs)
                {
                    if (arg is NumberExpression n)
                        numericArgs.Add(n.Value);
                    else
                        return new FunctionExpression(FunctionName, evaluatedArgs, OwnerObjectName);
                }
                try
                {
                    return new NumberExpression(mathFunc(numericArgs.ToArray()), OwnerObjectName);
                }
                catch
                {
                    return new NumberExpression(double.NaN, OwnerObjectName);
                }
            }

            if (FunctionName.Equals("conditional", StringComparison.OrdinalIgnoreCase) && evaluatedArgs.Count == 3)
            {
                if (evaluatedArgs[0] is BooleanExpression cond)
                    return cond.Value ? evaluatedArgs[1] : evaluatedArgs[2];
            }

            return new FunctionExpression(FunctionName, evaluatedArgs, OwnerObjectName);
        }

        public override Expression Simplify()
        {
            var simplifiedArgs = Arguments.Select(a => a.Simplify()).ToList();

            if (MathFunctions.TryGetValue(FunctionName.ToLowerInvariant(), out var mathFunc))
            {
                var numericArgs = new List<double>();
                foreach (var arg in simplifiedArgs)
                {
                    if (arg is NumberExpression n)
                        numericArgs.Add(n.Value);
                    else
                        return new FunctionExpression(FunctionName, simplifiedArgs, OwnerObjectName);
                }
                try
                {
                    return new NumberExpression(mathFunc(numericArgs.ToArray()), OwnerObjectName);
                }
                catch
                {
                    return new NumberExpression(double.NaN, OwnerObjectName);
                }
            }

            return new FunctionExpression(FunctionName, simplifiedArgs, OwnerObjectName);
        }

        public override Expression Copy() => new FunctionExpression(FunctionName, Arguments.Select(a => a.Copy()), OwnerObjectName) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0)
        {
            var args = string.Join(", ", Arguments.Select(a => a.ToString(persistent)));
            return $"{FunctionName}({args})";
        }

        public override bool IsTouched() => Arguments.Any(a => a.IsTouched());

        public override IEnumerable<Expression> GetChildren() => Arguments;

        public override void GetDeps(ExpressionDeps deps, DependencyOption option = DependencyOption.Normal)
        {
            foreach (var arg in Arguments)
                arg.GetDeps(deps, option);
        }

        internal override void CollectIdentifiers(Dictionary<ObjectIdentifier, bool> ids)
        {
            foreach (var arg in Arguments)
                arg.CollectIdentifiers(ids);
        }

        protected override bool IsSameCore(Expression other)
        {
            return other is FunctionExpression f
                && FunctionName == f.FunctionName
                && Arguments.Count == f.Arguments.Count
                && Arguments.Zip(f.Arguments).All(p => p.First.IsSame(p.Second, false));
        }
    }

    public class ConditionalExpression : Expression
    {
        public Expression Condition { get; }
        public Expression TrueExpr { get; }
        public Expression FalseExpr { get; }

        public ConditionalExpression(Expression condition, Expression trueExpr, Expression falseExpr, string? ownerObjectName = null)
            : base(ownerObjectName)
        {
            Condition = condition ?? throw new ArgumentNullException(nameof(condition));
            TrueExpr = trueExpr ?? throw new ArgumentNullException(nameof(trueExpr));
            FalseExpr = falseExpr ?? throw new ArgumentNullException(nameof(falseExpr));
        }

        public override int Priority => 0;

        public override Expression Eval()
        {
            var cond = Condition.Eval();
            if (cond is BooleanExpression b)
                return (b.Value ? TrueExpr : FalseExpr).Eval();
            return new ConditionalExpression(cond, TrueExpr.Eval(), FalseExpr.Eval(), OwnerObjectName);
        }

        public override Expression Simplify()
        {
            var cond = Condition.Simplify();
            if (cond is BooleanExpression b)
                return (b.Value ? TrueExpr : FalseExpr).Simplify();
            return new ConditionalExpression(cond, TrueExpr.Simplify(), FalseExpr.Simplify(), OwnerObjectName);
        }

        public override Expression Copy() => new ConditionalExpression(Condition.Copy(), TrueExpr.Copy(), FalseExpr.Copy(), OwnerObjectName) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0)
        {
            return $"{Condition.ToString(persistent, true)} ? {TrueExpr.ToString(persistent, true)} : {FalseExpr.ToString(persistent, true)}";
        }

        public override bool IsTouched() => Condition.IsTouched() || TrueExpr.IsTouched() || FalseExpr.IsTouched();

        public override IEnumerable<Expression> GetChildren() => new[] { Condition, TrueExpr, FalseExpr };

        public override void GetDeps(ExpressionDeps deps, DependencyOption option = DependencyOption.Normal)
        {
            Condition.GetDeps(deps, option);
            TrueExpr.GetDeps(deps, option);
            FalseExpr.GetDeps(deps, option);
        }

        internal override void CollectIdentifiers(Dictionary<ObjectIdentifier, bool> ids)
        {
            Condition.CollectIdentifiers(ids);
            TrueExpr.CollectIdentifiers(ids);
            FalseExpr.CollectIdentifiers(ids);
        }

        protected override bool IsSameCore(Expression other)
        {
            return other is ConditionalExpression c
                && Condition.IsSame(c.Condition, false)
                && TrueExpr.IsSame(c.TrueExpr, false)
                && FalseExpr.IsSame(c.FalseExpr, false);
        }
    }
}
