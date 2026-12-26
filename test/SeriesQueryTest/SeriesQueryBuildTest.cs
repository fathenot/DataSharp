using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.IndexTypes;
using DataProcessor.source.EngineWrapper.QueryEngine.Nodes;
using NUnit.Framework.Legacy;
using System;
namespace test.SeriesQueryTest
{
    public class SeriesQueryBuildTest
    {
        [Fact]
        public void Source_Build_ShouldReturnSeriesType()
        {
            var series = new Series(data: new List<object>(), dtype: typeof(int));
            var query = series.Query();
            query.Build();
            var sourceNode = query.Plan.Nodes.First();
            Assert.Equal(typeof(int), sourceNode.OutputType);
        }

        [Fact]
        public void Where_IntSeries_IntPredicate_ShouldPass()
        {
            object[] data = { 1, 2, 3, 4, null };
            var series = new Series(data: data);
            var query = series.Query();
            query.Where<int>(x => x > 0);
            query.Build();
            var sourceNode = query.Plan.Nodes[1];
            // Pass if no exception occcur

        }

        [Fact]
        public void Where_IntSeries_NullableIntPredicate_ShouldPass()
        {
            object[] data = { 1, 2, 3, 4, null };
            var series = new Series(data: data);
            var query = series.Query();
            query.Where<int?>(x => x > 0);
            query.Build();
            var sourceNode = query.Plan.Nodes[1];
            // Pass if no exception occcur
        }

        [Fact]
        public void Where_IntSeries_StringPredicate_ShouldThrow()
        {
            object[] data = { 1, 2, 3, 4, null };
            var series = new Series(data: data);
            var query = series.Query();
            query.Where<string?>(x => x == "0");
            var ex = Assert.Throws<InvalidOperationException>(() =>
            {
                query.Build();
            });
            var sourceNode = query.Plan.Nodes[1];

        }

        [Fact]
        public void Select_IntToDouble_ShouldResolveOutputType()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);
            var query = series.Query();
            query.Select<int, double>(x => x);
            query.Build();
            Assert.Equal(2, query.Plan.Nodes.Count);
            Assert.Equal(typeof(int), query.Plan.Nodes[1].InputType);
            Assert.Equal(typeof(double), query.Plan.Nodes[1].OutputType);
        }
        [Fact]
        public void Select_Chain_ShouldPropagateOutputType()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);
            var query = series.Query();
            query.Select<int, double>(x => x);
            query.Select(x => x.ToString());
            query.Build();

            Assert.Equal(3, query.Plan.Nodes.Count);
            Assert.Equal(typeof(double), query.Plan.Nodes[1].OutputType);
            Assert.Equal(typeof(double), query.Plan.Nodes[2].InputType);

            // Output type cannot be inferred because this overload uses
            // Func<dynamic, dynamic>, which is represented as Func<object, object>
            // at runtime.
            // Therefore, Build() keeps the output type as object.
            //
            // Assert.Equal(typeof(string), query.Plan.Nodes[2].OutputType);
        }

        [Fact]
        public void SortByValue_Default_ShouldInjectComparer()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);
            var query = series.Query();
            query.SortByValue();
            query.Build();

            var sortNode = (SortByValueNode)query.Plan.Nodes[1];
            Assert.NotNull(sortNode.Comparator);
            Assert.Equal(typeof(int), sortNode.OutputType);
        }

        [Fact]
        public void SortByValue_CustomComparer_ShouldNotReplaceComparer()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);

            Comparison<int> comparer = (x, y) => y.CompareTo(x);

            var query = series.Query();
            query.SortByValue(comparer);

            query.Build();

            var sortNode = (SortByValueNode)query.Plan.Nodes[1];

            Assert.Same(comparer, sortNode.Comparator);
        }

        [Fact]
        public void SortByValue_Descending_ShouldInjectDescendingComparer()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);
            var query = series.Query();
            query.SortByValue(asending: false);
            query.Build();

            var sortNode = (SortByValueNode)query.Plan.Nodes[1];
            Assert.NotNull(sortNode.Comparator);
            Assert.Equal(typeof(int), sortNode.OutputType);

            var comparator = sortNode.Comparator;

            Assert.True((int)comparator.DynamicInvoke(2, 1) < 0);
            Assert.True((int)comparator.DynamicInvoke(1, 2) > 0);
            Assert.Equal(0, (int)comparator.DynamicInvoke(2, 2));
        }

        [Fact]
        public void SortByIndex_ShouldResolveIndexType()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);
            var index = series.IndexType;
            var query = series.Query();
            query.SortByIndex();
            query.Build();
            Assert.Equal(typeof(int), query.Plan.Nodes[1].OutputType);
            Assert.Equal(typeof(int), index);
        }

        [Fact]
        public void SortByIndex_StringIndex()
        {
            object[] data = { 1, 2, 3, 4 };
            object[] index = { "a", "234", "argf", "ág" };
            var series = new Series(data: data, index: index);
            var indexType = series.IndexType;
            var query = series.Query();
            query.SortByIndex();
            query.Build();
            Assert.Equal(typeof(int), query.Plan.Nodes[1].OutputType);
            Assert.Equal(typeof(string), indexType);
        }

        [Fact]
        public void TestSortMultikeyIndex()
        {
            object[] data = { 10, 20, 30, 40 };

            var index = new List<object>
            {
                new MultiKey(1, "A"),
                new MultiKey(2, "B"),
                new MultiKey(3, "A"),
                new MultiKey(4, "C")
            };

            var series = new Series(
                data: data,
                index: index
            );

            var query = series.Query();
            query.SortByIndex();

            query.Build();

            var sortNode = (SortByIndexNode)query.Plan.Nodes[1];

            Assert.Equal(typeof(MultiKey), sortNode.IndexType);
        }

        [Fact]
        public void Build_ShouldPropagateTypesAcrossNodes()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);

            var query = series.Query();

            query.Where<int>(x => x > 0);
            query.Select<int, double>(x => x * 1.5);
            query.Where<double>(x => x > 0);
            query.SortByValue();

            query.Build();

            var nodes = query.Plan.Nodes;

            var where1 = (SeriesWhereNode)nodes[1];
            var select = (SeriesSelectNode)nodes[2];
            var where2 = (SeriesWhereNode)nodes[3];
            var sort = (SortByValueNode)nodes[4];

            // Where<int>
            Assert.Equal(typeof(int), where1.InputType);
            Assert.Equal(typeof(int), where1.OutputType);

            // Select<int, double>
            Assert.Equal(typeof(int), select.InputType);
            Assert.Equal(typeof(double), select.OutputType);

            // Where<double>
            Assert.Equal(typeof(double), where2.InputType);
            Assert.Equal(typeof(double), where2.OutputType);

            // SortByValue<double>
            Assert.Equal(typeof(double), sort.InputType);
            Assert.Equal(typeof(double), sort.OutputType);
            Assert.Equal(typeof(double), sort.ExpectedType);
            Assert.NotNull(sort.Comparator);
        }

        [Fact]
        public void Build_InvalidQuery_ShouldThrow()
        {
            object[] data = { 1, 2, 3, 4 };
            var series = new Series(data: data);

            var query = series.Query();

            query.Select<int, double>(x => x * 1.5);

            // Current type sau Select là double,
            // nhưng Where yêu cầu int.
            query.Where<int>(x => x > 0);

            var exception = Assert.Throws<InvalidOperationException>(() =>
            {
                query.Build();
            });

            Assert.Contains(typeof(int).ToString(), exception.Message);
            Assert.Contains(typeof(double).ToString(), exception.Message);
        }
    }
}
