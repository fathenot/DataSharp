namespace DataProcessor.source.Core.IndexTypes
{
    public class DoubleIndex : DataIndex
    {
        private readonly List<double> indexList;
        private Dictionary<double, List<int>>? positionMap;

        // Key -> positions. Built on the first lookup: queries only read keys by position.
        private Dictionary<double, List<int>> indexMap =>
            positionMap ?? LazyInitializer.EnsureInitialized(ref positionMap, () => BuildPositionMap<double>(indexList));

        private static double ConvertToDouble(object value)
        {
            if (value == null)
                throw new ArgumentNullException(nameof(value));
            try
            {
                return Convert.ToDouble(value);
            }
            catch (Exception ex)
            {
                throw new ArgumentException($"Invalid index: cannot convert {value} to double.", ex);
            }
        }
        // constructor
        public DoubleIndex(List<double> index)
        {
            ArgumentNullException.ThrowIfNull(index);
            indexList = index;
        }

        public override Type IndexType => typeof(double);

        public override int Count => indexList.Count;

        public override IReadOnlyList<object> IndexList => indexList.Cast<object>().ToList().AsReadOnly();

        //public and internal methods
        public override DataIndex Slice(int start, int end, int step)
        {
            List<double> slicedIndex = new List<double>();

            if (step == 0)
            {
                throw new ArgumentException($"step must not be 0");
            }
            else if (step > 0)
            {
                for (int i = start; i <= end; i += step)
                {
                    slicedIndex.Add(indexList[i]);
                }
            }
            else
            {
                for (int i = start; i >= end; i += step)
                {
                    slicedIndex.Add(indexList[i]);
                }
            }
            return new DoubleIndex(slicedIndex);
        }

        public override DataIndex TakeKeys(List<object> indexList)
        {
            List<double> slicedIndex = new List<double>();
            foreach (var item in indexList)
            {
                var convertedValue = ConvertToDouble(item);
                if (!indexMap.ContainsKey(convertedValue))
                {
                    throw new ArgumentException($"Index {item} not found in the current index.");
                }
                foreach (var position in indexMap[convertedValue])
                {
                    slicedIndex.Add(convertedValue);
                }
            }
            return new DoubleIndex(slicedIndex);
        }
        public override object GetIndex(int idx)
        {
            return indexList[idx];
        }

        public override bool Contains(object key)
        {
            double tmp = ConvertToDouble(key);
            return indexMap.ContainsKey(tmp);
        }

        public override int FirstPositionOf(object key)
        {
            double tmp = ConvertToDouble(key);
            if (indexMap.ContainsKey(tmp))
                return indexMap[tmp][0];
            return -1;
        }

        public override IReadOnlyList<int> GetIndexPosition(object index)
        {
            if (index is double doubleKey && indexMap.ContainsKey(doubleKey))
            {
                return indexMap[doubleKey];
            }
            throw new KeyNotFoundException($"Index {index} not found");
        }

        public override IEnumerable<object> DistinctIndices()
        {
            return indexList.Distinct().Cast<object>();
        }

        public override IEnumerator<object> GetEnumerator()
        {
            foreach (object item in indexList)
            {
                yield return item;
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
                var newKey = (double)value; // validate before anything changes
                MovePosition(indexMap, indexList[index], newKey, index);
                indexList[index] = newKey;
            }
        }

        public override DataIndex Clone()
        {
            return new DoubleIndex(indexList);
        }
    }
}

