using System;
using System.Collections.Generic;
using System.Linq;
using PX.Commerce.BigCommerce.API.REST;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Data;
using PX.Objects.IN;
using System.Threading.Tasks;
using System.Threading;
using System.Net;
using PX.Commerce.BigCommerce.API.REST.Inventory;
using PX.Commerce.BigCommerce.API.REST.Locations;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Commerce.Objects.Model;
using PX.Common;

namespace PX.Commerce.BigCommerce.Processors.ProductAvailability
{
	public class BCAvailabilityEntityBucket : EntityBucketBase, IEntityBucket
	{
		public IMappedEntity Primary => Product;
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };

		public AbsoluteAdjustmentRequest AdjustmentRequest { get; set; }

		public MappedAvailability Product;
	}

	/// <summary>
	/// Class responsible for implement restriction for <see cref="MappedAvailability"/>.
	/// </summary>
	public class BCAvailabilityRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Availability
			return base.Restrict<MappedAvailability>(mapped, delegate (MappedAvailability obj)
			{
				if (obj?.Local?.Availability?.Value == BCItemAvailabilities.DoNotUpdate)
				{
					return new FilterResult(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogAvaillabilityDoNotUpdate, obj.Local.InventoryCD?.Value ?? obj.Local.SyncID.ToString()));
				}

				return null;
			});
			#endregion
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode) => null;
	}

	[BCProcessor(typeof(BCConnector), BCEntitiesAttribute.ProductAvailability, BCCaptions.ProductAvailability, 110,
		IsInternal = false,
		Direction = SyncDirection.Export,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		PrimaryGraph = typeof(PX.Objects.IN.InventorySummaryEnq),
		ExternTypes = new Type[] { },
		LocalTypes = new Type[] { },
		GIScreenID = BCConstants.GenericInquiryAvailability,
		GIResult = typeof(StorageDetails),
		AcumaticaPrimaryType = typeof(InventoryItem),
		URL = "products/{0}/edit",
		Requires = new string[] { },
		RequiresOneOf = new string[] { BCEntitiesAttribute.StockItem + "." + BCEntitiesAttribute.ProductWithVariant }
	)]
	[BCProcessorRealtime(PushSupported = true, HookSupported = false,
		PushSources = new String[] { "BC-PUSH-AvailabilityStockItem", "BC-PUSH-AvailabilityTemplates" }, PushDestination = BCConstants.PushNotificationDestination)]
	public class BCAvailabilityProcessor : AvailabilityProcessorBase<BCAvailabilityProcessor, BCAvailabilityEntityBucket, MappedAvailability>
	{
		protected IStockRestDataProvider<ProductData> productDataProvider;
		protected IChildUpdateAllRestDataProvider<ProductsVariantData> variantBatchRestDataProvider;
		protected IChildRestDataProvider<ProductsVariantData> productVariantDataProvider;
		protected IInventoryAvailabilityRestDataProvider inventoryAvailabilityRestDataProvider;
		protected ILocationRestDataProvider locationRestDataProvider;

		#region Factories
		[InjectDependency]
		protected IBCRestClientFactory bcRestClientFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IStockRestDataProvider<ProductData>> productDataProviderFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IChildUpdateAllRestDataProvider<ProductsVariantData>> variantBatchRestDataProviderFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IChildRestDataProvider<ProductsVariantData>> productVariantDataProviderFactory { get; set; }
		[InjectDependency]
		protected Func<IBigCommerceRestClient, IInventoryAvailabilityRestDataProvider> inventoryAvailabilityRestDataProviderFactory { get; set; }
		[InjectDependency]
		protected Func<IBigCommerceRestClient, ILocationRestDataProvider> locationRestDataProviderFactory { get; set; }
		#endregion

		#region Constructor
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			var client = bcRestClientFactory.GetRestClient(GetBindingExt<BCBindingBigCommerce>());
			productDataProvider = productDataProviderFactory.CreateInstance(client);
			variantBatchRestDataProvider = variantBatchRestDataProviderFactory.CreateInstance(client);
			productVariantDataProvider = productVariantDataProviderFactory.CreateInstance(client);
			inventoryAvailabilityRestDataProvider = inventoryAvailabilityRestDataProviderFactory(client);
			locationRestDataProvider = locationRestDataProviderFactory(client);
		}
		#endregion

		#region Common
		public override void NavigateLocal(IConnector connector, ISyncStatus status, ISyncDetail detail = null)
		{
			PX.Objects.IN.InventorySummaryEnq extGraph = PXGraph.CreateInstance<PX.Objects.IN.InventorySummaryEnq>();
			InventorySummaryEnqFilter filter = extGraph.Filter.Current;
			InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.noteID, Equal<Required<InventoryItem.noteID>>>>.Select(this, status.LocalID);
			filter.InventoryID = item.InventoryID;

			if (filter.InventoryID != null)
				throw new PXRedirectRequiredException(extGraph, "Navigation") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
		}
		public override async Task<MappedAvailability> PullEntity(Guid? localID, Dictionary<string, object> fields, CancellationToken cancellationToken = default)
		{
			if (localID == null) return null;
			DateTime? timeStamp = fields.Where(f => f.Key.EndsWith(nameof(BCEntity.LastModifiedDateTime), StringComparison.OrdinalIgnoreCase)).Select(f => f.Value?.ToDate()).Max();
			int? parentID = fields.Where(f => f.Key.EndsWith(nameof(BCSyncStatus.SyncID), StringComparison.InvariantCultureIgnoreCase)).Select(f => f.Value).LastOrDefault()?.ToInt();
			localID = fields.Where(f => f.Key.EndsWith("TemplateItem_noteID", StringComparison.InvariantCultureIgnoreCase)).Select(f => f.Value).LastOrDefault()?.ToGuid() ?? localID;
			return new MappedAvailability(new StorageDetailsResult(), localID, timeStamp, parentID);
		}

		public override void UpdateSyncStatusRemoved(BCSyncStatus status, string operation)
		{
			if (status.EntityType == BCEntitiesAttribute.ProductAvailability && operation == BCSyncOperationAttribute.LocalDelete)
				base.UpdateSyncStatusRemoved(status, operation, BCMessages.ProductAvailabilityMissing);
			else
				base.UpdateSyncStatusRemoved(status, operation);
		}
		#endregion

		#region Import
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task FetchBucketsImport(CancellationToken cancellationToken = default)
		{

		}
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task<List<BCAvailabilityEntityBucket>> GetBucketsImport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			return null;
		}
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task MapBucketImport(BCAvailabilityEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task SaveBucketsImport(List<BCAvailabilityEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		#endregion

		#region Export

		public override MappedAvailability CreateMappedObject(StorageDetailsResult storageDetailsResult) =>
			new(storageDetailsResult, storageDetailsResult.InventoryNoteID.Value, storageDetailsResult.LastModifiedDateTime.Value, storageDetailsResult.ParentSyncId.Value);

		public override async Task<List<BCAvailabilityEntityBucket>> GetBucketsExport(List<BCSyncStatus> syncIDs, CancellationToken cancellationToken = default)
		{
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			List<BCAvailabilityEntityBucket> buckets = new();

			WarehouseMappingInfo warehouseMappingInfo = GetWarehouseMappingInfo(bindingExt);

			var localIDs = syncIDs.Select(status => status.LocalID);
			IEnumerable<StorageDetailsResult> storageDetailsResult = base.FindImplementation<IDetailedAvailabilityService<StorageDetailsResult>>()
																		.GetGroupedByResult(localIDs, warehouseMappingInfo);

			var allVariants = storageDetailsResult.Where(x => x.TemplateItemID?.Value != null);

			foreach (StorageDetailsResult storageDetail in storageDetailsResult.Where(x => x.TemplateItemID?.Value == null))
			{
				if (storageDetail.IsTemplate?.Value == true)
				{
					storageDetail.VariantDetails = new List<StorageDetailsResult>();
					storageDetail.VariantDetails.AddRange(allVariants.Where(x => x.TemplateItemID?.Value == storageDetail.InventoryID.Value));
					if (storageDetail.VariantDetails.Count() == 0) continue;

					storageDetail.LastModifiedDateTime = new[] { storageDetail.VariantDetails.Max(variant => variant.LastModifiedDateTime.Value), storageDetail.LastModifiedDateTime.Value }.Max(d => d.Value).ValueField();
				}

				BCAvailabilityEntityBucket bucket = new();
				MappedAvailability obj = bucket.Product = CreateMappedObject(storageDetail);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

				obj.ParentID = storageDetail.ParentSyncId.Value;
				if (Operation.PrepareMode != PrepareMode.Reconciliation && Operation.PrepareMode != PrepareMode.Full && status != EntityStatus.Pending && Operation.SyncMethod != SyncMode.Force)
				{
					SelectTimeStamp();
					SynchronizeStatus(bucket.Product, BCSyncOperationAttribute.Reconfiguration);
					Statuses.Cache.Persist(PXDBOperation.Update);
					Statuses.Cache.Persisted(false);
					continue;
				}

				buckets.Add(bucket);
			}
			return buckets;
		}

		public override WarehouseMappingInfo GetWarehouseMappingInfo(BCBindingExt bindingExt)
		{
			Dictionary<int, INSite> warehouses = new Dictionary<int, INSite>();
			List<BCLocations> locationMappings = BCLocationSlot.GetBCLocations(bindingExt.BindingID);
			Dictionary<int, Dictionary<int, INLocation>> siteLocationIDs = BCLocationSlot.GetWarehouseLocations(bindingExt.BindingID);
			if (bindingExt.WarehouseMode == BCWarehouseModeAttribute.SpecificWarehouse)
			{
				warehouses = BCLocationSlot.GetWarehouses(bindingExt.BindingID);
			}
			bool anyLocation = locationMappings.Any(x => x.LocationID != null);
			var bindingBigCommerce = GetBindingExt<BCBindingBigCommerce>();

			return new WarehouseMappingInfo()
			{
				SiteLocationIDs = siteLocationIDs,
				Warehouses = warehouses,
				LocationMappings = locationMappings,
				AnyLocation = anyLocation,
				DefaultExtLocation = bindingBigCommerce.DefaultLocationID?.ToString()
			};
		}

		public override async Task MapBucketExport(BCAvailabilityEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();

			StorageDetailsResult local = bucket.Product.Local;

			ProductQtyData existingData = existing?.Extern as ProductQtyData;
			var warehouseMappingInfo = GetWarehouseMappingInfo(bindingExt);

			var (warehouseLocations, externalLocations, defaultLocationId)
				= await GetDataForWarehouseMappingValidation(warehouseMappingInfo);
			warehouseMappingInfo.DefaultExtLocation = defaultLocationId;

			ProductQtyData external = bucket.Product.Extern ??= new()
			{
				Locations = externalLocations,
				WarehouseLocations = warehouseLocations
			};

			var locations = warehouseLocations;
			var locationsMap = locations
				.GroupBy(x => (x.SiteID, x.LocationID))
				.ToDictionary(x => x.Key, x => x.First().ExternalLocationID.ToInt());
			var requestItems = new List<AbsoluteAdjustmentItem>();

			external.Id = local.ProductExternID.Value.ToInt();

			string availability = BCItemAvailabilities.Convert(local.Availability?.Value);
			if (availability is null or BCCaptions.StoreDefault)
			{
				availability = BCItemAvailabilities.Convert(GetBindingExt<BCBindingExt>().Availability);
			}

			string notAvailable = BCItemAvailabilities.Convert(local.NotAvailMode?.Value);
			if (notAvailable is null or BCCaptions.StoreDefault)
			{
				notAvailable = BCItemNotAvailModes.Convert(GetBindingExt<BCBindingExt>().NotAvailMode);
			}

			if (availability == BCCaptions.AvailableTrack)
			{
				//Template item
				if (local.IsTemplate?.Value == true)
				{
					external.Variants = new List<ProductsVariantData>();
					foreach (var variant in local.VariantDetails)
					{
						ProductsVariantData variantData = new ProductsVariantData();

						string existingVariantID = bucket.Primary.Details.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.Variant && d.LocalID == local.Id)?.ExternID;
						ProductsVariantData existingVariant = existingData?.Variants.FirstOrDefault(v => v?.Id.ToString() == existingVariantID);

						if (variant.VariantExternID.Value == null)
							continue;

						variantData.Id = variant.VariantExternID.Value.ToInt();
						variantData.ProductId = external.Id;
						variantData.OptionValues = null;
						//Inventory Level
						var inventoryLevel = Math.Max(0, GetInventoryLevel(bindingExt, variant));

						string variantAvailability = BCItemNotAvailModes.Convert(variant.Availability.Value);
						if (variantAvailability is null or BCCaptions.StoreDefault)
						{
							variantAvailability = BCItemAvailabilities.Convert(GetBindingExt<BCBindingExt>().Availability);
						}

						string variantNotAvailable = BCItemNotAvailModes.Convert(variant.NotAvailMode.Value);
						if (variantNotAvailable == null || variantAvailability == BCCaptions.StoreDefault)
						{
							variantNotAvailable = BCItemAvailabilities.Convert(GetBindingExt<BCBindingExt>().NotAvailMode);
						}

						string variantStatus = local.ItemStatus?.Value;
						string parentStatus = local.ItemStatus?.Value;
						if (parentStatus is InventoryItemStatus.Active or InventoryItemStatus.NoPurchases or InventoryItemStatus.NoRequest)
						{
							if (variantStatus is InventoryItemStatus.Active or InventoryItemStatus.NoPurchases or InventoryItemStatus.NoRequest)
							{
								variantData.PurchasingDisabled = false;
								if (variantAvailability == BCCaptions.AvailableTrack)
								{
									if (inventoryLevel <= 0)
									{
										variantData.PurchasingDisabled = variantNotAvailable switch
										{
											BCCaptions.DisableItem => true,
											BCCaptions.DoNothing or BCCaptions.DoNotUpdate => existingVariant
												?.PurchasingDisabled ?? false,
											_ => variantData.PurchasingDisabled
										};
									}

									requestItems.AddRange(
											GetAdjustmentItems(variantData.Id.Value, AbsoluteAdjustmentItem.FromVariant,
												bindingExt, variant, locationsMap, warehouseMappingInfo));
								}
								else if (variantAvailability == BCCaptions.DoNotUpdate)
								{
									variantData.PurchasingDisabled = existingVariant?.PurchasingDisabled ?? false;
								}
								else if (variantAvailability == BCCaptions.Disabled)
								{
									variantData.PurchasingDisabled = true;
								}
							}
							else if (variantStatus is InventoryItemStatus.Inactive or InventoryItemStatus.NoSales or InventoryItemStatus.MarkedForDeletion)
							{
								variantData.PurchasingDisabled = true;
							}
						}
						else if (parentStatus is InventoryItemStatus.Inactive or InventoryItemStatus.NoSales or InventoryItemStatus.MarkedForDeletion)
						{
							variantData.PurchasingDisabled = true;
						}
						external.Variants.Add(variantData);
					}
					if (local.ItemStatus?.Value is InventoryItemStatus.Active or InventoryItemStatus.NoPurchases or InventoryItemStatus.NoRequest)
					{
						external.Availability = BigCommerceConstants.AvailabilityAvailable;
						external.InventoryTracking = BigCommerceConstants.InventoryTrackingVariant;

						bool? positiveInventoryLevel = requestItems.Sum(v => v.Quantity) > 0;
						bool? purchasableVariants = external?.Variants.Any(v => v.PurchasingDisabled == false);

						if (positiveInventoryLevel == true && purchasableVariants == true)
						{
							external.Availability = BigCommerceConstants.AvailabilityAvailable;
							external.InventoryTracking = BigCommerceConstants.InventoryTrackingVariant;
						}
						else if (positiveInventoryLevel == false && purchasableVariants == true)
						{
							external.Availability = BigCommerceConstants.AvailabilityPreOrder;
							external.InventoryTracking = BigCommerceConstants.InventoryTrackingNone;
							external.PreorderDate = existingData?.PreorderDate;
							external.IsPreorderOnly = existingData?.IsPreorderOnly;
						}
						else if (purchasableVariants == false)
						{
							external.Availability = BigCommerceConstants.AvailabilityDisabled;
							external.InventoryTracking = BigCommerceConstants.InventoryTrackingVariant;
						}
					}
					else if (local.ItemStatus?.Value == InventoryItemStatus.Inactive || local.ItemStatus?.Value == InventoryItemStatus.NoSales || local.ItemStatus?.Value == InventoryItemStatus.MarkedForDeletion)
					{
						external.Availability = BigCommerceConstants.AvailabilityDisabled;
						external.InventoryTracking = BigCommerceConstants.InventoryTrackingNone;
					}
				}
				//Stock Item
				else
				{
					var inventoryLevel = Math.Max(0, GetInventoryLevel(bindingExt, local));

					requestItems.AddRange(
						GetAdjustmentItems(local.ProductExternID.Value.ToInt().Value, AbsoluteAdjustmentItem.FromProduct,
							bindingExt, local, locationsMap, warehouseMappingInfo));

					external.Availability = BigCommerceConstants.AvailabilityAvailable;
					external.InventoryTracking = BigCommerceConstants.InventoryTrackingProduct;

					//If there is no existing product default to enable.
					if (inventoryLevel <= 0)
					{
						if (notAvailable == BCCaptions.DisableItem)
						{
							external.Availability = BigCommerceConstants.AvailabilityDisabled;
							external.IsPriceHidden = true;
						}
						else if (notAvailable is BCCaptions.PreOrderItem or BCCaptions.ContinueSellingItem or BCCaptions.EnableSellingItem)
						{
							external.Availability = BigCommerceConstants.AvailabilityPreOrder;
							external.InventoryTracking = BigCommerceConstants.InventoryTrackingNone;
							external.PreorderDate = existingData?.PreorderDate;
							external.IsPreorderOnly = existingData?.IsPreorderOnly;
						}
						else if (notAvailable is BCCaptions.DoNothing or BCCaptions.DoNotUpdate)
						{
							//If there is no existing product default to available
							external.Availability = existingData?.Availability ?? BigCommerceConstants.AvailabilityAvailable;
						}
					}
				}
			}
			else
			{
				if (availability == BCCaptions.AvailableSkip)
				{
					external.Availability = BigCommerceConstants.AvailabilityAvailable;
					external.InventoryTracking = BigCommerceConstants.InventoryTrackingNone;
				}
				else if (availability == BCCaptions.PreOrder)
				{
					external.Availability = BigCommerceConstants.AvailabilityPreOrder;
					external.InventoryTracking = BigCommerceConstants.InventoryTrackingNone;
					external.PreorderDate = existingData?.PreorderDate;
					external.IsPreorderOnly = existingData?.IsPreorderOnly;
				}
				else if (availability == BCCaptions.DisableItem)
				{
					external.Availability = BigCommerceConstants.AvailabilityDisabled;
					external.InventoryTracking = BigCommerceConstants.InventoryTrackingNone;
					external.IsPriceHidden = true;
				}
				else if (availability == BCCaptions.DoNotUpdate)
				{
					external.Availability = existingData?.Availability ?? BigCommerceConstants.AvailabilityAvailable;
					external.InventoryTracking = existingData?.InventoryTracking ?? BigCommerceConstants.InventoryTrackingNone;
					external.PreorderDate = existingData?.PreorderDate;
					external.IsPreorderOnly = existingData?.IsPreorderOnly;
				}
			}

			bucket.AdjustmentRequest = new() { Items = requestItems };
		}

		protected virtual int? GetTargetLocationId(
			bool mapToDefaultWarehouse,
			Dictionary<(int? siteId, int? locationId), int?> locationsMap,
			StorageDetailsResult localItem,
			WarehouseMappingInfo warehouseMappingInfo)
		{
			if (mapToDefaultWarehouse) return warehouseMappingInfo.DefaultExtLocation.ToInt();

			if (locationsMap.TryGetValue((localItem.SiteID?.Value, localItem.LocationID?.Value), out var locationId)
			    && locationId.HasValue)
				return locationId.Value;

			if (locationsMap.TryGetValue((localItem.SiteID?.Value, null), out locationId)
			    && locationId.HasValue)
				return locationId.Value;

			return null;
		}

		protected virtual IEnumerable<AbsoluteAdjustmentItem> GetAdjustmentItems(
			int id,
			Func<int, int, int, AbsoluteAdjustmentItem> constructor,
			BCBindingExt bindingExt,
			StorageDetailsResult localItem,
			Dictionary<(int?, int?), int?> locationsMap,
			WarehouseMappingInfo warehouseMappingInfo)
		{
			var mapToDefaultWarehouse = bindingExt.WarehouseMode == BCWarehouseModeAttribute.AllWarehouse;

			if (localItem.InventoryDetails is null or { Count: 0 })
			{
				localItem.InventoryDetails = [localItem];
			}

			var itemsByTargetLocation = localItem.InventoryDetails.Select(item => (item,
					locationID: GetTargetLocationId(mapToDefaultWarehouse, locationsMap, item, warehouseMappingInfo)))
				.Where(p => p.locationID.HasValue)
				.GroupBy(p => p.locationID.Value)
				.Select(g => (MergeItems(g.Select(p => p.item)), g.Key));

			foreach (var (mergedItem, locationId) in itemsByTargetLocation)
			{
				var inventoryLevel = Math.Max(0, GetInventoryLevel(bindingExt, mergedItem));
				yield return constructor(id, locationId, inventoryLevel);
			}
		}

		private StorageDetailsResult MergeItems(IEnumerable<StorageDetailsResult> items)
		{
			var itemsArray = items.ToArray();

			itemsArray[0].LocationAvailable = itemsArray.Sum(item => item.LocationAvailable?.Value ?? item.SiteAvailable?.Value ?? 0m).ValueField();
			itemsArray[0].LocationAvailableforShipping = itemsArray.Sum(item => item.LocationAvailableforShipping?.Value ?? item.SiteAvailableforShipping?.Value ?? 0m).ValueField();
			itemsArray[0].LocationOnHand = itemsArray.Sum(item => item.LocationOnHand?.Value ?? item.SiteOnHand?.Value ?? 0m).ValueField();

			return itemsArray[0];
		}

		/// <inheritdoc />
		public override int GetInventoryLevel(BCBindingExt store, StorageDetailsResult detailsResult)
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

			if (inventoryLevel > 0 && detailsResult.BaseToSalesUnitConversionRate is { Value: > 0 })
			{
				inventoryLevel *= detailsResult.BaseToSalesUnitConversionRate.Value.Value;
			}

			var warehouseMode = store.WarehouseMode;
			var warehouseMappingInfo = GetWarehouseMappingInfo(store);
			var mappings = warehouseMappingInfo.LocationMappings.ToList();
			var locationsMap = mappings
				.GroupBy(x => (x.SiteID, x.LocationID))
				.ToDictionary(x => x.Key, x => x.First().ExternalLocationID.ToInt());
			var defaultLocation = warehouseMappingInfo.DefaultExtLocation;
			var shouldApplyAdjustment = warehouseMode == BCWarehouseModeAttribute.AllWarehouse
				|| mappings.Count == 1
				|| GetTargetLocationId(false, locationsMap, detailsResult, warehouseMappingInfo) == defaultLocation.ToInt();

			if (shouldApplyAdjustment)
				inventoryLevel = ApplyAvailabilityAdjustment(detailsResult.AvailabilityAdjustment?.Value,
					inventoryLevel, maxValue: 999999999);

			return (int)Math.Floor(inventoryLevel);
		}

		private async Task<WarehouseMappingValidationData> GetDataForWarehouseMappingValidation(WarehouseMappingInfo mappingInfo) =>
			new(
				mappingInfo.LocationMappings.ToArray(),
				await locationRestDataProvider
					.GetAll()
					.Where(x => x is { Id: not null })
					.ToListAsync(),
				mappingInfo.DefaultExtLocation ?? (await locationRestDataProvider.GetDefaultLocation())?.Id?.ToString());

		public override async Task SaveBucketsExport(List<BCAvailabilityEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			SyncResult syncResult = SyncResult.Error;
			Exception Error = null;
			var adjustmentItems = GroupAdjustmentItems(buckets.SelectMany(x => x.AdjustmentRequest.Items).ToList());

			foreach (var bucket in buckets)
			{
				var external = bucket.Product.Extern;

				if (external.InventoryTracking?.Equals(BigCommerceConstants.InventoryTrackingNone, StringComparison.InvariantCultureIgnoreCase) != false)
					external.InventoryLevel = null;
			}

			await productDataProvider.UpdateAllQty(buckets.Select(b => b.Product.Extern).ToList(), async (callback) =>
			{
				BCAvailabilityEntityBucket bucket = buckets[callback.Index];
				if (callback.IsSuccess)
				{
					ProductQtyData data = callback.Result;
					if (bucket.Product.Extern.Variants is { Count: > 0 })
					{
						await variantBatchRestDataProvider.UpdateAll(bucket.Product.Extern.Variants.ToList(), (callbackVariant) =>
						{
							if (!callbackVariant.IsSuccess)
							{
								Error = callbackVariant.Error;
							}
							return Task.CompletedTask;
						});
					}
					if (Error != null)
					{
						List<string> notFoundVariantsInvCode = new List<string>();
						//Trying to re sync individually
						if (Error is RestException restException && restException.ResponceStatusCode == BigCommerceConstants.HttpInvalidData)
						{
							foreach (ProductsVariantData variant in bucket.Product.Extern.Variants)
							{
								try
								{
									await productVariantDataProvider.Update(variant, variant.Id.ToString(), variant.ProductId.ToString());
								}
								catch (RestException ex)
								{
									if (ex.ResponceStatusCode == HttpStatusCode.NotFound.ToString())
									{
										string inventoryCode = bucket.Product.Local.VariantDetails.FirstOrDefault(x => x.VariantExternID.Value == variant.Id.ToString())?.InventoryCD.Value;
										notFoundVariantsInvCode.Add(inventoryCode);
									}
								}
							}
						}

						if (notFoundVariantsInvCode.Any())
						{
							string errorMessage = String.Format(BCMessages.RecordPartialDeletedInExternalSystem, String.Join(",", notFoundVariantsInvCode));
							DeleteStatus(bucket.Product, BCSyncOperationAttribute.LocalDelete, errorMessage);
							syncResult = SyncResult.Processed;
							Error = null;
						}
						else
						{
							Log(bucket.Product?.SyncID, SyncDirection.Export, Error);
							UpdateStatus(bucket.Product, BCSyncOperationAttribute.ExternFailed, Error.ToString());
						}

					}
					else if (bucket.Product.Local.Availability?.Value != BCItemAvailabilities.AvailableTrack)
					{
						bucket.Product.AddExtern(data, data.Id?.ToString(), null, data.DateModified);
						DeleteStatus(bucket.Product, BCSyncOperationAttribute.LocalDelete, BCMessages.ProductAvailabilityReconfigured);
						syncResult = SyncResult.Processed;
					}
					else
					{
						var request = new AbsoluteAdjustmentRequest()
						{
							Items = ExtractAdjustmentsForProductAndVariants(adjustmentItems, bucket.Product.Extern).ToList()
						};
						await ExportAvailability(request, cancellationToken);

						bucket.Product.AddExtern(data, data.Id?.ToString(), null, data.DateModified);
						UpdateStatus(bucket.Product, BCSyncOperationAttribute.ExternUpdate);
						syncResult = SyncResult.Processed;
					}

				}
				else
				{
					await productDataProvider.UpdateAllQty(new List<ProductQtyData>() { bucket.Product.Extern }, async (retrycallback) =>
				   {
					   if (retrycallback.IsSuccess)
					   {
						   ProductQtyData data = retrycallback.Result;

						   var request = new AbsoluteAdjustmentRequest()
						   {
							   Items = ExtractAdjustmentsForProductAndVariants(adjustmentItems, data).ToList()
						   };
						   await ExportAvailability(request, cancellationToken);

						   bucket.Product.AddExtern(data, data.Id?.ToString(), null, data.DateModified);
						   UpdateStatus(bucket.Product, BCSyncOperationAttribute.ExternUpdate);
						   syncResult = SyncResult.Processed;
					   }
					   else if (retrycallback.Error?.ResponceStatusCode == BigCommerceConstants.HttpInvalidData) //id not found
					   {
						   UpdateSyncStatusRemoved(BCSyncStatus.PK.Find(this, bucket.Product.ParentID), BCSyncOperationAttribute.ExternDelete);
						   syncResult = SyncResult.Deleted;
						   Error = null;
					   }
					   else if (retrycallback.Error?.ResponceStatusCode == BigCommerceConstants.HttpPartialSuccess)
					   {
						   var externVariants = (await variantBatchRestDataProvider.GetVariants(bucket.Product?.ExternID)).ToList();
						   var notFoundVariantsIds = bucket.Product.Extern.Variants.Select(x => x.Id.ToString()).Except(externVariants.Select(x => x.Id.ToString()));
						   List<string> notFoundVariantsInvCode = bucket.Product.Local.VariantDetails
																						   .Where(detail => notFoundVariantsIds.Contains(detail.VariantExternID.Value))
																						   .Select(detail => detail.InventoryCD.Value)
																						   .ToList();

						   var request = new AbsoluteAdjustmentRequest()
						   {
							   Items = ExtractAdjustmentsForProductAndVariants(adjustmentItems, bucket.Product.Extern, externVariants.Select(x => x.Id)).ToList()
						   };
						   await ExportAvailability(request, cancellationToken);

						   if (notFoundVariantsIds.Any())
						   {
							   string errorMessage = String.Format(BCMessages.RecordPartialDeletedInExternalSystem, String.Join(",", notFoundVariantsInvCode));
							   DeleteStatus(bucket.Product, BCSyncOperationAttribute.LocalDelete, errorMessage);
							   syncResult = SyncResult.Processed;
							   Error = null;
						   }
					   }

					   if (syncResult == SyncResult.Error)
					   {
						   Log(bucket.Product?.SyncID, SyncDirection.Export, retrycallback.Error);
						   UpdateStatus(bucket.Product, BCSyncOperationAttribute.ExternFailed, retrycallback.Error.ToString());
						   Error = retrycallback.Error;
					   }
				   });
				}
				Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, syncResult, Error));
			});
		}

		private List<AbsoluteAdjustmentItem> GroupAdjustmentItems(IEnumerable<AbsoluteAdjustmentItem> sourceItems)
		{
			return sourceItems
				.GroupBy(x => x.GetGroupingKey())
				.Select(g => g.First().Apply(x => x.Quantity = g.Sum(i => i.Quantity)))
				.ToList();
		}

		private IEnumerable<AbsoluteAdjustmentItem> ExtractAdjustmentsForProductAndVariants(
			ICollection<AbsoluteAdjustmentItem> items,
			ProductQtyData data,
			IEnumerable<int?> variantIds = null)
		{
			return items.Where(x => x is AbsoluteAdjustmentItem.WithProductId pi && pi.ProductId == data.Id)
				.Concat(variantIds is null
					? items
						.OfType<AbsoluteAdjustmentItem.WithVariantId>()
						.Join(data.Variants ?? Enumerable.Empty<ProductsVariantData>(),
							vi => vi.VariantId,
							v => v.Id,
							(vi, _) => vi)
					: items
						.OfType<AbsoluteAdjustmentItem.WithVariantId>()
						.Where(x => variantIds.Contains(x.VariantId)));
		}

		private async Task ExportAvailability(AbsoluteAdjustmentRequest request, CancellationToken cancellationToken)
		{
			if (request.Items is { Count: > 0 })
				await inventoryAvailabilityRestDataProvider.MakeAbsoluteAdjustment(request, cancellationToken);
		}
		#endregion

		private record WarehouseMappingValidationData(
			BCLocations[] WarehouseLocations,
			List<Location> ExternalLocations,
			string DefaultLocationId);
	}
}
