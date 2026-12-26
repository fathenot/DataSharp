using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.ValueStorage;
using DataProcessor.source.API.NonGenericsSeries.NumericTypeSystem;
namespace DataProcessor.source.API.NonGenericsSeries
{
    public partial class Series
    {
        /// <summary>
        /// Creates an appropriate value storage instance for the specified collection of elements, inferring the most
        /// suitable storage type based on the data contained.
        /// </summary>
        /// <remarks>The method analyzes the types of the provided elements to select the most efficient
        /// storage implementation. If the elements contain null values, a nullable storage type is used where
        /// applicable. The copy parameter is honored only by certain storage types; for others, it may be
        /// ignored.</remarks>
        /// <param name="elements">The list of elements to be stored. Elements may be of mixed types and can include null values.</param>
        /// <param name="copy">true to create a copy of the elements for storage; false to use the original array where possible. The
        /// effect of this parameter may vary depending on the inferred storage type.</param>
        /// <returns>An instance of a subclass of AbstractValueStorage that efficiently stores the provided elements according to
        /// their inferred data type.</returns>
        internal static AbstractValueStorage CreateValueStorage(List<object?> elements, bool copy = false)
        {
            if (elements == null) throw new ArgumentNullException(nameof(elements));

            var dataType = TypeInference.InferDataType(elements);
            return CreateValueStorageCore(dataType, elements, copy);
        }

        /// <summary>
        /// Storage factories for the numeric kinds that have a dedicated storage, keyed by <see cref="NumericKind"/>.
        /// </summary>
        /// <remarks>
        /// <c>ElementType</c> is the CLR type the kind is stored and inferred as (for example <c>short</c> is stored and
        /// inferred as <c>int</c>), matching <see cref="NumericInference.InferNumericType"/>.
        /// <c>FromTyped</c> builds storage straight from a statically typed sequence of any C# numeric type mapped to the
        /// kind (<c>IEnumerable&lt;T&gt;</c> or <c>IEnumerable&lt;T?&gt;</c>), widening without boxing each element. It
        /// returns <see langword="null"/> for any other source type (for example <c>nint</c>, which the boxed path does not
        /// treat as numeric), which then goes through the boxed path. <c>ToArray</c> always copies, so the storage never
        /// aliases the caller's collection.
        /// <c>FromBoxed</c> builds storage from elements already converted to <c>ElementType</c>.
        /// </remarks>
        private static readonly Dictionary<NumericKind, NumericStorageFactory> NumericStorageFactories = new()
        {
            [NumericKind.Int32] = new(
                ElementType: typeof(int),
                FromTyped: data => data switch
                {
                    IEnumerable<int> e => new Int32ValuesStorage(e.ToArray(), copy: false),
                    IEnumerable<int?> e => new Int32ValuesStorage(e.ToArray()),
                    IEnumerable<short> e => new Int32ValuesStorage(e.Select(x => (int)x).ToArray(), copy: false),
                    IEnumerable<short?> e => new Int32ValuesStorage(e.Select(x => (int?)x).ToArray()),
                    IEnumerable<ushort> e => new Int32ValuesStorage(e.Select(x => (int)x).ToArray(), copy: false),
                    IEnumerable<ushort?> e => new Int32ValuesStorage(e.Select(x => (int?)x).ToArray()),
                    IEnumerable<byte> e => new Int32ValuesStorage(e.Select(x => (int)x).ToArray(), copy: false),
                    IEnumerable<byte?> e => new Int32ValuesStorage(e.Select(x => (int?)x).ToArray()),
                    IEnumerable<sbyte> e => new Int32ValuesStorage(e.Select(x => (int)x).ToArray(), copy: false),
                    IEnumerable<sbyte?> e => new Int32ValuesStorage(e.Select(x => (int?)x).ToArray()),
                    _ => null
                },
                FromBoxed: (converted, hasNull, copy) => hasNull
                    ? new Int32ValuesStorage(converted.Select(e => IsStorageNull(e) ? (int?)null : Convert.ToInt32(e)).ToArray())
                    : new Int32ValuesStorage(converted.Select(Convert.ToInt32).ToArray(), copy)),

            [NumericKind.Int64] = new(
                ElementType: typeof(long),
                FromTyped: data => data switch
                {
                    IEnumerable<long> e => new Int64ValuesStorage(e.ToArray(), copy: false),
                    IEnumerable<long?> e => new Int64ValuesStorage(e.ToArray()),
                    _ => null
                },
                FromBoxed: (converted, hasNull, copy) => hasNull
                    ? new Int64ValuesStorage(converted.Select(e => IsStorageNull(e) ? (long?)null : Convert.ToInt64(e)).ToArray())
                    : new Int64ValuesStorage(converted.Select(Convert.ToInt64).ToArray(), copy)),

            [NumericKind.Double] = new(
                ElementType: typeof(double),
                FromTyped: data => data switch
                {
                    IEnumerable<double> e => new DoubleValueStorage(e.ToArray(), copy: false),
                    IEnumerable<double?> e => new DoubleValueStorage(e.ToArray()),
                    IEnumerable<float> e => new DoubleValueStorage(e.Select(x => (double)x).ToArray(), copy: false),
                    IEnumerable<float?> e => new DoubleValueStorage(e.Select(x => (double?)x).ToArray()),
                    _ => null
                },
                FromBoxed: (converted, hasNull, copy) => hasNull
                    ? new DoubleValueStorage(converted.Select(e => IsStorageNull(e) ? (double?)null : Convert.ToDouble(e)).ToArray())
                    : new DoubleValueStorage(converted.Select(Convert.ToDouble).ToArray(), copy)),

            [NumericKind.Decimal] = new(
                ElementType: typeof(decimal),
                FromTyped: data => data switch
                {
                    IEnumerable<decimal> e => new DecimalStorage(e.ToArray(), copy: false),
                    IEnumerable<decimal?> e => new DecimalStorage(e.ToArray()),
                    _ => null
                },
                FromBoxed: (converted, hasNull, copy) => hasNull
                    ? new DecimalStorage(converted.Select(e => IsStorageNull(e) ? (decimal?)null : Convert.ToDecimal(e)).ToArray())
                    : new DecimalStorage(converted.Select(Convert.ToDecimal).ToArray(), copy)),
        };

