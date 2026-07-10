namespace Feii.Core.Geometry.Parametric
{
    public readonly struct ObjectIdentifier : IEquatable<ObjectIdentifier>
    {
        public string DocumentName { get; }
        public string ObjectName { get; }
        public string PropertyName { get; }
        public string? SubPropertyName { get; }

        public ObjectIdentifier(string documentName, string objectName, string propertyName, string? subPropertyName = null)
        {
            DocumentName = documentName ?? string.Empty;
            ObjectName = objectName ?? throw new ArgumentNullException(nameof(objectName));
            PropertyName = propertyName ?? throw new ArgumentNullException(nameof(propertyName));
            SubPropertyName = subPropertyName;
        }

        public static ObjectIdentifier Local(string objectName, string propertyName, string? subPropertyName = null)
        {
            return new ObjectIdentifier(string.Empty, objectName, propertyName, subPropertyName);
        }

        public bool IsLocal => string.IsNullOrEmpty(DocumentName);

        public string ToString(bool persistent = false)
        {
            var sb = new System.Text.StringBuilder();
            if (!IsLocal)
            {
                sb.Append(persistent ? DocumentName : DocumentName);
                sb.Append('#');
            }
            sb.Append(ObjectName);
            sb.Append('.');
            sb.Append(PropertyName);
            if (SubPropertyName != null)
            {
                sb.Append('.');
                sb.Append(SubPropertyName);
            }
            return sb.ToString();
        }

        public override string ToString() => ToString(false);

        public bool Equals(ObjectIdentifier other)
        {
            return DocumentName == other.DocumentName
                && ObjectName == other.ObjectName
                && PropertyName == other.PropertyName
                && SubPropertyName == other.SubPropertyName;
        }

        public override bool Equals(object? obj) => obj is ObjectIdentifier other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(DocumentName, ObjectName, PropertyName, SubPropertyName);

        public static bool operator ==(ObjectIdentifier left, ObjectIdentifier right) => left.Equals(right);

        public static bool operator !=(ObjectIdentifier left, ObjectIdentifier right) => !left.Equals(right);

        public static ObjectIdentifier Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Identifier cannot be empty", nameof(text));

            var span = text.AsSpan();
            string? docName = null;
            string objName;
            string propName;
            string? subPropName = null;

            var hashIdx = span.IndexOf('#');
            if (hashIdx >= 0)
            {
                docName = span[..hashIdx].ToString();
                span = span[(hashIdx + 1)..];
            }

            var dotIdx = span.IndexOf('.');
            if (dotIdx < 0)
                throw new FormatException($"Invalid object identifier format: {text}");

            objName = span[..dotIdx].ToString();
            span = span[(dotIdx + 1)..];

            var subDotIdx = span.IndexOf('.');
            if (subDotIdx >= 0)
            {
                propName = span[..subDotIdx].ToString();
                subPropName = span[(subDotIdx + 1)..].ToString();
            }
            else
            {
                propName = span.ToString();
            }

            return new ObjectIdentifier(docName ?? string.Empty, objName, propName, subPropName);
        }
    }
}
