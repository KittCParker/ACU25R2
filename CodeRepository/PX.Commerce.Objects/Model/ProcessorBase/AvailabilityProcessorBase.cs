using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using System.Threading.Tasks;
using System.Threading;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Commerce.Objects.Model;

namespace PX.Commerce.Objects
{
	public abstract class AvailabilityProcessorBase<TGraph, TEntityBucket, TPrimaryMapped> : BCProcessorBulkBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[PXDBLastModifiedDateTime(UseTimeZone = true, PreserveTime = true)]
		public void _(Events.CacheAttached<PX.Objects.IN.InventoryItem.lastModifiedDateTime> e) { }

		public override async Task FetchBucketsExport(CancellationToken cancellationToken = default)
		{
			foreach (var lineItem in GetStorageDetailsResults())
			{
				TPrimaryMapped mappedObj = CreateMappedObject(lineItem);
				EntityStatus status = EnsureStatus(mappedObj, SyncDirection.Export);
				if (status == EntityStatus.Deleted) EnsureStatus(mappedObj, SyncDirection.Export, resync: true);
			}
		}

		/// <summary>
		/// Returns storage details results (availability) for StockItem and TemplateItem entities.
		/// </summary>
		/// <returns></returns>
		protected virtual IEnumerable<StorageDetailsResult> GetStorageDetailsResults()
		{
			DateTime? startDate = Operation.PrepareMode == PrepareMode.Incremental ? GetEntityStats()?.LastIncrementalExportDateTime : Operation.StartDate;
			DateTime? endDate = Operation.EndDate;

			IEnumerable<StorageDetailsResult> stockItemAvailavilityResult = Enumerable.Empty<StorageDetailsResult>();
			if (GetEntity(BCEntitiesAttribute.StockItem)?.IsActive == true)
			{
				stockItemAvailavilityResult = base.FindImplementation<IStockItemFetchAvailabilityService<StorageDetailsResult>>().Select(startDate, endDate);
			}

			IEnumerable<StorageDetailsResult> templateItemAvailabilityResult = Enumerable.Empty<StorageDetailsResult>();
			if (GetEntity(BCEntitiesAttribute.ProductWithVariant)?.IsActive == true)
			{
				templateItemAvailabilityResult = base.FindImplementation<ITemplateItemFetchAvailabilityService<StorageDetailsResult>>().Select(startDate, endDate);
			}

			return stockItemAvailavilityResult.Concat(templateItemAvailabilityResult);
		}

		/// <summary>
		/// Creates a mapped object from the storage details result.
		/// </summary>
		/// <param name="storageDetailsResult"></param>
		/// <returns>A mapped object</returns>
		public abstract TPrimaryMapped CreateMappedObject(StorageDetailsResult storageDetailsResult);

		#region Map Product Availability

		/// <summary>
		/// Determines the inventory level of the inventory item.
		/// </summary>
		/// <param name="store">The store's binding</param>
		/// <param name="detailsResult">The detail result for an individual inventory item</param>
		/// <returns>the inventory level</returns>
		public virtual int GetInventoryLevel(BCBindingExt store, StorageDetailsResult detailsResult)
		{
			decimal inventoryLevel = 0;

			switch (store.AvailabilityCalcRule)
			{
				case BCAvailabilityLevelsAttribute.Available:
					inventoryLevel = (decimal)(detailsResult.LocationAvailable?.Value ?? detailsResult.SiteAvailable.Value);
					break;
				case BCAvailabilityLevelsAttribute.AvailableForShipping:
					inventoryLevel = (decimal)(detailsResult.LocationAvailableforShipping?.Value ?? detailsResult.SiteAvailableforShipping.Value);
					break;
				case BCAvailabilityLevelsAttribute.OnHand:
					inventoryLevel = (decimal)(detailsResult.LocationOnHand?.Value ?? detailsResult.SiteOnHand.Value);
					break;
				default:
					inventoryLevel = 0;
					break;
			}

			if (inventoryLevel > 0 && detailsResult.BaseToSalesUnitConversionRate != null && detailsResult.BaseToSalesUnitConversionRate.Value > 0)
			{
				inventoryLevel *= detailsResult.BaseToSalesUnitConversionRate.Value.Value;
			}

			inventoryLevel = ApplyAvailabilityAdjustment(detailsResult.AvailabilityAdjustment?.Value, inventoryLevel, maxValue: 999999999);

			return (int)Math.Floor(inventoryLevel);
		}

		/// <summary>
		/// Applies <paramref name="valueToAdjust"/> to <paramref name="inventoryLevel"/> considering <paramref name="minValue"/> and <paramref name="maxValue"/> values.
		/// </summary>
		/// <param name="valueToAdjust"></param>
		/// <param name="inventoryLevel"></param>
		/// <param name="minValue">0 by default.</param>
		/// <param name="maxValue"></param>
		/// <returns><paramref name="inventoryLevel"/> adjusted value.</returns>
		public virtual decimal ApplyAvailabilityAdjustment(decimal? valueToAdjust, decimal inventoryLevel, decimal minValue = 0, decimal maxValue = decimal.MaxValue)
		{			
			if (!valueToAdjust.HasValue) return inventoryLevel;

			inventoryLevel += valueToAdjust.Value;
			if (inventoryLevel < minValue) return minValue;
			else if (inventoryLevel > maxValue) return maxValue;
			return inventoryLevel;
		}

		#endregion

		public abstract WarehouseMappingInfo GetWarehouseMappingInfo(BCBindingExt bindingExt);
	}
}
