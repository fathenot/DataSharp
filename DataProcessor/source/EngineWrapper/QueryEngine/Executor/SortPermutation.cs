namespace DataProcessor.source.EngineWrapper.QueryEngine.Executor
{
    /// <summary>
    /// Shared pieces of the two sort executors: binding comparer delegates and applying a permutation.
    /// </summary>
    internal static class SortPermutation
    {
        /// <summary>Gets the element type a comparer delegate of shape (T, T) -> int compares.</summary>
        internal static Type KeyType(Delegate comparer)
        {
            var method = comparer.GetType().GetMethod("Invoke")!;
            var parameters = method.GetParameters();

            if (method.ReturnType != typeof(int)
                || parameters.Length != 2
                || parameters[0].ParameterType != parameters[1].ParameterType)
            {
                throw new InvalidOperationException(
                    $"A sort comparer must have the shape (T, T) -> int, but received {comparer.GetType()}.");
            }

            return parameters[0].ParameterType;
        }

        internal static Comparison<T> ToComparison<T>(Delegate comparer)
        {
            return comparer switch
            {
                Comparison<T> comparison => comparison,
                Func<T, T, int> func => new Comparison<T>(func),
                _ => throw new InvalidOperationException(
                    $"Use Comparison<T> or Func<T, T, int> as a sort comparer, not {comparer.GetType()}.")
            };
        }

        /// <summary>
        /// Sorts row positions and reorders the whole state by them. Equal rows keep their original order.
        /// </summary>
        internal static ExecutionState Apply(ExecutionState state, Comparison<int> compareRows)
        {
            var order = new int[state.Count];
            for (int i = 0; i < order.Length; i++)
                order[i] = i;

            Array.Sort(order, (a, b) =>
            {
                int result = compareRows(a, b);
                return result != 0 ? result : a.CompareTo(b);
            });

            for (int i = 0; i < order.Length; i++)
            {
                if (order[i] != i)
                    return state.Take(order);
            }

            return state;
        }
    }
}
