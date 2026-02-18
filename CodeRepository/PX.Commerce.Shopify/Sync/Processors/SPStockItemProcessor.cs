using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.Sync.Processors.Utility;
using PX.Commerce.Shopify.Utilities;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify stock item between local and external systems.
	/// </summary>
	public class SPStockItemEntityBucket : SPProductEntityBucket<MappedStockItem>
	{
	}

	/// <summary>
	/// Represents a restrictor for Shopify stock item synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPStockItemRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region StockItems
			return base.Restrict<MappedStockItem>(mapped, delegate (MappedStockItem obj)
			{
				if (obj.Local is { TemplateItemID.Value: not null })
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogStockSkippedVariant, obj.Local.InventoryID?.Value ?? obj.Local.SyncID.ToString()));
				}

				if (obj.Local is { ExportToExternal.Value: false })
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogItemNoExport, obj.Local.InventoryID?.Value ?? obj.Local.SyncID.ToString()));
				}

				return null;
			});
			#endregion
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict<MappedStockItem>(mapped, delegate (MappedStockItem obj)
			{
				ProductDataGQL external = obj.Extern;
				if (external.IsTemplateItem)
				{
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogProductItemImportSkippedTemplateItem, external.Title));
				}

				if (external.Variants.Any(v => v.RequiresShipping == false))
				{
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogStockImportSkippedNonStockItem, external.Title));
				}

				if (mode != FilterMode.Merge && external.Status.IsIn([ProductStatusGQL.Archived, ProductStatusGQL.Unlisted]))
				{
					return new FilterResult(FilterStatus.Filtered, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.PIInvalidProductStatus, external.Status));
				}

				return null;
			});
		}
	}

	/// <summary>
	/// Processes non stock item in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.StockItem, BCCaptions.StockItem, 30,
		IsInternal = false,
		Direction = SyncDirection.Bidirect,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		PrimaryGraph = typeof(PX.Objects.IN.InventoryItemMaint),
		ExternTypes = new Type[] { typeof(ProductDataGQL) },
		LocalTypes = new Type[] { typeof(StockItem) },
		AcumaticaPrimaryType = typeof(PX.Objects.IN.InventoryItem),
		AcumaticaPrimarySelect = typeof(Search<
			PX.Objects.IN.InventoryItem.inventoryCD,
			Where<PX.Objects.IN.InventoryItem.stkItem, Equal<True>>>),
		URL = "products/{0}",
		Requires = new string[] { }
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.ProductVideo, EntityName = BCCaptions.ProductVideo, AcumaticaType = typeof(BCInventoryFileUrls))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.RelatedItem, EntityName = BCCaptions.RelatedItem, AcumaticaType = typeof(PX.Objects.IN.InventoryItem))]
	[BCProcessorRealtime(PushSupported = true, HookSupported = false,
		PushSources = new String[] { "BC-PUSH-Stocks" },
		PushDestination = BCConstants.PushNotificationDestination,
		WebHookType = typeof(WebHookMessage),
		WebHooks = new String[]
		{
			WebhooksTopics.ProductsCreate,
			WebhooksTopics.ProductsDelete,
			WebhooksTopics.ProductsUpdate,
		})]
	[BCProcessorExternCustomField(BCConstants.ShopifyMetaFields, ShopifyCaptions.Metafields, nameof(ProductDataGQL.Metafields), typeof(ProductDataGQL), writeAsCollection: false)]
	[BCProcessorExternCustomField(BCConstants.ShopifyMetaFields, ShopifyCaptions.Metafields, nameof(ProductVariantGQL.VariantMetafields), typeof(ProductVariantGQL), writeAsCollection: false)]
	public class SPStockItemProcessor : SPProductProcessor<SPStockItemProcessor, SPStockItemEntityBucket, MappedStockItem, ProductDataGQL, StockItem>
	{
		#region Fields
		/// <summary>
		/// The service used to map local entities to external entities and vice versa.
		/// </summary>
		private IEntityMappingService<ProductDataGQL, StockItem> _stockItemMappingService;

		private IAvailabilityProvider _availabilityProvider;
		#endregion

		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			_availabilityProvider = this.AvailabilityProviderFactory.CreateInstance<StockItemAvailabilityProvider>();
		}
		#endregion

		#region Common
		/// <inheritdoc/>
		public override async Task<MappedStockItem> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			StockItem impl = cbapi.GetByID(localID,
				new StockItem()
				{
					ReturnBehavior = ReturnBehavior.OnlySpecified,
					Attributes = new List<AttributeValue>() { new AttributeValue() },
					Categories = new List<CategoryStockItem>() { new CategoryStockItem() },
					CrossReferences = new List<InventoryItemCrossReference>() { new InventoryItemCrossReference() },
					VendorDetails = new List<ProductItemVendorDetail>() { new ProductItemVendorDetail() },
					FileURLs = new List<InventoryFileUrls>() { new InventoryFileUrls() }
				});
			if (impl == null) return null;

			MappedStockItem obj = new MappedStockItem(impl, impl.SyncID, impl.SyncTime);

			return obj;
		}

		/// <inheritdoc/>
		public override async Task<MappedStockItem> PullEntity(String externID, String externalInfo, CancellationToken cancellationToken = default)
		{
			ProductDataGQL data = await ProductGQLDataProvider.GetProductByIdAsync(externID);
			if (data == null) return null;

			MappedStockItem obj = new MappedStockItem(data, data.GetNumericId(), data.Title, data.UpdatedAt.ToDate(false));

			return obj;
		}

		/// <summary>
		/// Initialize a new object of the entity to be used to Fetch bucket
		/// </summary>
		/// <returns>The initialized entity</returns>
		protected override StockItem CreateEntityForFetch()
		{
			StockItem entity = new StockItem();

			entity.InventoryID = new StringReturn();
			entity.TemplateItemID = new StringReturn();
			entity.Categories = new List<CategoryStockItem>() { new CategoryStockItem() { CategoryID = new IntReturn() } };
			entity.ExportToExternal = new BooleanReturn();

			return entity;
		}

		/// <summary>
		/// Initialize a new object of the entity to be used to Get bucket
		/// </summary>
		/// <returns>The initialized entity</returns>
		protected override StockItem CreateEntityForGet()
		{
			StockItem entity = new StockItem();

			entity.ReturnBehavior = ReturnBehavior.OnlySpecified;
			entity.Attributes = new List<AttributeValue>() { new AttributeValue() };
			entity.Categories = new List<CategoryStockItem>() { new CategoryStockItem() };
			entity.CrossReferences = new List<InventoryItemCrossReference>() { new InventoryItemCrossReference() };
			entity.VendorDetails = new List<ProductItemVendorDetail>() { new ProductItemVendorDetail() };
			entity.FileURLs = new List<InventoryFileUrls>() { new InventoryFileUrls() };

			return entity;
		}

		/// <summary>
		/// Creates a mapped entity for the passed entity
		/// </summary>
		/// <param name="entity">The entity to create the mapped entity from</param>
		/// <param name="syncId">The sync id of the entity</param>
		/// <param name="syncTime">The timestamp of the last modification</param>
		/// <returns>The mapped entity</returns>
		protected override MappedStockItem CreateMappedEntity(StockItem entity, Guid? syncId, DateTime? syncTime)
		{
			return new MappedStockItem(entity, entity.SyncID, entity.SyncTime);
		}

		#endregion

		#region Import
		/// <inheritdoc/>
		protected override bool FetchSimpleProducts => true;

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedStockItem>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			string uniqueStr = ((ProductDataGQL)entity)?.Variants?.FirstOrDefault()?.Sku;

			if (string.IsNullOrEmpty(uniqueStr))
				return null;

			var products = ProductImportService.FindSimilarProductForSku<StockItem>(uniqueStr);

			var entities = cbapi.GetAll<StockItem>(new StockItem() { CrossReferences = new List<InventoryItemCrossReference>() }, null, null, null);

			if (products == null || !products.Any())
				return null;
			
			return new PullSimilarResult<MappedStockItem>
			{
				UniqueField = uniqueStr,
				Entities = products.Select(item => new MappedStockItem((StockItem)item, item.Id, item.LastModifiedDateTime.Value)).ToList()
			};
		}

		/// <inheritdoc/>	
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			IGQLFilter filter = GetFetchBucketImportFilter(minDateTime, maxDateTime);
			string[] simpleProductFields = 
			[
				..
				GetFetchBucketImportProductFields(),
				nameof(ProductDataGQL.HasOnlyDefaultVariant),
				nameof(ProductDataGQL.Id),
				nameof(ProductDataGQL.Status),
				nameof(ProductDataGQL.UpdatedAt),
				nameof(ProductDataGQL.VariantsCountGQL),
				nameof(ProductDataGQL.VariantsConnection)
			];

			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
            await foreach (ProductDataGQL data in ProductGQLDataProvider.GetProductsAsync(filter, pageSizeForConnections: 1, cancellationToken: cancellationToken, specifiedFieldsOnly: simpleProductFields))
			{
				if (data.IsTemplateItem || data.Variants.Any(v => v.RequiresShipping == false))
					continue;

				SPStockItemEntityBucket bucket = CreateBucket();

				IMappedEntity obj = bucket.Product = new MappedStockItem(data, data.GetNumericId(), data.Title, data.UpdatedAt.ToDate());
				EntityStatus status = EnsureStatus(obj, SyncDirection.Import);
			}
		}

		/// <inheritdoc/>	
		public override async Task<EntityStatus> GetBucketForImport(SPStockItemEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			ProductDataGQL data = await ProductGQLDataProvider.GetProductByIdAsync(syncstatus.ExternID, includeMetafields: true, cancellationToken);

			if (data == null)
				return EntityStatus.None;

			this.FillVariantMappings(bucket, data);

			MappedStockItem obj = bucket.Product = bucket.Product.Set(data, data.GetNumericId(), data.Title, data.UpdatedAt.ToDate(false));
			EntityStatus status = EnsureStatus(obj, SyncDirection.Import);

			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPStockItemEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			ProductDataGQL external = bucket.Product.Extern;

			MappedStockItem existingMapped = existing as MappedStockItem;

			StockItem existingData = existingMapped?.Local;

			ProductVariantGQL variant = external.Variants.FirstOrDefault();

			if (variant is null)
				throw new PXInvalidOperationException(BCMessages.PIProductHasNoVariant, external.GetNumericId());

			Objects.BCBindingExt bindingExt = GetBindingExt<Objects.BCBindingExt>();

			StockItem local = MapProductImport<StockItem>(external, variant, existingData, bindingExt.StockItemClassID);

			if (existingData == null)
			{
				local.Availability = _availabilityProvider.GetAvailability(variant.InventoryItem.IsTracked);

				if (variant.InventoryItem.IsTracked)
				{
					string notAvailableBehavior = variant.InventoryPolicy == InventoryPolicyGQL.Continue
												? BCItemNotAvailModes.DoNothing : BCItemNotAvailModes.DisableItem;

					local.NotAvailable = notAvailableBehavior.ValueField();
				}
				else
				{
					local.NotAvailable = BCItemNotAvailModes.StoreDefault.ValueField();
				}
			}

			GetHelper<SPHelper>().AddExternalSku(existingData, local, variant.Sku);
			GetHelper<SPHelper>().AddBarCode(existingData, local, variant.Barcode);

			local.WeightUOM = GetLocalWeightUnit(variant.WeightUnit)?.ValueField();
			local.DimensionWeight = GetWeight(variant.InventoryItem?.Measurement?.Weight, variant.WeightUnit)?.ValueField();
			bucket.Product.Local = local;
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPStockItemEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			StockItem local = bucket.Product.Local;

			local = cbapi.Put<StockItem>(local, bucket.Product.LocalID);
			bucket.Product.AddLocal(local, local.SyncID, local.SyncTime);
			bucket.Product.AddVariantToDetails();

			UpdateStatus(bucket.Product, operation);
		}

		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedStockItem>> PullSimilar(ILocalEntity entity, CancellationToken cancellationToken = default)
		{
			var uniqueStr = ((StockItem)entity)?.InventoryID?.Value;
			IEnumerable<MappedStockItem> mappedStockItems = [];
			if (!string.IsNullOrWhiteSpace(uniqueStr))
			{
				ProductVariantsQueryFilter filterBySku = new()
				{
					Sku = FilterArgument<string>.New(uniqueStr)
				};
				IEnumerable<ProductVariantGQL> existingVariants = await ProductGQLDataProvider.GetProductVariantsAsync(filterBySku, cancellationToken);

				mappedStockItems = existingVariants
					.Select(variant => variant.Product)
					.Select(product => new MappedStockItem(product, product.GetNumericId(), product.Title, product.UpdatedAt.ToDate(false)));
			}

			return new PullSimilarResult<MappedStockItem>() { UniqueField = uniqueStr, Entities = mappedStockItems };
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPStockItemEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			StockItem local = bucket.Product.Local;
			List<MetafieldGQL> externalMetafields = bucket.Product.Extern?.Metafields?.ToList() ?? [];
			ProductDataGQL external = bucket.Product.Extern = new ProductDataGQL();

			MappedStockItem existingMapped = existing as MappedStockItem;
			ProductDataGQL existingData = existingMapped?.Extern;

			MapInventoryItem(bucket, local, external, existingData);

			ProductVariantGQL productVariant = external.Variants.First();

			MapAvailability(bucket, local, productVariant, existingData);
			MapTaxability(local, productVariant);
			MapMetadata(bucket, local, external, externalMetafields);

			var visibility = local?.Visibility?.Value;
			if (visibility == null || visibility == BCCaptions.StoreDefault) visibility = BCItemVisibility.Convert(GetBindingExt<Objects.BCBindingExt>().Visibility);

			SetProductStatus(external, local.ItemStatus?.Value, local.Availability.Value, visibility);
		}

		public virtual void MapInventoryItem(SPStockItemEntityBucket bucket, StockItem local, ProductDataGQL external, ProductDataGQL existingData)
		{
			external.Title = local.Description?.Value;
			external.BodyHTML = GetHelper<SPHelper>().ClearHTMLContent(local.Content?.Value);
			external.ProductType = SelectFrom<INItemClass>
				.Where<INItemClass.itemClassCD.IsEqual<@P.AsString>>
				.View.Select(this, local.ItemClass.Value).FirstOrDefault()?.GetItem<INItemClass>().Descr;
			external.Vendor = (local.VendorDetails?.FirstOrDefault(v => v.Default?.Value == true) ?? local.VendorDetails?.FirstOrDefault())?.VendorName?.Value;
			external.Options = [ProductOptionGQL.Default];

			decimal? price = local.CurySpecificPrice.Value;
			decimal? msrp = local.CurySpecificMSRP?.Value != null && local.CurySpecificMSRP?.Value > local.CurySpecificPrice.Value ? local.CurySpecificMSRP?.Value : 0;
			string salesUnit = string.IsNullOrEmpty(local.SalesUOM?.Value) ? local.BaseUOM.Value : local.SalesUOM.Value;
			if (local.BaseUOM.Value != salesUnit)
			{
				CalculatePrices(local.InventoryID.Value.Trim(), ref msrp, ref price);
			}
			ProductVariantGQL productVariant = new()
			{
				Id = bucket.VariantMappings.ContainsKey(local.InventoryID?.Value) ? bucket.VariantMappings[local.InventoryID?.Value] : null,
				Title = local.Description?.Value,
				Price = price,
				OriginalPrice = msrp,
				VariantMetafields = bucket.VariantMappings.ContainsKey(local.InventoryID?.Value) ? null :
					new List<MetafieldGQL>()
					{
						new()
						{
							Key = ShopifyConstants.Variant,
							Value = local.NoteID.Value.ToString(),
							Type = ShopifyConstants.ValueType_SingleString,
							Namespace = BCObjectsConstants.Namespace_Global
						}
					},
				Weight = local.DimensionWeight?.Value,
				WeightUnit = local.WeightUOM?.Value?.ToGQLUnit() ?? bucket.Shop.WeightUnit,
				Sku = this.GetProductSku(bucket.Product.Local, bucket.ExternalProduct),
				Barcode = GetBarcode(local, salesUnit.ValueField(), local.BaseUOM),
				SelectedOptions = [SelectedOptionGQL.Default]
			};

			productVariant.InventoryItem.IsRequireShipping = true;

			external.Variants.Add(productVariant);
		}

		public virtual void MapAvailability(SPStockItemEntityBucket bucket, StockItem local, ProductVariantGQL external, ProductDataGQL existingProduct)
		{
			string availability = local.Availability?.Value;

			if (availability == null || availability == BCCaptions.StoreDefault)
			{
				availability = BCItemAvailabilities.Convert(GetBindingExt<BCBindingExt>().Availability);
			}
			string notAvailable = local.NotAvailable?.Value;

			if (notAvailable == null || notAvailable == BCCaptions.StoreDefault)
			{
				notAvailable = BCItemNotAvailModes.Convert(GetBindingExt<BCBindingExt>().NotAvailMode);
			}

			if (local.ItemStatus?.Value?.IsIn(PX.Objects.IN.Messages.Active, PX.Objects.IN.Messages.NoPurchases, PX.Objects.IN.Messages.NoRequest) == true)
			{
				switch (availability)
				{
					case BCCaptions.AvailableTrack:
						external.InventoryItem.IsTracked = true;

						switch (notAvailable)
						{
							case BCCaptions.DoNothing:
							case BCCaptions.DoNotUpdate:
								external.InventoryPolicy = existingProduct?.Variants.First().InventoryPolicy ?? InventoryPolicyGQL.Continue;
								break;
							case BCCaptions.DisableItem:
								external.InventoryPolicy = InventoryPolicyGQL.Deny;
								break;
							case BCCaptions.PreOrderItem:
							case BCCaptions.ContinueSellingItem:
							case BCCaptions.EnableSellingItem:
								external.InventoryPolicy = InventoryPolicyGQL.Continue;
								break;
						}
						break;
					case BCCaptions.AvailableSkip:
					case BCCaptions.PreOrder:
					case BCCaptions.DisableItem:
						external.InventoryItem.IsTracked = false;
						external.InventoryPolicy = InventoryPolicyGQL.Deny;
						break;
					case BCCaptions.DoNotUpdate:
						ProductVariantGQL externVariant = existingProduct?.Variants?.FirstOrDefault(x => x.Id == external.Id);

						external.InventoryItem.IsTracked = externVariant?.InventoryItem?.IsTracked ?? true;
						external.InventoryPolicy = existingProduct?.Variants.First().InventoryPolicy ?? InventoryPolicyGQL.Deny;
						break;
				}
			}
			else if (local.ItemStatus?.Value?.IsIn(PX.Objects.IN.Messages.Inactive, PX.Objects.IN.Messages.NoSales, PX.Objects.IN.Messages.ToDelete) == true)
			{
				external.InventoryItem.IsTracked = false;
				external.InventoryPolicy = InventoryPolicyGQL.Deny;
			}
		}

		/// <inheritdoc/>
		protected override List<MetafieldGQL> CreateProductMetafields<TProductItem>(TProductItem local)
		{
			return
			[
				new()
				{
					Key = ShopifyCaptions.Product,
					Value = local.NoteID.Value.ToString(),
					Type = ShopifyConstants.ValueType_SingleString,
					Namespace = BCObjectsConstants.Namespace_Global
				},
				new()
				{
					Key = nameof(MetafieldKeyProductTypes),
					Value = BCCaptions.StockItem,
					Type = ShopifyConstants.ValueType_SingleString,
					Namespace = BCObjectsConstants.Namespace_Global
				}
			];
		}

		/// <inheritdoc/>
		public override object GetAttribute(SPStockItemEntityBucket bucket, string attributeID)
		{
			return GetAttribute(bucket.Product?.Local, attributeID);
		}

		/// <inheritdoc/>
		public override void AddAttributeValue(SPStockItemEntityBucket bucket, string attributeID, object attributeValue)
		{
			MappedStockItem obj = bucket.Product;
			StockItem impl = obj.Local;
			impl.Attributes = impl.Attributes ?? new List<AttributeValue>();
			AttributeValue attributeDetail = new AttributeValue();
			attributeDetail.AttributeID = new StringValue() { Value = attributeID };
			attributeDetail.Value = new StringValue() { Value = attributeValue?.ToString() };
			attributeDetail.ValueDescription = new StringValue() { Value = attributeValue.ToString() };
			impl.Attributes.Add(attributeDetail);
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPStockItemEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedStockItem obj = bucket.Product;
			ProductDataGQL product = null;
			if (obj.Extern.Categories?.Count > 0 && GetBindingExt<BCBindingShopify>()?.CombineCategoriesToTags == BCSalesCategoriesExportAttribute.SyncToProductTags)
			{
				obj.Extern.Tags = Enumerable.Concat(obj.Extern.Categories, obj.Extern.Tags ?? []);
			}
			try
			{
				product = await ProductGQLDataProvider.ProductSetAsync(obj.Extern, cancellationToken);

				if (obj.ExternID is null)
				{
					obj.Extern.Id = product.Id;
					obj.Extern.Variants.First().Id = product.Variants.First().Id;
				}
				else
				{
					var externallyStoredVariantSKUs = obj.Extern.Variants.Select(variant => variant.Sku).ToHashSet();
					var notExistedVariantIds = bucket.VariantMappings.Where(x => !externallyStoredVariantSKUs.Contains(x.Key)).Select(x => x.Value).ToList();

					if (notExistedVariantIds.Count > 0)
						await ProductGQLDataProvider.DeleteProductVariantsBulkAsync(obj.ExternID, notExistedVariantIds, cancellationToken);
				}

				ProductDataGQL updatedProduct = await ProductGQLDataProvider.UpdateProductVariantsBulkAsync(obj.Extern, cancellationToken);
				product = updatedProduct ?? product;
				await PublishUnpublishProduct(obj.Extern, cancellationToken);
			}
			catch (Exception ex)
			{
				throw new PXException(ex.Message);
			}

			DateTime productTimestamp = product.UpdatedAt ?? DateTime.Now;

			obj.AddVariantToDetails();
			obj.AddExtern(product, product.GetNumericId(), product.Title, productTimestamp.ToDate(false));

			await SaveImages(product, obj, obj.Local?.FileURLs, cancellationToken);

			UpdateStatus(obj, operation);
		}

		#endregion
	}
}
