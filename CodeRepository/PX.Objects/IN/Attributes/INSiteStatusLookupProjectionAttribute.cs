using PX.Data;
using PX.Data.BQL;
using PX.Data.SQLTree;
using PX.Objects.Common.Bql;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.GraphExtensions;
using System;

namespace PX.Objects.IN.Attributes
{
	public class INSiteStatusLookupProjectionAttribute : PXProjectionAttribute
	{
		public INSiteStatusLookupProjectionAttribute()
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
					On<INLocationStatusByCostCenter.FK.InventoryItem>,
				LeftJoin<INLocation,
					On<INLocationStatusByCostCenter.locationID, Equal<INLocation.locationID>>,
				LeftJoin<INSubItem,
					On<INLocationStatusByCostCenter.FK.SubItem>,
				LeftJoin<INSite,
					On<INSite.siteID, Equal<INLocationStatusByCostCenter.siteID>, And<INSite.siteID, NotEqual<SiteAttribute.transitSiteID>,
						And<INSite.baseCuryID, EqualBaseCuryID<Current2<INRegister.branchID>>>>>,
				LeftJoin<INItemXRef,
					On<INItemXRef.inventoryID, Equal<InventoryItem.inventoryID>,
						And2<Where<INItemXRef.subItemID, Equal<INLocationStatusByCostCenter.subItemID>,
							Or<INLocationStatusByCostCenter.subItemID, IsNull>>,
						And<Where<CurrentValue<INSiteStatusFilter.barCode>, IsNotNull,
						And<INItemXRef.alternateType, In3<INAlternateType.barcode, INAlternateType.gIN>>>>>>,
				LeftJoin<INItemClass,
					On<InventoryItem.FK.ItemClass>,
				LeftJoin<INPriceClass,
					On<InventoryItem.FK.PriceClass>,
				LeftJoin<INCostCenter,
					On<INLocationStatusByCostCenter.costCenterID, Equal<INCostCenter.costCenterID>>
					>>>>>>>>>(command);

			command = command.WhereNew<
				Where2<CurrentMatch<InventoryItem, AccessInfo.userName>,
					And2<Where<INLocationStatusByCostCenter.siteID, IsNull, Or<INSite.branchID, IsNotNull,
						And2<CurrentMatch<INSite, AccessInfo.userName>,
						And<Where2<FeatureInstalled<FeaturesSet.interBranch>,
							Or<SameOrganizationBranch<INSite.branchID, Current<INRegister.branchID>>>>>>>>,
					And2<Where<INLocationStatusByCostCenter.subItemID, IsNull,
						Or<CurrentMatch<INSubItem, AccessInfo.userName>>>,
					And2<Where<CurrentValue<INSiteStatusFilter.onlyAvailable>, Equal<CS.boolFalse>,
						 Or<INLocationStatusByCostCenter.qtyOnHand, Greater<decimal0>>>,
					And<InventoryItem.stkItem, Equal<boolTrue>,
					And<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.inactive>,
					And<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.markedForDeletion>>>>>>>>>();

			return command;
		}
	}
}
