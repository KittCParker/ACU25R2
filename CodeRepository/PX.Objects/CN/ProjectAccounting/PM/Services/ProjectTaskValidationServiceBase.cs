using System.Linq;
using PX.Data;

namespace PX.Objects.CN.ProjectAccounting.PM.Services
{
    public abstract class ProjectTaskValidationServiceBase
    {
        private readonly PXGraph graph;

        protected ProjectTaskValidationServiceBase()
        {
			graph = PXGraph.CreateInstance(typeof(PXGraph));
		}

        protected abstract bool IsTaskUsedInCostDocument(int? projectID, int? taskId);

        protected abstract bool IsTaskUsedInRevenueDocument(int? projectID, int? taskId);

        protected bool IsTaskUsed<TTable, TProjectField, TProjectTaskField>(int? projectID, int? projectTaskId)
            where TTable : class, IBqlTable, new()
            where TProjectField : IBqlField
			where TProjectTaskField : IBqlField
		{
            return new PXSelect<TTable,
                    Where<TProjectField, Equal<Required<TProjectField>>, And<TProjectTaskField, Equal<Required<TProjectTaskField>>>>>(graph)
                .Select(projectID, projectTaskId).FirstTableItems.Any();
        }

        protected bool IsTaskUsed<TTable, TProjectField, TProjectTaskField, TBudgetTypeField>(int? projectID, int? projectTaskId, string budgetType)
            where TTable : class, IBqlTable, new()
			where TProjectField : IBqlField
			where TProjectTaskField : IBqlField
            where TBudgetTypeField : IBqlField
        {
            return new PXSelect<TTable,
                    Where<TProjectField, Equal<Required<TProjectField>>, And<TProjectTaskField, Equal<Required<TProjectTaskField>>,
                        And<TBudgetTypeField, Equal<Required<TBudgetTypeField>>>>>>(graph)
                .Select(projectID, projectTaskId, budgetType).FirstTableItems.Any();
        }
    }
}
