using PX.Data;
using PX.Objects.IN.Attributes;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.FS
{
	public class ServiceOrderCostCenterDispatcher : CostCenterDispatcher<ServiceOrderEntry, FSSODet, FSSODet.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>()
				|| PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<FSSODet.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<FSSODetSplit.costCenterID> e) { }

		protected virtual void _(Events.FieldDefaulting<FSSODetSplit, FSSODetSplit.costCenterID> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<FSSODet>(e.Cache, e.Row)?.CostCenterID;
			e.Cancel = true;
		}
	}
}
