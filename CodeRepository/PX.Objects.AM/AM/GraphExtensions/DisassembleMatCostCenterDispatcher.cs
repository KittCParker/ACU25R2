using PX.Data;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.AM
{
	/// <summary>
	/// VendorShipment cost center dispatcher extension
	/// </summary>
	public abstract class DisassembleMatCostCenterDispatcher : CostCenterDispatcher<DisassemblyEntry, AMDisassembleTran, AMDisassembleTran.costCenterID>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.projectAccounting>();
		}

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMDisassembleTran.costCenterID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(PXDefaultAttribute))]
		[PXDBDefault(typeof(INCostCenter.costCenterID))]
		protected virtual void _(Events.CacheAttached<AMDisassembleTranSplit.costCenterID> e) { }

		protected virtual void _(Events.FieldDefaulting<AMDisassembleTran, AMDisassembleTran.costCenterID> e)
		{
			var row = (AMDisassembleTran)e.Row;
			AMProdItem parent = AMProdItem.PK.Find(Base, row?.OrderType, row?.ProdOrdID);
			if (parent == null || parent.ProjectID == null || parent.TaskID == null || parent.SiteID == null)
			{
				e.NewValue = CostCenter.FreeStock;
				e.Cancel = true;
				return;
			}
			int newCostCenterID = GetCostCenterIDByLine(row);
			var oldCostCenterID = (int?)e.Cache.GetValue<AMDisassembleTran.costCenterID>(row);
			if (oldCostCenterID != newCostCenterID)
			{
				e.NewValue = newCostCenterID;
				foreach (AMDisassembleTranSplit split in PXParentAttribute.SelectChildren(e.Cache, row, typeof(AMDisassembleTran)))
				{
					e.Cache.Graph.Caches<AMDisassembleTranSplit>().RaiseFieldDefaulting<AMDisassembleTranSplit.costCenterID>(split, out var _);
				}
			}
		}

		protected virtual void _(
			Events.FieldDefaulting<AMDisassembleTranSplit, AMDisassembleTranSplit.costCenterID> e)
		{
			e.NewValue = PXParentAttribute.SelectParent<AMDisassembleTran>(e.Cache, e.Row)?.CostCenterID ?? CostCenter.FreeStock;
			e.Cancel = true;
		}
	}
}
