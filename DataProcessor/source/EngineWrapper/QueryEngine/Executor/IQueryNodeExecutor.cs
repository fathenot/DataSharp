using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataProcessor.source.EngineWrapper.QueryEngine.Executor
{
    internal interface IQueryNodeExecutor<in TNode>
        where TNode : Nodes.QueryNode
    {
        ExecutionState Execute(ExecutionState state, TNode node);
    }
}
