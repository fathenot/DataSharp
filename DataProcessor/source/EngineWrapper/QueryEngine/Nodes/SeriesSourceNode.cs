using DataProcessor.source.API.DataFrame;
using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.IndexTypes;
using DataProcessor.source.Core.ValueStorage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Nodes
{
    internal class SeriesSourceNode: QueryNode
    {
        internal DataIndex? index { get; }
        internal Series series;
        
        public SeriesSourceNode(Series series, DataIndex index): base(series.DataType, series.DataType)
        {
            this.series = series;
            this.index = index;
            this.OutputType = series.DataType;
            this.InputType = series.DataType;
        }

        protected override void Validate(Type currentType)
        {
            // Source node is always valid.
        }

        protected override void ResolveTypes(Type currentType)
        {
            // Source node already defines its input/output types.
        }

    }
}
