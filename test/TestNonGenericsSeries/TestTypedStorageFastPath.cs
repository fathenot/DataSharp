using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.IndexTypes;
using DataProcessor.source.Core.ValueStorage;
using System.Collections;
using Xunit;
using Xunit.Abstractions;
namespace test.TestNonGenericsSeries
{
    /// <summary>
    /// Tests for the typed fast path of the <see cref="Series"/> constructor (statically typed numeric sequences
    /// stored without boxing) and the <c>NumericKind</c> storage factory table.
    /// The boxed path is used as the oracle: the same values passed as <c>List&lt;object?&gt;</c> carry no static
    /// element type, so they always go through type inference.
    /// </summary>
    public class TestTypedStorageFastPath(ITestOutputHelper output)
    {
        private static Series Boxed(IEnumerable data) => new Series(data.Cast<object?>().ToList());

        private static void AssertSameAsBoxedPath(IEnumerable data)
        {
            var typed = new Series(data);
            var boxed = Boxed(data);

            Assert.Equal(boxed.DataType, typed.DataType);
            Assert.Equal(boxed.Storage.GetType(), typed.Storage.GetType());
            Assert.Equal(boxed.Storage.ToList(), typed.Storage.ToList());
            Assert.Equal(boxed.Storage.NullIndices, typed.Storage.NullIndices);
            Assert.Equal(boxed.RawIndex.GetType(), typed.RawIndex.GetType());
            Assert.Equal(boxed.RawIndex.ToList(), typed.RawIndex.ToList());
        }

        public static TheoryData<IEnumerable> TypedNumericInputs => new()
        {
            new List<int> { 3, -1, int.MaxValue },
            new[] { 3, 1, 2 },
            new List<int?> { 3, 1, 2 },
            new List<int?> { 3, null, 2 },
            new int?[] { null, 7 },
            new List<long> { 1, long.MinValue },
            new long?[] { null, 5 },
            new List<double> { 1.5, double.NaN, double.NegativeInfinity },
            new List<double?> { 1.5, null },
            new List<decimal> { 1.5m, decimal.MaxValue },
            new List<decimal?> { null, 2m },
            new HashSet<long> { 7, 8 },

            // Narrower types widened to the kind's element type.
            new List<short> { short.MinValue, 2 },
            new short?[] { null, short.MaxValue },
            new List<ushort> { ushort.MaxValue, 0 },
            new ushort?[] { 1, null },
            new List<byte> { byte.MaxValue, 0 },
            new byte?[] { null, 3 },
            new List<sbyte> { sbyte.MinValue, sbyte.MaxValue },
            new sbyte?[] { -1, null },
            new List<float> { 1.5f, float.NaN, float.PositiveInfinity, float.MaxValue },
            new float?[] { null, 0.1f },
        };

        // Inputs whose element type has no typed factory: they must keep going through the boxed path.
        public static TheoryData<IEnumerable> FallbackInputs => new()
        {
            new List<uint> { 1u },
            new List<ulong> { 1ul },
            new List<nuint> { 1 },
            new List<string> { "a", "b" },
            new List<object> { 1, 2 },
            new List<object?> { 1, null, 2.5 },
        };

        [Theory]
        [MemberData(nameof(TypedNumericInputs))]
        public void TypedInput_MatchesBoxedPath(IEnumerable data)
        {
            AssertSameAsBoxedPath(data);
        }

        [Theory]
        [MemberData(nameof(FallbackInputs))]
        public void FallbackInput_MatchesBoxedPath(IEnumerable data)
        {
            AssertSameAsBoxedPath(data);
        }

        [Theory]
        [InlineData(typeof(int), typeof(int), typeof(Int32ValuesStorage))]
        [InlineData(typeof(short), typeof(int), typeof(Int32ValuesStorage))]
        [InlineData(typeof(ushort), typeof(int), typeof(Int32ValuesStorage))]
        [InlineData(typeof(byte), typeof(int), typeof(Int32ValuesStorage))]
        [InlineData(typeof(sbyte), typeof(int), typeof(Int32ValuesStorage))]
        [InlineData(typeof(long), typeof(long), typeof(Int64ValuesStorage))]
        [InlineData(typeof(double), typeof(double), typeof(DoubleValueStorage))]
        [InlineData(typeof(float), typeof(double), typeof(DoubleValueStorage))]
        [InlineData(typeof(decimal), typeof(decimal), typeof(DecimalStorage))]
        public void TypedInput_WithoutNulls_UsesKindElementType(Type sourceType, Type expectedType, Type expectedStorage)
        {
            var data = Array.CreateInstance(sourceType, 2);
            data.SetValue(Convert.ChangeType(1, sourceType), 0);
            data.SetValue(Convert.ChangeType(2, sourceType), 1);

            var series = new Series(data);

            Assert.Equal(expectedType, series.DataType);
            Assert.IsType(expectedStorage, series.Storage);
            Assert.Empty(series.Storage.NullIndices);
            Assert.Equal(new[] { Convert.ChangeType(1, expectedType), Convert.ChangeType(2, expectedType) }, series.Storage.ToList());
        }

