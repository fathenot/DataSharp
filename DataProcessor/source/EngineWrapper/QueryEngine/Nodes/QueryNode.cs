using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Nodes
{
    public abstract class QueryNode
    {
        public Type InputType { get; internal set; }
        public Type OutputType { get; internal set; }

        public QueryNode(Type inputType, Type outputType)
        {
            this.InputType = inputType;
            this.OutputType = outputType;
        }

        public Type Build(Type current)
        {

            Validate(current);

            ResolveTypes(current);

            return OutputType;
        }

        protected abstract void Validate(Type currentType);

        protected abstract void ResolveTypes(Type currentType);
    }
}

