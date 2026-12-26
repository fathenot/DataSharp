using DataProcessor.source.Core.IndexTypes;

namespace test.TestIndex
{
    public class TestLazyIndexLookup
    {
        private sealed class Writable : Int32Index
        {
            public Writable(List<int> keys) : base(keys) { }

            public void Set(int position, int key) => this[position] = key;
        }

        [Fact]
        public void Lookup_AfterConstruction_FindsAllDuplicatePositions()
        {
            var index = new Int32Index(new List<int> { 7, 3, 7 });

            Assert.Equal(new[] { 0, 2 }, index.GetIndexPosition(7));
            Assert.True(index.Contains(3));
            Assert.Equal(-1, index.FirstPositionOf(4));
        }

        [Fact]
        public void Set_BeforeAnyLookup_DoesNotDuplicatePositions()
        {
            var index = new Writable(new List<int> { 1, 2 });

            index.Set(0, 2);

            Assert.Equal(new[] { 0, 1 }, index.GetIndexPosition(2));
            Assert.False(index.Contains(1));
        }

        [Fact]
        public void ConcurrentFirstLookups_Agree()
        {
            var index = new Int64Index(Enumerable.Range(0, 10_000).Select(i => (long)(i % 100)).ToList());

            Parallel.For(0, 64, i => Assert.Equal(100, index.GetIndexPosition((long)(i % 100)).Count()));
        }

        [Fact]
        public void NullKeys_AreStillRejectedAtConstruction()
        {
            Assert.Throws<ArgumentNullException>(() => new ObjectIndex(new List<object> { 1, null! }));
        }
    }
}