        [Fact]
        public void NarrowNullableTypedInput_WithNulls_UsesNullableKindElementType()
        {
            var series = new Series(new List<short?> { 1, null });

            Assert.Equal(typeof(int?), series.DataType);
            Assert.IsType<Int32ValuesStorage>(series.Storage);
            Assert.Equal(new object?[] { 1, null }, series.Storage.ToList());
        }

        [Fact]
        public void NullableTypedInput_WithNulls_UsesNullableType()
        {
            var series = new Series(new List<double?> { null, 1.0, null });

            Assert.Equal(typeof(double?), series.DataType);
            Assert.Equal(new[] { 0, 2 }, series.Storage.NullIndices);
            Assert.Equal(new object?[] { null, 1.0, null }, series.Storage.ToList());
        }

        [Fact]
        public void NullableTypedInput_WithoutNulls_UsesNonNullableType()
        {
            // Data-first inference: a nullable static type without actual nulls is inferred as the plain type.
            var series = new Series(new List<int?> { 1, 2 });

            Assert.Equal(typeof(int), series.DataType);
        }

        [Fact]
        public void AllNullTypedInput_FallsBackToObjectStorage()
        {
            var series = new Series(new List<int?> { null, null });

            Assert.Equal(typeof(object), series.DataType);
            Assert.IsType<ObjectValueStorage>(series.Storage);
            Assert.Equal(2, series.Count);
            Assert.Equal(new[] { 0, 1 }, series.Storage.NullIndices);
        }

        [Fact]
        public void EmptyTypedInput_FallsBackToObjectStorage()
        {
            var series = new Series(new List<int>());

            Assert.Equal(typeof(object), series.DataType);
            Assert.IsType<ObjectValueStorage>(series.Storage);
            Assert.Equal(0, series.Count);
        }

        [Fact]
        public void TypedInput_IsCopied_NotAliased()
        {
            var source = new[] { 1, 2, 3 };
            var series = new Series(source, copy: false);

            source[0] = 99;

            Assert.Equal(1, series.Storage.GetValue(0));
        }

        [Fact]
        public void TypedInput_IsEnumeratedOnce()
        {
            var source = new CountingEnumerable<int>(new[] { 1, 2, 3 });

            var series = new Series(source);

            Assert.Equal(1, source.EnumerationCount);
            Assert.Equal(3, series.Count);
        }

        [Fact]
        public void AllNullTypedInput_IsEnumeratedOnce()
        {
            var source = new CountingEnumerable<int?>(new int?[] { null, null });

            var series = new Series(source);

            Assert.Equal(1, source.EnumerationCount);
            Assert.Equal(typeof(object), series.DataType);
        }

        [Fact]
        public void TypedInput_WithIndex_UsesProvidedIndex()
        {
            var series = new Series(new List<int> { 1, 2 }, index: new object[] { "x", "y" });

            Assert.IsType<StringIndex>(series.RawIndex);
            Assert.Equal(new object[] { "x", "y" }, series.RawIndex.ToList());
        }

        [Fact]
        public void TypedInput_WithMismatchedIndex_Throws()
        {
            Assert.Throws<ArgumentException>(() => new Series(new List<int> { 1, 2 }, index: new object[] { "x" }));
        }

        [Fact]
        public void TypedInput_DefaultIndex_MatchesCount()
        {
            var series = new Series(new List<long> { 5, 6, 7 });

            Assert.IsType<RangeIndex>(series.RawIndex);
            Assert.Equal(3, series.RawIndex.Count);
            Assert.Equal(new object[] { 0, 1, 2 }, series.RawIndex.ToList());
        }

        [Theory]
        [InlineData(typeof(long), typeof(Int64ValuesStorage))]
        [InlineData(typeof(double), typeof(DoubleValueStorage))]
        public void TypedInput_WithDtype_UsesSpecifiedType(Type dtype, Type expectedStorage)
        {
            // An explicit dtype bypasses the fast path and converts through the boxed path.
            var series = new Series(new List<int> { 1, 2 }, dtype: dtype);

            Assert.Equal(dtype, series.DataType);
            Assert.IsType(expectedStorage, series.Storage);
            Assert.Equal(new[] { Convert.ChangeType(1, dtype), Convert.ChangeType(2, dtype) }, series.Storage.ToList());
        }

