using PX.Data;
using PX.Objects.IN.Attributes;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.FS
{
	public class AppointmentCostCenterDispatcher : CostCenterDispatcher<AppointmentEntry, FSAppointmentDet, FSAppointmentDet.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>()
				|| PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<FSAppointmentDet.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[CostCenterDBDefault]
		protected virtual void _(Events.CacheAttached<FSApptLineSplit.costCenterID> e) { }

		protected virtual void _(Events.FieldDefaulting<FSApptLineSplit, FSApptLineSplit.costCenterID> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<FSAppointmentDet>(e.Cache, e.Row)?.CostCenterID;
			e.Cancel = true;
		}
	}
}
