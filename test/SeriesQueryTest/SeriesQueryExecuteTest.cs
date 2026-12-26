using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.IndexTypes;
using DataProcessor.source.Core.ValueStorage;

namespace test.SeriesQueryTest
{
    public class SeriesQueryExecuteTest
    {
        private static Series Ints(params object?[] values) => new Series(data: values);

        [Fact]
        public void Where_KeepsValueAndIndexAligned()
        {
            var result = Ints(1, 2, 3, 4, 5).Query().Where<int>(v => v % 2 == 1).Execute();

            Assert.Equal(new object?[] { 1, 3, 5 }, result.Values);
            Assert.Equal(new object[] { 0, 2, 4 }, result.Index);
            Assert.IsType<Int32ValuesStorage>(result.Storage);
        }

        [Fact]
        public void Where_ChainedWithNulls_SkipsNullsAndKeepsSchema()
        {
            var result = Ints(1, null, 3, null, 5).Query()
                .Where<int>(v => v > 1).Where<int>(v => v < 5).Execute();

            Assert.Equal(new object?[] { 3 }, result.Values);
            Assert.Equal(new object[] { 2 }, result.Index);
            Assert.Equal(typeof(int?), result.DataType);
        }

        [Fact]
        public void Where_NullablePredicate_SeesNulls()
        {
            var result = Ints(1, null, 3).Query().Where<int?>(v => v == null).Execute();

            Assert.Equal(new object?[] { null }, result.Values);
            Assert.Equal(new object[] { 1 }, result.Index);
        }

        [Fact]
        public void Where_Strings()
        {
            var series = new Series(data: new object?[] { "a", "bb", null, "dd" });

            var result = series.Query().Where<string>(v => v.Length >= 2).Execute();

            Assert.Equal(new object?[] { "bb", "dd" }, result.Values);
            Assert.Equal(new object[] { 1, 3 }, result.Index);
        }

        [Fact]
        public void Where_RemovingEverything_ReturnsEmptySeries()
        {
            var result = Ints(1, 2).Query().Where<int>(v => v > 10).Execute();

            Assert.Empty(result.Values);
            Assert.Empty(result.Index);
        }

        [Fact]
        public void Execute_WithoutChange_ReturnsSource()
        {
            var series = Ints(1, 2, 3);

            Assert.Same(series, series.Query().Execute());
            Assert.Same(series, series.Query().Where<int>(v => v > 0).SortByValue().SortByIndex().Execute());
        }

        [Fact]
        public void Select_UsesStorageOfOutputType()
        {
            var result = Ints(1, 2).Query().Select<int, double>(v => v * 1.5).Execute();

            Assert.IsType<DoubleValueStorage>(result.Storage);
            Assert.Equal(typeof(double), result.DataType);
            Assert.Equal(new object?[] { 1.5, 3.0 }, result.Values);
        }

        [Fact]
        public void Select_PropagatesNulls()
        {
            var result = Ints(1, null, 3).Query().Select<int, int>(v => v * 10).Execute();

            Assert.IsType<Int32ValuesStorage>(result.Storage);
            Assert.Equal(typeof(int?), result.DataType);
            Assert.Equal(new object?[] { 10, null, 30 }, result.Values);
        }

        [Fact]
        public void Select_NullableIntToString()
        {
            var result = Ints(1, null).Query().Select<int, string>(v => $"#{v}").Execute();

            Assert.IsType<StringStorage>(result.Storage);
            Assert.Equal(new object?[] { "#1", null }, result.Values);
        }

        [Fact]
        public void Select_Dynamic_FallsBackToObjectStorage()
        {
            var result = Ints(1, 2).Query().Select(v => v + 1).Execute();

            Assert.IsType<ObjectValueStorage>(result.Storage);
            Assert.Equal(new object?[] { 2, 3 }, result.Values);
        }

