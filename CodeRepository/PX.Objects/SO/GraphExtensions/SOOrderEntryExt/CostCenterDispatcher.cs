using PX.Data;
using PX.Objects.IN;
using PX.Objects.IN.Attributes;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	public class CostCenterDispatcher : CostCenterDispatcher<SOOrderEntry, SOLine, SOLine.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>()
				|| PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<SOLine.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<SOLineSplit.costCenterID> e) { }

		protected override void MoveCostCenterViewCacheToTop()
		{
			int costCenterIndex = Base.Views.Caches.IndexOf(typeof(INCostCenter));
			Base.Views.Caches.RemoveAt(costCenterIndex);
			// insert INCostCenter right after SOOrder to be able to sync autonumbered OrderNbr
			int headerIndex = Base.Views.Caches.IndexOf(typeof(SOOrder));
			Base.Views.Caches.Insert(headerIndex + 1, typeof(INCostCenter));
		}

		protected virtual void _(Events.FieldDefaulting<SOLineSplit, SOLineSplit.costCenterID> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<SOLine>(e.Cache, e.Row)?.CostCenterID;
			e.Cancel = true;
		}
	}
}
