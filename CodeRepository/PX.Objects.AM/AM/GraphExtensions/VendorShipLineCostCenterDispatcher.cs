using PX.Data;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.AM
{
	/// <summary>
	/// VendorShipment cost center dispatcher extension
	/// </summary>
	public abstract class VendorShipLineCostCenterDispatcher : CostCenterDispatcher<VendorShipmentEntry, AMVendorShipLine, AMVendorShipLine.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMVendorShipLine.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMVendorShipLineSplit.costCenterID> e) { }

		protected virtual void _(Events.FieldDefaulting<AMVendorShipLine, AMVendorShipLine.costCenterID> e)
		{
			var row = (AMVendorShipLine)e.Row;
			AMProdItem parent = AMProdItem.PK.Find(Base, row?.OrderType, row?.ProdOrdID);
			if (parent == null || parent.ProjectID == null || parent.TaskID == null || parent.SiteID == null)
			{
				e.NewValue = CostCenter.FreeStock;
				e.Cancel = true;
				return;
			}
			int newCostCenterID = GetCostCenterIDByLine(row);
			var oldCostCenterID = (int?)e.Cache.GetValue<AMVendorShipLine.costCenterID>(row);
			if (oldCostCenterID != newCostCenterID)
			{
				e.NewValue = newCostCenterID;
				foreach (AMVendorShipLineSplit split in PXParentAttribute.SelectChildren(e.Cache, row, typeof(AMVendorShipLine)))
				{
					e.Cache.Graph.Caches<AMVendorShipLineSplit>().RaiseFieldDefaulting<AMVendorShipLineSplit.costCenterID>(split, out var _);
				}
			}
		}

		protected virtual void _(
			Events.FieldDefaulting<AMVendorShipLineSplit, AMVendorShipLineSplit.costCenterID> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<AMVendorShipLine>(e.Cache, e.Row)?.CostCenterID ?? CostCenter.FreeStock;
			e.Cancel = true;
		}
	}
}
