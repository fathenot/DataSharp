using DataProcessor.source.Core.IndexTypes;

namespace test.TestIndex
{
    public class TestRangeIndex
    {
        [Fact]
        public void TestRangeIndexCreation()
        {
            // Arrange
            var rangeValues = new List<int> { 1, 2, 3, 4, 5 };
            var index = new RangeIndex(1, 5);

            // Act
            var count = index.Count;
            var firstValue = index.GetIndex(0);

            // Assert
            Assert.Equal(5, count);
            Assert.Equal(1, (int)firstValue);
        }

        [Fact]
        public void TestRangeIndexContains()
        {
            // Arrange
            var index = new RangeIndex(1, 5);

            // Act
            var containsValue = index.Contains(3);

            // Assert
            Assert.True(containsValue);
        }

        [Fact]
        public void TestRangeIndexDoesNotContain1()
        {
            // Arrange
            var index = new RangeIndex(1, 5);

            // Act
            var containsValue = index.Contains(6);

            // Assert
            Assert.False(containsValue);
        }

        [Fact]
        public void TestRangeIndexDoesNotContain2()
        {
            var index = new RangeIndex(1, 6, 2);
            Assert.False(index.Contains(6));
            Assert.True(index.Contains(5));
        }

        [Fact]
        public void TestRangeIndexGetIndexPosition()
        {
            // Arrange
            var index = new RangeIndex(1, 250, 8);
            // Act
            var positions = index.GetIndexPosition(17);
            // Assert
            Assert.Single(positions);
            Assert.Equal(2, positions[0]);
        }

        [Fact]
        public void TestApplyLinq()
        {
            var index = new RangeIndex(1, 251, 8);
            // Act
            var result = index.Select(x => (int)x * 2).ToList();
            // Assert
            Assert.Equal(32, result.Count);
            Assert.Equal(2, result[0]);
            Assert.Equal(249 * 2, result[31]);
        }

        [Fact]
        public void TestLargeNumberOfelement()
        {
            var index = new RangeIndex(0, 1999999);
            Assert.Equal(2000000, index.Count);
        }
    }
}

namespace test.TestIndex
{
    public class TestRangeIndexInclusiveEnd
    {
        [Theory]
        [InlineData(0, -1, 1, 0)]
        [InlineData(5, 2, 1, 0)]
        [InlineData(2, 5, -1, 0)]
        [InlineData(3, 3, 1, 1)]
        [InlineData(0, 4, 2, 3)]
        [InlineData(0, 5, 2, 3)]
        [InlineData(5, 0, -2, 3)]
        public void Count_AndDistinct_IncludeEnd(int start, int stop, int step, int expected)
        {
            var index = new DataProcessor.source.Core.IndexTypes.RangeIndex(start, stop, step);

            Assert.Equal(expected, index.Count);
            Assert.Equal(expected, index.IndexList.Count);
            Assert.Equal(index.IndexList, index.DistinctIndices());
        }

        [Fact]
        public void EmptySeries_HasEmptyIndex()
        {
            var series = new DataProcessor.source.API.NonGenericsSeries.Series(data: new List<object>(), dtype: typeof(int));

            Assert.Empty(series.Index);
        }
    }
}
