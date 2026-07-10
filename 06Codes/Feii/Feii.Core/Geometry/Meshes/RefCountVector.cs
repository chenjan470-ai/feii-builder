namespace Feii.Core.Geometry.Meshes
{
    public class RefCountVector
    {
        private short[] _refCounts;
        private int _count;
        private int _freeCount;
        private int _freeList;
        private int _capacity;

        public int Count => _count;
        public int Capacity => _capacity;
        public int FreeCount => _freeCount;

        public RefCountVector(int initialCapacity = 8)
        {
            _capacity = initialCapacity;
            _refCounts = new short[_capacity];
            _count = 0;
            _freeCount = 0;
            _freeList = -1;
        }

        public bool IsValid(int index)
        {
            return index >= 0 && index < _count && _refCounts[index] > 0;
        }

        public bool IsFree(int index)
        {
            return index >= 0 && index < _count && _refCounts[index] == 0;
        }

        public int Allocate()
        {
            if (_freeCount > 0)
            {
                int index = _freeList;
                _freeList = DecodeFreeIndex(_refCounts[index]);
                _refCounts[index] = 1;
                _freeCount--;
                return index;
            }

            if (_count >= _capacity)
                Grow();

            int result = _count;
            _refCounts[result] = 1;
            _count++;
            return result;
        }

        public bool Free(int index)
        {
            if (!IsValid(index)) return false;

            _refCounts[index] = EncodeFreeIndex(_freeList);
            _freeList = index;
            _freeCount++;
            return true;
        }

        public void Increment(int index)
        {
            if (IsValid(index))
                _refCounts[index]++;
        }

        public bool Decrement(int index)
        {
            if (!IsValid(index)) return false;

            _refCounts[index]--;
            if (_refCounts[index] == 0)
            {
                _refCounts[index] = EncodeFreeIndex(_freeList);
                _freeList = index;
                _freeCount++;
            }
            return true;
        }

        public short GetRefCount(int index)
        {
            if (index < 0 || index >= _count) return 0;
            return _refCounts[index] > 0 ? _refCounts[index] : (short)0;
        }

        public void SetRefCount(int index, short count)
        {
            if (index < 0 || index >= _capacity) return;
            _refCounts[index] = count > 0 ? count : EncodeFreeIndex(_freeList);
        }

        public IEnumerable<int> ValidIndices
        {
            get
            {
                for (int i = 0; i < _count; i++)
                {
                    if (_refCounts[i] > 0)
                        yield return i;
                }
            }
        }

        public int[] ToValidIndexArray()
        {
            var result = new List<int>();
            for (int i = 0; i < _count; i++)
            {
                if (_refCounts[i] > 0)
                    result.Add(i);
            }
            return result.ToArray();
        }

        public int MapToDenseIndex(int sparseIndex)
        {
            int dense = 0;
            for (int i = 0; i < sparseIndex; i++)
            {
                if (_refCounts[i] > 0)
                    dense++;
            }
            return dense;
        }

        public int MapToSparseIndex(int denseIndex)
        {
            int count = 0;
            for (int i = 0; i < _count; i++)
            {
                if (_refCounts[i] > 0)
                {
                    if (count == denseIndex)
                        return i;
                    count++;
                }
            }
            return -1;
        }

        public void Compact()
        {
            int writeIdx = 0;
            for (int readIdx = 0; readIdx < _count; readIdx++)
            {
                if (_refCounts[readIdx] > 0)
                {
                    if (writeIdx != readIdx)
                        _refCounts[writeIdx] = _refCounts[readIdx];
                    writeIdx++;
                }
            }

            for (int i = writeIdx; i < _count; i++)
                _refCounts[i] = 0;

            _count = writeIdx;
            _freeCount = 0;
            _freeList = -1;
        }

        public void Clear()
        {
            Array.Clear(_refCounts, 0, _count);
            _count = 0;
            _freeCount = 0;
            _freeList = -1;
        }

        public void Resize(int newCapacity)
        {
            if (newCapacity <= _capacity) return;

            Array.Resize(ref _refCounts, newCapacity);
            _capacity = newCapacity;
        }

        private void Grow()
        {
            int newCapacity = _capacity * 2;
            if (newCapacity < 8) newCapacity = 8;
            Resize(newCapacity);
        }

        private static short EncodeFreeIndex(int nextFree)
        {
            return (short)(-(nextFree + 2));
        }

        private static int DecodeFreeIndex(short encoded)
        {
            return -encoded - 2;
        }

        public int this[int index]
        {
            get => GetRefCount(index);
            set => SetRefCount(index, (short)value);
        }
    }
}
