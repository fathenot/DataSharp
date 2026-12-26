using DataProcessor.source.EngineWrapper.SortingEngine;
using System.Collections;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Nodes
{
    internal class SortByValueNode : QueryNode
    {
        /// <summary>
        /// The comparator for sorting
        /// This comparer can be changed in build phase when user don't explicit comparer
        /// </summary>
        public Delegate? Comparator { get; internal set; }

        /// <summary>
        /// Expected value type
        /// </summary>
        public Type ExpectedType { get; internal set; } // it has to be internal set to handle the case query chain - th ValueType is unpredicted/ not shown.
        public bool Ascending { get; }

        public SortByValueNode(Delegate? comparator, Type type, bool ascending = true) : base(type, type)
        {
            Comparator = comparator;
            ExpectedType = type;
            Ascending = ascending;
        }

        protected override void ResolveTypes(Type currentType)
        {

            InputType = currentType;
            OutputType = currentType;
            if (Comparator == null)
            {
                Comparator = ComparerFactory.Create(currentType, Ascending);
            }
        }

        protected override void Validate(Type currentType)
        {
            if (!TypeCompatibility.IsCompatible(ExpectedType, currentType))
            {
                throw new InvalidOperationException(
                    $"SortByValue expects {InputType}, but received {currentType}.");
            }

            // (Có thể thêm kiểm tra IComparable ở đây hoặc để executor xử lý)
        }

    }
}
