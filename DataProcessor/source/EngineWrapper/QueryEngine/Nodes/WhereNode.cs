using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Nodes
{
    internal class SeriesWhereNode: QueryNode
    {
        public Delegate Predicate { get; }

        public Type ValueType { get; }

        public SeriesWhereNode(Delegate predicate, Type valueType): base(valueType, valueType)
        {
            Predicate = predicate;
            ValueType = valueType;
        }

        protected override void Validate(Type currentType)
        {
            if (!TypeCompatibility.IsCompatible(InputType, currentType))
            {
                throw new InvalidOperationException(
                    $"Where expects {InputType}, but received {currentType}.");
            }
        }

        protected override void ResolveTypes(Type currentType)
        {
            InputType = currentType;
            OutputType = currentType;
        }
    }
}

