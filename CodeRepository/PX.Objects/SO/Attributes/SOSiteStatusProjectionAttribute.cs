using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.SQLTree;
using PX.Objects.Common.Bql;

using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.IN.DAC;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.SO
{
	public class SOSiteStatusProjectionAttribute : PXProjectionAttribute
	{
		protected Type _branch, _customer, _customerLocation, _currentBehavior;

		public SOSiteStatusProjectionAttribute(Type branch, Type customer, Type customerLocation, Type currentBehavior)
			: base(BuildSelect(branch, customer, customerLocation, currentBehavior).GetType())
		{
			_branch = branch;
			_customer = customer;
			_customerLocation = customerLocation;
			_currentBehavior = currentBehavior;
		}

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);

			if (PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>())
			{
				tableselection = new FTSBqlRowSelection(
					_branch, _customer, _customerLocation, _currentBehavior, sender, Child ?? this, tableselection);
			}
		}

		private class FTSBqlRowSelection : BqlRowSelection
		{
			protected Type _branch, _customer, _customerLocation, _currentBehavior;

			public FTSBqlRowSelection(Type branch, Type customer, Type customerLocation, Type currentBehavior,
				PXCache cache, PXDBInterceptorAttribute child, BqlCommand command)
				: base(cache, child, command)
			{
				_branch = branch;
				_customer = customer;
				_customerLocation = customerLocation;
				_currentBehavior = currentBehavior;
			}

			public override Query GetQueryInternal(PXGraph graph, BqlCommandInfo info, Selection selection)
			{
				_Command = BuildSelect(_branch, _customer, _customerLocation, _currentBehavior);

				return base.GetQueryInternal(graph, info, selection);
			}
		}

		private static BqlCommand BuildSelect(Type branch, Type customer, Type customerLocation, Type currentBehavior)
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
						And<InventoryItem.stkItem, Equal<boolTrue>,
						And<INSiteStatusByCostCenter.siteID, NotEqual<SiteAttribute.transitSiteID>,
						And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>>>,
				LeftJoin<INSubItem,
					On<INSiteStatusByCostCenter.FK.SubItem>,
				LeftJoin<INSite,
					On2<INSiteStatusByCostCenter.FK.Site,
						And<Where<INSite.baseCuryID, EqualBaseCuryID<Current2<BqlPlaceholder.B>>,
							Or<CurrentValue<BqlPlaceholder.B>, IsNull,
								And<INSite.baseCuryID, EqualBaseCuryID<Current2<AccessInfo.branchID>>>>>>>,
				LeftJoin<INItemXRef,
				On<INItemXRef.inventoryID, Equal<InventoryItem.inventoryID>,
					And2<Where<INItemXRef.subItemID, Equal<INSiteStatusByCostCenter.subItemID>,
							Or<INSiteStatusByCostCenter.subItemID, IsNull>>,
					And<Where<CurrentValue<SOSiteStatusFilter.barCode>, IsNotNull,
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
								Or<INItemPartNumber.bAccountID, Equal<CurrentValue<BqlPlaceholder.C>>,
								Or<INItemPartNumber.alternateType, Equal<INAlternateType.vPN>>>>,
							And<Where<INItemPartNumber.subItemID, Equal<INSiteStatusByCostCenter.subItemID>,
								Or<INSiteStatusByCostCenter.subItemID, IsNull>>>>>>>>(command);
			}
			else
			{
				command = BqlCommand.AppendJoin<
					LeftJoin<INItemPartNumber,
						On<INItemPartNumber.inventoryID, Equal<InventoryItem.inventoryID>,
							And<INItemPartNumber.alternateID, Like<CurrentValue<SOSiteStatusFilter.inventory_Wildcard>>,
							And2<Where<INItemPartNumber.bAccountID, Equal<Zero>,
								Or<INItemPartNumber.bAccountID, Equal<CurrentValue<BqlPlaceholder.C>>,
								Or<INItemPartNumber.alternateType, Equal<INAlternateType.vPN>>>>,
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
						And<Where<InventoryItemCurySettings.curyID, EqualBaseCuryID<Current2<BqlPlaceholder.B>>,
							Or<CurrentValue<BqlPlaceholder.B>, IsNull,
								And<InventoryItemCurySettings.curyID, EqualBaseCuryID<Current2<AccessInfo.branchID>>>>>>>,
				LeftJoin<BAccountR,
					On<BAccountR.bAccountID, Equal<InventoryItemCurySettings.preferredVendorID>>,
				LeftJoin<INItemCustSalesStats,
					On<CurrentValue<SOSiteStatusFilter.mode>, Equal<SOAddItemMode.byCustomer>,
						And<INItemCustSalesStats.inventoryID, Equal<InventoryItem.inventoryID>,
						And<INItemCustSalesStats.subItemID, Equal<INSiteStatusByCostCenter.subItemID>,
						And<INItemCustSalesStats.siteID, Equal<INSiteStatusByCostCenter.siteID>,
						And<INItemCustSalesStats.bAccountID, Equal<CurrentValue<BqlPlaceholder.C>>,
						And<Where<INItemCustSalesStats.lastDate, GreaterEqual<CurrentValue<SOSiteStatusFilter.historyDate>>,
							Or<CurrentValue<SOSiteStatusFilter.dropShipSales>, Equal<True>,
								And<INItemCustSalesStats.dropShipLastDate, GreaterEqual<CurrentValue<SOSiteStatusFilter.historyDate>>>>>>>>>>>,
				LeftJoin<Location,
					On<Location.bAccountID, Equal<CurrentValue<BqlPlaceholder.C>>,
						And<Location.locationID, Equal<CurrentValue<BqlPlaceholder.L>>>>,
				LeftJoin<INUnit,
					On<INUnit.inventoryID, Equal<InventoryItem.inventoryID>,
						And<INUnit.unitType, Equal<INUnitType.inventoryItem>,
						And<INUnit.fromUnit, Equal<InventoryItem.salesUnit>,
						And<INUnit.toUnit, Equal<InventoryItem.baseUnit>>>>>
					>>>>>>>>(command);

			command = command.WhereNew<
				Where<CurrentValue<BqlPlaceholder.C>, IsNotNull,
					And2<CurrentMatch<InventoryItem, AccessInfo.userName>,
					And2<Where<INSiteStatusByCostCenter.siteID, IsNull, Or<INSite.branchID, IsNotNull, And2<CurrentMatch<INSite, AccessInfo.userName>,
						And<Where2<FeatureInstalled<FeaturesSet.interBranch>,
							Or2<SameOrganizationBranch<INSite.branchID, Current2<BqlPlaceholder.B>>,
							Or2<Where<CurrentValue<BqlPlaceholder.B>, IsNull,
								And<SameOrganizationBranch<INSite.branchID, Current2<AccessInfo.branchID>>>>,
							Or<BqlPlaceholder.E, Equal<SOBehavior.qT>>>>>>>>>,
					And2<Where<INSiteStatusByCostCenter.subItemID, IsNull, Or<CurrentMatch<INSubItem, AccessInfo.userName>>>,
					And2<Where<CurrentValue<INSiteStatusFilter.onlyAvailable>, Equal<boolFalse>,
						Or<INSiteStatusByCostCenter.qtyAvail, Greater<CS.decimal0>>>,
					And2<Where<CurrentValue<SOSiteStatusFilter.mode>, Equal<SOAddItemMode.bySite>,
						Or<INItemCustSalesStats.lastQty, Greater<decimal0>,
						Or<CurrentValue<SOSiteStatusFilter.dropShipSales>, Equal<True>, And<INItemCustSalesStats.dropShipLastQty, Greater<decimal0>>>>>,
					And<InventoryItem.isTemplate, Equal<False>,
					And<InventoryItem.itemStatus, NotIn3<
						InventoryItemStatus.unknown,
						InventoryItemStatus.inactive,
						InventoryItemStatus.markedForDeletion,
						InventoryItemStatus.noSales>>>>>>>>>>();

			return BqlTemplate.FromCommand(command)
				.Replace<BqlPlaceholder.B>(branch)
				.Replace<BqlPlaceholder.C>(customer)
				.Replace<BqlPlaceholder.L>(customerLocation)
				.Replace<BqlPlaceholder.E>(currentBehavior).ToCommand();
		}
	}
}
