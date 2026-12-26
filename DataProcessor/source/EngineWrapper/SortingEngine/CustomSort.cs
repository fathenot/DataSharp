using System.Collections;

namespace DataProcessor.source.EngineWrapper.SortingEngine
{
    /// <summary>
    /// Provides static methods for sorting parallel arrays of values and associated index objects using various
    /// comparison strategies.
    /// </summary>
    /// <remarks>The IndexValueSorter class is intended for internal use to maintain synchronization between a
    /// primary array of values and a corresponding list of index objects during sorting operations. All methods operate
    /// in-place, modifying the order of both the value array and the index list to reflect the sorted order. This class
    /// is not thread-safe.</remarks>
    internal static class IndexValueSorter
    {
        private static void ValidateArgument<T>(T[] array, List<object> index)
        {
            if(array == null)
            {
                throw new ArgumentNullException(nameof(array));
            }
            if (index == null)
            {
                throw new ArgumentNullException(nameof(index));
            }
            if (array.Length != index.Count)
            {
                throw new ArgumentException($"Mismatch length index and data: {nameof(array)}, {nameof(index)}");
            }
        }
        public static void SortByIndexWithComparer<T>(T[] array, List<object> index, Comparer<object?>? comparer = null)
        {
            ValidateArgument(array, index);
            if (comparer != null)
            {
                SortPairs<T>(array, index, (x, y) => comparer.Compare(x.Index, y.Index));
                return;
            }
            SortPairs<T>(array, index, (x, y) => Comparer.Default.Compare(x.Index, y.Index));
        }

        public static void SortByIndex<T>(T[] values, List<object> index, bool ascending = true)
        {
            ValidateArgument(values, index);
            if (ascending)
            {
                SortPairs<T>(values, index, (x, y) => Comparer.Default.Compare(x.Index, y.Index));
                return;
            }
            SortPairs<T>(values, index, (x, y) => Comparer.Default.Compare(y.Index, x.Index));
        }

        public static void SortByValue<T>(T[] array, List<object> index, bool ascending = true)
        {
            ValidateArgument(array, index);
            if (!ascending)
            {
                SortPairs<T>(array, index, (x, y) => Comparer<T>.Default.Compare(y.Value, x.Value));
                return;
            }
            SortPairs<T>(array, index, (x, y) => Comparer<T>.Default.Compare(x.Value, y.Value));
        }

        public static void SortByValueWithComparer<T>(T[] array, List<object> index, Comparer<T> valueComparer)
        {
            ValidateArgument(array, index);
            SortPairs<T>(array, index, (x, y) => valueComparer.Compare(x.Value, y.Value));
        }

        internal static void SortPairs<T>(
        T[] values,
        List<object> index,
        Comparison<(T Value, object Index)> comparison)
        {
            ValidateArgument(values, index);

            var pairs = new (T Value, object Index)[values.Length];

            for (int i = 0; i < values.Length; i++)
            {
                pairs[i] = (values[i], index[i]);
            }

            Array.Sort(
                pairs,
                (x, y) => comparison(x, y));

            for (int i = 0; i < pairs.Length; i++)
            {
                values[i] = pairs[i].Value;
                index[i] = pairs[i].Index;
            }
        }
    }
}
