#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Data;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.Processors.ProductAvailability.GraphExtensions
{
	public class SPDetailedAvailabilityServiceGraphExtension : DetailedAvailabilityProviderGraphExtension<SPAvailabilityProcessor>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.shopifyIntegration>();

		public override IEnumerable<StorageDetailsResult> GetGroupedByResult(IEnumerable<Guid?> localIDs, WarehouseMappingInfo warehouseMappingInfo)
		{
			var rawResponse = base.Select(localIDs);

			foreach (var detailsGroup in rawResponse.GroupBy(r => new { InventoryID = r.InventoryCD?.Value }))
			{
				StorageDetailsResult storageDetail = null;
				if (warehouseMappingInfo.DefaultExtLocation == null)
				{
					storageDetail = new StorageDetailsResult()
					{
						AvailabilityAdjustment = detailsGroup.First().AvailabilityAdjustment,
						InventoryDescription = detailsGroup.First().InventoryDescription,
						InventoryID = detailsGroup.First().InventoryID,
						InventoryCD = detailsGroup.First().InventoryCD,
						InventoryNoteID = detailsGroup.First().InventoryNoteID,
						Availability = detailsGroup.First().Availability,
						NotAvailMode = detailsGroup.First().NotAvailMode,
						ItemStatus = detailsGroup.First().ItemStatus,
						TemplateItemID = detailsGroup.First().TemplateItemID,
						TemplateItemCD = detailsGroup.First().TemplateItemCD,
						IsTemplate = detailsGroup.First().IsTemplate,
						InventoryLastModifiedDate = detailsGroup.First().InventoryLastModifiedDate,
						ParentSyncId = detailsGroup.First().ParentSyncId,
						ProductExternID = detailsGroup.First().ProductExternID,
						VariantExternID = detailsGroup.First().VariantExternID,
						BaseToSalesUnitConversionRate = detailsGroup.First().BaseToSalesUnitConversionRate
					};
					//If defaultExtLocation is null, that means there are multiple shopify locations in the mapping, we need to recalculate the Inventory by Location
					storageDetail.InventoryDetails = detailsGroup.ToList();
				}
				else
					storageDetail = detailsGroup.First();
				storageDetail.SiteLastModifiedDate = detailsGroup.Where(d => d.SiteLastModifiedDate?.Value != null).Select(d => d.SiteLastModifiedDate.Value).Max().ValueField();
				storageDetail.LocationLastModifiedDate = detailsGroup.Where(d => d.LocationLastModifiedDate?.Value != null).Select(d => d.LocationLastModifiedDate.Value).Max().ValueField();
				storageDetail.SiteOnHand = detailsGroup.Sum(k => k.SiteOnHand?.Value ?? 0m).ValueField();
				storageDetail.SiteAvailable = detailsGroup.Sum(k => k.SiteAvailable?.Value ?? 0m).ValueField();
				storageDetail.SiteAvailableforIssue = detailsGroup.Sum(k => k.SiteAvailableforIssue?.Value ?? 0m).ValueField();
				storageDetail.SiteAvailableforShipping = detailsGroup.Sum(k => k.SiteAvailableforShipping?.Value ?? 0m).ValueField();
				if (Base.GetBindingExt<BCBindingExt>().WarehouseMode == BCWarehouseModeAttribute.SpecificWarehouse && !warehouseMappingInfo.LocationMappings.Any())//if warehouse is specific but nothing is configured in table
				{
					storageDetail.LocationOnHand = storageDetail.LocationAvailable = storageDetail.LocationAvailableforIssue = storageDetail.LocationAvailableforShipping = 0m.ValueField();
				}
				else
				{
					if (detailsGroup.Any(i => i.SiteID?.Value != null))
					{
						storageDetail.LocationOnHand = warehouseMappingInfo.AnyLocation ? detailsGroup.Where(k => warehouseMappingInfo.Warehouses.Count <= 0 || (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0) && (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0 || (k.LocationID?.Value != null && warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value))))).Sum(k => k.LocationOnHand?.Value ?? 0m).ValueField() : null;
						storageDetail.LocationAvailable = warehouseMappingInfo.AnyLocation ? detailsGroup.Where(k => warehouseMappingInfo.Warehouses.Count <= 0 || (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0) && (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0 || (k.LocationID?.Value != null && warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value))))).Sum(k => k.LocationAvailable?.Value ?? 0m).ValueField() : null;
						storageDetail.LocationAvailableforIssue = warehouseMappingInfo.AnyLocation ? detailsGroup.Where(k => warehouseMappingInfo.Warehouses.Count <= 0 || (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0) && (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0 || (k.LocationID?.Value != null && warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value))))).Sum(k => k.LocationAvailableforIssue?.Value ?? 0m).ValueField() : null;
						storageDetail.LocationAvailableforShipping = warehouseMappingInfo.AnyLocation ? detailsGroup.Where(k => warehouseMappingInfo.Warehouses.Count <= 0 || (warehouseMappingInfo.SiteLocationIDs.ContainsKey(k.SiteID?.Value ?? 0) && (warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].Count == 0 || (k.LocationID?.Value != null && warehouseMappingInfo.SiteLocationIDs[k.SiteID?.Value ?? 0].ContainsKey(k.LocationID.Value.Value))))).Sum(k => k.LocationAvailableforShipping?.Value ?? 0m).ValueField() : null;
					}
					else
						storageDetail.LocationOnHand = storageDetail.LocationAvailable = storageDetail.LocationAvailableforIssue = storageDetail.LocationAvailableforShipping = null;
				}
				storageDetail.LastModifiedDateTime =
					new DateTime?[] { storageDetail.LocationLastModifiedDate?.Value, storageDetail.SiteLastModifiedDate?.Value, storageDetail.InventoryLastModifiedDate.Value }
					.Where(d => d != null)
					.Select(d => d.Value)
					.Max()
					.ValueField();

				yield return storageDetail;
			}
			yield break;
		}


	}
}