        [Fact]
        public void BoxedPath_StillUsesNumericFactories()
        {
            var storage = Series.CreateValueStorage(typeof(long), new List<object?> { 1, null, 3L }, copy: false);

            Assert.IsType<Int64ValuesStorage>(storage);
            Assert.Equal(new object?[] { 1L, null, 3L }, storage.ToList());
        }

        [Fact]
        public void TypedInput_DoesNotBoxElements()
        {
            const int count = 1_000_000;
            var source = Enumerable.Range(0, count).ToList();

            long before = GC.GetAllocatedBytesForCurrentThread();
            var series = new Series(source);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            // One int[] copy plus the null bitmap; boxing would cost at least 24 bytes per element.
            long rawBytes = (long)count * sizeof(int);
            Assert.True(allocated < rawBytes * 2, $"Allocated {allocated:N0} bytes for {rawBytes:N0} bytes of data.");
            Assert.Equal(count, series.Count);
        }

        [Fact]
        public void NullableStorageConstructors_DoNotBoxElements()
        {
            const int count = 100_000;
            var doubles = Enumerable.Range(0, count).Select(i => (double?)i).ToArray();
            var decimals = Enumerable.Range(0, count).Select(i => (decimal?)i).ToArray();

            long before = GC.GetAllocatedBytesForCurrentThread();
            var doubleStorage = new DoubleValueStorage(doubles);
            long doubleAllocated = GC.GetAllocatedBytesForCurrentThread() - before;

            before = GC.GetAllocatedBytesForCurrentThread();
            var decimalStorage = new DecimalStorage(decimals);
            long decimalAllocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.True(doubleAllocated < (long)count * sizeof(double) * 2, $"double: {doubleAllocated:N0} bytes");
            Assert.True(decimalAllocated < (long)count * sizeof(decimal) * 2, $"decimal: {decimalAllocated:N0} bytes");
            Assert.Equal((double)(count - 1), doubleStorage.GetValue(count - 1));
            Assert.Equal((decimal)(count - 1), decimalStorage.GetValue(count - 1));
        }

        private const int TwoMillion = 2_000_000;

        private static void AssertDoubleSeries(Series series, Func<int, double> expectedAt)
        {
            Assert.Equal(typeof(double), series.DataType);
            Assert.IsType<DoubleValueStorage>(series.Storage);
            Assert.Equal(TwoMillion, series.Count);
            Assert.Empty(series.Storage.NullIndices);
            Assert.IsType<RangeIndex>(series.RawIndex);
            Assert.Equal(TwoMillion, series.RawIndex.Count);

            var values = ((DoubleValueStorage)series.Storage).ValuesSpan;
            for (int i = 0; i < TwoMillion; i++)
            {
                if (values[i] != expectedAt(i))
                    Assert.Fail($"Value at {i}: expected {expectedAt(i)}, got {values[i]}.");
            }
        }

        [Fact]
        [Trait("Category", "Stress")]
        public void TwoMillionDoubles_UseTypedPath()
        {
            var source = Enumerable.Range(0, TwoMillion).Select(i => i + 0.5).ToList();

            long before = GC.GetAllocatedBytesForCurrentThread();
            var series = new Series(source);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            output.WriteLine($"Series(List<double> 2M): {allocated / 1048576.0:F1} MB allocated");

            AssertDoubleSeries(series, i => i + 0.5);

            // One double[] copy plus the null bitmap.
            long rawBytes = (long)TwoMillion * sizeof(double);
            Assert.True(allocated < rawBytes * 2, $"Allocated {allocated:N0} bytes for {rawBytes:N0} bytes of data.");
        }

        [Fact]
        [Trait("Category", "Stress")]
        public void TwoMillionFloats_AreWidenedToDouble_WithoutBoxing()
        {
            // i + 0.5f is exactly representable for i < 2^21, so the widened value is exact.
            var source = Enumerable.Range(0, TwoMillion).Select(i => i + 0.5f).ToList();

            long before = GC.GetAllocatedBytesForCurrentThread();
            var series = new Series(source);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            output.WriteLine($"Series(List<float> 2M): {allocated / 1048576.0:F1} MB allocated");

            AssertDoubleSeries(series, i => (double)(i + 0.5f));

            // One widened double[] plus the null bitmap.
            long rawBytes = (long)TwoMillion * sizeof(double);
            Assert.True(allocated < rawBytes * 2, $"Allocated {allocated:N0} bytes for {rawBytes:N0} bytes of data.");
        }

        private sealed class CountingEnumerable<T>(IEnumerable<T> inner) : IEnumerable<T>
        {
            public int EnumerationCount { get; private set; }

            public IEnumerator<T> GetEnumerator()
            {
                EnumerationCount++;
                return inner.GetEnumerator();
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }
    }
}