        private readonly record struct NumericStorageFactory(
            Type ElementType,
            Func<object, AbstractValueStorage?> FromTyped,
            Func<List<object?>, bool, bool, AbstractValueStorage> FromBoxed);

        /// <summary>
        /// Tries to create storage directly from a statically typed numeric sequence, without boxing each element.
        /// </summary>
        /// <remarks>The result matches the boxed inference path: the data type is the kind's element type (for example
        /// <c>int</c> for <c>short</c> input), or its nullable form when the data contains nulls. Empty and all-null input is delegated to the boxed path, which
        /// infers <see cref="object"/> for it, so the source is still enumerated only once.</remarks>
        /// <param name="data">The source collection.</param>
        /// <param name="copy">Forwarded to the boxed path for empty or all-null input.</param>
        /// <param name="storage">The created storage, when the method returns <see langword="true"/>.</param>
        /// <param name="dataType">The data type of the created storage, when the method returns <see langword="true"/>.</param>
        /// <returns><see langword="true"/> if <paramref name="data"/> is a sequence of a numeric type with a typed factory;
        /// otherwise, <see langword="false"/> and the caller should use the boxed path.</returns>
        internal static bool TryCreateTypedValueStorage(object data, bool copy, out AbstractValueStorage storage, out Type dataType)
        {
            storage = null!;
            dataType = null!;

            var elementType = GetSequenceElementType(data.GetType());
            if (elementType == null)
                return false;

            var underlying = Nullable.GetUnderlyingType(elementType) ?? elementType;
            var kind = NumericKindExtensions.GetNumericKind(underlying);
            if (!NumericStorageFactories.TryGetValue(kind, out var factory))
                return false;

            var created = factory.FromTyped(data);
            if (created == null)
                return false;

            int nullCount = created.NullIndices.Count();
            if (nullCount == created.Count)
            {
                // Empty or all-null: build the same result the boxed path produces for it.
                created.Dispose();
                var nulls = new List<object?>(new object?[created.Count]);
                dataType = TypeInference.InferDataType(nulls);
                storage = CreateValueStorageCore(dataType, nulls, copy);
                return true;
            }

            storage = created;
            dataType = nullCount > 0 ? typeof(Nullable<>).MakeGenericType(factory.ElementType) : factory.ElementType;
            return true;
        }

