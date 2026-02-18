using PX.Data;
using PX.Data.BQL;
using PX.Data.SQLTree;
using PX.Objects.Common.Bql;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;
using System;
using PX.Objects.IN.GraphExtensions;
using static PX.Objects.IN.INTransferEntry.SiteStatusLookup;

namespace PX.Objects.IN.Attributes
{
	public class INTransferSiteStatusProjectionAttribute : PXProjectionAttribute
	{
		public INTransferSiteStatusProjectionAttribute()
			: base(BuildSelect().GetType())
		{
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			if (PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>())
			{
				tableselection = new FTSBqlRowSelection(sender, Child ?? this, tableselection);
			}
		}

		private class FTSBqlRowSelection : BqlRowSelection
		{
			public FTSBqlRowSelection(PXCache cache, PXDBInterceptorAttribute child, BqlCommand command)
				: base(cache, child, command)
			{
			}

			public override Query GetQueryInternal(PXGraph graph, BqlCommandInfo info, Selection selection)
			{
				_Command = BuildSelect();

				return base.GetQueryInternal(graph, info, selection);
			}
		}

		private static BqlCommand BuildSelect()
		{
			BqlCommand command = null;

			if (InventoryFullTextSearchSelectScope.IsActive)
			{
				command = new Select2<InventorySearchIndexAlternateIDTop,
					InnerJoin<InventoryItem,
						On<InventorySearchIndexAlternateIDTop.inventoryID, Equal<InventoryItem.inventoryID>>>>();
			}
			else
			{
				command = new Select<InventoryItem>();
			}

			command = BqlCommand.AppendJoin<
				LeftJoin<INLocationStatusByCostCenter,
					On2<INLocationStatusByCostCenter.FK.InventoryItem,
						And<INLocationStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>,
				LeftJoin<INLocation,
					On<INLocationStatusByCostCenter.locationID, Equal<INLocation.locationID>>,
				LeftJoin<INSubItem,
					On<INLocationStatusByCostCenter.FK.SubItem>,
				LeftJoin<INSite,
					On<INLocationStatusByCostCenter.FK.Site>,
				LeftJoin<INItemXRef,
					On2<INItemXRef.FK.InventoryItem,
						And<INItemXRef.alternateType, In3<INAlternateType.barcode, INAlternateType.gIN>,
						And2<Where<INItemXRef.subItemID, Equal<INLocationStatusByCostCenter.subItemID>,
							Or<INLocationStatusByCostCenter.subItemID, IsNull>>,
						And<CurrentValue<INSiteStatusFilter.barCode>, IsNotNull>>>>,
				LeftJoin<INItemClass,
					On<InventoryItem.FK.ItemClass>,
				LeftJoin<INPriceClass,
					On<InventoryItem.FK.PriceClass>,
				LeftJoin<PO.POReceiptLine,
					On<PO.POReceiptLine.receiptType, Equal<PO.POReceiptType.poreceipt>,
						And<PO.POReceiptLine.receiptNbr, Equal<CurrentValue<INTransferStatusFilter.receiptNbr>>,
						And<PO.POReceiptLine.siteID, Equal<CurrentValue<INRegister.siteID>>,
						And<PO.POReceiptLine.inventoryID, Equal<InventoryItem.inventoryID>>>>>>>>>>>>>>(command);

			command = command.WhereNew<
				Where2<CurrentMatch<InventoryItem, AccessInfo.userName>,
					And2<Where<INLocationStatusByCostCenter.siteID, IsNull, Or<INSite.branchID, IsNotNull, And2<CurrentMatch<INSite, AccessInfo.userName>,
						And<Where2<FeatureInstalled<FeaturesSet.interBranch>,
							Or<SameOrganizationBranch<INSite.branchID, Current<INRegister.branchID>>>>>>>>,
					And2<Where<INLocationStatusByCostCenter.subItemID, IsNull,
						Or<CurrentMatch<INSubItem, AccessInfo.userName>>>,
					And2<Where<CurrentValue<INSiteStatusFilter.onlyAvailable>, Equal<boolFalse>,
						Or<INLocationStatusByCostCenter.qtyOnHand, Greater<decimal0>>>,
					And2<Where<CurrentValue<INTransferStatusFilter.receiptNbr>, IsNull,
						Or<PO.POReceiptLine.lineNbr, IsNotNull>>,
					And<InventoryItem.stkItem, Equal<boolTrue>,
					And<InventoryItem.isTemplate, Equal<False>,
					And<InventoryItem.itemStatus, NotIn3<InventoryItemStatus.unknown, InventoryItemStatus.inactive, InventoryItemStatus.markedForDeletion>>>>>>>>>>();

			return command;
		}
	}
}
