using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.IndexTypes;
using DataProcessor.source.Core.ValueStorage;
using System.Collections;
using System.Data.SqlTypes;
namespace DataProcessor.source.API.NonGenericsSeries
{
    public partial class Series
    {

        /// <summary>
        /// Initializes a new instance of the <see cref="Series"/> class, representing a one-dimensional array-like
        /// structure with associated index and data type.
        /// </summary>
        /// <remarks>The <see cref="Series"/> class is designed to handle structured data with an
        /// associated index, similar to a  one-dimensional array or a column in a table. The data type of the series
        /// can be explicitly specified or inferred  from the provided data. The index can be customized or
        /// automatically generated based on the data.  If <paramref name="data"/> is an <see cref="IDictionary"/>, the
        /// keys will be used as the index, and the values will  populate the series. If <paramref name="data"/> is an
        /// <see cref="IEnumerable"/>, its elements will populate the  series, and a default sequential index will be
        /// generated unless <paramref name="index"/> is provided.  The series supports various data types, including
        /// primitive types, <see cref="DateTime"/>, and <see cref="object"/>.  The index can also be customized to
        /// support grouped or multi-level indexing.</remarks>
        /// <param name="data">The data to populate the series. Must be either an <see cref="IDictionary"/> or an <see cref="IEnumerable"/>
        /// (excluding <see cref="string"/>). If <paramref name="data"/> is an <see cref="IDictionary"/>, the keys will
        /// be used  as the index, and the values will populate the series. If <paramref name="data"/> is an <see
        /// cref="IEnumerable"/>,  its elements will populate the series.</param>
        /// <param name="index">An optional collection of index values corresponding to the data. If provided, it must not contain null
        /// values.  If <paramref name="index"/> is not specified, a default sequential index will be generated.</param>
        /// <param name="dtype">An optional <see cref="Type"/> specifying the data type of the series. If not provided, the data type will
        /// be  inferred from the values in <paramref name="data"/>.</param>
        /// <param name="name">An optional name for the series. This can be used to identify the series in a larger context.</param>
        /// <param name="copy">A boolean value indicating whether to create a copy of the data. If <see langword="true"/>, the data will be
        /// copied; otherwise, the original data will be used directly.</param>
        /// <exception cref="ArgumentException">Thrown if <paramref name="data"/> is neither an <see cref="IDictionary"/> nor an <see cref="IEnumerable"/>,
        /// or if  <paramref name="index"/> contains null values.</exception>
        public Series(
          object? data = null,
          IEnumerable<object>? index = null,
          Type? dtype = null,
          string? name = null,
          bool copy = true)
        {
            List<object?>? values = null;
            List<object>? finalIndex = null;

            // validate index must not contanin null if index is not null
            if (index != null)
            {
                // validate index must not contain null
                if (index.Any(v => v is null))
                {
                    throw new ArgumentException("index must not contain nulls", nameof(index));
                }
            }

            // fast path: statically typed numeric sequences are stored without boxing each element
            if (dtype == null && data is not null && data is not IDictionary && data is not string
                && TryCreateTypedValueStorage(data, copy, out var typedStorage, out var typedDataType))
            {
                this.dataType = typedDataType;
                this.valueStorage = typedStorage;
            }

            // handle data is dictionary or enumerable except string
            else if (data is IDictionary dict)
            {
                values = new List<object?>();
                finalIndex = new List<object>();

                foreach (DictionaryEntry entry in dict)
                {
                    finalIndex.Add(entry.Key);
                    values.Add(entry.Value);
                }
            }

            // handle data is enumerable except string
            else if (data is IEnumerable enumerable && !(data is string))
            {
                values = new List<object?>();
                foreach (var item in enumerable)
                {
                    if (item is null || item == DBNull.Value)
                    {
                        values.Add(null);
                    }
                    else
                    {
                        values.Add(item);
                    }
                }
            }

            // throw exception if data is not IDictionary or IEnumerable
            else
            {
                throw new ArgumentException("Data must be an IDictionary or IEnumerable.", nameof(data));
            }

            //select the type of data storage with the given type or infer from values
           
            if (values == null)
            {
                // storage was already created by the typed fast path
            }
            else if( dtype != null)// handle the user specified data type
            {
                this.dataType = dtype;
                // change type
                values = values.Select(v => ChangeType(v, dtype)).ToList();
                this.valueStorage = CreateValueStorage(dtype, values, copy);
            }
            else
            {
                // infer the data type from the values
                this.dataType = TypeInference.InferDataType(values)!;
                // create the value storage based on the inferred data type (avoids inferring it a second time)
                this.valueStorage = CreateValueStorage(this.dataType, values, copy);
            }

            // if index is null, create a default RangeIndex with the length of values
            if (index == null) this.index = new RangeIndex(0, this.valueStorage.Count-1);
            else
            {
                if (this.valueStorage.Count == 0 && index.Count() == 0)
                {
                    this.index = new ObjectIndex(index.ToList());
                }
                else
                {
                    // create the index based on the finalIndex
                    this.index = CreateIndex(index.ToList());
                    if(this.valueStorage.Count != index.Count())
                    {
                        throw new ArgumentException($"Length of index must match length of data.", nameof(index));
                    }
                }
            }
            this.seriesName = name;
        }

        public Series(Series series, bool copy = false)
        {
            if (series == null) throw new ArgumentNullException(nameof(series));
            this.dataType = series.dataType;
            this.index = series.index;
            this.seriesName = series.seriesName;
            if (!copy)
            {
                this.valueStorage = series.valueStorage;
            }
            else
            {
                this.valueStorage = CreateValueStorage(series.Values.ToList(), copy);
            }

            if (series.index is RangeIndex rangeIndex)
            {
                this.index = new RangeIndex(rangeIndex.Start, rangeIndex.Stop, rangeIndex.Step);
            }
            else
            {
                // create a new index based on the existing index
                this.index = CreateIndex(series.index.ToList());
            }
        }

        internal Series(AbstractValueStorage storage, DataIndex index)
        {
            this.valueStorage = storage;
            this.index = index;
            this.dataType = storage.ElementType;
        }

        /// <summary>
        /// Wraps already-built storage while keeping the logical data type and name,
        /// which the physical storage type alone does not describe (for example nullability).
        /// </summary>
        internal Series(AbstractValueStorage storage, DataIndex index, Type dataType, string? name)
            : this(storage, index)
        {
            this.dataType = dataType;
            this.seriesName = name;
        }
    }
}

