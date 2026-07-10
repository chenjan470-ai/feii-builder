namespace Feii.Core.Geometry.Parametric
{
    public class NumberExpression : Expression
    {
        public double Value { get; }

        public NumberExpression(double value, string? ownerObjectName = null)
            : base(ownerObjectName)
        {
            Value = value;
        }

        public override int Priority => 0;

        public override Expression Eval() => new NumberExpression(Value, OwnerObjectName);

        public override Expression Simplify() => new NumberExpression(Value, OwnerObjectName);

        public override Expression Copy() => new NumberExpression(Value, OwnerObjectName) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0)
        {
            if (double.IsNaN(Value)) return "NaN";
            if (double.IsPositiveInfinity(Value)) return "Inf";
            if (double.IsNegativeInfinity(Value)) return "-Inf";
            return Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        public override bool IsTouched() => false;

        public override IEnumerable<Expression> GetChildren() => Array.Empty<Expression>();

        protected override bool IsSameCore(Expression other)
        {
            return other is NumberExpression n && Value.Equals(n.Value);
        }
    }

    public class StringExpression : Expression
    {
        public string Value { get; }

        public StringExpression(string value, string? ownerObjectName = null)
            : base(ownerObjectName)
        {
            Value = value ?? throw new ArgumentNullException(nameof(value));
        }

        public override int Priority => 0;

        public override Expression Eval() => new StringExpression(Value, OwnerObjectName);

        public override Expression Simplify() => new StringExpression(Value, OwnerObjectName);

        public override Expression Copy() => new StringExpression(Value, OwnerObjectName) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0) => $"<<{Value}>>";

        public override bool IsTouched() => false;

        public override IEnumerable<Expression> GetChildren() => Array.Empty<Expression>();

        protected override bool IsSameCore(Expression other)
        {
            return other is StringExpression s && Value == s.Value;
        }
    }

    public class BooleanExpression : Expression
    {
        public bool Value { get; }

        public BooleanExpression(bool value, string? ownerObjectName = null)
            : base(ownerObjectName)
        {
            Value = value;
        }

        public override int Priority => 0;

        public override Expression Eval() => new BooleanExpression(Value, OwnerObjectName);

        public override Expression Simplify() => new BooleanExpression(Value, OwnerObjectName);

        public override Expression Copy() => new BooleanExpression(Value, OwnerObjectName) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0) => Value ? "True" : "False";

        public override bool IsTouched() => false;

        public override IEnumerable<Expression> GetChildren() => Array.Empty<Expression>();

        protected override bool IsSameCore(Expression other)
        {
            return other is BooleanExpression b && Value == b.Value;
        }
    }

    public class IdentifierExpression : Expression
    {
        public ObjectIdentifier Identifier { get; set; }
        public bool IsHidden { get; }

        private readonly Func<ObjectIdentifier, object?>? _resolver;

        public IdentifierExpression(ObjectIdentifier identifier, bool isHidden = false, string? ownerObjectName = null, Func<ObjectIdentifier, object?>? resolver = null)
            : base(ownerObjectName)
        {
            Identifier = identifier;
            IsHidden = isHidden;
            _resolver = resolver;
        }

        public override int Priority => 0;

        public override Expression Eval()
        {
            var value = _resolver?.Invoke(Identifier);
            return value switch
            {
                double d => new NumberExpression(d, OwnerObjectName),
                int i => new NumberExpression(i, OwnerObjectName),
                float f => new NumberExpression(f, OwnerObjectName),
                string s => new StringExpression(s, OwnerObjectName),
                bool b => new BooleanExpression(b, OwnerObjectName),
                _ => new NumberExpression(0, OwnerObjectName)
            };
        }

        public override Expression Simplify()
        {
            if (_resolver != null)
            {
                var value = _resolver(Identifier);
                if (value is double d) return new NumberExpression(d, OwnerObjectName);
                if (value is int i) return new NumberExpression(i, OwnerObjectName);
                if (value is string s) return new StringExpression(s, OwnerObjectName);
                if (value is bool b) return new BooleanExpression(b, OwnerObjectName);
            }
            return Copy();
        }

        public override Expression Copy() => new IdentifierExpression(Identifier, IsHidden, OwnerObjectName, _resolver) { Comment = Comment };

        public override string ToString(bool persistent, bool checkPriority = false, int indent = 0) => Identifier.ToString(persistent);

        public override bool IsTouched() => false;

        public override IEnumerable<Expression> GetChildren() => Array.Empty<Expression>();

        public override void GetDeps(ExpressionDeps deps, DependencyOption option = DependencyOption.Normal)
        {
            if (option == DependencyOption.Normal && !IsHidden)
                deps.AddDependency(Identifier.ObjectName, Identifier.PropertyName, Identifier);
            else if (option == DependencyOption.Hidden && IsHidden)
                deps.AddDependency(Identifier.ObjectName, Identifier.PropertyName, Identifier);
            else if (option == DependencyOption.All)
                deps.AddDependency(Identifier.ObjectName, Identifier.PropertyName, Identifier);
        }

        internal override void CollectIdentifiers(Dictionary<ObjectIdentifier, bool> ids)
        {
            ids[Identifier] = IsHidden;
        }

        protected override bool IsSameCore(Expression other)
        {
            return other is IdentifierExpression i && Identifier == i.Identifier && IsHidden == i.IsHidden;
        }
    }
}
