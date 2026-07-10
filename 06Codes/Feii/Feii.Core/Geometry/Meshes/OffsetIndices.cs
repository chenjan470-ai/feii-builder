namespace Feii.Core.Geometry.Meshes
{
    public class OffsetIndices
    {
        private int[] _offsets;
        private int[] _data;
        private int _count;

        public int Count => _count;
        public int DataCount => _data?.Length ?? 0;

        public OffsetIndices()
        {
            _offsets = Array.Empty<int>();
            _data = Array.Empty<int>();
            _count = 0;
        }

        public OffsetIndices(int[] offsets, int[] data)
        {
            _offsets = offsets ?? Array.Empty<int>();
            _data = data ?? Array.Empty<int>();
            _count = _offsets.Length > 0 ? _offsets.Length - 1 : 0;
        }

        public static OffsetIndices FromLists(IReadOnlyList<IReadOnlyList<int>> lists)
        {
            if (lists == null || lists.Count == 0)
                return new OffsetIndices();

            int totalCount = 0;
            foreach (var list in lists)
                totalCount += list?.Count ?? 0;

            var offsets = new int[lists.Count + 1];
            var data = new int[totalCount];

            int offset = 0;
            for (int i = 0; i < lists.Count; i++)
            {
                offsets[i] = offset;
                var list = lists[i];
                if (list != null)
                {
                    for (int j = 0; j < list.Count; j++)
                        data[offset + j] = list[j];
                    offset += list.Count;
                }
            }
            offsets[lists.Count] = offset;

            return new OffsetIndices(offsets, data);
        }

        public static OffsetIndices FromDictionary(int elementCount, Dictionary<long, List<int>> dict, Func<long, int> keyToIndex)
        {
            var lists = new List<int>[elementCount];
            for (int i = 0; i < elementCount; i++)
                lists[i] = new List<int>();

            foreach (var kvp in dict)
            {
                int idx = keyToIndex(kvp.Key);
                if (idx >= 0 && idx < elementCount)
                    lists[idx] = kvp.Value;
            }

            return FromLists(lists);
        }

        public ReadOnlySpan<int> this[int index]
        {
            get
            {
                if (index < 0 || index >= _count)
                    return ReadOnlySpan<int>.Empty;

                int start = _offsets[index];
                int end = _offsets[index + 1];
                return _data.AsSpan(start, end - start);
            }
        }

        public int GetCount(int index)
        {
            if (index < 0 || index >= _count)
                return 0;
            return _offsets[index + 1] - _offsets[index];
        }

        public int GetElement(int index, int subIndex)
        {
            if (index < 0 || index >= _count)
                return -1;

            int start = _offsets[index];
            int end = _offsets[index + 1];
            int actualIndex = start + subIndex;

            if (actualIndex >= end)
                return -1;

            return _data[actualIndex];
        }

        public IEnumerable<int> GetAllElements(int index)
        {
            if (index < 0 || index >= _count)
                yield break;

            int start = _offsets[index];
            int end = _offsets[index + 1];

            for (int i = start; i < end; i++)
                yield return _data[i];
        }

        public void Clear()
        {
            _offsets = Array.Empty<int>();
            _data = Array.Empty<int>();
            _count = 0;
        }

        public bool IsEmpty => _count == 0 || _data.Length == 0;

        public int TotalSize => _offsets.Length * sizeof(int) + _data.Length * sizeof(int);
    }
}
