using DataProcessor.source.Core.IndexTypes;
using System.Text;

namespace test.TestIndex
{
    public class TestIndexSetter
    {
        // The setters are protected, so each index type is exposed through a small subclass.
        private interface IWritable { void Set(int position, object value); }

        private sealed class Chars(List<char> k) : CharIndex(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Dates(List<DateTime> k) : DateTimeIndex(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Decimals(List<decimal> k) : DecimalIndex(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Doubles(List<double> k) : DoubleIndex(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Int32s(List<int> k) : Int32Index(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Int64s(List<long> k) : Int64Index(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Multis(List<MultiKey> k) : MultiIndex(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Objects(List<object> k) : ObjectIndex(k), IWritable { public void Set(int p, object v) => this[p] = v; }
        private sealed class Strings(List<string> k) : StringIndex(k), IWritable { public void Set(int p, object v) => this[p] = v; }

        /// <summary>Builds an index holding [a, b, a] and returns it with the three sample keys.</summary>
        private static (DataIndex index, object a, object b, object c) Create(string kind)
        {
            var d = new DateTime(2024, 1, 1);
            return kind switch
            {
                "char" => (new Chars(new() { 'a', 'b', 'a' }), 'a', 'b', 'c'),
                "datetime" => (new Dates(new() { d, d.AddDays(1), d }), d, d.AddDays(1), d.AddDays(2)),
                "decimal" => (new Decimals(new() { 1m, 2m, 1m }), 1m, 2m, 3m),
                "double" => (new Doubles(new() { 1.5, 2.5, 1.5 }), 1.5, 2.5, 3.5),
                "int32" => (new Int32s(new() { 1, 2, 1 }), 1, 2, 3),
                "int64" => (new Int64s(new() { 1L, 2L, 1L }), 1L, 2L, 5_000_000_000L),
                "multi" => (new Multis(new() { new MultiKey(1, "x"), new MultiKey(2, "y"), new MultiKey(1, "x") }),
                            new MultiKey(1, "x"), new MultiKey(2, "y"), new MultiKey(3, "z")),
                "object" => (new Objects(new() { 1, "b", 1 }), 1, "b", 'c'),
                "string" => (new Strings(new() { "a", "b", "a" }), "a", "b", "c"),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };
        }

        public static TheoryData<string> Kinds => new()
            { "char", "datetime", "decimal", "double", "int32", "int64", "multi", "object", "string" };

        [Theory, MemberData(nameof(Kinds))]
        public void Set_NewKey_MovesThatPosition(string kind)
        {
            var (index, a, _, c) = Create(kind);

            ((IWritable)index).Set(0, c);

            Assert.Equal(c, index.GetIndex(0));
            Assert.Equal(new[] { 0 }, index.GetIndexPosition(c));
            Assert.Equal(new[] { 2 }, index.GetIndexPosition(a));
        }

        [Theory, MemberData(nameof(Kinds))]
        public void Set_LastPositionOfKey_RemovesTheKey(string kind)
        {
            var (index, a, _, c) = Create(kind);

            ((IWritable)index).Set(0, c);
            ((IWritable)index).Set(2, c);

            Assert.False(index.Contains(a));
            Assert.Equal(new[] { 0, 2 }, index.GetIndexPosition(c));
        }

        [Theory, MemberData(nameof(Kinds))]
        public void Set_ExistingKey_KeepsPositionsInOrder(string kind)
        {
            var (index, _, b, _) = Create(kind);

            ((IWritable)index).Set(0, b);

            Assert.Equal(new[] { 0, 1 }, index.GetIndexPosition(b));
            Assert.Equal(0, index.FirstPositionOf(b));
        }

        [Theory, MemberData(nameof(Kinds))]
        public void Set_OutOfRange_Throws(string kind)
        {
            var (index, a, _, _) = Create(kind);

            Assert.Throws<ArgumentOutOfRangeException>(() => ((IWritable)index).Set(3, a));
            Assert.Throws<ArgumentOutOfRangeException>(() => ((IWritable)index).Set(-1, a));
        }

        [Theory, MemberData(nameof(Kinds))]
        public void Set_Null_ThrowsAndLeavesIndexUnchanged(string kind)
        {
            var (index, a, _, _) = Create(kind);

            Assert.ThrowsAny<Exception>(() => ((IWritable)index).Set(0, null!));

            Assert.Equal(a, index.GetIndex(0));
            Assert.Equal(new[] { 0, 2 }, index.GetIndexPosition(a));
        }

        [Fact]
        public void Set_String_IsNormalizedLikeTheConstructor()
        {
            var index = new Strings(new() { "a" });
            var decomposed = "é".Normalize(NormalizationForm.FormD);

            index.Set(0, decomposed);

            Assert.True(index.Contains(decomposed));
            Assert.Equal(new[] { 0 }, index.GetIndexPosition("é".Normalize(NormalizationForm.FormC)));
        }
    }
}