        [Fact]
        public void Select_OtherOutputTypes()
        {
            var day = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var id = Guid.NewGuid();

            var dates = Ints(1, 2).Query().Select<int, DateTime>(v => day.AddDays(v)).Where<DateTime>(d => d > day.AddDays(1)).Execute();
            var floats = Ints(1, 2).Query().Select<int, float>(v => v / 2f).Where<float>(v => v > 0.5f).Execute();
            var flags = Ints(1, 2).Query().Select<int, bool>(v => v > 1).Where<bool>(v => v).Execute();
            var guids = Ints(1).Query().Select<int, Guid>(_ => id).Execute();

            Assert.Equal(DateTimeKind.Utc, ((DateTime)dates.Values[0]!).Kind);
            Assert.Equal(typeof(float), floats.DataType);
            Assert.Equal(new object?[] { 1.0 }, floats.Values);
            Assert.Equal(new object[] { 1 }, flags.Index);
            Assert.Equal(typeof(Guid), guids.DataType);
            Assert.Equal(new object?[] { id }, guids.Values);
        }

        [Theory]
        [InlineData(true, new object[] { 1, 2, 3 }, new object[] { 3, 2, 0 })]
        [InlineData(false, new object[] { 3, 2, 1 }, new object[] { 0, 2, 3 })]
        public void SortByValue_MovesIndexWithValue_NullsLast(bool ascending, object[] values, object[] index)
        {
            var result = Ints(3, null, 2, 1).Query().SortByValue(ascending).Execute();

            Assert.Equal(values.Append(null), result.Values);
            Assert.Equal(index.Append(1), result.Index);
        }

        [Fact]
        public void SortByValue_CustomComparers()
        {
            Comparison<int> reversed = (x, y) => y.CompareTo(x);
            Func<object, object, int> boxed = (x, y) => ((int)y).CompareTo((int)x);

            Assert.Equal(new object?[] { 3, 2, 1 }, Ints(1, 3, 2).Query().SortByValue(reversed).Execute().Values);
            Assert.Equal(new object?[] { 3, 2, 1 }, Ints(1, 3, 2).Query().SortByValue(boxed).Execute().Values);
        }

        [Fact]
        public void SortByValue_WrongComparerType_Throws()
        {
            Comparison<string> comparer = string.CompareOrdinal;

            Assert.Throws<InvalidOperationException>(() => Ints(2, 1).Query().SortByValue(comparer).Execute());
        }

        [Theory]
        [InlineData(true, new[] { "a", "b", "c" }, new object[] { 2, 3, 1 })]
        [InlineData(false, new[] { "c", "b", "a" }, new object[] { 1, 3, 2 })]
        public void SortByIndex_MovesValuesWithIndex(bool ascending, string[] index, object[] values)
        {
            var series = new Series(data: new object[] { 1, 2, 3 }, index: new object[] { "c", "a", "b" });

            var result = series.Query().SortByIndex(ascending).Execute();

            Assert.Equal(index, result.Index);
            Assert.Equal(values, result.Values);
        }

        [Fact]
        public void SortByIndex_MultiKey_ComparesLevelByLevel()
        {
            var series = new Series(
                data: new object[] { 1, 2, 3 },
                index: new List<object> { new MultiKey(2, "A"), new MultiKey(1, "B"), new MultiKey(1, "A") });

            var result = series.Query().SortByIndex().Execute();

            Assert.Equal(new object?[] { 3, 2, 1 }, result.Values);
        }

        [Fact]
        public void Pipeline_DoesNotModifySource_AndKeepsName()
        {
            var series = new Series(data: new object?[] { 3, null, 1, 2 }, name: "n");

            var result = series.Query()
                .Where<int>(v => v > 1)
                .Select<int, long>(v => v * 100L)
                .SortByValue()
                .Execute();

            Assert.Equal(new object?[] { 200L, 300L }, result.Values);
            Assert.Equal(new object[] { 3, 0 }, result.Index);
            Assert.Equal("n", result.Name);
            Assert.Equal(new object?[] { 3, null, 1, 2 }, series.Values);
            Assert.Equal(new object[] { 0, 1, 2, 3 }, series.Index);
        }
    }
}
