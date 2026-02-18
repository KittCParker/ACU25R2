using PX.Data;
using PX.Objects.CN.ProjectAccounting.Descriptor;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.PM;


namespace PX.Objects.CN.ProjectAccounting.EP.GraphExtensions
{
	public class ExpenseClaimDetailEntryExt : PXGraphExtension<ExpenseClaimDetailEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.construction>();
        }

        [PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRestrictor(typeof(Where<PMTask.type, NotEqual<ProjectTaskType.revenue>>),
            ProjectAccountingMessages.TaskTypeIsNotAvailable)]
        protected virtual void _(Events.CacheAttached<EPExpenseClaimDetails.taskID> e)
        {
        }
    }
}
