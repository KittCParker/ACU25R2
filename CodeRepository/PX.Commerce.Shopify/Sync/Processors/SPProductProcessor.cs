using AutoMapper;
using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.Sync.Processors.Utility;
using PX.Commerce.Shopify.Utilities;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.Common.Extensions;
using PX.Objects.CR;
using PX.Objects.GL;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify product between local and external systems.
	/// </summary>
	/// <typeparam name="TPrimaryMapped">The primary mapped entity type representing the product.</typeparam>
	public class SPProductEntityBucket<TPrimaryMapped> : EntityBucketBase, IEntityBucket
		where TPrimaryMapped : IMappedEntity
	{
		public IMappedEntity Primary => Product;
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };
		public TPrimaryMapped Product;
		public Dictionary<string, string> VariantMappings = new Dictionary<string, string>();

		/// <summary>
		/// Gets or sets the external product data.
		/// </summary>
		public ProductDataGQL ExternalProduct { get; set; }

		/// <summary>
		/// Gets or sets the shop data.
		/// </summary>
		public ShopGQL Shop { get; set; }
	}

	/// <summary>
	/// Base class for processing product in the Shopify connector.
	/// </summary>
	/// <typeparam name="TGraph">The graph type used for processing.</typeparam>
	/// <typeparam name="TEntityBucket">The entity bucket type containing product synchronization data.</typeparam>
	/// <typeparam name="TPrimaryMapped">The primary mapped entity type representing the product.</typeparam>
	/// <typeparam name="TExternType">The external product entity type from BigCommerce.</typeparam>
	/// <typeparam name="TLocalType">The local product entity type in Acumatica.</typeparam>
	public abstract class SPProductProcessor<TGraph, TEntityBucket, TPrimaryMapped, TExternType, TLocalType> :
		ProductProcessorBase<TGraph, TEntityBucket, TPrimaryMapped, TExternType, TLocalType>
		where TGraph : PXGraph
		where TEntityBucket : SPProductEntityBucket<TPrimaryMapped>, new()
		where TPrimaryMapped : class, IMappedEntityLocal<TLocalType>, new()
		where TExternType : BCAPIEntity, IExternEntity, new()
		where TLocalType : ProductItem, ILocalEntity, new()
	{
		protected IEnumerable<ProductVariantGQL> ExternProductVariantData = new List<ProductVariantGQL>();
		protected Dictionary<int, string> SalesCategories;
		protected IMetafieldsGQLDataProvider metafieldDataGQLProvider;
		private ISPMetafieldsMappingService metafieldsMappingService;

		/// <summary>
		/// Gets or sets the GQL product data provider.
		/// </summary>
		protected IProductGQLDataProvider ProductGQLDataProvider { get; set; }

		/// <summary>
		/// Gets or sets the GQL media data provider.
		/// </summary>
		protected IProductMediaDataProvider MediaGQLDataProvider { get; set; }

		/// <summary>
		/// Gets or sets the GQL price list data provider.
		/// </summary>
		protected IPriceListDataGQLProvider PriceListDataGQLProvider { get; set; }

		/// <summary>
		/// Gets or sets the GQL shop data provider.
		/// </summary>
		protected IShopGQLDataProvider ShopGQLDataProvider { get; set; }

		/// <summary>
		/// Gets or sets the product import service.
		/// </summary>
		public ProductImportService ProductImportService { get; set; }

		/// <inheritdoc/>
		protected override bool UseAutoMapper => true;

		/// <inheritdoc/>
		protected override void AddAutoMapperMappings(IMapperConfigurationExpression config)
		{
			config.AddProfile<ProductProfile>();
		}

		#region Factories
		/// <summary>
		/// Gets or sets the GQL media data provider factory.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IProductMediaDataProvider> MediaGQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets the GQL price list data provider factory.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IPriceListDataGQLProvider> PriceListGQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets the GQL shop data provider factory.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IShopGQLDataProvider> ShopGQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets the GQL metafield data provider factory.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLDataProviderFactory<MetaFieldsGQLDataProvider> MetafieldGQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets the GQL client factory.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		/// <summary>
		/// Gets or sets the GQL metafields mapping service factory.
		/// </summary>
		[InjectDependency]
		protected ISPMetafieldsMappingServiceFactory MetafieldsMappingServiceFactory { get; set; }

		/// <summary>
		/// Gets or sets the GQL product data provider factory.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLDataProviderFactory<IProductGQLDataProvider> ProductGraphQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets ot sets the product item availability provider factory.
		/// </summary>
		[InjectDependency]
		protected IAvailabilityProviderFactory AvailabilityProviderFactory { get; set; }
		#endregion

		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			var graphQLClient = ShopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());
			metafieldDataGQLProvider = MetafieldGQLDataProviderFactory.GetProvider(graphQLClient, this.Mapper);
			metafieldsMappingService = MetafieldsMappingServiceFactory.GetInstance(metafieldDataGQLProvider);
			ProductGQLDataProvider = ProductGraphQLDataProviderFactory.GetProvider(graphQLClient, this.Mapper);
			MediaGQLDataProvider = MediaGQLDataProviderFactory(graphQLClient, this.Mapper);
			PriceListDataGQLProvider = PriceListGQLDataProviderFactory(graphQLClient, this.Mapper);
			ShopGQLDataProvider = ShopGQLDataProviderFactory(graphQLClient, this.Mapper);
			SalesCategories = new Dictionary<int, string>();

			ProductImportService = GetHelper<CommerceHelper>().GetExtension<ProductImportService>();
		}

		#region Common
		/// <summary>
		/// Initialize a new object of the entity to be used to Get bucket
		/// </summary>
		/// <returns>The initialized entity</returns>
		protected abstract TLocalType CreateEntityForGet();

		/// <summary>
		/// Gets a value that defines if simple products (non-template items) should be fetched during prepare.
		/// </summary>
		protected abstract bool FetchSimpleProducts { get; }

		/// <inheritdoc/>
		protected override async Task DeleteImageFromExternalSystem(string parentId, IEnumerable<string> imageIds, CancellationToken cancellationToken)
		{
			if (imageIds is null || !imageIds.Any())
				return;

			try
			{
				await MediaGQLDataProvider.DeleteProductMediaAsync(parentId, imageIds);
			}
			catch (Exception ex)
			{
				throw new PXException(ex, ShopifyMessages.ErrorDuringImageDeletionExceptionMessage, ex.Message);
			}
		}

		/// <summary>
		/// Calculates the Default Price and MSRP (Manufacturer's Suggested Retail Price) 
		/// when the base unit of measure (UOM) and sales unit of measure (UOM) differ.
		/// This ensures that the prices are appropriately adjusted for the specified UOMs.
		/// </summary>
		/// <param name="inventoryCD">The unique identifier for the inventory item.</param>
		/// <param name="msrp">The Manufacturer's Suggested Retail Price to be calculated or updated.</param>
		/// <param name="defaultPrice">The default sales price to be calculated or updated.</param>
		public virtual void CalculatePrices(string inventoryCD, ref decimal? msrp, ref decimal? defaultPrice)
		{
			INUnit unit = null;
			var price = GetDefaultPrice(inventoryCD);
			if (price == null)
			{
				//convert based on converion rate
				unit = GetUnit(inventoryCD);
				defaultPrice = INUnitAttribute.ConvertValue(defaultPrice.Value, unit, INPrecision.UNITCOST);
			}
			else
			{
				defaultPrice = price;
			}

			if (msrp > 0)
			{
				if (unit == null)
				{
					unit = GetUnit(inventoryCD);
				}
				msrp = INUnitAttribute.ConvertValue(msrp.Value, unit, INPrecision.UNITCOST);
			}
		}

		public virtual INUnit GetUnit(string inventoryCD)
		{
			return PXSelectJoin<INUnit, InnerJoin<InventoryItem, On<INUnit.inventoryID, Equal<InventoryItem.inventoryID>
							   , And<INUnit.fromUnit, Equal<InventoryItem.salesUnit>>>>,
								   Where<INUnit.unitType, Equal<INUnitType.inventoryItem>,
									   And<InventoryItem.inventoryCD, Equal<Required<InventoryItem.inventoryCD>>>>>.Select(this, inventoryCD);
		}

		/// <summary>
		/// Retrieves the sales price for an inventory item from the Sales Prices form based on the following criteria:
		/// 1. The price base type is set to "Base Price".
		/// 2. The price is currently effective and has not expired.
		/// 3. The associated warehouse is null (i.e., no specific warehouse is assigned).
		/// 4. The price unit of measure (UOM) matches the inventory's sales conversion unit.
		/// 5. For multi-currency environments, the price's currency matches the store's base currency.
		/// </summary>
		/// <param name="inventoryCd">The unique, user-friendly identifier for the inventory item.</param>
		/// <returns>The determined sales price as a decimal, or null if no price matches the criteria.</returns>
		public virtual decimal? GetDefaultPrice(string inventoryCd)
		{
			decimal? price = null;
			var baseCurrency = Branch.PK.Find(this, GetBinding().BranchID)?.BaseCuryID.ValueField();
			var storeDefaultCurrency = GetBindingExt<Objects.BCBindingExt>().DefaultStoreCurrency;
			foreach (PXResult<ARSalesPrice, InventoryItem, INSite> item in PXSelectJoin<PX.Objects.AR.ARSalesPrice,
				InnerJoin<InventoryItem, On<InventoryItem.inventoryID, Equal<ARSalesPrice.inventoryID>, And<ARSalesPrice.uOM, Equal<InventoryItem.salesUnit>>>,
				LeftJoin<INSite, On<INSite.siteID, Equal<ARSalesPrice.siteID>>>>,
				Where<ARSalesPrice.priceType, Equal<PriceTypes.basePrice>,
				And<InventoryItem.inventoryCD, Equal<Required<InventoryItem.inventoryCD>>>>>.Select(this, inventoryCd))
			{
				ARSalesPrice salesPrice = (ARSalesPrice)item;
				InventoryItem inventoryItem = (InventoryItem)item;
				INSite warehouse = (INSite)item;
				if (salesPrice != null && (salesPrice.CuryID ?? baseCurrency?.Value) == storeDefaultCurrency && salesPrice.TaxCalcMode != PX.Objects.TX.TaxCalculationMode.Gross)
				{
					if ((salesPrice.BreakQty ?? 1) > 1 || warehouse?.SiteCD != null ||
					(salesPrice.ExpirationDate != null && ((DateTime)salesPrice.ExpirationDate.Value).Date < PX.Common.PXTimeZoneInfo.Now.Date) ||
					(salesPrice.EffectiveDate != null && ((DateTime)salesPrice.EffectiveDate.Value).Date > PX.Common.PXTimeZoneInfo.Now.Date))
					{
						continue;
					}

					if (salesPrice.BreakQty == null || salesPrice.BreakQty == 1)//if brk qty is 1 use it
					{
						return salesPrice.SalesPrice;
					}

					price = salesPrice.SalesPrice; //if brk qty is 0 then  check if brkqty 1 is present if not then use 0
				}
			}
			return price;
		}

		private Dictionary<string, MediaMetaData> GetStoredImageMetafieldData(ProductDataGQL externalProduct)
		{
			Dictionary<string, MediaMetaData> metafieldDataByUrl = [];
			foreach (MediaGQL mediaImage in externalProduct.Medias)
			{
				foreach (MetafieldGQL metafield in mediaImage.Metafields)
				{
					if (!string.Equals(metafield.Key, ShopifyConstants.ProductImage, StringComparison.OrdinalIgnoreCase))
						continue;

					metafieldDataByUrl[metafield.Value] = new MediaMetaData(metafield.Value, mediaImage.GetNumericId());
				}
			}

			return metafieldDataByUrl;
		}

		/// <summary>
		/// Saves the specified <paramref name="urls"/> as images for the specified <paramref name="externalProduct"/>.
		/// </summary>
		/// <param name="externalProduct">The already stored and updated product.</param>
		/// <param name="mappedEntity">The mapped entity.</param>
		/// <param name="urls">The list of URLs with image data.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		public virtual async Task SaveImages(ProductDataGQL externalProduct, IMappedEntity mappedEntity, List<InventoryFileUrls> urls, CancellationToken cancellationToken = default)
		{
			//
			// We have to re-request the medias information to have all the metafields.
			//
			externalProduct.Medias = await ProductGQLDataProvider.GetProductMediaImages(externalProduct.Id, cancellationToken);

			var fileURLs = urls?.Where(x => x.FileType?.Value == BCCaptions.Image && !string.IsNullOrEmpty(x.FileURL?.Value))?.ToList();

			await SyncDeletedMediaUrls(mappedEntity, fileURLs, cancellationToken);

			mappedEntity.ClearDetails(BCEntitiesAttribute.ProductImage);

			if (fileURLs == null || fileURLs.Count == 0)
				return;

			try
			{
				Dictionary<string, MediaMetaData> externalMediaMetaDatas = GetStoredImageMetafieldData(externalProduct);

				foreach (InventoryFileUrls inventoryFileUrl in fileURLs)
				{
					cancellationToken.ThrowIfCancellationRequested();

					MediaMetaData metafieldToCreate = null;

					if (externalMediaMetaDatas.TryGetValue(inventoryFileUrl.FileURL.Value, out MediaMetaData externalMediaMetaData))
						metafieldToCreate = externalMediaMetaData;

					if (externalMediaMetaData is not null)
					{
						if (mappedEntity.Details?.Any(x => x.EntityType == BCEntitiesAttribute.ProductImage && x.LocalID == inventoryFileUrl.NoteID?.Value) == false)
						{
							mappedEntity.AddDetail(BCEntitiesAttribute.ProductImage, inventoryFileUrl.NoteID.Value, externalMediaMetaData.MediaGQLIdNumber);
						}
						continue;
					};
					MediaGQL productImageData = new()
					{
						MediaContentType = MediaContentTypeGQL.Image,
						Image = new ImageGQL
						{
							Url = Uri.EscapeUriString(System.Web.HttpUtility.UrlDecode(inventoryFileUrl.FileURL.Value))
						}
					};

					IEnumerable<MediaGQL> addedMedia = await MediaGQLDataProvider.CreateProductMediaAsync(productImageData, externalProduct.Id, cancellationToken);

					metafieldToCreate = new MediaMetaData(inventoryFileUrl.FileURL.Value, addedMedia.First().GetNumericId());

					if ((mappedEntity.Details?.Any(x => x.EntityType == BCEntitiesAttribute.ProductImage && x.LocalID == inventoryFileUrl.NoteID?.Value)) == false)
						mappedEntity.AddDetail(BCEntitiesAttribute.ProductImage, inventoryFileUrl.NoteID.Value, metafieldToCreate.MediaGQLIdNumber);

					MetafieldGQL metafield = new()
					{
						Key = ShopifyConstants.ProductImage,
						Value = metafieldToCreate.MediaFileInternalUrl,
						Type = MetafieldTypeGQL.Url,
						Namespace = BCObjectsConstants.Namespace_Global,
						OwnerId = addedMedia.First().Id
					};

					await metafieldDataGQLProvider.SetMetafieldsAsync([metafield], cancellationToken);
				}
			}
			catch (Exception ex)
			{
				// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod Justification: The error message is from external platform
				// Acuminator disable once PX1051 NonLocalizableString Justification: The error message is from external platform
				throw new PXException(ex.Message);
			}
		}

		public virtual void SetProductStatus(ProductDataGQL data, string status, string availability, string visibility)
		{
			if (availability == BCCaptions.DoNotUpdate)
				return;

			if (status.Equals(PX.Objects.IN.Messages.Inactive) || status.Equals(PX.Objects.IN.Messages.NoSales) || status.Equals(PX.Objects.IN.Messages.ToDelete))
			{
				data.Status = ProductStatusGQL.Draft;
			}
			else
			{
				data.Status = ProductStatusGQL.Active;
				if (visibility == BCCaptions.Invisible || availability == BCCaptions.Disabled)
					data.Published = false;
				else
					data.Published = true;
			}
		}

		/// <inheritdoc/>
		public override List<(string fieldName, string fieldValue)> GetExternCustomFieldList(BCEntity entity, ExternCustomFieldInfo customFieldInfo)
		{
			List<(string fieldName, string fieldValue)> fieldsList = new List<(string fieldName, string fieldValue)>() { (BCConstants.MetafieldFormat, BCConstants.MetafieldFormat) };

			return fieldsList;
		}

		/// <inheritdoc/>
		public override void ValidateExternCustomField(BCEntity entity, ExternCustomFieldInfo customFieldInfo, string sourceObject, string sourceField, string targetObject, string targetField, EntityOperationType direction)
		{
			//Validate the field format
			if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
			{
				var fieldStrGroup = direction == EntityOperationType.ImportMapping ? sourceField.Split('.') : targetField.Split('.');
				if (fieldStrGroup.Length == 2)
				{
					var keyFieldName = fieldStrGroup[0].Replace("[", "").Replace("]", "").Replace(" ", "");
					if (!string.IsNullOrWhiteSpace(keyFieldName) && string.Equals(keyFieldName, BCConstants.MetafieldFormat, StringComparison.OrdinalIgnoreCase) == false)
						return;
				}
				throw new PXException(BCMessages.InvalidFilter, "Target", BCConstants.MetafieldFormat);
			}
		}

		/// <inheritdoc/>
		public override object GetExternCustomFieldValue(TEntityBucket entity, ExternCustomFieldInfo customFieldInfo, object sourceData, string sourceObject, string sourceField, out string displayName)
		{
			displayName = null;
			if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
			{
				if (string.IsNullOrWhiteSpace(sourceField))
				{
					return new List<object>() { sourceData };
				}

				var formattedSourceObject = sourceObject.Replace(" -> ", ".").Split('.').LastOrDefault();
				var sourceinfo = sourceField.Split('.');
				var metafields = GetPropertyValue(sourceData, formattedSourceObject, out displayName);
				if (metafields is not null && (metafields.GetType().IsGenericType && (metafields.GetType().GetGenericTypeDefinition() == typeof(List<>) || metafields.GetType().GetGenericTypeDefinition() == typeof(IList<>))))
				{
					var metafieldsList = (System.Collections.IList)metafields;
					if (sourceinfo.Length == 2)
					{
						var nameSpaceField = sourceinfo[0].Replace("[", "").Replace("]", "")?.Trim();
						var keyField = sourceinfo[1].Replace("[", "").Replace("]", "")?.Trim();
						foreach (object metaItem in metafieldsList)
						{
							if (metaItem is MetafieldGQL metaField)
							{
								if (metaField != null && string.Equals(metaField.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(metaField.Key, keyField, StringComparison.OrdinalIgnoreCase))
								{
									return metaField.Value;
								}
							}
						}
					}
				}
			}
			else if (customFieldInfo.Identifier == BCAPICaptions.Matrix)
			{
				if (string.IsNullOrWhiteSpace(sourceField))
				{
					return ((TemplateItems)sourceData)?.Matrix ?? new List<ProductItem>();
				}

				var result = GetPropertyValue(sourceData, sourceField, out displayName);
				displayName = sourceData != null && sourceData is ProductItem ? $"{BCAPICaptions.Matrix}{BCConstants.Arrow} {((ProductItem)sourceData)?.InventoryID?.Value}" : displayName;
				return result;
			}
			return null;
		}

		/// <inheritdoc/>
		public override void SetExternCustomFieldValue(TEntityBucket entity, ExternCustomFieldInfo customFieldInfo, object targetData, string targetObject, string targetField, string sourceObject, object value, IMappedEntity existing)
		{
			if (value == null)
			{
				Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, entity.Product), BCMessages.CustomFieldsWithoutValue, ((TLocalType)entity.Product.Local).InventoryID.Value, sourceObject);
				return;
			}
			else if (value == PXCache.NotSetValue)
				return;

			if (customFieldInfo.Identifier == BCConstants.MatrixItems)
			{
				SetPropertyValue(targetData, targetField, value);
				return;
			}

			if (customFieldInfo.Identifier != BCConstants.ShopifyMetaFields)
				return;

			var targetinfo = targetField?.Split('.');
			if (targetinfo.Length != 2)
				return;

			var nameSpaceField = targetinfo[0].Replace("[", "").Replace("]", "")?.Trim();
			var keyField = targetinfo[1].Replace("[", "").Replace("]", "")?.Trim();

			ProductDataGQL data = (ProductDataGQL)entity.Primary.Extern;
			ProductDataGQL existingProduct = existing?.Extern as ProductDataGQL;

			var entityType = customFieldInfo.ExternEntityType == typeof(ProductVariantGQL) ?
				ShopifyGraphQLConstants.OWNERTYPE_PRODUCTVARIANT : ShopifyGraphQLConstants.OWNERTYPE_PRODUCT;

			//Correct the metafield name - metafield names are case sensitive. But if we submit the same metafield name with different case, Shopify will raise an error
			//thus, we must check whethe the metafield exists or not and correct the name if needed
			var correctedName = metafieldsMappingService.CorrectMetafieldName(entityType, nameSpaceField, keyField, existingProduct?.Metafields);
			nameSpaceField = correctedName.Item1;
			keyField = correctedName.Item2;

			var metafieldValue = metafieldsMappingService.GetFormattedMetafieldValue(entityType, nameSpaceField, keyField, Convert.ToString(value));

			var newMetaField = new MetafieldGQL()
			{
				Namespace = nameSpaceField,
				Key = keyField,
				Value = metafieldValue.Value,
				Type = metafieldValue.GetShopifyType()
			};

			if (customFieldInfo.ExternEntityType == typeof(ProductDataGQL))
			{
				if (existingProduct?.Metafields?.Any() == true && TryFindMetafield(existingProduct.Metafields, nameSpaceField, keyField, out MetafieldGQL existedMetaField))
				{
					newMetaField.Id = existedMetaField?.Id;
					if (existedMetaField?.Type != null && !String.IsNullOrEmpty(existedMetaField.Type)) //always keep the original type of the metafield
						newMetaField.Type = existedMetaField.Type;
				}

				if (!TryFindMetafield(data.Metafields, nameSpaceField, keyField, out MetafieldGQL matchedData))
					data.Metafields.Add(newMetaField);
				else
					matchedData.Value = newMetaField.Value;

				return;
			}

			if (customFieldInfo.ExternEntityType == typeof(ProductVariantGQL))
			{
				bool anyFound = false;
				string matrixItemFormat = $"{BCAPICaptions.Matrix}{BCConstants.Arrow}";
				foreach (var variantItem in data.Variants)
				{
					bool targetIsVariantData = targetData is ProductVariantGQL;
					bool sourceObjectHasMatrixItemFormat = sourceObject.StartsWith(matrixItemFormat);
					if (sourceObjectHasMatrixItemFormat || targetIsVariantData)
					{
						if (sourceObjectHasMatrixItemFormat && string.Equals(variantItem.Sku, sourceObject.Substring(matrixItemFormat.Length)?.Trim(), StringComparison.OrdinalIgnoreCase) ||
							(targetIsVariantData && string.Equals(((ProductVariantGQL)targetData)?.Sku, variantItem.Sku, StringComparison.OrdinalIgnoreCase)))
							anyFound = true;
						else
							continue;
					}
					else
					{
						//If source object is not from Matrix item itself, all variants should have the same metafield data, but the ID should be different in each variant metafield record.
						//We should avoid to reference the same metafield object and cause both of them have the same ID value, so create the new object each time.
						newMetaField = new MetafieldGQL()
						{
							Namespace = nameSpaceField,
							Key = keyField,
							Value = metafieldValue.Value,
							Type = metafieldValue.GetShopifyType()
						};
					}
					if (existingProduct?.HasVariants == true)
					{
						var existedVariant = existingProduct.Variants.FirstOrDefault(x => string.Equals(x.Sku, variantItem.Sku, StringComparison.OrdinalIgnoreCase));
						if (existedVariant?.VariantMetafields?.Any() == true && TryFindMetafield(existingProduct.Metafields, nameSpaceField, keyField, out MetafieldGQL existedMetaField))
						{
							newMetaField.Id = existedMetaField?.Id;
						}
					}

					if (!TryFindMetafield(variantItem.VariantMetafields, nameSpaceField, keyField, out MetafieldGQL matchedData))
						variantItem.VariantMetafields.Add(newMetaField);
					else
						matchedData.Value = newMetaField.Value;

					if (anyFound)
						break;
				}
			}
		}

		protected virtual string GetBarcode(ProductItem entity, StringValue salesUnit, StringValue baseUnit)
		{
			return GetCrossReferenceValue(entity, salesUnit, PX.Objects.IN.Messages.GIN) ??
					GetCrossReferenceValue(entity, baseUnit, PX.Objects.IN.Messages.GIN) ??
					GetCrossReferenceValue(entity, null, PX.Objects.IN.Messages.GIN) ??
					GetCrossReferenceValue(entity, salesUnit, PX.Objects.IN.Messages.Barcode) ??
					GetCrossReferenceValue(entity, baseUnit, PX.Objects.IN.Messages.Barcode) ??
					GetCrossReferenceValue(entity, null, PX.Objects.IN.Messages.Barcode) ?? string.Empty;
		}

		protected virtual string GetCrossReferenceValue(ProductItem entity, StringValue UOMUnit, string AlternateTypeValue)
		{
			string result = null;

			if (!string.IsNullOrWhiteSpace(UOMUnit?.Value))
			{
				result = entity.CrossReferences?.FirstOrDefault(x => x.AlternateType?.Value == AlternateTypeValue && x.UOM?.Value == UOMUnit?.Value)?.AlternateID?.Value;
			}
			else
			{
				result = entity.CrossReferences?.FirstOrDefault(x => x.AlternateType?.Value == AlternateTypeValue)?.AlternateID?.Value;
			}

			return result;
		}

		/// <summary>
		/// Attempts to find a metafield in the specified collection that matches the given namespace and key.
		/// </summary>
		/// <param name="metafields">The collection of metafields to search.</param>
		/// <param name="nameSpace">The namespace to match (case-insensitive).</param>
		/// <param name="key">The key to match (case-insensitive).</param>
		/// <param name="foundMetafield">When this method returns, contains the matched metafield if found; otherwise, null.</param>
		/// <returns>True if a metafield with the specified namespace and key is found; otherwise, false.</returns>
		protected virtual bool TryFindMetafield(IEnumerable<MetafieldGQL> metafields, string nameSpace, string key, out MetafieldGQL foundMetafield)
		{
			foundMetafield = metafields?.FirstOrDefault(x =>
				string.Equals(x.Namespace, nameSpace, StringComparison.OrdinalIgnoreCase) &&
				string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase));

			return foundMetafield != null;
		}

		#endregion

		/// <inheritdoc/>
		public override Task RemapBucketExport(TEntityBucket entity, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			Task remapTask = base.RemapBucketExport(entity, existing, cancellationToken);

			FixVariantWeightObject(entity);

			return remapTask;
		}

		#region Export
		/// <summary>
		/// Fixes the <see cref="WeightGQL"/> to be valid for external system.
		/// </summary>
		/// <param name="bucket">The entity bucket.</param>
		/// <remarks>We should control the values from the custom mapping.</remarks>
		protected void FixVariantWeightObject(SPProductEntityBucket<TPrimaryMapped> bucket)
		{
			if (bucket?.Product?.Extern is null)
				return;

			ProductDataGQL productDataGQL = bucket.Product.Extern as ProductDataGQL;

			foreach (ProductVariantGQL productVariant in productDataGQL.Variants)
			{
				if (productVariant.Weight.HasValue && productVariant.Weight > decimal.Zero && string.IsNullOrWhiteSpace(productVariant.WeightUnit))
					productVariant.WeightUnit = bucket.Shop.WeightUnit;
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(TEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			TLocalType item = CreateEntityForGet();
			TLocalType impl = cbapi.GetByID<TLocalType>(syncstatus.LocalID, item, GetCustomFieldsForExport());

			if (impl == null)
				return EntityStatus.None;

			TPrimaryMapped obj = bucket.Product = bucket.Product.Set(impl, impl.SyncID, impl.SyncTime);
			EntityStatus status = EnsureStatus(obj, SyncDirection.Export);
			if (!bucket.VariantMappings.ContainsKey(impl.InventoryID.Value))
				bucket.VariantMappings.Add(impl.InventoryID.Value, null);
			var categories = impl.Categories;
			if (categories != null)
			{
				foreach (CategoryStockItem category in categories)
				{
					if (!SalesCategories.ContainsKey(category.CategoryID.Value.Value))
					{
						BCItemSalesCategory implCat = cbapi.Get<BCItemSalesCategory>(new BCItemSalesCategory() { CategoryID = new IntSearch() { Value = category.CategoryID.Value } });
						if (implCat == null) continue;
						if (category.CategoryID.Value != null)
						{
							SalesCategories[category.CategoryID.Value.Value] = implCat.Description.Value;
						}
					}
				}
			}

			if (!string.IsNullOrWhiteSpace(syncstatus.ExternID))
				bucket.ExternalProduct = await this.ProductGQLDataProvider.GetProductByIdAsync(syncstatus.ExternID, includeMetafields: true, cancellationToken: cancellationToken);

			bucket.Shop = await ShopGQLDataProvider.GetShop(GraphQLQueryBuilderConfig.Default, cancellationToken);

			return status;
		}

		/// <summary>
		/// Gets the product SKU basing on the specified <paramref name="local"/> locally stored data and the specified <paramref name="external"/> external data.
		/// </summary>
		/// <param name="local">The locally stored product data.</param>
		/// <param name="external">The external product data.</param>
		/// <returns>The SKU.</returns>
		protected virtual string GetProductSku(ProductItem local, ProductDataGQL external)
		{
			string externalSku = external?.Variants?.FirstOrDefault().Sku;

			return string.IsNullOrWhiteSpace(externalSku)
				? local?.InventoryID?.Value
				: externalSku;
		}

		/// <summary>
		/// Publishes/Unpublishes the specified <paramref name="product"/> to/from all channels.
		/// </summary>
		/// <param name="product">The product to be published/unpublished.</param>
		/// <param name="cancellationToken">The cancellation token.</param>
		protected virtual async Task PublishUnpublishProduct(ProductDataGQL product, CancellationToken cancellationToken)
		{
			if (product is null || string.IsNullOrWhiteSpace(product.Id))
				return;

			IEnumerable<PublicationGQL> channelToPublish = await PriceListDataGQLProvider.GetPublicationsAsync(cancellationToken: cancellationToken);

			if (channelToPublish is null || channelToPublish.IsEmpty())
				return;

			if (!product.Published.HasValue)
				return;

			if (product.Published == true)
				await ProductGQLDataProvider.PublishProductAsync(product.Id, channelToPublish, cancellationToken);
			else
				await ProductGQLDataProvider.UnpublishProductAsync(product.Id, channelToPublish, cancellationToken);
		}

		/// <summary>
		/// Sets the tax code value for the specified <paramref name="productVariant"/>.
		/// </summary>
		/// <param name="productVariant">The product variant to update.</param>
		/// <param name="product">The local product that contains the tax category to set.</param>
		[Obsolete(PX.Objects.Common.Messages.ItemIsObsoleteAndWillBeRemoved2026R2)]
		public virtual void SetTaxCode(ProductVariantGQL productVariant, ProductItem product)
		{
			productVariant.TaxCode = product.TaxCategory.Value;
		}

		private bool GetIsTaxable(ProductItem local)
		{
			if (string.IsNullOrWhiteSpace(local.TaxCategory?.Value))
				return false;

			string substitutedTaxCategory = GetHelper<SPHelper>().GetSubstituteLocalByExtern(GetBindingExt<BCBindingExt>().TaxCategorySubstitutionListID, local.TaxCategory.Value, string.Empty);

			if (string.IsNullOrWhiteSpace(substitutedTaxCategory))
				return true;

			if (!bool.TryParse(substitutedTaxCategory, out bool isTaxable))
				return true;

			return isTaxable;
		}

		/// <summary>
		/// Maps the taxable field from the specified <paramref name="local"/> to the specified <paramref name="external"/>.
		/// </summary>
		/// <param name="local">The local product.</param>
		/// <param name="external">The external product.</param>
		public virtual void MapTaxability(ProductItem local, ProductVariantGQL external)
		{
			external.Taxable = GetIsTaxable(local);
		}
		#endregion

		#region "Import"
		/// <summary>
		/// Gets the filter for the list of products to be queried during prepare.
		/// </summary>
		/// <param name="minDateTime">The from date time the prepare is being performed.</param>
		/// <param name="maxDateTime">The to date time the prepare is being performed.</param>
		/// <returns>The filter for fetching products.</returns>
		protected virtual IGQLFilter GetFetchBucketImportFilter(DateTime? minDateTime, DateTime? maxDateTime)
		{
			if (minDateTime.HasValue)
				minDateTime = minDateTime.Value.ToLocalTime().AddSeconds(-GetBindingExt<BCBindingShopify>().ApiDelaySeconds ?? 0);

			if (maxDateTime.HasValue)
				maxDateTime = maxDateTime.Value.ToLocalTime();

			DateQueryFilter dateFilter = GetHelper<SPHelper>().PrepareDateFilter(minDateTime, maxDateTime, syncOrdersFrom: null);
			ProductsQueryFilter productsQueryFilter = ProductsQueryFilter.With(dateFilter);
			productsQueryFilter.HasOnlyDefaultVariant = FilterArgument<bool>.New(FetchSimpleProducts);

			return productsQueryFilter;
		}

		/// <summary>
		/// Gets the list of the <see cref="ProductDataGQL"/> properties to be fetched for preparing for import process.
		/// </summary>
		/// <returns>The list of the <see cref="ProductDataGQL"/> properties to be fetched.</returns>
		protected IEnumerable<string> GetFetchBucketImportProductFields()
		{
			foreach (PropertyInfo propertyInfo in typeof(ProductDataGQL).GetProperties(BindingFlags.Public | BindingFlags.Instance))
			{
				CommerceDescriptionAttribute commerceDescription = propertyInfo.GetCustomAttribute<CommerceDescriptionAttribute>();

				if (commerceDescription is null
					|| commerceDescription.FilterStatus == FieldFilterStatus.Skipped)
					continue;

				yield return propertyInfo.Name;
			}
		}

		/// <inheritdoc/>
		public override async Task<bool> CheckExistingForImport(TEntityBucket bucket, BCSyncStatus status, CancellationToken cancellationToken = default)
		{
			var result = await base.CheckExistingForImport(bucket, status, cancellationToken);

			var existing = bucket.Product.Local as ProductItem;
			var external = bucket.Product.Extern as ProductDataGQL;
			var firstVariant = external.Variants.First();

			if (existing is null && this.ProductImportService.IsDuplicateInventoryCode(firstVariant.Sku))
				throw new PXException(ShopifyMessages.PIDuplicateInventoryCode, external.Title, firstVariant.Sku, this.GetBindingExt<BCBinding>().BindingName);

			return result;
		}

		/// <summary>
		/// Maps all the fields common between StockItems and Non Stock Items
		/// </summary>		
		/// <param name="external">The product from Shopify</param>
		/// <param name="variant">The first variant of the product</param>
		/// <param name="existing">The existing ERP product if it has already been synced</param>
		/// <param name="defaultItemClassId">The default class id (from the settings)</param>
		public virtual T MapProductImport<T>(ProductDataGQL external,ProductVariantGQL variant,
											 ProductItem existing, int? defaultItemClassId) where T : ProductItem, new()
		{
			var local = new T();

			//Validate that we can merge with the existing product item.
			//If we can't merge and an existing product exists with the same SKU, the method throws an exception.
			if (existing != null)
				ProductImportService.ValidateMergingWithExistingItem(existing, external.GetNumericId(), Operation.EntityType);

			local.Description = external.Title.ValueField();
			local.Content = external.BodyHTML.ValueField();
			local.ItemStatus = GetItemStatus(external).ValueField();

			local.InventoryID = existing?.InventoryID?.Value !=null ?
								existing.InventoryID : ProductImportService.GetNewProductInventoryID(variant?.Sku, external.Title).ValueField();

			local.Visibility = (external.Status == ProductStatusGQL.Active ? BCItemVisibility.Visible : BCItemVisibility.Invisible).ValueField();
			local.DefaultPrice = variant.Price?.ValueField();
			local.MSRP = variant.OriginalPrice?.ValueField();

			if (existing is null)
				this.MapItemClassAndTaxCategory(external, local);

			this.UpdateVendorDetails(local, existing, external.Vendor);

			return local;
		}

		/// <summary>
		/// Maps the item class and related tax category.
		/// </summary>
		/// <param name="external">The external product data.</param>
		/// <param name="local">The local product data.</param>
		public virtual void MapItemClassAndTaxCategory<T>(ProductDataGQL external, T local)
			where T : ProductItem, new()
		{
			string itemClassId = this.ProductImportService.GetItemClassFromID(external.ProductType);

			if (string.IsNullOrWhiteSpace(itemClassId))
				return;

			local.ItemClass = itemClassId.ValueField();
			INItemClass itemClass = this.ProductImportService.SearchForItemClassByID(itemClassId);
			this.SetTaxCaterogyForProductItem(local, external, itemClass);
			this.ProductImportService.ValidateItemClass(itemClass, external.Title);
		}

		/// <summary>
		/// Set the tax category from substitution list.
		/// If no tax category is found, the method tries to get the tax category from the item class if item class is not null.
		/// NB: If tax category has been mapped, it will not be updated.
		/// </summary>
		/// <param name="productItem">The local product item.</param>
		/// <param name="external">The external product item.</param>
		/// <param name="itemClass">The item class.</param>
		public virtual void SetTaxCaterogyForProductItem(ProductItem productItem, ProductDataGQL external, INItemClass itemClass)
		{
			var taxCategoryHasCustomMapping = this.ImportMappings.Select().Select(x => x.GetItem<BCEntityImportMapping>().TargetField).Contains(nameof(productItem.TaxCategory));

			//if the tax category has been mapped (custom mapping) no need to update it.
			if (taxCategoryHasCustomMapping || external.Variants.IsEmpty())
				return;

			string taxCode = external.Variants.First().Taxable.ToString();
			string taxCategory = !string.IsNullOrWhiteSpace(taxCode)
				? this.ProductImportService.GetTaxCategoryFromSubstitutionList(taxCode)
				: string.Empty;

			if (string.IsNullOrWhiteSpace(taxCategory) && itemClass != null)
				taxCategory = ProductImportService.GetTaxCategoryFromItemClass(itemClass.ItemClassCD);

			productItem.TaxCategory = taxCategory?.ValueField();

			if (string.IsNullOrWhiteSpace(productItem.TaxCategory?.Value))
				throw new PXException(BCMessages.PIINoTaxCategoryFound, external.Title);
		}

		/// <summary>
		/// Updates the vendor details of the specified <paramref name="local"/> with the specified <paramref name="vendorName"/>.
		/// </summary>
		/// <param name="local">The created product item to be sent to the CBAPI.</param>
		/// <param name="existing">The existing product item.</param>
		/// <param name="vendorName">The vendor name from the store.</param>
		public virtual void UpdateVendorDetails<T>(T local, ProductItem existing, string vendorName)
			where T : ProductItem
		{
			if (string.IsNullOrWhiteSpace(vendorName))
				return;

			var vendors = SelectFrom<Vendor>.Where<BAccount.acctName.IsEqual<P.AsString>>.View.Select(this, vendorName).RowCast<Vendor>();

			if (vendors is null || vendors.IsEmpty() || vendors.Count() > 1)
				return;

			local.VendorDetails ??= new List<ProductItemVendorDetail>();

			bool isVendorLinkedToProduct = false;

			if (existing?.VendorDetails?.Any() == true)
			{
				foreach (ProductItemVendorDetail vendorDetail in existing.VendorDetails)
				{
					ProductItemVendorDetail vendorDetailToLink = new() { RecordID = vendorDetail.RecordID };

					if (string.Equals(vendorDetail.VendorName.Value, vendorName, StringComparison.OrdinalIgnoreCase))
					{
						vendorDetailToLink.Default = true.ValueField();
						isVendorLinkedToProduct = true;
					}
					else
					{
						vendorDetailToLink.Default = false.ValueField();
					}

					local.VendorDetails.Add(vendorDetailToLink);
				}
			}

			if (isVendorLinkedToProduct)
				return;

			local.VendorDetails.Add(new ProductItemVendorDetail
			{
				VendorID = vendors.Single().AcctCD.ValueField(),
				Default = true.ValueField()
			});
		}

		public virtual string GetLocalWeightUnit(string convertToUnit)
		{
			switch (convertToUnit)
			{
				case WeightUnitGQL.Grams:
				case WeightUnitGQL.Ounces:
					return ERPWeightUnitOfMeasureId.KilogramUnit;
				case WeightUnitGQL.Pounds:
					return ERPWeightUnitOfMeasureId.PoundUnit;
				default:
					return convertToUnit.ToERPUnit();
			}
		}

		public virtual decimal? GetWeight(WeightGQL weightGQL, string convertToUnit)
		{
			if (weightGQL is null)
				return null;

			if (weightGQL.Value == decimal.Zero)
				return decimal.Zero;

			switch (convertToUnit)
			{
				case WeightUnitGQL.Grams:
				case WeightUnitGQL.Ounces:
					return weightGQL.ConvertTo(WeightUnitGQL.Kilograms);
				default:
					return weightGQL.Value;
			}
		}

		/// <summary>
		/// Returns the Item Status based on the imported product status
		/// </summary>
		/// <param name="external"></param>
		/// <returns></returns>
		/// <exception cref="PXInvalidOperationException"></exception>
		public virtual string GetItemStatus(ProductDataGQL external)
		{
			return external.Status switch
			{
				ProductStatusGQL.Active => PX.Objects.IN.Messages.Active,
				ProductStatusGQL.Draft => PX.Objects.IN.Messages.Inactive,
				ProductStatusGQL.Archived => PX.Objects.IN.Messages.ToDelete,
				_ => throw new PXInvalidOperationException(BCMessages.PIInvalidProductStatus, external.Status.ToString(), external.GetNumericId())
			};
		}

		/// <summary>
		/// Fills the variant mappings within the specified <paramref name="bucket"/> with the specified <paramref name="productData"/> data.
		/// </summary>
		/// <param name="bucket">The bucket contains the variant mappings.</param>
		/// <param name="productData">The external product data to fill the variant mappings.</param>
		protected void FillVariantMappings<TMappedEntity>(SPProductEntityBucket<TMappedEntity> bucket, ProductDataGQL productData)
			where TMappedEntity : IMappedEntity
		{
			if (bucket is null
				|| productData is null
				|| productData.Variants is null
				|| productData.Variants.IsEmpty())
				return;

			foreach (ProductVariantGQL variant in productData.Variants)
			{
				if (string.IsNullOrWhiteSpace(variant.Sku))
					continue;

				bucket.VariantMappings[variant.Sku] = variant.Id;
			}
		}

		/// <summary>
		/// Maps metadata from the local product item to the external product data.
		/// This includes categories, search keywords, page title, meta description, and metafields.
		/// </summary>
		/// <typeparam name="TProductEntityBucket">The entity bucket type containing product synchronization data.</typeparam>
		/// <typeparam name="TProductItem">The local product entity type in Acumatica.</typeparam>
		/// <param name="bucket">The entity bucket containing the product and synchronization information.</param>
		/// <param name="local">The local product item from Acumatica.</param>
		/// <param name="external">The external product data to be updated with metadata.</param>
		/// <param name="externalMetafields">The list of existing metafields from the external system.</param>
		public virtual void MapMetadata<TProductEntityBucket, TProductItem>(TProductEntityBucket bucket, TProductItem local, ProductDataGQL external, List<MetafieldGQL> externalMetafields)
			where TProductEntityBucket : SPProductEntityBucket<TPrimaryMapped>
			where TProductItem : ProductItem
		{
			List<string> categories = GetCategoryDescriptions(local.Categories);

			// Put all categories to the Tags
			if (categories != null && categories.Count > 0)
				external.Categories = categories;

			if (!string.IsNullOrEmpty(local.SearchKeywords?.Value))
				external.Tags = [local.SearchKeywords.Value];

			if (!string.IsNullOrEmpty(local.PageTitle?.Value))
				external.GlobalTitleTag = local.PageTitle.Value;

			if (!string.IsNullOrEmpty(local.MetaDescription?.Value))
				external.GlobalDescriptionTag = local.MetaDescription.Value;
			
			if (!string.IsNullOrEmpty(bucket.Product.ExternID))
			{
				external.Id = bucket.Product.ExternID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product);
			}
			else
			{
				external.Metafields = CreateProductMetafields(local);
			}

			external.Metafields = AddMissingMetaFields(external.Metafields, externalMetafields);
		}

		/// <summary>
		/// Adds metafields from the external system that are not present in the current metafields collection.
		/// This ensures that existing metafields from the external system are preserved during synchronization.
		/// </summary>
		/// <param name="currentMetafields">The current collection of metafields to be synchronized.</param>
		/// <param name="externalMetafields">The existing metafields from the external system.</param>
		/// <returns>The updated collection of metafields including any missing external metafields.</returns>
		protected virtual List<MetafieldGQL> AddMissingMetaFields(List<MetafieldGQL> currentMetafields, List<MetafieldGQL> externalMetafields)
		{
			externalMetafields= RemoveSpecialMetafields(externalMetafields);
			if (currentMetafields.IsNullOrEmpty())
				return externalMetafields;

			HashSet<string> existingKeys = new (
				currentMetafields
					.Where(currentMetafield => !string.IsNullOrWhiteSpace(currentMetafield.Key))
					.Select(currentMetafield => currentMetafield.Key),
				StringComparer.OrdinalIgnoreCase);

			foreach (MetafieldGQL externalMetafield in externalMetafields ?? [])
			{
				if (existingKeys.Add(externalMetafield.Key))
					continue;

				currentMetafields.Add(externalMetafield);
			}

			return currentMetafields;
		}

		/// <summary>
		/// Removes metafields that are managed by Shopify and should not be modified by the connector.
		/// These special keys represent Shopify SEO fields that the platform controls and that
		/// must be preserved on the external side to avoid accidental overwrites.
		/// </summary>
		/// <param name="externalMetafields">The list of metafields currently present in the external system (Shopify).</param>
		/// <returns>
		/// A filtered list that excludes Shopify-managed metafields (e.g. "title_tag", "description_tag").
		/// If <paramref name="externalMetafields"/> is null or empty, the same value is returned.
		/// </returns>
		protected virtual List<MetafieldGQL> RemoveSpecialMetafields(List<MetafieldGQL> externalMetafields)
		{
			// Keys that are managed by Shopify and should not be touched by import/export operations.
			string[] specialKeys = ["title_tag", "description_tag"];

			if (externalMetafields.IsNullOrEmpty())
				return externalMetafields;

			return [.. externalMetafields.Where(metafield => metafield.Key.IsNotIn(specialKeys))];
		}

		/// <summary>
		/// Creates product-specific metafields for the local product item.
		/// This is a virtual method that can be overridden in derived classes to add custom metafields.
		/// </summary>
		/// <typeparam name="TProductItem">The local product entity type in Acumatica.</typeparam>
		/// <param name="local">The local product item from Acumatica.</param>
		/// <returns>A list of metafields to be associated with the product. Returns an empty list by default.</returns>
		protected virtual List<MetafieldGQL> CreateProductMetafields<TProductItem>(TProductItem local)
			where TProductItem : ProductItem
			=> [];

		/// <summary>
		/// Retrieves the category descriptions for the specified product categories.
		/// Converts category IDs to their corresponding description strings using the SalesCategories dictionary.
		/// </summary>
		/// <param name="categories">The list of category stock items associated with the product.</param>
		/// <returns>A list of category description strings. Returns an empty list if no categories are found or if categories is null/empty.</returns>
		protected virtual List<string> GetCategoryDescriptions(List<CategoryStockItem> categories)
		{
			if (categories.IsNullOrEmpty())
				return [];

			List<string> categoryDescriptions = [];

			foreach (CategoryStockItem category in categories)
			{
				if (category.CategoryID?.Value is int categoryValue &&
					SalesCategories.TryGetValue(categoryValue, out var description) &&
					!string.IsNullOrEmpty(description))
				{
					categoryDescriptions.Add(description);
				}
			}

			return categoryDescriptions;
		}
		#endregion

		private record MediaMetaData(string MediaFileInternalUrl, string MediaGQLIdNumber);
	}
}
