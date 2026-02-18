using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.CS;
using System;

namespace PX.Objects.IN.Attributes
{

	public class INSiteStatusSummaryProjectionAttribute : PXProjectionAttribute
	{
		public INSiteStatusSummaryProjectionAttribute()
			: base(typeof(SelectFrom<INSiteStatusByCostCenter>
				.AggregateTo<
					GroupBy<INSiteStatusByCostCenter.inventoryID>, GroupBy<INSiteStatusByCostCenter.siteID>,
					Sum<INSiteStatusByCostCenter.qtyOnHand>, Sum<INSiteStatusByCostCenter.qtyAvail>, Sum<INSiteStatusByCostCenter.qtyNotAvail>>))
		{
			Persistent = false;
		}

		protected override Type GetSelect(PXCache sender)
		{
			if (SubItemsExist() || INSiteStatusProjectionAttribute.NonFreeStockExists())
				return base.GetSelect(sender);
			else
				return typeof(SelectFrom<INSiteStatusByCostCenter>
					.Where<INSiteStatusByCostCenter.subItemID.IsEqual<SubItemAttribute.defaultSubItemID>
						.And<INSiteStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>>);
		}

		public static bool SubItemsExist()
			=> PXAccess.FeatureInstalled<FeaturesSet.subItem>()
				&& RecordExistsSlot<INSubItem, INSubItem.subItemID,
					Where<INSubItem.subItemID.IsNotEqual<SubItemAttribute.defaultSubItemID>>>.IsRowsExists();
	}
}
