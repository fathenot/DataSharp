using DataProcessor.source.Core.ValueStorage;
using DataProcessor.source.EngineWrapper.QueryEngine.Nodes;
using System.Reflection;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Executor
{
    /// <summary>
    /// Blocking operator that reorders the whole dataset by value. Nulls go last in either direction,
    /// unless the comparer takes Nullable&lt;T&gt; and therefore orders them itself.
    /// </summary>
    internal sealed class SortByValueExecutor : IQueryNodeExecutor<SortByValueNode>
    {
        private static readonly MethodInfo RunMethod =
            typeof(SortByValueExecutor).GetMethod(nameof(Run), BindingFlags.NonPublic | BindingFlags.Static)!;

        public ExecutionState Execute(ExecutionState state, SortByValueNode node)
        {
            var comparer = node.Comparator
                ?? throw new InvalidOperationException("SortByValue has no comparer; the query was not built.");

            var keyType = SortPermutation.KeyType(comparer);
            if (!TypeCompatibility.IsCompatible(keyType, state.DataType))
            {
                throw new InvalidOperationException(
                    $"SortByValue comparer expects {keyType}, but the values are {state.DataType}.");
            }

            var run = RunMethod
                .MakeGenericMethod(keyType)
                .CreateDelegate<Func<ExecutionState, Delegate, ExecutionState>>();

            return run(state, comparer);
        }

        private static ExecutionState Run<TKey>(ExecutionState state, Delegate comparer)
        {
            var compare = SortPermutation.ToComparison<TKey>(comparer);
            var read = StorageReader.Create<TKey>(state.Storage);
            bool comparerTakesNull = Nullable.GetUnderlyingType(typeof(TKey)) != null;

            var keys = new TKey[state.Count];
            var isNullLast = new bool[state.Count];
            for (int i = 0; i < keys.Length; i++)
            {
                if (!state.NullMap.IsNull(i))
                    keys[i] = read(i);
                else
                    isNullLast[i] = !comparerTakesNull;
            }

            return SortPermutation.Apply(state, (a, b) =>
            {
                if (isNullLast[a] || isNullLast[b])
                    return isNullLast[a].CompareTo(isNullLast[b]);
                return compare(keys[a], keys[b]);
            });
        }
    }
}
