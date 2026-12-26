using DataProcessor.source.Core.ValueStorage;
using DataProcessor.source.EngineWrapper.QueryEngine.Nodes;
using System.Reflection;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Executor
{
    /// <summary>
    /// Projects every row into new typed storage. The index is unchanged.
    /// </summary>
    internal sealed class SelectExecutor : IQueryNodeExecutor<SeriesSelectNode>
    {
        private static readonly MethodInfo RunMethod =
            typeof(SelectExecutor).GetMethod(nameof(Run), BindingFlags.NonPublic | BindingFlags.Static)!;

        public ExecutionState Execute(ExecutionState state, SeriesSelectNode node)
        {
            // Bind the generic loop once from the selector's own signature, Func<TIn, TOut>.
            var run = RunMethod
                .MakeGenericMethod(node.Selector.GetType().GetGenericArguments())
                .CreateDelegate<Func<ExecutionState, SeriesSelectNode, ExecutionState>>();

            return run(state, node);
        }

        private static ExecutionState Run<TIn, TOut>(ExecutionState state, SeriesSelectNode node)
        {
            var selector = (Func<TIn, TOut>)node.Selector;
            var read = StorageReader.Create<TIn>(state.Storage);

            // Null propagates without calling the selector, unless the selector declares that it takes it:
            // a Nullable<T> input, or the untyped object -> object form.
            bool selectorTakesNull = Nullable.GetUnderlyingType(typeof(TIn)) != null
                || (typeof(TIn) == typeof(object) && typeof(TOut) == typeof(object));

            var values = new TOut[state.Count];
            var nulls = new NullBitMap(state.Count);

            for (int i = 0; i < values.Length; i++)
            {
                bool isNull = state.NullMap.IsNull(i);
                if (isNull && !selectorTakesNull)
                {
                    nulls.SetNull(i, true);
                    continue;
                }

                TOut result = selector(isNull ? default! : read(i));
                values[i] = result;
                if (result is null)
                    nulls.SetNull(i, true);
            }

            return new ExecutionState
            {
                Storage = StorageFactory.Create(values, nulls),
                NullMap = nulls,
                Index = state.Index,
                DataType = node.OutputType
            };
        }
    }
}
