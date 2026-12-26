using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace DataProcessor.source.EngineWrapper.SortingEngine
{
    internal static class ComparerFactory
    {
        /// <summary>
        /// Creates a strongly typed comparison delegate for the specified type.
        /// </summary>
        /// <param name="type">The value type to compare.</param>
        /// <param name="ascending">
        /// Whether the comparison should use ascending order.
        /// </param>
        /// <returns>
        /// A <see cref="Comparison{T}"/> delegate represented as <see cref="Delegate"/>.
        /// </returns>
        public static Delegate Create(Type type, bool ascending = true)
        {
            if (type == null)
                throw new ArgumentNullException(nameof(type));

            // Nullable<T> is compared using T.
            type = Nullable.GetUnderlyingType(type) ?? type;

            var comparerType = typeof(Comparer<>).MakeGenericType(type);

            var comparer = comparerType
                .GetProperty(nameof(Comparer<int>.Default))!
                .GetValue(null)!;

            var comparisonType = typeof(Comparison<>)
                .MakeGenericType(type);

            var comparerDelegate = comparerType
                .GetMethod(nameof(Comparer<int>.Compare))!
                .CreateDelegate(
                    comparisonType,
                    comparer);

            if (ascending)
                return comparerDelegate;

            return Reverse(comparerDelegate, type);
        }

        private static Delegate Reverse(
            Delegate comparator,
            Type type)
        {
            var method = typeof(ComparerFactory)
                .GetMethod(
                    nameof(ReverseGeneric),
                    BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(type);

            return (Delegate)method.Invoke(
                null,
                new object[] { comparator })!;
        }

        private static Comparison<T> ReverseGeneric<T>(
            Delegate comparator)
        {
            var compare = (Comparison<T>)comparator;

            return (x, y) => compare(y, x);
        }
    }
}
