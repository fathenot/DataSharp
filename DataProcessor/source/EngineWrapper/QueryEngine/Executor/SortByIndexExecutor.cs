using DataProcessor.source.Core.IndexTypes;
using DataProcessor.source.EngineWrapper.QueryEngine.Nodes;
using System.Reflection;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Executor
{
    /// <summary>
    /// Blocking operator that reorders the whole dataset according to its index.
    /// </summary>
    internal sealed class SortByIndexExecutor : IQueryNodeExecutor<SortByIndexNode>
    {
        private static readonly MethodInfo RunMethod =
            typeof(SortByIndexExecutor).GetMethod(nameof(Run), BindingFlags.NonPublic | BindingFlags.Static)!;

        public ExecutionState Execute(ExecutionState state, SortByIndexNode node)
        {
            if (node.Comparator == null)
            {
                Comparison<object> byDefault = node.IsAscending
                    ? CompareKeys
                    : (x, y) => CompareKeys(y, x);
                return Run<object>(state, byDefault);
            }

            var run = RunMethod
                .MakeGenericMethod(SortPermutation.KeyType(node.Comparator))
                .CreateDelegate<Func<ExecutionState, Delegate, ExecutionState>>();

            return run(state, node.Comparator);
        }

        private static ExecutionState Run<TKey>(ExecutionState state, Delegate comparer)
        {
            var compare = SortPermutation.ToComparison<TKey>(comparer);

            var keys = new TKey[state.Count];
            for (int i = 0; i < keys.Length; i++)
            {
                object key = state.Index.GetIndex(i);
                keys[i] = key is TKey typed
                    ? typed
                    : throw new InvalidOperationException(
                        $"SortByIndex comparer expects {typeof(TKey)}, but the index holds {key.GetType()}.");
            }

            return SortPermutation.Apply(state, (a, b) => compare(keys[a], keys[b]));
        }

        /// <summary>Default key order. Multi-level keys are compared level by level.</summary>
        private static int CompareKeys(object x, object y)
        {
            if (x is MultiKey left && y is MultiKey right)
            {
                for (int level = 0; level < Math.Min(left.Length, right.Length); level++)
                {
                    int result = CompareKeys(left[level], right[level]);
                    if (result != 0)
                        return result;
                }
                return left.Length.CompareTo(right.Length);
            }

            return Comparer<object>.Default.Compare(x, y);
        }
    }
}