        /// <summary>
        /// Gets the element type <c>T</c> of an array or a type implementing exactly one <c>IEnumerable&lt;T&gt;</c>.
        /// </summary>
        /// <remarks><see cref="Type.GetInterfaces"/> does not report variant interfaces, so a <c>List&lt;string&gt;</c>
        /// yields <c>string</c> rather than <c>object</c>.</remarks>
        private static Type? GetSequenceElementType(Type type)
        {
            if (type.IsArray)
                return type.GetElementType();

            Type? elementType = null;
            foreach (var implemented in type.GetInterfaces())
            {
                if (!implemented.IsGenericType || implemented.GetGenericTypeDefinition() != typeof(IEnumerable<>))
                    continue;

                if (elementType != null)
                    return null; // several IEnumerable<T>: ambiguous, use the boxed path

                elementType = implemented.GetGenericArguments()[0];
            }

            return elementType;
        }
        /// <summary>
        /// Converts an object to the specified type, handling common conversions including nullable types, enums,
        /// booleans, and GUIDs.
        /// </summary>
        /// <remarks>This method supports conversion for common .NET types, including enums (from string
        /// or numeric values), booleans (from string or integer representations), and GUIDs (from string). If the value
        /// is already of the target type, it is returned unchanged. For other types, standard .NET type conversion is
        /// used. The method does not support custom type converters.</remarks>
        /// <param name="value">The object to convert. May be null if the target type is a reference type or a nullable value type.</param>
        /// <param name="toType">The type to convert the value to. Must not be null.</param>
        /// <returns>An object of the specified type representing the converted value, or null if the input value is null and the
        /// target type is nullable or a reference type.</returns>
        /// <exception cref="InvalidCastException">Thrown if the conversion cannot be performed, such as when converting null to a non-nullable value type or
        /// when the value cannot be converted to the specified type.</exception>
        internal static object? ChangeType(object? value, Type toType)
        {
            if (value == null)
            {
                // Trả null nếu kiểu đích là nullable hoặc reference type
                if (!toType.IsValueType || Nullable.GetUnderlyingType(toType) != null)
                    return null;

                throw new InvalidCastException($"Cannot convert null to non-nullable type {toType.Name}");
            }

            Type valueType = value.GetType();

            // Nếu đã đúng kiểu thì return luôn
            if (toType.IsAssignableFrom(valueType))
                return value;

            // Nếu kiểu đích là nullable, lấy kiểu gốc ra
            Type underlyingType = Nullable.GetUnderlyingType(toType) ?? toType;

            // Handle Enum
            if (underlyingType.IsEnum)
            {
                if (value is string s)
                    return Enum.Parse(underlyingType, s, ignoreCase: true);
                else
                    return Enum.ToObject(underlyingType, value);
            }

            // Special handling for boolean
            if (underlyingType == typeof(bool))
            {
                if (value is string str)
                {
                    if (bool.TryParse(str, out bool boolResult))
                        return boolResult;
                    if (int.TryParse(str, out int intVal))
                        return intVal != 0;
                    throw new InvalidCastException($"Cannot convert '{str}' to bool.");
                }

                if (value is int i)
                    return i != 0;
            }

            // Handle Guid
            if (underlyingType == typeof(Guid))
            {
                if (value is string s)
                    return Guid.Parse(s);
                throw new InvalidCastException($"Cannot convert {valueType.Name} to Guid.");
            }

