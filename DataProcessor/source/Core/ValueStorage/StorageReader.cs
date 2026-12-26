using DataProcessor.source.API.NonGenericsSeries;

namespace DataProcessor.source.Core.ValueStorage
{
    /// <summary>
    /// Creates typed element accessors over value storage, so per-element loops need neither
    /// reflection nor boxing when the requested type matches the physical storage.
    /// </summary>
    internal static class StorageReader
    {
        /// <summary>
        /// Returns a function that reads the element at a position as <typeparamref name="T"/>.
        /// When <typeparamref name="T"/> cannot hold null, callers must skip null positions.
        /// </summary>
        internal static Func<int, T> Create<T>(AbstractValueStorage storage)
        {
            object? direct = storage switch
            {
                Int64ValuesStorage s => ForStruct<T, long>(i => s.ValuesSpan[i], s.NullBitmap),
                // Narrow types are stored widened; read them back without boxing.
                DoubleValueStorage s when Is<T, float>() => ForStruct<T, float>(i => (float)s.ValuesSpan[i], s.NullBitmap),
                Int32ValuesStorage s when Is<T, short>() => ForStruct<T, short>(i => (short)s.ValuesSpan[i], s.NullBitmap),
                Int32ValuesStorage s when Is<T, ushort>() => ForStruct<T, ushort>(i => (ushort)s.ValuesSpan[i], s.NullBitmap),
                Int32ValuesStorage s when Is<T, byte>() => ForStruct<T, byte>(i => (byte)s.ValuesSpan[i], s.NullBitmap),
                Int32ValuesStorage s when Is<T, sbyte>() => ForStruct<T, sbyte>(i => (sbyte)s.ValuesSpan[i], s.NullBitmap),
                Int32ValuesStorage s => ForStruct<T, int>(i => s.ValuesSpan[i], s.NullBitmap),
                DoubleValueStorage s => ForStruct<T, double>(i => s.ValuesSpan[i], s.NullBitmap),
                DecimalStorage s => ForStruct<T, decimal>(i => s.ValuesSpan[i], s.NullBitmap),
                BoolStorage s => ForStruct<T, bool>(s.GetBoolean, s.NullBitmap),
                CharStorage s => ForStruct<T, char>(i => s.ValuesSpan[i], s.NullBitmap),
                DateTimeStorage s => ForStruct<T, DateTime>(i => new DateTime(s.TicksSpan[i], s.KindsSpan[i]), s.NullBitmap),
                StringStorage s when typeof(T) == typeof(string) => new Func<int, string?>(i => s.ValuesSpan[i]),
                _ => null
            };

            if (direct != null)
                return (Func<int, T>)direct;

            // Object storage, or a requested type that differs from the physical one.
            return i =>
            {
                object? value = storage.GetValue(i);
                if (value is null)
                    return default!;
                if (value is T typed)
                    return typed;
                return (T)Series.ChangeType(value, typeof(T))!;
            };
        }

        private static bool Is<T, TValue>() => (Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T)) == typeof(TValue);

        private static object? ForStruct<T, TValue>(Func<int, TValue> read, NullBitMap nulls)
            where TValue : struct
        {
            if (typeof(T) == typeof(TValue))
                return read;
            if (typeof(T) == typeof(TValue?))
                return new Func<int, TValue?>(i => nulls.IsNull(i) ? null : read(i));
            return null;
        }
    }
}
