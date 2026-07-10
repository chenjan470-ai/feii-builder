namespace Feii.Core.Geometry.Parametric
{
    public abstract class Expression
    {
        public string? OwnerObjectName { get; }
        public string Comment { get; set; } = string.Empty;

        protected Expression(string? ownerObjectName = null)
        {
            OwnerObjectName = ownerObjectName;
        }

        public abstract Expression Eval();
        public abstract Expression Simplify();
        public abstract Expression Copy();
        public abstract string ToString(bool persistent, bool checkPriority = false, int indent = 0);
        public abstract bool IsTouched();
        public abstract int Priority { get; }

        public abstract IEnumerable<Expression> GetChildren();

        public void Visit(ExpressionVisitor visitor)
        {
            visitor.Visit(this);
            foreach (var child in GetChildren())
                child.Visit(visitor);
        }

        public virtual void GetDeps(ExpressionDeps deps, DependencyOption option = DependencyOption.Normal) { }

        public virtual Dictionary<ObjectIdentifier, bool> GetIdentifiers()
        {
            var ids = new Dictionary<ObjectIdentifier, bool>();
            CollectIdentifiers(ids);
            return ids;
        }

        internal virtual void CollectIdentifiers(Dictionary<ObjectIdentifier, bool> ids) { }

        public override string ToString() => ToString(false);

        public static Expression Parse(string? ownerObjectName, string buffer)
        {
            return ExpressionParser.Parse(ownerObjectName, buffer);
        }

        public bool IsSame(Expression other, bool checkComment = true)
        {
            if (GetType() != other.GetType()) return false;
            if (checkComment && Comment != other.Comment) return false;
            return IsSameCore(other);
        }

        protected abstract bool IsSameCore(Expression other);
    }
}
