namespace DataProcessor.source.Core.ValueStorage
{
    /// <summary>
    /// Allocates the typed physical storage for a set of execution results.
    /// Nullability is carried by the <see cref="NullBitMap"/>, not by separate nullable storage types.
    /// </summary>
    internal static class StorageFactory
    {
        /// <summary>
        /// Creates storage for <paramref name="values"/>. The storage takes ownership of the array where it can.
        /// </summary>
        /// <typeparam name="T">The element type, either a plain type or <see cref="Nullable{T}"/>.</typeparam>
        /// <param name="values">The values, one per row. Slots marked null in <paramref name="nulls"/> are ignored.</param>
        /// <param name="nulls">The null positions of <paramref name="values"/>.</param>
        internal static AbstractValueStorage Create<T>(T[] values, NullBitMap nulls)
        {
            Type type = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);

            if (type == typeof(int))
                return Build<T, int>(values, nulls, v => new Int32ValuesStorage(v), v => new Int32ValuesStorage(v));
            if (type == typeof(long))
                return Build<T, long>(values, nulls, v => new Int64ValuesStorage(v), v => new Int64ValuesStorage(v));
            if (type == typeof(double))
                return Build<T, double>(values, nulls, v => new DoubleValueStorage(v, copy: false), v => new DoubleValueStorage(v));
            if (type == typeof(decimal))
                return Build<T, decimal>(values, nulls, v => new DecimalStorage(v, copy: false), v => new DecimalStorage(v));
            if (type == typeof(bool))
                return Build<T, bool>(values, nulls, v => new BoolStorage(v), v => new BoolStorage(v));
            if (type == typeof(char))
                return Build<T, char>(values, nulls, v => new CharStorage(v, copy: false), v => new CharStorage(v));
            if (type == typeof(DateTime))
                return Build<T, DateTime>(values, nulls, v => new DateTimeStorage(v), v => new DateTimeStorage(v));

            // Narrow numeric types are widened the same way the Series constructor stores them.
            if (type == typeof(float))
                return Widen<T, float, double>(values, nulls, x => x);
            if (type == typeof(short))
                return Widen<T, short, int>(values, nulls, x => x);
            if (type == typeof(ushort))
                return Widen<T, ushort, int>(values, nulls, x => x);
            if (type == typeof(byte))
                return Widen<T, byte, int>(values, nulls, x => x);
            if (type == typeof(sbyte))
                return Widen<T, sbyte, int>(values, nulls, x => x);

            if (typeof(T) == typeof(string))
                return new StringStorage((string?[])(object)values, copy: false);

            // Fallback for types without a typed storage.
            if (typeof(T) == typeof(object))
                return new ObjectValueStorage((object?[])(object)values, copy: false);

            var boxed = new object?[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                if (!nulls.IsNull(i))
                    boxed[i] = values[i];
            }
            return new ObjectValueStorage(boxed, copy: false);
        }

        private static AbstractValueStorage Build<T, TValue>(
            T[] values,
            NullBitMap nulls,
            Func<TValue[], AbstractValueStorage> dense,
            Func<TValue?[], AbstractValueStorage> sparse)
            where TValue : struct
        {
            if (typeof(T) == typeof(TValue?))
                return sparse((TValue?[])(object)values);

            var typed = (TValue[])(object)values;
            if (nulls.CountNulls() == 0)
                return dense(typed);

            var withNulls = new TValue?[typed.Length];
            for (int i = 0; i < typed.Length; i++)
            {
                if (!nulls.IsNull(i))
                    withNulls[i] = typed[i];
            }
            return sparse(withNulls);
        }

        private static AbstractValueStorage Widen<T, TNarrow, TWide>(
            T[] values,
            NullBitMap nulls,
            Func<TNarrow, TWide> widen)
            where TNarrow : struct
            where TWide : struct
        {
            var widened = new TWide[values.Length];
            if (typeof(T) == typeof(TNarrow?))
            {
                var source = (TNarrow?[])(object)values;
                for (int i = 0; i < source.Length; i++)
                {
                    if (!nulls.IsNull(i))
                        widened[i] = widen(source[i]!.Value);
                }
            }
            else
            {
                var source = (TNarrow[])(object)values;
                for (int i = 0; i < source.Length; i++)
                    widened[i] = widen(source[i]);
            }
            return Create(widened, nulls);
        }
    }
}
