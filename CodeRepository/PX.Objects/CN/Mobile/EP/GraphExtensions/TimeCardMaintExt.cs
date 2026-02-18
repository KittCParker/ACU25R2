using PX.Data;
using PX.Objects.CN.Mobile.EP.Descriptor.Attributes;
using PX.Objects.CS;
using PX.Objects.EP;
using PX.Objects.GL;

namespace PX.Objects.CN.Mobile.EP.GraphExtensions.TimeCardMaintExt
{
    public class TimeCardMaintExt : PXGraphExtension<TimeCardMaint>
    {
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.construction>();
		}

		[MobileProjectCostCode(
								typeof(TimeCardMaint.EPTimeCardSummaryWithInfo.projectTaskID),
								AccountType.Expense,
								projectField: typeof(TimeCardMaint.EPTimeCardSummaryWithInfo.projectID),
								inventoryField: typeof(TimeCardMaint.EPTimeCardSummaryWithInfo.labourItemID),
								useNewDefaulting: true)]
		protected virtual void _(Events.CacheAttached<TimeCardMaint.EPTimeCardSummaryWithInfo.costCodeID> e)
        {
        }

		[MobileProjectCostCode(
								typeof(TimeCardMaint.EPTimecardDetail.projectTaskID),
								AccountType.Expense,
								projectField: typeof(TimeCardMaint.EPTimecardDetail.projectID),
								inventoryField: typeof(TimeCardMaint.EPTimecardDetail.labourItemID),
								useNewDefaulting: true)]
		protected virtual void _(Events.CacheAttached<TimeCardMaint.EPTimecardDetail.costCodeID> e)
        {
        }

		[MobileProjectCostCode(
								typeof(EPTimeCardItem.taskID),
								AccountType.Expense,
								projectField: typeof(EPTimeCardItem.projectID),
								inventoryField: typeof(EPTimeCardItem.inventoryID),
								useNewDefaulting: true)]
		protected virtual void _(Events.CacheAttached<EPTimeCardItem.costCodeID> e)
        {
        }
    }
}
