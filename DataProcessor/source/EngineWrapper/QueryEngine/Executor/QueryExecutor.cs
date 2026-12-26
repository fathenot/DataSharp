using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.EngineWrapper.QueryEngine.Nodes;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Executor
{
    /// <summary>
    /// Runs a built query plan by passing one <see cref="ExecutionState"/> through each node's executor.
    /// </summary>
    internal static class QueryExecutor
    {
        private static readonly SelectExecutor Select = new();
        private static readonly WhereExecutor Where = new();
        private static readonly SortByValueExecutor SortByValue = new();
        private static readonly SortByIndexExecutor SortByIndex = new();

        /// <summary>
        /// Executes the plan against <paramref name="source"/>. Returns the source itself when no row,
        /// value or ordering changed.
        /// </summary>
        internal static Series Execute(Series source, SeriesQueryWorks plan)
        {
            var initial = ExecutionState.FromSeries(source);
            var state = initial;

            // Node 0 is the source node, already represented by the initial state.
            for (int i = 1; i < plan.Nodes.Count; i++)
            {
                state = plan.Nodes[i] switch
                {
                    SeriesSelectNode node => Select.Execute(state, node),
                    SeriesWhereNode node => Where.Execute(state, node),
                    SortByValueNode node => SortByValue.Execute(state, node),
                    SortByIndexNode node => SortByIndex.Execute(state, node),
                    var node => throw new NotSupportedException($"No executor for {node.GetType().Name}.")
                };
            }

            return ReferenceEquals(state, initial) ? source : state.ToSeries(source.Name);
        }
    }
}
