using PX.Objects.IN.InventoryRelease;

namespace PX.Objects.IN.GraphExtensions.INReleaseProcessExt
{
	public class INTranSplitPlan : INRegisterEntryBaseExt.INTranSplitPlan<INReleaseProcess>
	{
	}

	public class SOLineSplitPlanSyncOnly : ItemPlanSyncOnly<INReleaseProcess, SO.SOLineSplit>
	{
	}
}
