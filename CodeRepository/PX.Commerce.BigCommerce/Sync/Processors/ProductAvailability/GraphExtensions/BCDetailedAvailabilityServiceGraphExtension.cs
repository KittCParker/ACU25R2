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
using BCBindingExt = PX.Commerce.Objects.BCBindingExt;

namespace PX.Commerce.BigCommerce.Processors.ProductAvailability.GraphExtensions
{
	public class BCDetailedAvailabilityServiceGraphExtension
		: DetailedAvailabilityProviderGraphExtension<BCAvailabilityProcessor>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.bigCommerceIntegration>();

		public override IEnumerable<StorageDetailsResult> GetGroupedByResult(IEnumerable<Guid?> localIDs,
			WarehouseMappingInfo warehouseMappingInfo)
		{
			var rawResponse = base.Select(localIDs);
			var bindingExt = Base.GetBindingExt<BCBindingExt>();

			foreach (var detailsGroup in rawResponse.GroupBy(r => new { InventoryID = r.InventoryCD?.Value }))
			{
				var storageDetail = new StorageDetailsResult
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
					BaseToSalesUnitConversionRate = detailsGroup.First().BaseToSalesUnitConversionRate,
					SiteLastModifiedDate = detailsGroup.Where(d => d.SiteLastModifiedDate?.Value != null)
						.Select(d => d.SiteLastModifiedDate.Value).Max().ValueField(),
					LocationLastModifiedDate = detailsGroup
						.Where(d => d.LocationLastModifiedDate?.Value != null)
						.Select(d => d.LocationLastModifiedDate.Value).Max().ValueField(),
					SiteOnHand = detailsGroup.Sum(k => k.SiteOnHand?.Value ?? 0m).ValueField(),
					SiteAvailable = detailsGroup.Sum(k => k.SiteAvailable?.Value ?? 0m).ValueField(),
					SiteAvailableforIssue = detailsGroup.Sum(k => k.SiteAvailableforIssue?.Value ?? 0m).ValueField(),
					SiteAvailableforShipping = detailsGroup.Sum(k => k.SiteAvailableforShipping?.Value ?? 0m).ValueField()
				};

				SetLastModifiedDateTime(storageDetail);
				//If defaultExtLocation is null, that means there are multiple shopify locations in the mapping, we need to recalculate the Inventory by Location
				if (!warehouseMappingInfo.LocationMappings.Any())
				{
					//if warehouse is specific but nothing is configured in table
					if (bindingExt.WarehouseMode == BCWarehouseModeAttribute.SpecificWarehouse)
					{
						storageDetail.LocationOnHand = storageDetail.LocationAvailable =
							storageDetail.LocationAvailableforIssue =
								storageDetail.LocationAvailableforShipping = 0m.ValueField();
					}
					else if (detailsGroup.Any(i => i.SiteID?.Value != null))
					{
						var filteredDetails = warehouseMappingInfo.AnyLocation
							? detailsGroup.Where(ShouldIncludeToQuantityCalculation).ToList()
							: null;

						storageDetail.LocationOnHand = filteredDetails?
							.Sum(k => k.LocationOnHand?.Value ?? 0m)
							.ValueField();
						storageDetail.LocationAvailable = filteredDetails?
							.Sum(k => k.LocationAvailable?.Value ?? 0m)
							.ValueField();
						storageDetail.LocationAvailableforIssue = filteredDetails?
							.Sum(k => k.LocationAvailableforIssue?.Value ?? 0m)
							.ValueField();
						storageDetail.LocationAvailableforShipping = filteredDetails?
							.Sum(k => k.LocationAvailableforShipping?.Value ?? 0m)
							.ValueField();
					}
					else
					{
						storageDetail.LocationOnHand
							= storageDetail.LocationAvailable
								= storageDetail.LocationAvailableforIssue
									= storageDetail.LocationAvailableforShipping = null;
					}
				}
				else
				{
					storageDetail.InventoryDetails = detailsGroup.ToList();
				}

				yield return storageDetail;
			}

			yield break;

			bool ShouldIncludeToQuantityCalculation(StorageDetailsResult storageDetailsResult)
			{
				if (warehouseMappingInfo.Warehouses.Count <= 0) return true;
				if (!warehouseMappingInfo.SiteLocationIDs.TryGetValue(storageDetailsResult.SiteID?.Value ?? 0, out var locationsMapping))
					return false;
				if (locationsMapping.Count == 0) return true;
				if (storageDetailsResult.LocationID?.Value == null) return false;
				return locationsMapping.ContainsKey(storageDetailsResult.LocationID.Value.Value);
			}
		}

		private static void SetLastModifiedDateTime(StorageDetailsResult storageDetail)
		{
			storageDetail.LastModifiedDateTime =
				new[]
					{
						storageDetail.LocationLastModifiedDate?.Value,
						storageDetail.SiteLastModifiedDate?.Value,
						storageDetail.InventoryLastModifiedDate.Value
					}
					.OfType<DateTime>()
					.Max()
					.ValueField();
		}
	}
}