            // Nếu là kiểu chuyển đổi cơ bản
            try
            {
                return Convert.ChangeType(value, underlyingType);
            }
            catch (Exception ex)
            {
                throw new InvalidCastException($"Cannot convert {value} (type {valueType.Name}) to {toType.Name}.", ex);
            }
        }

        /// <summary>
        /// Creates an instance of <see cref="AbstractValueStorage"/> to store a collection of values  of the specified
        /// type, with optional copying of the input elements.
        /// </summary>
        /// <remarks>The method dynamically determines the appropriate storage type based on the provided
        /// <paramref name="type"/>  and the presence of null values in <paramref name="elements"/>. If the type is a
        /// value type and null values  are present, a nullable version of the type is used for storage. Specialized
        /// storage implementations are  used for common types such as <see cref="bool"/>, <see cref="string"/>, <see
        /// cref="double"/>, and others.</remarks>
        /// <param name="type">The type of the values to be stored. Must not be <see langword="null"/>.</param>
        /// <param name="elements">A list of values to be stored. Must not be <see langword="null"/>.  Null values in the list may result in the
        /// use of nullable types for storage.</param>
        /// <param name="copy">A <see langword="bool"/> indicating whether the input elements should be copied  into the storage. If <see
        /// langword="false"/>, the storage may directly reference the input elements.</param>
        /// <returns>An instance of <see cref="AbstractValueStorage"/> capable of storing the provided values  with the specified
        /// type.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="type"/> or <paramref name="elements"/> is <see langword="null"/>.</exception>
        internal static AbstractValueStorage CreateValueStorage(Type type, List<object?> elements, bool copy)
        {
            if (type == null) throw new ArgumentNullException(nameof(type));
            if (elements == null) throw new ArgumentNullException(nameof(elements));

            return CreateValueStorageCore(type, elements, copy);
        }

        private static AbstractValueStorage CreateValueStorageCore(Type type, List<object?> elements, bool copy)
        {
            var dataType = Nullable.GetUnderlyingType(type) ?? type;
            var converted = ConvertElements(dataType, elements);
            var hasNull = converted.Any(IsStorageNull);
            var numericKind = NumericKindExtensions.GetNumericKind(dataType);

            if (NumericStorageFactories.TryGetValue(numericKind, out var numericFactory))
                return numericFactory.FromBoxed(converted, hasNull, copy);

            if (dataType == typeof(bool))
            {
                if (hasNull)
                    return new BoolStorage(converted.Select(e => IsStorageNull(e) ? (bool?)null : Convert.ToBoolean(e)).ToArray());

                return new BoolStorage(converted.Select(Convert.ToBoolean).ToArray());
            }

            if (dataType == typeof(string))
            {
                return new StringStorage(converted.Select(e => IsStorageNull(e) ? null : Convert.ToString(e)).ToArray(), copy);
            }

            if (dataType == typeof(DateTime))
            {
                if (hasNull)
                    return new DateTimeStorage(converted.Select(e => IsStorageNull(e) ? (DateTime?)null : Convert.ToDateTime(e)).ToArray());

                return new DateTimeStorage(converted.Select(Convert.ToDateTime).ToArray());
            }

            if (dataType == typeof(char))
            {
                if (hasNull)
                    return new CharStorage(converted.Select(e => IsStorageNull(e) ? (char?)null : Convert.ToChar(e)).ToArray());

                return new CharStorage(converted.Select(Convert.ToChar).ToArray(), copy);
            }

            return new ObjectValueStorage(converted.ToArray(), copy);
        }

        private static List<object?> ConvertElements(Type type, List<object?> elements)
        {
            if (type == typeof(object))
                return elements.Select(e => IsStorageNull(e) ? null : e).ToList();

            return elements.Select(e => IsStorageNull(e) ? null : ChangeType(e, type)).ToList();
        }

        private static bool IsStorageNull(object? value)
        {
            return value == null || value == DBNull.Value;
        }    
    }
}

