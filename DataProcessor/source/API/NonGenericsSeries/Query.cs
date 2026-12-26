using DataProcessor.source.EngineWrapper.QueryEngine;
using DataProcessor.source.EngineWrapper.QueryEngine.Nodes;

namespace DataProcessor.source.API.NonGenericsSeries
{
    public partial class Series
    {
        /// <summary>
        /// Executes a query against the current series using a builder function to define query parameters and
        /// operations.
        /// </summary>
        /// <remarks>The builder function is invoked with a new <see cref="SeriesQuery"/> instance,
        /// allowing you to fluently specify filters, projections, or other query operations. The query is executed
        /// immediately after the builder function completes.</remarks>
        /// <param name="build">A function that configures a <see cref="SeriesQuery"/> by specifying query criteria and operations.
        /// The function should return the configured builder instance.</param>
        /// <returns>A <see cref="Series"/> containing the results of the executed query. The returned series reflects the
        /// criteria and operations defined in the builder function.</returns>
        public SeriesQuery Query()
        {
            var plan = new SeriesQueryWorks();
            plan.Add(new SeriesSourceNode(this, this.index));
            return new SeriesQuery(plan);
        }

        //public Series Query(Func<SeriesQuery, SeriesQuery> build)
        //{
        //    ArgumentNullException.ThrowIfNull(build);

        //    return build(Query()).Execute();
        //}
    }
}

