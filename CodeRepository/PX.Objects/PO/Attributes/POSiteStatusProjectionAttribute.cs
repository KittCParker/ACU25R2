using PX.Data;
using PX.Data.BQL;
using PX.Data.SQLTree;
using PX.Objects.AP;
using PX.Objects.Common.Bql;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using PX.Objects.IN.GraphExtensions;
using System;

namespace PX.Objects.PO.Attributes
{
	public class POSiteStatusProjectionAttribute : PXProjectionAttribute
	{
		public POSiteStatusProjectionAttribute()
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
				LeftJoin<INSiteStatusByCostCenter,
					On<INSiteStatusByCostCenter.inventoryID, Equal<InventoryItem.inventoryID>,
						And<INSiteStatusByCostCenter.siteID, NotEqual<SiteAttribute.transitSiteID>,
						And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>>,
				LeftJoin<INSubItem,
					On<INSiteStatusByCostCenter.FK.SubItem>,
				LeftJoin<INSite,
					On2<INSiteStatusByCostCenter.FK.Site,
						And<INSite.baseCuryID, EqualBaseCuryID<Current2<POOrder.branchID>>>>,
				LeftJoin<INItemXRef,
					On<INItemXRef.inventoryID, Equal<InventoryItem.inventoryID>,
						And2<Where<INItemXRef.subItemID, Equal<INSiteStatusByCostCenter.subItemID>,
							Or<INSiteStatusByCostCenter.subItemID, IsNull>>,
						And<Where<CurrentValue<POSiteStatusFilter.barCode>, IsNotNull,
						And<INItemXRef.alternateType, In3<INAlternateType.barcode, INAlternateType.gIN>>>>>>>>>>>(command);

			if (InventoryFullTextSearchSelectScope.IsActive)
			{
				command = BqlCommand.AppendJoin<
					LeftJoin<INItemPartNumber,
						On<INItemPartNumber.inventoryID, Equal<InventoryItem.inventoryID>,
							And2<Where<INItemPartNumber.alternateID, Like<CurrentValue<InventoryFullTextSearchFilter.word1>>,
								Or<INItemPartNumber.alternateID, Like<CurrentValue<InventoryFullTextSearchFilter.word2>>,
								Or<INItemPartNumber.alternateID, Like<CurrentValue<InventoryFullTextSearchFilter.word3>>,
								Or<INItemPartNumber.alternateID, Like<CurrentValue<InventoryFullTextSearchFilter.word4>>,
								Or<INItemPartNumber.alternateID, Like<CurrentValue<InventoryFullTextSearchFilter.word5>>,
								Or<INItemPartNumber.alternateID, Like<CurrentValue<InventoryFullTextSearchFilter.word6>>>>>>>>,
							And2<Where<INItemPartNumber.bAccountID, Equal<Zero>,
								Or<INItemPartNumber.bAccountID, Equal<CurrentValue<POOrder.vendorID>>,
								Or<INItemPartNumber.alternateType, Equal<INAlternateType.cPN>>>>,
							And<Where<INItemPartNumber.subItemID, Equal<INSiteStatusByCostCenter.subItemID>,
								Or<INSiteStatusByCostCenter.subItemID, IsNull>>>>>>>>(command);
			}
			else
			{
				command = BqlCommand.AppendJoin<
					LeftJoin<INItemPartNumber,
						On<INItemPartNumber.inventoryID, Equal<InventoryItem.inventoryID>,
							And<INItemPartNumber.alternateID, Like<CurrentValue<POSiteStatusFilter.inventory_Wildcard>>,
							And2<Where<INItemPartNumber.bAccountID, Equal<Zero>,
								Or<INItemPartNumber.bAccountID, Equal<CurrentValue<POOrder.vendorID>>,
								Or<INItemPartNumber.alternateType, Equal<INAlternateType.cPN>>>>,
							And<Where<INItemPartNumber.subItemID, Equal<INSiteStatusByCostCenter.subItemID>,
								Or<INSiteStatusByCostCenter.subItemID, IsNull>>>>>>>>(command);
			}

			command = BqlCommand.AppendJoin<
				LeftJoin<INItemClass,
					On<InventoryItem.FK.ItemClass>,
				LeftJoin<INPriceClass,
					On<INPriceClass.priceClassID, Equal<InventoryItem.priceClassID>>,
				LeftJoin<InventoryItemCurySettings,
					On<InventoryItemCurySettings.inventoryID, Equal<InventoryItem.inventoryID>,
						And<InventoryItemCurySettings.curyID, EqualBaseCuryID<Current2<POOrder.branchID>>>>,
				LeftJoin<Vendor,
					On<Vendor.bAccountID, Equal<InventoryItemCurySettings.preferredVendorID>>,
				LeftJoin<INUnit,
					On<INUnit.inventoryID, Equal<InventoryItem.inventoryID>,
						And<INUnit.unitType, Equal<INUnitType.inventoryItem>,
						And<INUnit.fromUnit, Equal<InventoryItem.purchaseUnit>,
						And<INUnit.toUnit, Equal<InventoryItem.baseUnit>>>>>>>>>>>(command);

			command = command.WhereNew<
				Where2<CurrentMatch<InventoryItem, AccessInfo.userName>,
					And2<Where<INSiteStatusByCostCenter.siteID, IsNull, Or<INSite.branchID, IsNotNull,
						And2<CurrentMatch<INSite, AccessInfo.userName>,
						And<Where2<FeatureInstalled<FeaturesSet.interBranch>,
							Or2<SameOrganizationBranch<INSite.branchID, Current<POOrder.branchID>>,
							Or<CurrentValue<POOrder.orderType>, Equal<POOrderType.standardBlanket>>>>>>>>,
					And2<Where<INSiteStatusByCostCenter.subItemID, IsNull,
						Or<CurrentMatch<INSubItem, AccessInfo.userName>>>,
					And<InventoryItem.stkItem, Equal<boolTrue>,
					And<InventoryItem.isTemplate, Equal<False>,
					And<InventoryItem.itemStatus, NotIn3<
						InventoryItemStatus.unknown,
						InventoryItemStatus.inactive,
						InventoryItemStatus.markedForDeletion,
						InventoryItemStatus.noPurchases>>>>>>>>();

			return command;
		}
	}
}
