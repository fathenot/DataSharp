namespace DataProcessor.source.Core.IndexTypes
{

    /// <summary>
    /// this class represents a multi-key used for multi-indexing.
    /// </summary>
    public readonly struct MultiKey : IEquatable<MultiKey>
    {
        private readonly object[] _values;

        public MultiKey(params object[] values)
        {
            _values = values ?? throw new ArgumentNullException(nameof(values));
        }

        public MultiKey(MultiKey other)
        {
            _values = new object[other.Values.Length];
            for (int i = 0; i < other.Values.Length; i++)
            {
                _values[i] = other.Values[i];
            }
        }

        public bool Equals(MultiKey other)
        {
            if (_values.Length != other._values.Length) return false;

            for (int i = 0; i < _values.Length; i++)
            {
                // Kiểm tra giá trị null để tránh NullReferenceException
                if (_values[i] == null && other._values[i] != null || _values[i] != null && !_values[i].Equals(other._values[i]))
                    return false;
            }
            return true;
        }

        public override bool Equals(object? obj)
            => obj is MultiKey other && Equals(other);

        // Cập nhật GetHashCode để xử lý null và đảm bảo tính đồng nhất với Equals
        public override int GetHashCode()
        {
            int hash = 17;
            foreach (var val in _values)
            {
                // Null kiểm tra trước khi gọi GetHashCode
                hash = hash * 31 + (val?.GetHashCode() ?? 0);
            }
            return hash;
        }

        public object this[int index] => _values[index];

        public int Length => _values.Length;

        public override string ToString() => $"({string.Join(", ", _values)})";

        public object[] Values => _values;
    }

    /// <summary>
    /// this class represents a multi-index, which is a collection of multi-keys.
    /// </summary>
    public class MultiIndex : DataIndex
    {
        private List<MultiKey> indexList;
        private Dictionary<MultiKey, List<int>>? positionMap;

        // Key -> positions. Built on the first lookup: queries only read keys by position.
        private Dictionary<MultiKey, List<int>> indexMap =>
            positionMap ?? LazyInitializer.EnsureInitialized(ref positionMap, () => BuildPositionMap<MultiKey>(indexList));

        // constructors
        public MultiIndex(List<object[]> indexList) : base()
        {
            this.indexList = new List<MultiKey>(indexList.Count);
            for (int i = 0; i < indexList.Count; i++)
            {
                this.indexList.Add(new MultiKey(indexList[i]));
            }
        }

        public MultiIndex(List<MultiKey> indexList)
        {
            ArgumentNullException.ThrowIfNull(indexList);
            this.indexList = indexList;
        }

        // properties

        public override Type IndexType => typeof(MultiKey);

        public override int Count => indexList.Count;

        public override IReadOnlyList<object> IndexList => indexList.Cast<object>().ToList().AsReadOnly();

        // methods
        public override MultiIndex Slice(int start, int end, int step = 1)
        {
            // Cắt phần tử từ indexList theo start, end, step
            var slicedList = indexList.GetRange(start, end - start)
                                      .Where((item, index) => index % step == 0)
                                      .ToList();

            return new MultiIndex(slicedList);
        }

        public override DataIndex TakeKeys(List<object> key)
        {
            // convert elemeents of key to MultiKey forrmat
            var convertedToMultikeys = key.Select(k =>
            {
                if (k is object[] arr)
                    return new MultiKey(arr);
                else
                    return new MultiKey(k);
            }).ToList();

            List<MultiKey> filteredList = new List<MultiKey>();
            foreach (var item in convertedToMultikeys)
            {
                List<int>? positions;
                indexMap.TryGetValue(item, out positions);
                if (positions != null)
                {
                    foreach (var pos in positions)
                    {
                        filteredList.Add(indexList[pos]);
                    }
                }
                else
                {
                    // Nếu không tìm thấy, có thể thêm một thông báo hoặc xử lý khác
                    throw new ArgumentException($"Key {item} not found in the index.");
                }
            }
            return new MultiIndex(filteredList);
        }
        public MultiIndex SliceLevel(int level, object key)
        {
            // Lọc các phần tử có giá trị tại level == key
            var filteredList = indexList.Where(item => EqualityComparer<object>.Default.Equals(item[level], key))
                                        .ToList();

            return new MultiIndex(filteredList);
        }

        public bool Contains(object[] key)
        {
            var multiKey = new MultiKey(key);
            return indexMap.ContainsKey(multiKey);
        }

        public override bool Contains(object key)
        {
            if (key is MultiKey multiKey)
            {
                return indexMap.ContainsKey(multiKey);
            }

            if (key is object[] arr)
            {
                return Contains(arr);
            }

            throw new ArgumentException($"{nameof(key)} must be object array or multikey");
        }
        public IReadOnlyList<int> GetIndexPosition(object[] key)
        {
            var multiKey = new MultiKey(key);
            if (indexMap.ContainsKey(multiKey))
            {
                return indexMap[multiKey];
            }
            throw new KeyNotFoundException($"Key {string.Join(", ", key)} not found.");
        }

        public override IReadOnlyList<int> GetIndexPosition(object index)
        {
            if (index is object[] arr)
            {
                return indexMap[new MultiKey(arr)];
            }
            if (index is MultiKey multiKey)
            {
                return indexMap[multiKey];
            }
            throw new ArgumentException($"index {nameof(index)} must be array of object of multikey");
        }

        public override int FirstPositionOf(object key)
        {
            if (key is MultiKey multiKey)
            {
                return indexList.IndexOf(multiKey);
            }
            if (key is object[] arr)
            {
                var tmp = new MultiKey(arr);
                return indexList.IndexOf(tmp);
            }
            throw new ArgumentException($"{nameof(key)} must be object array or multikey");
        }

        // Phương thức để lấy index của tuple tại vị trí idx
        public override object GetIndex(int idx)
        {
            return indexList[idx];
        }

        // Phương thức để lấy các distinct index
        public override IEnumerable<object> DistinctIndices()
        {
            return indexList.Distinct().Cast<object>();
        }

        public override IEnumerator<object> GetEnumerator()
        {
            for (int i = 0; i < indexList.Count; i++)
            {
                yield return indexList[i];
            }
        }

        public override object this[int index]
        {
            protected set
            {
                if (index < 0 || index >= indexList.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index), "Index is out of range.");
                }
                var newKey = (MultiKey)value; // validate before anything changes
                MovePosition(indexMap, indexList[index], newKey, index);
                indexList[index] = newKey;
            }
        }

        public override DataIndex Clone()
        {
            return new MultiIndex(indexList);
        }
    }

}

