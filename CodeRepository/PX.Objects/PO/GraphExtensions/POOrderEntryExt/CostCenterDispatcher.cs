using PX.Data;
using PX.Objects.IN;
using PX.Objects.IN.Attributes;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.PO.GraphExtensions.POOrderEntryExt
{
	public class CostCenterDispatcher : CostCenterDispatcher<POOrderEntry, POLine, POLine.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>()
				|| PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();
		}

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<POLine.costCenterID> e) { }
	}
}
