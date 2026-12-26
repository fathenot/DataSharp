using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.IndexTypes;
using DataProcessor.source.Core.ValueStorage;

namespace DataProcessor.source.EngineWrapper.QueryEngine
{
    /// <summary>
    /// Represents the current materialized state of a query execution pipeline.
    /// Storage, NullMap, and Index must always describe the same row set and ordering.
    /// A state is never mutated; executors return either a new state or the input unchanged.
    /// </summary>
    internal class ExecutionState
    {
        internal required AbstractValueStorage Storage { get; init; }
        internal required NullBitMap NullMap { get; init; }
        internal required DataIndex Index { get; init; }

        /// <summary>The logical element type, which may be nullable or wider than the storage type.</summary>
        internal required Type DataType { get; init; }

        internal int Count => Storage.Count;

        internal static ExecutionState FromSeries(Series series)
        {
            return new ExecutionState
            {
                Storage = series.Storage,
                NullMap = new NullBitMap(series.Storage.Count, series.Storage.NullIndices),
                Index = series.RawIndex,
                DataType = series.DataType
            };
        }

        internal Series ToSeries(string? name)
        {
            Type dataType = DataType;
            if (dataType.IsValueType && Nullable.GetUnderlyingType(dataType) == null && NullMap.CountNulls() > 0)
                dataType = typeof(Nullable<>).MakeGenericType(dataType);

            return new Series(Storage, Index, dataType, name);
        }

        /// <summary>
        /// Builds a state holding the rows at <paramref name="positions"/>, in that order.
        /// </summary>
        internal ExecutionState Take(ReadOnlySpan<int> positions)
        {
            var (storage, nulls) = Storage switch
            {
                Int32ValuesStorage => Gather<int>(positions),
                Int64ValuesStorage => Gather<long>(positions),
                DoubleValueStorage => Gather<double>(positions),
                DecimalStorage => Gather<decimal>(positions),
                BoolStorage => Gather<bool>(positions),
                CharStorage => Gather<char>(positions),
                DateTimeStorage => Gather<DateTime>(positions),
                StringStorage => Gather<string>(positions),
                ObjectValueStorage => Gather<object>(positions),
                _ => throw new NotSupportedException($"Unsupported storage: {Storage.GetType().Name}")
            };

            return new ExecutionState
            {
                Storage = storage,
                NullMap = nulls,
                Index = TakeIndex(positions),
                DataType = DataType
            };
        }

        private (AbstractValueStorage, NullBitMap) Gather<T>(ReadOnlySpan<int> positions)
        {
            var read = StorageReader.Create<T>(Storage);
            var values = new T[positions.Length];
            var nulls = new NullBitMap(positions.Length);

            for (int i = 0; i < positions.Length; i++)
            {
                if (NullMap.IsNull(positions[i]))
                    nulls.SetNull(i, true);
                else
                    values[i] = read(positions[i]);
            }

            return (StorageFactory.Create(values, nulls), nulls);
        }

        private DataIndex TakeIndex(ReadOnlySpan<int> positions)
        {
            return Index switch
            {
                RangeIndex or Int32Index => new Int32Index(Keys<int>(positions)),
                Int64Index => new Int64Index(Keys<long>(positions)),
                DoubleIndex => new DoubleIndex(Keys<double>(positions)),
                DecimalIndex => new DecimalIndex(Keys<decimal>(positions)),
                DateTimeIndex => new DateTimeIndex(Keys<DateTime>(positions)),
                CharIndex => new CharIndex(Keys<char>(positions)),
                StringIndex => new StringIndex(Keys<string>(positions)),
                MultiIndex => new MultiIndex(Keys<MultiKey>(positions)),
                _ => new ObjectIndex(Keys<object>(positions))
            };
        }

        private List<TKey> Keys<TKey>(ReadOnlySpan<int> positions)
        {
            var keys = new List<TKey>(positions.Length);
            foreach (int position in positions)
                keys.Add((TKey)Index.GetIndex(position));
            return keys;
        }
    }
}
