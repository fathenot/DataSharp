using DataProcessor.source.Core.ValueStorage;
using DataProcessor.source.EngineWrapper.QueryEngine.Nodes;
using System.Reflection;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Executor
{
    /// <summary>
    /// Keeps the rows that satisfy the predicate, in a single scan.
    /// </summary>
    internal sealed class WhereExecutor : IQueryNodeExecutor<SeriesWhereNode>
    {
        private static readonly MethodInfo RunMethod =
            typeof(WhereExecutor).GetMethod(nameof(Run), BindingFlags.NonPublic | BindingFlags.Static)!;

        public ExecutionState Execute(ExecutionState state, SeriesWhereNode node)
        {
            var run = RunMethod
                .MakeGenericMethod(node.Predicate.GetType().GetGenericArguments()[0])
                .CreateDelegate<Func<ExecutionState, Delegate, ExecutionState>>();

            return run(state, node.Predicate);
        }

        private static ExecutionState Run<T>(ExecutionState state, Delegate predicateDelegate)
        {
            var predicate = (Func<T, bool>)predicateDelegate;
            var read = StorageReader.Create<T>(state.Storage);

            // Null rows are dropped unless the predicate explicitly takes Nullable<T>.
            bool predicateTakesNull = Nullable.GetUnderlyingType(typeof(T)) != null;

            var kept = new int[state.Count];
            int count = 0;

            for (int i = 0; i < kept.Length; i++)
            {
                bool isNull = state.NullMap.IsNull(i);
                if (isNull && !predicateTakesNull)
                    continue;

                if (predicate(isNull ? default! : read(i)))
                    kept[count++] = i;
            }

            return count == state.Count ? state : state.Take(kept.AsSpan(0, count));
        }
    }
}
