#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects.Availability;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Objects.Model.ProductAvailabilityServices
{
	public abstract class DetailedAvailabilityProviderGraphExtension<TGraph> : PXGraphExtension<TGraph>, IDetailedAvailabilityService<StorageDetailsResult>
		where TGraph : PXGraph, IProcessor
	{
		public virtual FetchCommand PrepareCommand(IEnumerable<Guid?> LocalIDs)
		{
			List<object> parameters = new();

			int? bindingExt = Base.GetBindingExt<BCBindingExt>().BindingID;

			var siteLocations = BCLocationSlot.GetWarehouseLocations(bindingExt);
			List<Type> typesList = new List<Type> {
				typeof(Select5<,,,,>),
				typeof(BCSyncStatus),
				typeof(LeftJoin<,,>), typeof(BCSyncDetail),
				typeof(On<BCSyncStatus.syncID, Equal<BCSyncDetail.syncID>,
						And<BCSyncDetail.entityType, Equal<BCEntitiesAttribute.variant>>>),
				typeof(InnerJoin<,,>), typeof(ChildInventoryItem),
				typeof(On<ChildInventoryItem.noteID, Equal<BCSyncDetail.localID>,
						Or<ChildInventoryItem.noteID, Equal<BCSyncStatus.localID>>>),
				typeof(LeftJoin<,,>), typeof(PX.Objects.IN.InventoryItem),
				typeof(On<PX.Objects.IN.InventoryItem.noteID, Equal<BCSyncStatus.localID>>),
				typeof(LeftJoin<,,>), typeof(INSite),
				typeof(On<INSite.active, Equal<True>>),
				typeof(LeftJoin<,,>), typeof(InventoryItemINUnit),
				typeof(On<InventoryItemINUnit.inventoryID, Equal<PX.Objects.IN.InventoryItem.inventoryID>,
						And<InventoryItemINUnit.fromUnit, Equal<PX.Objects.IN.InventoryItem.salesUnit>,
						And<InventoryItemINUnit.toUnit, Equal<PX.Objects.IN.InventoryItem.baseUnit>>>>),
				typeof(LeftJoin<,,>), typeof(ItemClassINUnit),
				typeof(On<ItemClassINUnit.itemClassID, Equal<PX.Objects.IN.InventoryItem.itemClassID>,
						And<ItemClassINUnit.fromUnit, Equal<PX.Objects.IN.InventoryItem.salesUnit>,
						And<ItemClassINUnit.toUnit, Equal<PX.Objects.IN.InventoryItem.baseUnit>>>>),
				typeof(LeftJoin<,,>), typeof(GlobalINUnit),
				typeof(On<GlobalINUnit.unitType, Equal<GlobalINUnit.globalUnitType>,
						And<GlobalINUnit.fromUnit, Equal<PX.Objects.IN.InventoryItem.salesUnit>,
						And<GlobalINUnit.toUnit, Equal<PX.Objects.IN.InventoryItem.baseUnit>>>>),
			};

			Type groupBy = typeof(Aggregate<GroupBy<ChildInventoryItem.inventoryID, GroupBy<INSiteStatusByCostCenter.siteID>>>);
			if (BCLocationSlot.GetExportBCLocations(bindingExt).Any(x => x.LocationID != null))
			{
				groupBy = typeof(Aggregate<GroupBy<ChildInventoryItem.inventoryID, GroupBy<INSiteStatusByCostCenter.siteID, GroupBy<INLocationStatusByCostCenter.locationID>>>>);
				typesList.Add(typeof(LeftJoin<,,>));
				typesList.Add(typeof(INSiteStatusByCostCenter));
				typesList.Add(typeof(On<INSiteStatusByCostCenter.inventoryID, Equal<ChildInventoryItem.inventoryID>,
					And<INSite.siteID, Equal<INSiteStatusByCostCenter.siteID>,
					And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>>));
				typesList.Add(typeof(LeftJoin<INLocationStatusByCostCenter,
						On<INSiteStatusByCostCenter.inventoryID.IsEqual<INLocationStatusByCostCenter.inventoryID>
							.And<INSiteStatusByCostCenter.siteID.IsEqual<INLocationStatusByCostCenter.siteID>
							.And<INLocationStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>>>>));
			}
			else
			{
				typesList.Add(typeof(LeftJoin<,>));
				typesList.Add(typeof(INSiteStatusByCostCenter));
				typesList.Add(typeof(On<INSiteStatusByCostCenter.inventoryID, Equal<ChildInventoryItem.inventoryID>,
					And<INSite.siteID, Equal<INSiteStatusByCostCenter.siteID>,
					And<INSiteStatusByCostCenter.costCenterID, Equal<CostCenter.freeStock>>>>));
			}

			Type where = typeof(Where<ChildInventoryItem.stkItem.IsEqual<True>
					.And<ChildInventoryItem.exportToExternal.IsEqual<True>>
					.And<BCSyncStatus.connectorType.IsEqual<P.AsString>>
					.And<BCSyncStatus.bindingID.IsEqual<P.AsInt>>
					.And<Brackets<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.stockItem>
						.Or<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.productWithVariant>>>>

					.And<Brackets<ChildInventoryItem.itemStatus.IsEqual<InventoryItemStatus.active>
						.Or<ChildInventoryItem.itemStatus.IsEqual<InventoryItemStatus.noPurchases>
						.Or<ChildInventoryItem.itemStatus.IsEqual<InventoryItemStatus.noRequest>>>>>

					.And<BCSyncStatus.localID.IsNotNull>
					.And<BCSyncStatus.externID.IsNotNull>
					.And<BCSyncStatus.deleted.IsNotEqual<True>>>);


			typesList.Add(where);
			typesList.Add(groupBy);
			typesList.Add(typeof(OrderBy<Asc<BCSyncStatus.syncID, Asc<ChildInventoryItem.inventoryID>>>));

			Type select = BqlCommand.Compose(typesList.ToArray());
			BqlCommand cmd = BqlCommand.CreateInstance(select);
			PXView view = new PXView(Base, true, cmd);

			parameters.Add(Base.Operation.ConnectorType);
			parameters.Add(bindingExt);

			Type siteConditions = null;
			foreach (var key in siteLocations.Keys)
			{
				siteConditions = siteConditions == null ? BqlCommand.Compose(typeof(Where<,>), typeof(INSite.siteID), typeof(Equal<>), typeof(P.AsInt)) :
					BqlCommand.Compose(typeof(Where2<,>), siteConditions, typeof(Or<,>), typeof(INSite.siteID), typeof(Equal<>), typeof(P.AsInt));
				parameters.Add(key);
			}
			if (siteConditions != null)
				view.WhereAnd(siteConditions);

			Type condition = null;
			foreach (var localID in LocalIDs)
			{
				if (localID == null) continue;
				if (condition == null)
					condition = BqlCommand.Compose(typeof(Where<,,>), typeof(PX.Objects.IN.InventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid),
						typeof(Or<,>), typeof(ChildInventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid));
				else
					condition = BqlCommand.Compose(typeof(Where2<,>), condition, typeof(Or<,,>), typeof(PX.Objects.IN.InventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid),
						typeof(Or<,>), typeof(ChildInventoryItem.noteID), typeof(Equal<>), typeof(P.AsGuid));
				parameters.Add(localID);
				parameters.Add(localID);
			}

			if (condition != null)
				view.WhereAnd(condition);

			return new FetchCommand(view, parameters);
		}

		public virtual IEnumerable<StorageDetailsResult> Select(IEnumerable<Guid?> listOfLocalID)
		{
			FetchCommand fetchCommand = PrepareCommand(listOfLocalID);

			using (new PXFieldScope(fetchCommand.View, typeof(ChildInventoryItem.noteID), typeof(ChildInventoryItem.inventoryID), typeof(ChildInventoryItem.inventoryCD), typeof(ChildInventoryItem.templateItemID),
				 typeof(PX.Objects.IN.InventoryItem.descr), typeof(ChildInventoryItem.isTemplate), typeof(ChildInventoryItem.availability), typeof(ChildInventoryItem.lastModifiedDateTime),
				typeof(ChildInventoryItem.itemStatus), typeof(PX.Objects.IN.InventoryItem.notAvailMode), typeof(ChildInventoryItem.exportToExternal), typeof(ChildInventoryItem.availabilityAdjustment), typeof(BCSyncDetail.externID), typeof(BCSyncStatus.localID), typeof(BCSyncStatus.externID), typeof(BCSyncStatus.syncID),
				typeof(INSiteStatusByCostCenter.siteID), typeof(INSiteStatusByCostCenter.qtyAvail), typeof(INSiteStatusByCostCenter.qtyActual), typeof(INSiteStatusByCostCenter.qtyHardAvail), typeof(INSiteStatusByCostCenter.qtyOnHand), typeof(INSiteStatusByCostCenter.lastModifiedDateTime),
				typeof(INSiteLotSerial.qtyActual), typeof(INSiteLotSerial.qtyAvail), typeof(INSiteLotSerial.qtyHardAvail), typeof(INSiteLotSerial.qtyOnHand), typeof(INLocationStatusByCostCenter.locationID),
				typeof(INLocationStatusByCostCenter.qtyAvail), typeof(INLocationStatusByCostCenter.qtyActual), typeof(INLocationStatusByCostCenter.qtyHardAvail), typeof(INLocationStatusByCostCenter.qtyOnHand), typeof(INLocationStatusByCostCenter.lastModifiedDateTime),
				typeof(InventoryItemINUnit.fromUnit), typeof(InventoryItemINUnit.toUnit), typeof(InventoryItemINUnit.unitMultDiv), typeof(InventoryItemINUnit.unitRate),
				typeof(ItemClassINUnit.fromUnit), typeof(ItemClassINUnit.toUnit), typeof(ItemClassINUnit.unitMultDiv), typeof(ItemClassINUnit.unitRate),
				typeof(GlobalINUnit.fromUnit), typeof(GlobalINUnit.toUnit), typeof(GlobalINUnit.unitMultDiv), typeof(GlobalINUnit.unitRate)))
			{
				foreach (PXResult row in fetchCommand.View.SelectMulti(fetchCommand.Parameters))
				{
					yield return ParseResult(row);
				}
			}

			yield break;
		}

		public virtual StorageDetailsResult ParseResult(PXResult row)
		{
			ChildInventoryItem inventoryItem = row.GetItem<ChildInventoryItem>();
			BCSyncStatus parentStatus = row.GetItem<BCSyncStatus>();
			BCSyncDetail syncDetail = row.GetItem<BCSyncDetail>();
			InventoryItemINUnit inventoryItemINUnit = row.GetItem<InventoryItemINUnit>();
			ItemClassINUnit inventoryItemClassINUnit = row.GetItem<ItemClassINUnit>();
			GlobalINUnit globalINUnit = row.GetItem<GlobalINUnit>();
			INSiteStatusByCostCenter siteStatus = row.GetItem<INSiteStatusByCostCenter>();
			INSiteLotSerial siteLotSerial = row.GetItem<INSiteLotSerial>();
			INLocationStatusByCostCenter locationStatus = row.GetItem<INLocationStatusByCostCenter>();

			BCBindingExt bindingExt = Base.GetBindingExt<BCBindingExt>();

			BCLocationSlot.GetWarehouses(bindingExt.BindingID).TryGetValue(siteStatus != null && siteStatus.SiteID.HasValue ? siteStatus.SiteID.Value : 0, out INSite site);
			INLocation location = null;
			if (locationStatus != null && locationStatus.LocationID.HasValue)
				BCLocationSlot.GetLocations(bindingExt.BindingID).TryGetValue(locationStatus.LocationID.Value, out location);

			StorageDetailsResult result = new StorageDetailsResult();
			result.ParentSyncId = parentStatus.SyncID.ValueField();
			result.Availability = (inventoryItem.Availability == null || string.Equals(inventoryItem.Availability.Trim(), BCItemAvailabilities.StoreDefault) ? bindingExt.Availability : inventoryItem.Availability.Trim()).ValueField();
			result.AvailabilityAdjustment = inventoryItem.AvailabilityAdjustment.ValueField();
			result.InventoryDescription = inventoryItem.Descr?.Trim().ValueField();
			result.InventoryID = inventoryItem.InventoryID.ValueField();
			result.InventoryCD = inventoryItem.InventoryCD.Trim().ValueField();
			result.InventoryNoteID = inventoryItem.NoteID.ValueField();
			result.InventoryLastModifiedDate = inventoryItem?.LastModifiedDateTime.ValueField();
			result.IsTemplate = inventoryItem.IsTemplate.ValueField();
			result.ItemStatus = inventoryItem?.ItemStatus.ValueField();
			result.LocationDescription = inventoryItem.IsTemplate == true ? null : location?.Descr?.Trim().ValueField();
			result.LocationID = inventoryItem.IsTemplate == true ? null : location?.LocationID.ValueField();
			result.LocationCD = inventoryItem.IsTemplate == true ? null : location?.LocationCD?.Trim().ValueField();
			result.LocationLastModifiedDate = locationStatus?.LastModifiedDateTime.ValueField();
			result.LocationAvailableforIssue = locationStatus?.QtyActual.ValueField();
			result.LocationAvailable = locationStatus?.QtyAvail.ValueField();
			result.LocationAvailableforShipping = locationStatus?.QtyHardAvail.ValueField();
			result.LocationOnHand = locationStatus?.QtyOnHand.ValueField();
			result.NotAvailMode = (inventoryItem.NotAvailMode == null || string.Equals(inventoryItem.NotAvailMode.Trim(), BCItemAvailabilities.StoreDefault) ? bindingExt.NotAvailMode : inventoryItem.NotAvailMode.Trim()).ValueField();
			result.SiteDescription = inventoryItem.IsTemplate == true ? null : site?.Descr?.Trim().ValueField();
			result.SiteID = inventoryItem.IsTemplate == true ? null : site?.SiteID.ValueField();
			result.SiteCD = inventoryItem.IsTemplate == true ? null : site?.SiteCD?.Trim().ValueField();
			result.SiteAvailable = (siteLotSerial?.QtyAvail ?? siteStatus?.QtyAvail ?? 0).ValueField();
			result.SiteAvailableforIssue = (siteLotSerial?.QtyActual ?? siteStatus?.QtyActual ?? 0).ValueField();
			result.SiteAvailableforShipping = (siteLotSerial?.QtyHardAvail ?? siteStatus?.QtyHardAvail ?? 0).ValueField();
			result.SiteOnHand = (siteLotSerial?.QtyOnHand ?? siteStatus?.QtyOnHand ?? 0).ValueField();
			result.SiteLastModifiedDate = siteStatus?.LastModifiedDateTime.ValueField();
			result.TemplateItemID = inventoryItem.TemplateItemID.ValueField();
			result.ExportToExternal = inventoryItem.ExportToExternal.ValueField();
			result.ProductExternID = parentStatus.ExternID.ValueField();
			result.VariantExternID = syncDetail?.ExternID == null && inventoryItem.IsTemplate == false && inventoryItem.TemplateItemID == null ? parentStatus.ExternID.ValueField() : syncDetail?.ExternID.ValueField();
			result.BaseToSalesUnitConversionRate = inventoryItemINUnit?.UnitRate.ValueField() ?? inventoryItemClassINUnit?.UnitRate.ValueField() ?? globalINUnit?.UnitRate.ValueField() ?? null;

			//Because we can only guarantee a conversion from sales to base unit exists thats what we retrieve,
			//but in order to convert from base to sales unit we need to reverse the BaseToSalesUnitConversionMethod.
			var method = inventoryItemINUnit?.UnitMultDiv.ValueField() ?? inventoryItemClassINUnit?.UnitMultDiv.ValueField() ?? globalINUnit?.UnitMultDiv.ValueField() ?? null;
			if (method != null && result.BaseToSalesUnitConversionRate != null && result.BaseToSalesUnitConversionRate.Value > 0)
			{
				result.BaseToSalesUnitConversionRate = method.Value == MultDiv.Multiply ? (1 / result.BaseToSalesUnitConversionRate.Value).ValueField() : result.BaseToSalesUnitConversionRate;
			}

			return result;
		}

		public abstract IEnumerable<StorageDetailsResult> GetGroupedByResult(IEnumerable<Guid?> localIDs, WarehouseMappingInfo warehouseMappingInfo);
	}
}
