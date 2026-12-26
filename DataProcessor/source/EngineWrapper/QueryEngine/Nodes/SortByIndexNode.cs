using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Nodes
{
    internal class SortByIndexNode: QueryNode
    {
        /// <summary>
        /// The comparator for sorting
        /// </summary>
        public Delegate? Comparator { get; }

        /// <summary>
        /// Expected data type of index
        /// </summary>
        public Type IndexType { get; internal set; }

        public Type? SeriesDataType = null; // it is uninittialized type.In build phase it can be changed

        public bool IsAscending { get; internal set; }

        public SortByIndexNode(Delegate? comparator, Type type, Type? seriesDataType = null, bool ascending = true) : base(type, type)
        {
            Comparator = comparator;
            IndexType = type;
            SeriesDataType = seriesDataType;
            IsAscending = ascending;
        }

        protected override void Validate(Type currentType)
        {
            // needn't to care about the current type due to this just sort the index

            // Có thể validate comparer ở đây nếu muốn
        }

        protected override void ResolveTypes(Type currentType)
        {
            InputType = currentType;
            OutputType = currentType;
        }
    }
}
