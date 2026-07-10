namespace Feii.Core.Geometry.Parametric
{
    public class ExpressionDeps
    {
        private readonly Dictionary<string, Dictionary<string, List<ObjectIdentifier>>> _deps = new();

        public void AddDependency(string objectName, string propertyName, ObjectIdentifier identifier)
        {
            if (!_deps.TryGetValue(objectName, out var propMap))
            {
                propMap = new Dictionary<string, List<ObjectIdentifier>>();
                _deps[objectName] = propMap;
            }

            if (!propMap.TryGetValue(propertyName, out var idList))
            {
                idList = new List<ObjectIdentifier>();
                propMap[propertyName] = idList;
            }

            if (!idList.Contains(identifier))
                idList.Add(identifier);
        }

        public void Merge(ExpressionDeps other)
        {
            foreach (var (objName, propMap) in other._deps)
            {
                if (!_deps.TryGetValue(objName, out var existingPropMap))
                {
                    existingPropMap = new Dictionary<string, List<ObjectIdentifier>>();
                    _deps[objName] = existingPropMap;
                }

                foreach (var (propName, idList) in propMap)
                {
                    if (!existingPropMap.TryGetValue(propName, out var existingList))
                    {
                        existingList = new List<ObjectIdentifier>();
                        existingPropMap[propName] = existingList;
                    }

                    foreach (var id in idList)
                    {
                        if (!existingList.Contains(id))
                            existingList.Add(id);
                    }
                }
            }
        }

        public IReadOnlyDictionary<string, Dictionary<string, List<ObjectIdentifier>>> Dependencies => _deps;

        public bool HasDependencies => _deps.Count > 0;

        public IEnumerable<string> GetDependentObjectNames() => _deps.Keys;

        public IEnumerable<ObjectIdentifier> GetAllIdentifiers()
        {
            foreach (var propMap in _deps.Values)
            {
                foreach (var idList in propMap.Values)
                {
                    foreach (var id in idList)
                        yield return id;
                }
            }
        }

        public void Clear() => _deps.Clear();
    }

    public enum DependencyOption
    {
        Normal,
        Hidden,
        All
    }
}
