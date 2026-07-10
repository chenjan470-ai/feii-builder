namespace Feii.Core.Geometry.Parametric
{
    public abstract class ExpressionVisitor
    {
        public abstract void Visit(Expression expression);

        public virtual void AboutToChange() { }

        public virtual int Changed() => 0;

        public virtual void Reset() { }

        public void VisitChildren(Expression expression)
        {
            foreach (var child in expression.GetChildren())
            {
                child.Visit(this);
            }
        }
    }

    public class ExpressionModifier : ExpressionVisitor
    {
        private int _changed;

        public override void Visit(Expression expression) { }

        public override void AboutToChange()
        {
            _changed++;
        }

        public override int Changed() => _changed;

        public override void Reset()
        {
            _changed = 0;
        }
    }

    public class ExpressionDependencyCollector : ExpressionVisitor
    {
        private readonly Dictionary<ObjectIdentifier, bool> _identifiers = new();

        public IReadOnlyDictionary<ObjectIdentifier, bool> Identifiers => _identifiers;

        public override void Visit(Expression expression)
        {
            if (expression is IdentifierExpression identifier)
            {
                _identifiers[identifier.Identifier] = identifier.IsHidden;
            }

            VisitChildren(expression);
        }
    }

    public class ExpressionRenamer : ExpressionVisitor
    {
        private readonly Dictionary<ObjectIdentifier, ObjectIdentifier> _renames;
        private int _changed;

        public ExpressionRenamer(Dictionary<ObjectIdentifier, ObjectIdentifier> renames)
        {
            _renames = renames ?? throw new ArgumentNullException(nameof(renames));
        }

        public override void Visit(Expression expression)
        {
            if (expression is IdentifierExpression identifier)
            {
                if (_renames.TryGetValue(identifier.Identifier, out var newId))
                {
                    identifier.Identifier = newId;
                    _changed++;
                    AboutToChange();
                }
            }

            VisitChildren(expression);
        }

        public override int Changed() => _changed;

        public override void Reset() { _changed = 0; }
    }
}
