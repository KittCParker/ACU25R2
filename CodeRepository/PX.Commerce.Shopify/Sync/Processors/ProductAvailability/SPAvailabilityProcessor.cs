using AutoMapper;
using PX.Api;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Common;
using PX.Data;
using PX.Objects.Common;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.Processors.ProductAvailability
{
	public class SPAvailabilityEntityBucket : EntityBucketBase, IEntityBucket
	{
		public IMappedEntity Primary => Product;
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };
		public MappedAvailability Product;
		public Dictionary<string, StorageDetailsResult> InventoryMappings = new Dictionary<string, StorageDetailsResult>();

		/// <summary>
		/// Gets or sets a value that defines if the current store has multiple warehouse mappings.
		/// </summary>
		public bool HasMultipleWarehouseMappings { get; set; }
	}

	/// <summary>
	/// Class responsible for implement restriction for <see cref="MappedAvailability"/>.
	/// </summary>
	public class SPAvailabilityRestrictor : BCBaseRestrictor, IRestrictor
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

	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.ProductAvailability, BCCaptions.ProductAvailability, 70,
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
		URL = "products/{0}",
		Requires = new string[] { },
		RequiresOneOf = new string[] { BCEntitiesAttribute.StockItem + "." + BCEntitiesAttribute.ProductWithVariant }
	)]
	[BCProcessorRealtime(PushSupported = true, HookSupported = false,
		PushSources = new String[] { "BC-PUSH-AvailabilityStockItem", "BC-PUSH-AvailabilityTemplates" }, PushDestination = BCConstants.PushNotificationDestination)]
	public class SPAvailabilityProcessor : AvailabilityProcessorBase<SPAvailabilityProcessor, SPAvailabilityEntityBucket, MappedAvailability>
	{
		protected IProductGQLDataProvider ProductGQLDataProvider;
		protected IInventoryGQLDataProvider InventoryGQLDataProvider;
		protected IEnumerable<LocationGQL> InventoryLocations;
		protected BCBinding CurrentBinding;

		#region Factories

		/// <summary>
		/// Factory used to create the GraphQL client factory used by any DataProviders.
		/// </summary>
		[InjectDependency]
		public ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IInventoryGQLDataProvider> InventoryGQLDataProviderFactory { get; set; }

		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IProductGQLDataProvider> ProductGQLDataProviderFactory { get; set; }

		#endregion

		#region Constructor
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			CurrentBinding = GetBinding();

			var client = ShopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());

			ProductGQLDataProvider = ProductGQLDataProviderFactory(client, this.Mapper);
			InventoryGQLDataProvider = InventoryGQLDataProviderFactory(client, this.Mapper);
		}
		#endregion

		#region Common

		/// <inheritdoc />
		protected override bool UseAutoMapper => true;

		/// <inheritdoc />
		protected override void AddAutoMapperMappings(IMapperConfigurationExpression config)
		{
			config.AddProfile<ProductProfile>();
		}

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

		/// <inheritdoc />
		public override void UpdateSyncStatusRemoved(BCSyncStatus status, string operation)
		{
			if (status.EntityType == BCEntitiesAttribute.ProductAvailability && operation == BCSyncOperationAttribute.LocalDelete)
				base.UpdateSyncStatusRemoved(status, operation, BCMessages.ProductAvailabilityMissing);
			else
				base.UpdateSyncStatusRemoved(status, operation);
		}
		#endregion

		#region Import

		/// <inheritdoc />
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task FetchBucketsImport(CancellationToken cancellationToken = default)
		{

		}

		/// <inheritdoc />
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task<List<SPAvailabilityEntityBucket>> GetBucketsImport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			return null;
		}

		/// <inheritdoc />
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task MapBucketImport(SPAvailabilityEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc />
		[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
		public override async Task SaveBucketsImport(List<SPAvailabilityEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		#endregion

		#region Export

		/// <inheritdoc />
		public override MappedAvailability CreateMappedObject(StorageDetailsResult storageDetailsResult) =>
			new(storageDetailsResult, storageDetailsResult.InventoryNoteID.Value, storageDetailsResult.LastModifiedDateTime.Value, storageDetailsResult.ParentSyncId.Value);

		/// <summary>
		/// Get all active inventory locations from external store
		/// </summary>
		/// <returns>The list of Inventory Location data</returns>
		public virtual async Task<List<LocationGQL>> GetInventoryLocations(CancellationToken cancellationToken = default)
		{
			await Task.Yield();
			List<LocationGQL> inventoryLocations = await AsyncEnumerable.ToListAsync(InventoryGQLDataProvider.GetAllActiveInventoryLocationsAsync(GraphQLQueryBuilderConfig.Default, EmptyFilter.Instance, cancellationToken));

			if (inventoryLocations.IsEmpty())
			{
				throw new PXException(ShopifyMessages.InventoryLocationNotFound);
			}

			return inventoryLocations;
		}

		/// <inheritdoc />
		public override async Task<List<SPAvailabilityEntityBucket>> GetBucketsExport(List<BCSyncStatus> syncIDs, CancellationToken cancellationToken = default)
		{
			List<SPAvailabilityEntityBucket> buckets = new();
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();

			InventoryLocations = await GetInventoryLocations(cancellationToken);
			WarehouseMappingInfo warehouseMappingInfo = GetWarehouseMappingInfo(bindingExt);

			var localIDs = syncIDs.Select(status => status.LocalID);
			IEnumerable<StorageDetailsResult> storageDetailsResult =
				base.FindImplementation<IDetailedAvailabilityService<StorageDetailsResult>>().GetGroupedByResult(localIDs, warehouseMappingInfo);

			var allVariants = storageDetailsResult.Where(x => x.TemplateItemID?.Value != null);

			foreach (StorageDetailsResult storageDetail in storageDetailsResult.Where(x => x.TemplateItemID?.Value == null))
			{
				storageDetail.VariantDetails = new();

				if (storageDetail.IsTemplate?.Value == true)
				{
					storageDetail.VariantDetails.AddRange(allVariants.Where(x => x.TemplateItemID?.Value == storageDetail.InventoryID.Value));
					if (storageDetail.VariantDetails.Count() == 0) continue;

					storageDetail.LastModifiedDateTime = new[] { storageDetail.VariantDetails.Max(x => x.LastModifiedDateTime.Value), storageDetail.LastModifiedDateTime.Value }.Max(d => d.Value).ValueField();
				}
				else
				{
					storageDetail.VariantDetails.Add(storageDetail);
				}

				SPAvailabilityEntityBucket bucket = new();
				bucket.HasMultipleWarehouseMappings = warehouseMappingInfo.LocationMappings?.Count() > 1;
				MappedAvailability obj = bucket.Product = CreateMappedObject(storageDetail);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);
				if (storageDetail.Availability?.Value == BCItemAvailabilities.DoNotUpdate)
				{
					//If Default Availability is "Set as Available(Track Qty)", sync to Shopify, otherwise skip the update and set Sync status to Deleted.
					continue;
				}

				if (obj.ExternID == null || obj.ExternID != storageDetail.ProductExternID.Value)
					obj.ExternID = storageDetail.ProductExternID.Value;

				List<ProductVariantGQL> variantsList = null;
				foreach (var variantItem in storageDetail.VariantDetails)
				{
					string inventoryItemId = string.Empty;
					string availabilitySyncDetailExternalId = obj.Details.FirstOrDefault(x => x.EntityType == BCEntitiesAttribute.ProductInventory && x.LocalID == variantItem.InventoryNoteID?.Value)?.ExternID;

					if (availabilitySyncDetailExternalId.IsComplexKey())
					{
						string variantId = availabilitySyncDetailExternalId.KeySplit(1);

						bool variantIdSameAsAtStore = variantId.Equals(variantItem.ProductExternID.Value);
						if (variantIdSameAsAtStore)
							inventoryItemId = availabilitySyncDetailExternalId.KeySplit(0);
					}

					bool variantIdChangedAtStore = string.IsNullOrWhiteSpace(inventoryItemId);
					if (variantsList is null
						&& (string.IsNullOrWhiteSpace(availabilitySyncDetailExternalId) || variantIdChangedAtStore))
					{
						ProductVariantsQueryFilter filterByProductId = new()
						{
							ProductId = FilterArgument<string>.New(storageDetail.ProductExternID.Value)
						};
						string[] specifiedFields = [nameof(ProductVariantGQL.Id), nameof(ProductVariantGQL.Product), nameof(ProductVariantGQL.Sku), nameof(ProductVariantGQL.InventoryItem)];
						await Task.Yield();
						variantsList = (await ProductGQLDataProvider.GetProductVariantsAsync(filterByProductId, cancellationToken, specifiedFields)).ToList();
					}

					if (string.IsNullOrWhiteSpace(inventoryItemId))
					{
						ProductVariantGQL variantData = null;
						variantData = variantsList?.FirstOrDefault(x => x.Id.ConvertGidToId() == variantItem.VariantExternID.Value);
						if (variantData == null && variantsList?.Count == 1)
						{// if there is only one variant even if it does not not match sync detail  allow updating inventory
							variantData = variantsList.FirstOrDefault();
						}
						const string fakeIdForCorrectHandlingOfMissingVariants = "0";

						inventoryItemId = variantData?.InventoryItem.Id is not null
							? variantData.InventoryItem.Id.ConvertGidToId()
							: fakeIdForCorrectHandlingOfMissingVariants;
					}

					variantItem.ExternInventoryItemID = inventoryItemId;
					bucket.InventoryMappings[$"{variantItem.ProductExternID.Value};{variantItem.VariantExternID.Value}"] = variantItem;
					variantItem.VariantDetails = new List<StorageDetailsResult>();

					if (warehouseMappingInfo.DefaultExtLocation == null && warehouseMappingInfo.MappedLocations?.Length > 1)
					{
						//Handle multiple locations mapping
						foreach (var locationId in warehouseMappingInfo.MappedLocations)
						{
							var mappingsWithLocation = warehouseMappingInfo.LocationMappings.Where(x => x.ExternalLocationID == locationId && x.MappingDirection == BCMappingDirectionAttribute.Export).ToList();
							StorageDetailsResult result = new StorageDetailsResult()
							{
								AvailabilityAdjustment = variantItem.AvailabilityAdjustment,
								InventoryDescription = variantItem.InventoryDescription,
								InventoryCD = variantItem.InventoryCD,
								InventoryNoteID = variantItem.InventoryNoteID,
								Availability = variantItem.Availability,
								NotAvailMode = variantItem.NotAvailMode,
								ItemStatus = variantItem.ItemStatus,
								ParentSyncId = variantItem.ParentSyncId,
								ProductExternID = variantItem.ProductExternID,
								VariantExternID = variantItem.VariantExternID,
								ExternLocationID = locationId,
								ExternInventoryItemID = inventoryItemId,
								BaseToSalesUnitConversionRate = variantItem.BaseToSalesUnitConversionRate
							};
							var matchedSiteDetails = variantItem.InventoryDetails.Where(x => x.SiteID?.Value != null && mappingsWithLocation.Any(l => l.SiteID == x.SiteID?.Value));
							result.SiteOnHand = matchedSiteDetails.Sum(k => k.SiteOnHand?.Value ?? 0m).ValueField();
							result.SiteAvailable = matchedSiteDetails.Sum(k => k.SiteAvailable?.Value ?? 0m).ValueField();
							result.SiteAvailableforIssue = matchedSiteDetails.Sum(k => k.SiteAvailableforIssue?.Value ?? 0m).ValueField();
							result.SiteAvailableforShipping = matchedSiteDetails.Sum(k => k.SiteAvailableforShipping?.Value ?? 0m).ValueField();
							if (matchedSiteDetails.Any(i => i.LocationID?.Value != null))
							{
								var matchedLocationDetails = matchedSiteDetails.Where(x => mappingsWithLocation.Any(l => l.SiteID == x.SiteID?.Value && (l.LocationID == null || (l.LocationID != null && l.LocationID == x.LocationID?.Value))));
								result.LocationOnHand = matchedLocationDetails.Sum(k => k.LocationOnHand?.Value ?? 0m).ValueField();
								result.LocationAvailable = matchedLocationDetails.Sum(k => k.LocationAvailable?.Value ?? 0m).ValueField();
								result.LocationAvailableforIssue = matchedLocationDetails.Sum(k => k.LocationAvailableforIssue?.Value ?? 0m).ValueField();
								result.LocationAvailableforShipping = matchedLocationDetails.Sum(k => k.LocationAvailableforShipping?.Value ?? 0m).ValueField();
							}
							else
								result.LocationOnHand = result.LocationAvailable = result.LocationAvailableforIssue = result.LocationAvailableforShipping = null;

							variantItem.VariantDetails.Add(result);
						}
					}
					else
					{
						variantItem.ExternLocationID = warehouseMappingInfo.DefaultExtLocation;
						variantItem.VariantDetails.Add(variantItem);
					}
				}

				if (bucket.InventoryMappings.Count > 0)
					buckets.Add(bucket);
			}

			return buckets;
		}

		public override WarehouseMappingInfo GetWarehouseMappingInfo(BCBindingExt bindingExt)
		{
			string defaultExtLocation = null;
			Dictionary<int, Dictionary<int, INLocation>> siteLocationIDs = BCLocationSlot.GetWarehouseLocations(bindingExt.BindingID);
			Dictionary<int, INSite> warehouses = new();
			List<BCLocations> locationMappings = new();
			string[] mappedLocations = null;
			if (bindingExt.WarehouseMode == BCWarehouseModeAttribute.SpecificWarehouse &&
				(PXAccess.FeatureInstalled<FeaturesSet.warehouse>() || PXAccess.FeatureInstalled<FeaturesSet.warehouseLocation>()))
			{
				warehouses = BCLocationSlot.GetWarehouses(bindingExt.BindingID);
				locationMappings = BCLocationSlot.GetExportBCLocations(bindingExt.BindingID).ToList();
				if (locationMappings.Any())
				{
					locationMappings.ForEach(locMapping =>
					{
						if (!string.IsNullOrEmpty(locMapping.ExternalLocationID) && InventoryLocations.Any(x => x.Id?.ConvertGidToId() == locMapping.ExternalLocationID) == false)
						{
							throw new PXException(ShopifyMessages.ExternalLocationNotFound);
						}
					});
					mappedLocations = locationMappings.Select(x => x.ExternalLocationID).Distinct().ToArray();
					defaultExtLocation = mappedLocations.Length > 1 ?
						null :
						(mappedLocations.Length == 1 ?
							mappedLocations[0] :
							(InventoryLocations.FirstOrDefault(x => x.ShipsInventory) ?? InventoryLocations.First()).Id.ConvertGidToId());
				}
				else
					defaultExtLocation = InventoryLocations.Count() > 1 ?
						(InventoryLocations.FirstOrDefault(x => x.ShipsInventory) ?? InventoryLocations.First()).Id.ConvertGidToId() : InventoryLocations.First().Id?.ConvertGidToId();
			}
			else
			{
				defaultExtLocation = InventoryLocations.Count() > 1 ?
					(InventoryLocations.FirstOrDefault(x => x.ShipsInventory) ?? InventoryLocations.First()).Id?.ConvertGidToId() : InventoryLocations.First().Id?.ConvertGidToId();
			}
			bool anyLocation = locationMappings.Any(x => x.LocationID != null);

			return new WarehouseMappingInfo()
			{
				DefaultExtLocation = defaultExtLocation,
				SiteLocationIDs = siteLocationIDs,
				Warehouses = warehouses,
				LocationMappings = locationMappings,
				MappedLocations = mappedLocations,
				AnyLocation = anyLocation
			};
		}

		public override async Task SaveBucketsExport(List<SPAvailabilityEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			foreach (var bucket in buckets)
			{
				//When syncing availabilities for variants, it can happen that some of the variants have been deleted from
				//Shopify. In that case, we must set the availability to 'Synchronized' with a  message.
				//in the case where none of the Availabilities could be synced, we must set the status to 'Deleted'

				DateTime? syncTime = DateTime.Now;
				bool hasInventoryQtyUpdateRecord = false;
				MappedAvailability obj = bucket.Product;
				StorageDetailsResult impl = obj.Local;
				ProductDataGQL data = obj.Extern = new ProductDataGQL() { Id = obj.ExternID, VariantsConnection = new() };
				List<ProductVariantGQL> productVariantsList = [];
				List<Exception> listOfExceptions = [];
				Dictionary<string, Exception> exceptionsByItem = new();
				List<DetailInfo> syncDetailForLocations = obj.Details?.Where(x => x?.EntityType == BCEntitiesAttribute.InventoryLocation)?.ToList();

				obj.ClearDetails();

				foreach (var item in bucket.InventoryMappings)
				{
					if (item.Value.Availability.Value == BCItemAvailabilities.DoNotUpdate)
						continue;

					if(string.IsNullOrWhiteSpace(item.Value.ExternInventoryItemID) || item.Value.ExternInventoryItemID == "0")
					{
						if(!exceptionsByItem.ContainsKey(item.Key))
						{
							Exception ex = new(BCMessages.RecordDeletedInExternalSystem);
							listOfExceptions.Add(ex);
							exceptionsByItem.Add(item.Key, ex);
						}
						continue;
					}

					string externalID = new[] { item.Value.ExternInventoryItemID, item.Value.VariantExternID?.Value }.KeyCombine();
					obj.AddDetail(BCEntitiesAttribute.ProductInventory, item.Value.InventoryNoteID?.Value, externalID);
					bool IsAvailableTrack = item.Value.Availability?.Value == BCItemAvailabilities.AvailableTrack;

					if (obj.OriginalStatus?.LocalTS == null
						|| obj.OriginalStatus?.LocalTS < GetBinding().LastModifiedDateTime
						|| obj.OriginalStatus?.LocalTS < impl.InventoryLastModifiedDate?.Value)
					{
						productVariantsList.Add(new()
						{
							Id = item.Value.VariantExternID?.Value.ConvertIdToGid(ShopifyGraphQLConstants.Objects.ProductVariant),
							InventoryPolicy = item.Value.NotAvailMode?.Value == BCItemNotAvailModes.DisableItem ? InventoryPolicyGQL.Deny
								: (item.Value.NotAvailMode?.Value == BCItemNotAvailModes.PreOrderItem ? InventoryPolicyGQL.Continue : null),
							InventoryItem = new()
							{
								IsTracked = IsAvailableTrack
							}
						});
					}

					if (IsAvailableTrack)
					{
						InventoryLevelGQL inventoryLevel = new();
						bool isItemActive = !(item.Value.ItemStatus?.Value == InventoryItemStatus.Inactive
						|| item.Value.ItemStatus?.Value == InventoryItemStatus.MarkedForDeletion
						|| item.Value.ItemStatus?.Value == InventoryItemStatus.NoSales);
						List<InventoryQuantityGQL> inventoryQtyList = [];
						List<InventoryBulkToggleActivationInput> bulkToggleActivationInputList = [];
						var syncDetailForLocation = syncDetailForLocations?.FirstOrDefault(x => x.EntityType == BCEntitiesAttribute.InventoryLocation && x.LocalID == item.Value.InventoryNoteID?.Value);
						string externIdOfSyncDetail = string.IsNullOrWhiteSpace(syncDetailForLocation?.ExternID) ? $"{item.Value.ExternInventoryItemID};" :
							(syncDetailForLocation.ExternID.Contains(item.Value.ExternInventoryItemID) ? syncDetailForLocation.ExternID : $"{item.Value.ExternInventoryItemID};{syncDetailForLocation.ExternID}");

						foreach (var locationItem in item.Value?.VariantDetails ?? [])
						{
							if(!externIdOfSyncDetail.Contains(locationItem.ExternLocationID))
							{
								bulkToggleActivationInputList.Add(new()
								{
									Activate = true,
									LocationId = locationItem.ExternLocationID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Location),
								});
								externIdOfSyncDetail += $"{locationItem.ExternLocationID};";
							}

							if (bucket.HasMultipleWarehouseMappings)
								SkipAvailabilityAdjustmentForNonDefaultLocation(locationItem);

							inventoryQtyList.Add(new()
							{
								InventoryItemId = locationItem.ExternInventoryItemID,
								LocationId = locationItem.ExternLocationID,
								Quantity = isItemActive ? GetInventoryLevel(bindingExt, locationItem) : 0,
							});
						};

						try
						{
							await ActivateInventoryLocations(item.Value.ExternInventoryItemID, bulkToggleActivationInputList, cancellationToken);

							hasInventoryQtyUpdateRecord = inventoryQtyList.Any();

							var qtyUpdateResult = await UpdateInventoryQuantities(inventoryLevel, inventoryQtyList, cancellationToken);
							syncTime = qtyUpdateResult?.CreatedAt ?? syncTime;

							obj.AddDetail(BCEntitiesAttribute.InventoryLocation, item.Value.InventoryNoteID?.Value, externIdOfSyncDetail);
						}
						catch(Exception ex)
						{
							listOfExceptions.Add(ex);
							exceptionsByItem.Add(item.Key, ex);
							obj.ClearDetails();
						}
					}
				}

				try
				{
					data = await UpdateProductVariants(data, productVariantsList, cancellationToken);
					syncTime = data?.UpdatedAt ?? syncTime;
				}
				catch (Exception ex)
				{
					listOfExceptions.Add(ex);
				}

				if(exceptionsByItem.Any() && exceptionsByItem.Count == listOfExceptions.Count)
				{
					bool moreExceptionsThanVariants = bucket.InventoryMappings.Keys.All(x => exceptionsByItem.ContainsKey(x));

					string errorMessage;
					if (moreExceptionsThanVariants)
					{
						errorMessage = BCMessages.RecordDeletedInExternalSystem;
					}
					else
					{
						var notFoundVariantsInvCode = bucket.InventoryMappings.Where(x => exceptionsByItem.ContainsKey(x.Key)).Select(x => x.Value.InventoryCD.Value);
						errorMessage = String.Format(BCMessages.RecordPartialDeletedInExternalSystem, String.Join(",", notFoundVariantsInvCode));
					}

					DeleteStatus(bucket.Product, BCSyncOperationAttribute.LocalDelete, errorMessage);
					Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
				}
				else if (listOfExceptions.Any())
				{
					Exception exception = listOfExceptions.First();
					obj.ClearDetails();
					UpdateStatus(bucket.Product, BCSyncOperationAttribute.ExternFailed, exception.Message);
					Log(bucket?.Primary?.SyncID, SyncDirection.Export, exception);
					Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Error, exception));
				}
				else if (!hasInventoryQtyUpdateRecord)
				{
					bucket.Product.AddExtern(data, obj.ExternID, null, syncTime.ToDate(false));
					DeleteStatus(bucket.Product, BCSyncOperationAttribute.LocalDelete, BCMessages.ProductAvailabilityReconfigured);
					Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
				}
				else
				{
					bucket.Product.AddExtern(data, obj.ExternID, null, syncTime.ToDate(false));
					UpdateStatus(bucket.Product, BCSyncOperationAttribute.ExternUpdate);
					Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
				}
			}
		}

		/// <summary>
		/// Skips the availability adjustments for non-default external locations.
		/// </summary>
		/// <param name="locationItem">The local storage details.</param>
		/// <remarks>Applicable for multiple warehouse configuration only.</remarks>
		protected virtual void SkipAvailabilityAdjustmentForNonDefaultLocation(StorageDetailsResult locationItem)
		{
			if (locationItem is null
				|| string.IsNullOrWhiteSpace(locationItem.ExternLocationID))
				return;

			LocationGQL locationGQL = InventoryLocations.FirstOrDefault(inventoryLocation => string.Equals(inventoryLocation.Id.ConvertGidToId(), locationItem.ExternLocationID));

			bool isDefaultLocation = locationGQL?.ShipsInventory == true;

			if (!isDefaultLocation)
				locationItem.AvailabilityAdjustment = decimal.Zero.ValueField();
		}

		/// <summary>
		/// Update related field in the product variants
		/// </summary>
		/// <param name="data">The ProductDataGQL</param>
		/// <param name="productVariantsList">The product variants list need to update </param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The updated ProductDataGQL data</returns>
		protected virtual async Task<ProductDataGQL> UpdateProductVariants(ProductDataGQL data, List<ProductVariantGQL> productVariantsList, CancellationToken cancellationToken)
		{
			if (data is null || productVariantsList?.Any() != true)
				return data;

			data.VariantsConnection.Nodes = productVariantsList;
			ProductDataGQL updatedProduct = await ProductGQLDataProvider.UpdateProductVariantsBulkAsync(data, cancellationToken);

			return updatedProduct ?? data;
		}

		/// <summary>
		/// Activate the Inventory locations for the specified InventoryItem
		/// </summary>
		/// <param name="inventoryItemId">The specified InventoryItemId</param>
		/// <param name="bulkToggleActivationInputList">The list of inventory locations that need to activate. </param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns></returns>
		protected virtual async Task ActivateInventoryLocations(string inventoryItemId, List<InventoryBulkToggleActivationInput> bulkToggleActivationInputList, CancellationToken cancellationToken)
		{
			if (bulkToggleActivationInputList.Any())
			{
				await InventoryGQLDataProvider.ActivateInventoryBulkToggle(inventoryItemId, bulkToggleActivationInputList, cancellationToken);
			}
		}

		/// <summary>
		/// Update the variant's quantity to the specified inventory locations
		/// </summary>
		/// <param name="inventoryLevel">The inventoryLevel data</param>
		/// <param name="inventoryQtyList">The list contains the quantity and locations information</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns>The InventoryAdjustmentGroupGQL data, if no quantity adjustment, InventoryAdjustmentGroupGQL is null</returns>
		protected virtual async Task<InventoryAdjustmentGroupGQL> UpdateInventoryQuantities(InventoryLevelGQL inventoryLevel, List<InventoryQuantityGQL> inventoryQtyList, CancellationToken cancellationToken)
		{
			if (inventoryLevel is null || inventoryQtyList?.Any() != true)
				return null;

			inventoryLevel.Quantities = inventoryQtyList;
			return await InventoryGQLDataProvider.SetInventoryQuantities(inventoryLevel, cancellationToken);
		}

		#endregion
	}
}
