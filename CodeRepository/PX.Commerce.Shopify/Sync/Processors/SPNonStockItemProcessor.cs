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
	/// A container for objects necessary to synchronize Shopify non stock item between local and external systems.
	/// </summary>
	public class SPNonStockItemEntityBucket : SPProductEntityBucket<MappedNonStockItem> { }

	/// <summary>
	/// Represents a restrictor for Shopify non stock item synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPNonStockItemRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc />
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region StockItems
			return base.Restrict<MappedNonStockItem>(mapped, delegate (MappedNonStockItem obj)
			{
				if (obj.Local is { TemplateItemID.Value: not null })
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogNonStockSkippedVariant, obj.Local.InventoryID?.Value ?? obj.Local.SyncID.ToString()));
				}

				if (obj.Local is { ExportToExternal.Value: false })
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogItemNoExport, obj.Local.InventoryID?.Value ?? obj.Local.SyncID.ToString()));
				}

				BCBindingExt bindingExt = processor.GetBindingExt<BCBindingExt>();
				if (bindingExt.GiftCertificateItemID != null && obj.Local?.InventoryID?.Value != null)
				{
					PX.Objects.IN.InventoryItem giftCertificate = bindingExt.GiftCertificateItemID != null ? PX.Objects.IN.InventoryItem.PK.Find((PXGraph)processor, bindingExt.GiftCertificateItemID) : null;
					if (giftCertificate != null && obj.Local.InventoryID?.Value.Trim() == giftCertificate.InventoryCD?.Trim())
					{
						return new FilterResult(FilterStatus.Invalid,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogNonStockSkippedGift, obj.Local.InventoryID?.Value ?? obj.Local.SyncID.ToString()));
					}
				}

				if (bindingExt.RefundAmountItemID != null && obj.Local?.InventoryID?.Value != null)
				{
					PX.Objects.IN.InventoryItem refundItem = bindingExt.RefundAmountItemID != null ? PX.Objects.IN.InventoryItem.PK.Find((PXGraph)processor, bindingExt.RefundAmountItemID) : null;
					if (refundItem != null && obj.Local.InventoryID.Value.Trim() == refundItem.InventoryCD?.Trim())
					{
						return new FilterResult(FilterStatus.Invalid,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogNonStockSkippedRefund, obj.Local.InventoryID.Value ?? obj.Local.SyncID.ToString()));
					}
				}
				return null;
			});

			#endregion
		}

		/// <inheritdoc />
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict<MappedNonStockItem>(mapped, delegate (MappedNonStockItem obj)
			{
				ProductDataGQL external = obj.Extern;
				if (external.IsTemplateItem)
				{
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogProductItemImportSkippedTemplateItem, external.Title));
				}

				if (external.Variants.Any(v => v.RequiresShipping == true))
				{
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogNonStockImportSkippedStockItem, external.Title));
				}

				if (mode != FilterMode.Merge && external.Status.IsIn([ProductStatusGQL.Archived, ProductStatusGQL.Unlisted]))
				{
					return new FilterResult(FilterStatus.Filtered, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.PIInvalidProductStatus, external.Status));
				}

				if (obj.Local != null && obj.OriginalStatus != null
					&& obj.Local.NoteID?.Value == obj.OriginalStatus.LocalID
					&& obj.OriginalStatus.ExternID != external.GetNumericId())
				{
					var sku = obj.Extern.Variants.FirstOrDefault()?.Sku;
					var localInventoryCD = obj.Local;
					return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.PICannotImportBecauseOfDuplicateSku, external.GetNumericId(), sku, localInventoryCD));
				}

				return null;
			});
		}
	}

	/// <summary>
	/// Processes non stock item in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.NonStockItem, BCCaptions.NonStockItem, 40,
		IsInternal = false,
		Direction = SyncDirection.Bidirect,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		PrimaryGraph = typeof(PX.Objects.IN.NonStockItemMaint),
		ExternTypes = new Type[] { typeof(ProductDataGQL) },
		LocalTypes = new Type[] { typeof(NonStockItem) },
		AcumaticaPrimaryType = typeof(PX.Objects.IN.InventoryItem),
		AcumaticaPrimarySelect = typeof(Search<PX.Objects.IN.InventoryItem.inventoryCD, Where<PX.Objects.IN.InventoryItem.stkItem, Equal<False>>>),
		URL = "products/{0}",
		Requires = new string[] { }
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.ProductVideo, EntityName = BCCaptions.ProductVideo, AcumaticaType = typeof(BCInventoryFileUrls))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.RelatedItem, EntityName = BCCaptions.RelatedItem, AcumaticaType = typeof(PX.Objects.IN.InventoryItem))]
	[BCProcessorRealtime(PushSupported = true, HookSupported = false,
		PushSources = new String[] { "BC-PUSH-NonStocks" },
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
	public class SPNonStockItemProcessor : SPProductProcessor<SPNonStockItemProcessor, SPNonStockItemEntityBucket, MappedNonStockItem, ProductDataGQL, NonStockItem>
	{
		private IAvailabilityProvider _availabilityProvider;

		#region Constructor
		/// <inheritdoc />
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			_availabilityProvider = this.AvailabilityProviderFactory.CreateInstance<NonStockItemAvailabilityProvider>();
		}
		#endregion

		#region Common
		/// <inheritdoc />
		public override async Task<MappedNonStockItem> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			NonStockItem impl = cbapi.GetByID(localID,
				new NonStockItem()
				{
					ReturnBehavior = ReturnBehavior.OnlySpecified,
					Attributes = new List<AttributeValue>() { new AttributeValue() },
					Categories = new List<CategoryStockItem>() { new CategoryStockItem() },
					CrossReferences = new List<InventoryItemCrossReference>() { new InventoryItemCrossReference() },
					VendorDetails = new List<ProductItemVendorDetail>() { new ProductItemVendorDetail() },
					FileUrls = new List<InventoryFileUrls>() { new InventoryFileUrls() },
				});
			if (impl == null) return null;

			MappedNonStockItem obj = new MappedNonStockItem(impl, impl.SyncID, impl.SyncTime);

			return obj;
		}

		/// <inheritdoc />
		public override async Task<MappedNonStockItem> PullEntity(String externID, String externalInfo, CancellationToken cancellationToken = default)
		{
			ProductDataGQL data = await ProductGQLDataProvider.GetProductByIdAsync(externID);
			if (data == null) return null;

			MappedNonStockItem obj = new MappedNonStockItem(data, data.GetNumericId(), data.Title, data.UpdatedAt.ToDate(false));

			return obj;
		}

		/// <summary>
		/// Initialize a new object of the entity to be used to Fetch bucket
		/// </summary>
		/// <returns>The initialized entity</returns>
		protected override NonStockItem CreateEntityForFetch()
		{
			NonStockItem entity = new NonStockItem
			{
				InventoryID = new StringReturn(),
				TemplateItemID = new StringReturn(),
				Categories = new List<CategoryStockItem>() { new CategoryStockItem() { CategoryID = new IntReturn() } },
				ExportToExternal = new BooleanReturn()
			};

			return entity;
		}

		/// <summary>
		/// Initialize a new object of the entity to be used to Get bucket
		/// </summary>
		/// <returns>The initialized entity</returns>
		protected override NonStockItem CreateEntityForGet()
		{
			NonStockItem entity = new NonStockItem();

			entity.ReturnBehavior = ReturnBehavior.OnlySpecified;
			entity.Attributes = new List<AttributeValue>() { new AttributeValue() };
			entity.Categories = new List<CategoryStockItem>() { new CategoryStockItem() };
			entity.CrossReferences = new List<InventoryItemCrossReference>() { new InventoryItemCrossReference() };
			entity.VendorDetails = new List<ProductItemVendorDetail>() { new ProductItemVendorDetail() };
			entity.FileUrls = new List<InventoryFileUrls>() { new InventoryFileUrls() };

			return entity;
		}

		/// <summary>
		/// Creates a mapped entity for the passed entity
		/// </summary>
		/// <param name="entity">The entity to create the mapped entity from</param>
		/// <param name="syncId">The sync id of the entity</param>
		/// <param name="syncTime">The timestamp of the last modification</param>
		/// <returns>The mapped entity</returns>
		protected override MappedNonStockItem CreateMappedEntity(NonStockItem entity, Guid? syncId, DateTime? syncTime)
		{
			return new MappedNonStockItem(entity, entity.SyncID, entity.SyncTime);
		}

		#endregion

		#region Import
		/// <inheritdoc/>
		protected override bool FetchSimpleProducts => true;

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedNonStockItem>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			string uniqueStr = ((ProductDataGQL)entity)?.Variants?.FirstOrDefault()?.Sku;

			if (string.IsNullOrEmpty(uniqueStr))
				return null;

			var products = ProductImportService.FindSimilarProductForSku<NonStockItem>(uniqueStr);
			if (products == null || !products.Any())
				return null;

			return new PullSimilarResult<MappedNonStockItem>
			{
				UniqueField = uniqueStr,
				Entities = products.Select(item => new MappedNonStockItem((NonStockItem)item, item.Id, item.LastModifiedDateTime.Value)).ToList()
			};
		}

		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			IGQLFilter filter = GetFetchBucketImportFilter(minDateTime, maxDateTime);
			BCEntity entity = GetEntity(Operation.EntityType);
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
				if (data.IsTemplateItem || data.Variants.Any(v => v.RequiresShipping == true))
					continue;

				SPNonStockItemEntityBucket bucket = CreateBucket();

				IMappedEntity obj = bucket.Product = new MappedNonStockItem(data, data.GetNumericId(), data.Title, data.UpdatedAt.ToDate());

				if (entity.EntityType != obj.EntityType)
					entity = GetEntity(obj.EntityType);

				EntityStatus status = EnsureStatus(obj, SyncDirection.Import);
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPNonStockItemEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			ProductDataGQL data = await ProductGQLDataProvider.GetProductByIdAsync(syncstatus.ExternID, includeMetafields: true, cancellationToken);

			if (data == null)
				return EntityStatus.None;

			this.FillVariantMappings(bucket, data);

			var externalId = data?.GetNumericId() ?? syncstatus.ExternID;
			MappedNonStockItem obj = bucket.Product = bucket.Product.Set(data, externalId, data?.Title, data?.UpdatedAt.ToDate(false));
			EntityStatus status = EnsureStatus(obj, SyncDirection.Import);

			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPNonStockItemEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			ProductDataGQL external = bucket.Product.Extern;
			if (external == null && bucket.Product.Local != null)
				return;

			MappedNonStockItem existingMapped = existing as MappedNonStockItem;
			NonStockItem existingData = existingMapped?.Local;
			
			ProductVariantGQL variant = external.Variants.FirstOrDefault();

			if (variant is null)
			{
				throw new PXInvalidOperationException(BCMessages.PIProductHasNoVariant, external.GetNumericId());
			}

			Objects.BCBindingExt bindingExt = GetBindingExt<Objects.BCBindingExt>();
			NonStockItem local = MapProductImport<NonStockItem>(external, variant, existingData, bindingExt.NonStockItemClassID);

			if (existingData == null)
			{
				local.Availability = _availabilityProvider.GetAvailability(variant.InventoryItem.IsTracked);
			}

			local.RequireShipment = new BooleanValue() { Value = false };

			GetHelper<SPHelper>().AddExternalSku(existingData, local, variant.Sku);
			GetHelper<SPHelper>().AddBarCode(existingData, local, variant.Barcode);

			bucket.Product.Local = local;
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPNonStockItemEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			NonStockItem local = bucket.Product.Local;
			MappedNonStockItem obj = bucket.Product;
			var external = bucket.Product.Extern;

			//Save the item
			local = cbapi.Put(local, bucket.Product.LocalID);
			bucket.Product.AddLocal(local, local.SyncID, local.SyncTime);
			obj.AddVariantToDetails();

			UpdateStatus(bucket.Product, operation);
		}
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedNonStockItem>> PullSimilar(ILocalEntity entity, CancellationToken cancellationToken = default)
		{
			var uniqueStr = ((NonStockItem)entity)?.InventoryID?.Value;
			IEnumerable<MappedNonStockItem> mappedNonStockItems = [];
			if (!string.IsNullOrWhiteSpace(uniqueStr))
			{
				ProductVariantsQueryFilter filterBySku = new()
				{
					Sku = FilterArgument<string>.New(uniqueStr)
				};
				IEnumerable<ProductVariantGQL> existingVariants = await ProductGQLDataProvider.GetProductVariantsAsync(filterBySku, cancellationToken);

				mappedNonStockItems = existingVariants
					.Select(variant => variant.Product)
					.Select(product => new MappedNonStockItem(product, product.GetNumericId(), product.Title, product.UpdatedAt.ToDate(false)));
			}

			return new PullSimilarResult<MappedNonStockItem>() { UniqueField = uniqueStr, Entities = mappedNonStockItems };
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPNonStockItemEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			NonStockItem local = bucket.Product.Local;
			List<MetafieldGQL> externalMetafields = bucket.Product.Extern?.Metafields?.ToList() ?? [];
			ProductDataGQL external = bucket.Product.Extern = new ProductDataGQL();

			MappedNonStockItem existingMapped = existing as MappedNonStockItem;
			ProductDataGQL existingData = existingMapped?.Extern;

			MapInventoryItem(bucket, local, external, existingData);

			ProductVariantGQL productVariant = external.Variants.First();

			MapAvailability(bucket, local, productVariant, existingData);
			MapTaxability(local, productVariant);
			MapMetadata(bucket, local, external, externalMetafields);

			string visibility = local?.Visibility?.Value;
			if (visibility == null || visibility == BCCaptions.StoreDefault) visibility = BCItemVisibility.Convert(GetBindingExt<BCBindingExt>().Visibility);

			SetProductStatus(external, local.ItemStatus?.Value, local.Availability?.Value, visibility);
		}

		public virtual void MapInventoryItem(SPNonStockItemEntityBucket bucket, NonStockItem local, ProductDataGQL external, ProductDataGQL existingData)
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
			string salesUnit = string.IsNullOrEmpty(local.SalesUnit?.Value) ? local.BaseUnit.Value : local.SalesUnit.Value;
			if (local.BaseUnit.Value != salesUnit)
			{
				CalculatePrices(local.InventoryID.Value.Trim(), ref msrp, ref price);
			}

			var productVariant = new ProductVariantGQL()
			{
			Id = bucket.VariantMappings.ContainsKey(local.InventoryID?.Value) ? bucket.VariantMappings[local.InventoryID?.Value] : null,
				Title = local.Description?.Value,
				Price = price,
				OriginalPrice = msrp,
				Weight = local.DimensionWeight?.Value == decimal.Zero ? null : local.DimensionWeight?.Value,
				WeightUnit = local.WeightUOM?.Value?.ToGQLUnit(),
				VariantMetafields = bucket.VariantMappings.ContainsKey(local.InventoryID?.Value) ? null :
								new List<MetafieldGQL>() { new MetafieldGQL() { Key = ShopifyConstants.Variant, Value = local.Id.Value.ToString(), Type = ShopifyConstants.ValueType_SingleString, Namespace = BCObjectsConstants.Namespace_Global } }
			};

			productVariant.Sku = this.GetProductSku(bucket.Product.Local, bucket.ExternalProduct);
			productVariant.Barcode = GetBarcode(local, salesUnit.ValueField(), local.BaseUnit);
			productVariant.SelectedOptions = [SelectedOptionGQL.Default];

			external.Variants.Add(productVariant);
		}

		public virtual void MapAvailability(SPNonStockItemEntityBucket bucket, NonStockItem local, ProductVariantGQL productVariant, ProductDataGQL existing)
		{
			ProductVariantGQL externVariant = existing?.Variants?.FirstOrDefault(x => x.Id == productVariant.Id);

			productVariant.InventoryItem.IsTracked = externVariant?.InventoryItem?.IsTracked ?? true;
			productVariant.InventoryPolicy = bucket.Product.IsNew ? InventoryPolicyGQL.Continue : existing?.Variants.FirstOrDefault()?.InventoryPolicy;
			productVariant.RequiresShipping = local.RequireShipment.Value ?? false;
		}

		/// <inheritdoc/>
		protected override List<MetafieldGQL> CreateProductMetafields<TProductItem>(TProductItem local)
		{
			return
			[
				new()
				{
					Key = ShopifyCaptions.Product,
					Value = local.Id.Value.ToString(),
					Type = ShopifyConstants.ValueType_SingleString,
					Namespace = BCObjectsConstants.Namespace_Global
				},
				new()
				{
					Key = nameof(MetafieldKeyProductTypes),
					Value = BCCaptions.NonStockItem,
					Type = ShopifyConstants.ValueType_SingleString,
					Namespace = BCObjectsConstants.Namespace_Global
				}
			];
		}

		/// <inheritdoc/>
		public override object GetAttribute(SPNonStockItemEntityBucket bucket, string attributeID)
		{
			return GetAttribute(bucket.Product?.Local, attributeID);
		}

		/// <inheritdoc/>
		public override void AddAttributeValue(SPNonStockItemEntityBucket bucket, string attributeID, object attributeValue)
		{
			MappedNonStockItem obj = bucket.Product;
			NonStockItem impl = obj.Local;
			impl.Attributes = impl.Attributes ?? new List<AttributeValue>();
			AttributeValue attribute = new AttributeValue();
			attribute.AttributeID = new StringValue() { Value = attributeID };
			attribute.Value = new StringValue() { Value = attributeValue?.ToString() };
			attribute.ValueDescription = new StringValue() { Value = attributeValue?.ToString() };
			impl.Attributes.Add(attribute);
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPNonStockItemEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedNonStockItem obj = bucket.Product;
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

					if (notExistedVariantIds.Any())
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

			obj.AddExtern(product, product.GetNumericId(), product.Title, productTimestamp.ToDate(false));
			obj.AddVariantToDetails();

			await SaveImages(product, obj, obj.Local?.FileUrls, cancellationToken);

			UpdateStatus(obj, operation);
		}
		#endregion
	}
}
