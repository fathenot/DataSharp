using System;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Nodes
{
    /// <summary>
    /// Represents a select operation in a series query plan.
    /// </summary>
    internal class SeriesSelectNode : QueryNode
    {
        /// <summary>
        /// Gets the delegate used to project each input value.
        /// </summary>
        public Delegate Selector { get; }
        public Type ValueType => InputType;
        public Type ResultType => OutputType;

        /// <summary>
        /// Initializes a new instance of the <see cref="SeriesSelectNode"/> class.
        /// </summary>
        /// <param name="selector">The delegate used to project input values.</param>
        /// <param name="valueType">The selector input type.</param>
        /// <param name="resultType">The selector result type.</param>
        public SeriesSelectNode(Delegate selector, Type valueType, Type resultType): base(valueType, resultType)
        {
            Selector = selector;
        }

        protected override void Validate(Type currentType)
        {
            if (!TypeCompatibility.IsCompatible(InputType, currentType))
            {
                throw new InvalidOperationException(
                    $"Select expects {InputType}, but received {currentType}.");
            }
        }

        protected override void ResolveTypes(Type currentType)
        {
            InputType = currentType;
            // Reference types already hold null and cannot be wrapped in Nullable<>.
            if (Nullable.GetUnderlyingType(currentType) != null && OutputType.IsValueType)
            {
                OutputType = typeof(Nullable<>)
                    .MakeGenericType(Nullable.GetUnderlyingType(OutputType) ?? OutputType);
            }
        }
    }
}
