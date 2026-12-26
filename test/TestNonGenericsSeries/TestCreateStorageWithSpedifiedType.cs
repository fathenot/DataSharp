using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.ValueStorage;
namespace test.TestNonGenericsSeries
{
    public class TestCreateStorageWithSpedifiedType
    {

        public static IEnumerable<object[]> TypeInferenceData => new List<object[]>
{
    // Basic specialized types
    new object[] { new object[] { 1, 2, 3 }, typeof(long), typeof(Int64ValuesStorage) },
    new object[] { new object[] { 1.0f, 2.0f }, typeof(double), typeof(DoubleValueStorage) },
    new object[] { new object[] { 3.14, 2.71 }, typeof(double), typeof(DoubleValueStorage) },
    new object[] { new object[] { 1.5m, 2.5m }, typeof(decimal), typeof(DecimalStorage) },
    new object[] { new object[] { true, false }, typeof(bool), typeof(BoolStorage) },
    new object[] { new object[] { "Hello", "World" }, typeof(string), typeof(StringStorage) },
    new object[] { new object[] { 'a', 'b' }, typeof(char), typeof(CharStorage) },
    new object[] { new object[] { new DateTime(2020, 1, 1) }, typeof(DateTime), typeof(DateTimeStorage) },

    // Null values
    new object[] { new object[] { null, true, false }, typeof(bool), typeof(BoolStorage) },
    new object[] { new object[] { 3.14, 2.71, null }, typeof(double), typeof(DoubleValueStorage) },
    new object[] { new object[] { 1, 2, null }, typeof(int), typeof(Int32ValuesStorage) },
    new object[] { new object[] { 1L, 2L, null }, typeof(long), typeof(Int64ValuesStorage) },
    new object[] { new object[] { "Hello", null }, typeof(string), typeof(StringStorage) },
    new object[] { new object[] { 'a', null }, typeof(char), typeof(CharStorage) },
    new object[] { new object[] { new DateTime(2020, 1, 1), null }, typeof(DateTime), typeof(DateTimeStorage) },

    // Integer family
    new object[] { new object[] { 1, 2, 3 }, typeof(int), typeof(Int32ValuesStorage) },
    new object[] { new object[] { 1L, 2L, 3L }, typeof(long), typeof(Int64ValuesStorage) },
    new object[] { new object[] { (short)1, (short)2 }, typeof(short), typeof(Int32ValuesStorage) },
    new object[] { new object[] { (byte)1, (byte)2 }, typeof(byte), typeof(Int32ValuesStorage) },

    // Explicit nullable types
    new object[] { new object[] { 1, 2, null }, typeof(int?), typeof(Int32ValuesStorage) },
    new object[] { new object[] { 1.5, null }, typeof(double?), typeof(DoubleValueStorage) },

    // Object / fallback
    new object[] { new object[] { Guid.NewGuid() }, typeof(Guid), typeof(ObjectValueStorage) },
    new object[] { new object[] { new Guid() }, typeof(Guid), typeof(ObjectValueStorage) },
    new object[] { new object[] { new object(), new object() }, typeof(object), typeof(ObjectValueStorage) },
};
        [Theory]
        [MemberData(nameof(TypeInferenceData))]

        public void RunTest(object[] rawData, Type type, Type expectedTypeStorage)
        {
            Assert.Equal(expectedTypeStorage, Series.CreateValueStorage(type, rawData.ToList(), false).GetType());
        }

        [Fact]
        public void CreateValueStorage_NullType_ShouldThrow()
        {
            var data = new List<object?> { 1, 2, 3 };

            Assert.Throws<ArgumentNullException>(() =>
                Series.CreateValueStorage(null!, data, false));
        }

        [Fact]
        public void CreateValueStorage_NullElements_ShouldThrow()
        {
            Assert.Throws<ArgumentNullException>(() =>
                Series.CreateValueStorage(typeof(int), null!, false));
        }

        [Theory]
        [InlineData(typeof(int))]
        [InlineData(typeof(long))]
        [InlineData(typeof(double))]
        [InlineData(typeof(decimal))]
        public void CreateValueStorage_WithNullValue_ShouldCreateStorage(Type type)
        {
            var data = new List<object?> { 1, 2, null };

            var storage = Series.CreateValueStorage(type, data, false);

            Assert.NotNull(storage);
        }
        public static IEnumerable<object[]> SupportedStorageValueData => new List<object[]>
        {
            new object[] { typeof(bool), new object?[] { true, null, false }, typeof(BoolStorage), new object?[] { true, null, false }, new[] { 1 } },
            new object[] { typeof(string), new object?[] { "a", null, "b" }, typeof(StringStorage), new object?[] { "a", null, "b" }, new[] { 1 } },
            new object[] { typeof(double), new object?[] { 1.5, null, 2 }, typeof(DoubleValueStorage), new object?[] { 1.5, null, 2.0 }, new[] { 1 } },
            new object[] { typeof(decimal), new object?[] { 1.5m, null, 2 }, typeof(DecimalStorage), new object?[] { 1.5m, null, 2m }, new[] { 1 } },
            new object[] { typeof(DateTime), new object?[] { new DateTime(2024, 1, 1), null }, typeof(DateTimeStorage), new object?[] { new DateTime(2024, 1, 1), null }, new[] { 1 } },
            new object[] { typeof(char), new object?[] { 'a', null, 'b' }, typeof(CharStorage), new object?[] { 'a', null, 'b' }, new[] { 1 } },
            new object[] { typeof(int), new object?[] { 1, null, 2 }, typeof(Int32ValuesStorage), new object?[] { 1, null, 2 }, new[] { 1 } },
            new object[] { typeof(short), new object?[] { (short)1, null, (short)2 }, typeof(Int32ValuesStorage), new object?[] { 1, null, 2 }, new[] { 1 } },
            new object[] { typeof(long), new object?[] { 1L, null, 2L }, typeof(Int64ValuesStorage), new object?[] { 1L, null, 2L }, new[] { 1 } },
            new object[] { typeof(float), new object?[] { 1.5f, null, 2.5f }, typeof(DoubleValueStorage), new object?[] { 1.5, null, 2.5 }, new[] { 1 } },
            new object[] { typeof(int?), new object?[] { 1, null, 2 }, typeof(Int32ValuesStorage), new object?[] { 1, null, 2 }, new[] { 1 } },
            new object[] { typeof(Guid), new object?[] { new Guid("11111111-1111-1111-1111-111111111111"), null }, typeof(ObjectValueStorage), new object?[] { new Guid("11111111-1111-1111-1111-111111111111"), null }, new[] { 1 } },
        };

        [Theory]
        [MemberData(nameof(SupportedStorageValueData))]
        public void CreateValueStorage_WithSpecifiedType_PreservesValuesAndNulls(Type type, object?[] rawData, Type expectedStorageType, object?[] expectedValues, int[] expectedNullIndices)
        {
            var storage = Series.CreateValueStorage(type, rawData.ToList(), false);

            Assert.Equal(expectedStorageType, storage.GetType());
            Assert.Equal(expectedValues, storage.ToList());
            Assert.Equal(expectedNullIndices, storage.NullIndices.ToArray());
        }
    }
}