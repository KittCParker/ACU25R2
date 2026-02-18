using PX.Commerce.Shopify.API.REST;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Data;
using PX.SM;
using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using System.Net;
using PX.Commerce.Objects;
using System.Threading.Tasks;
using System.Threading;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify image between local and external systems.
	/// </summary>
	public class SPImageEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Image;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };

		public MappedProductImage Image;
	}

	/// <summary>
	/// Processes image in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.ProductImage, BCCaptions.ProductImage, 60,
		IsInternal = false,
		Direction = SyncDirection.Export,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		PrimaryGraph = typeof(PX.SM.WikiFileMaintenance),
		ExternTypes = new Type[] { },
		LocalTypes = new Type[] { },
		AcumaticaPrimaryType = typeof(PX.SM.UploadFileWithIDSelector),
		URL = "products/{0}",
		Requires = new string[] { },
		RequiresOneOf = new string[] { BCEntitiesAttribute.StockItem + "." + BCEntitiesAttribute.NonStockItem + "." + BCEntitiesAttribute.ProductWithVariant }
	)]
	public class SPImageProcessor : ImageProcessorBase<SPImageProcessor, SPImageEntityBucket, MappedStockItem>
	{
		protected IProductRestDataProvider<ProductData> productDataProvider;
		protected IChildRestDataProvider<ProductImageData> productImageDataProvider;
		protected Dictionary<string, List<ProductImageData>> existingImages;
		protected UploadFileMaintenance uploadGraph;
		protected BCBinding currentBinding;

		#region Factories
		[InjectDependency]
		protected ISPRestDataProviderFactory<IProductRestDataProvider<ProductData>> productDataProviderFactory { get; set; }
		[InjectDependency]
		protected ISPRestDataProviderFactory<IChildRestDataProvider<ProductImageData>> productImageDataProviderFactory { get; set; }

		/// <summary>
		/// Factory used to create the Restclient factory used by any DataProviders.
		/// </summary>
		[InjectDependency]
		protected IShopifyRestClientFactory shopifyRestClientFactory { get; set; }

		[InjectDependency]
		protected IImageDataProvider<SPImageProcessor> ImageDataProvider { get; set; }

		#endregion

		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			currentBinding = GetBinding();

			var client = shopifyRestClientFactory.GetRestClient(GetBindingExt<BCBindingShopify>());

			productDataProvider = productDataProviderFactory.CreateInstance(client);
			productImageDataProvider = productImageDataProviderFactory.CreateInstance(client);
			uploadGraph = PXGraph.CreateInstance<UploadFileMaintenance>();
			existingImages = new Dictionary<string, List<ProductImageData>>();
		}
		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsImport(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task SaveBucketsImport(List<SPImageEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<List<SPImageEntityBucket>> GetBucketsImport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsExport(CancellationToken cancellationToken = default)
		{
			List<ItemImageDetails> itemImageDetails = ImageDataProvider.Select(this).ToList();
			if (itemImageDetails == null || itemImageDetails.Count == 0) return;

			var results = FilterImages(itemImageDetails);

			BCEntityStats entityStats = GetEntityStats();
			foreach (ItemImageDetails image in itemImageDetails)
			{
				if (image.ExternalInventoryID == null) continue;
				SetSyncTime(image);
				if (Operation.PrepareMode == PrepareMode.Incremental)
				{
					if (entityStats?.LastIncrementalExportDateTime != null && image.SyncTime < entityStats.LastIncrementalExportDateTime)
						continue;
				}

				MappedProductImage obj = new MappedProductImage(image, image.FileNoteID.Value, image.SyncTime, ((int?)image.SyncID));
				EnsureStatus(obj, SyncDirection.Export);
			}
		}

		/// <inheritdoc/>
		public override async Task SaveBucketsExport(List<SPImageEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			foreach (SPImageEntityBucket bucket in buckets)
			{
				try
				{
					var localObj = bucket.Image.Local;

					// to avoid duplication of image linking to product
					#region Check if Exists

					ProductImageData productImageData = null;
					List<ProductImageData> imageList = null;
					var externalProductId = localObj.ExternalInventoryID;
					var externalVariantId = localObj.ExternalVarientID;

					if (!existingImages.TryGetValue(externalProductId, out imageList))
					{
						try
						{
							imageList = new List<ProductImageData>();
							// to force the code to run asynchronously and keep UI responsive.
							//In some case it runs synchronously especially when using IAsyncEnumerable
							await Task.Yield();
							await foreach (var image in productImageDataProvider.GetAll(externalProductId, new FilterWithFields() { Fields = "id,product_id,src,variant_ids,position" }, cancellationToken: cancellationToken))
								imageList.Add(image);
						}
						catch (RestException ex)
						{
							SPImageEntityBucket failBucket = new SPImageEntityBucket() { Image = bucket.Image };
							if (failBucket.Primary != null)
							{
								if (ex.ResponceStatusCode == HttpStatusCode.NotFound.ToString())
								{
									UpdateSyncStatusRemoved(BCSyncStatus.PK.Find(this, bucket.Image.ParentID), BCSyncOperationAttribute.ExternDelete);
									Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Deleted));
								}
								else
								{
									Log(failBucket.Primary.SyncID, SyncDirection.Export, ex);
									UpdateStatus(failBucket.Primary, BCSyncOperationAttribute.ExternFailed, ex.Message);
									Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Error, ex));
								}
							}
							continue;
						}
						if (imageList != null && imageList.Count() > 0)
						{

							existingImages.Add(externalProductId, imageList);
						}
					}
					if (imageList?.Count > 0)
					{
						productImageData = imageList.Where(x => (x.Metafields != null &&
							x.Metafields.Any(m => string.Equals(m.Key, ShopifyConstants.ProductImage, StringComparison.OrdinalIgnoreCase) && string.Equals(m.Value, localObj.FileNoteID?.Value?.ToString(), StringComparison.OrdinalIgnoreCase)))).FirstOrDefault();
						if (productImageData != null && ((externalVariantId == null && localObj.IsDefault?.Value != true) || (externalVariantId != null && productImageData.VariantIds.Contains(externalVariantId.ToLong()))))
						{
							bucket.Image.ExternID = null;
							bucket.Image.AddExtern(productImageData, new object[] { localObj.ExternalInventoryID, productImageData.Id.ToString() }.KeyCombine(), null, productImageData.DateModifiedAt.ToDate(false));
							UpdateStatus(bucket.Image, BCSyncOperationAttribute.ExternUpdate);
							Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
							continue;
						}
					};
					#endregion
					if (productImageData == null && bucket.Image.ExternID != null && Operation.SyncMethod != SyncMode.Force)
					{
						DeleteStatus(bucket.Image, BCSyncOperationAttribute.ExternDelete, BCMessages.RecordDeletedInExternalSystem);
						Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Deleted));
						continue;
					}

					ProductImageData newImageData = null;
					if (productImageData != null)
					{//For Update
						newImageData = new ProductImageData() { Id = productImageData.Id };
						if (externalVariantId != null)
							newImageData.VariantIds = new long?[] { externalVariantId.ToLong() };
						if ((localObj.EntityType != BCEntitiesAttribute.ProductWithVariant || (localObj.EntityType == BCEntitiesAttribute.ProductWithVariant && localObj.ExternalVarientID == null)) && localObj.IsDefault?.Value == true)
							newImageData.Position = 1;
						newImageData = await productImageDataProvider.Update(newImageData, externalProductId, productImageData.Id.ToString());
					}
					else
					{ //For Creation
						SM.FileInfo file = uploadGraph.GetFile(localObj.FileID.Value.Value);
						if (file == null)
							return;
						localObj.Content = file.BinData;

						//Convert to BaseString64
						string base64Image = Convert.ToBase64String(localObj.Content);
						string fileName = string.Format("{0}_{1}.{2}", localObj.FileNoteID?.Value.ToString(), localObj.InventoryID?.Value, localObj.Extension?.Value);
						newImageData = new ProductImageData()
						{
							Attachment = base64Image,
							Filename = fileName,
							Metafields = new List<MetafieldData>() { new MetafieldData() { Key = ShopifyConstants.ProductImage, Value = localObj.FileNoteID.Value.ToString(), Type = ShopifyConstants.ValueType_SingleString, Namespace = BCObjectsConstants.Namespace_Global } },
						};
						var metafields = newImageData.Metafields;
						if (externalVariantId != null)
							newImageData.VariantIds = new long?[] { externalVariantId.ToLong() };
						if ((localObj.EntityType != BCEntitiesAttribute.ProductWithVariant || (localObj.EntityType == BCEntitiesAttribute.ProductWithVariant && localObj.ExternalVarientID == null)) && localObj.IsDefault?.Value == true)
							newImageData.Position = 1;
						newImageData = await productImageDataProvider.Create(newImageData, externalProductId);
						newImageData.Metafields = metafields;
						if (existingImages.ContainsKey(externalProductId))
						{
							existingImages[externalProductId].Add(newImageData);
						}
						else
						{
							existingImages.Add(externalProductId, new List<ProductImageData>() { newImageData });
						}
					}

					bucket.Image.ExternID = null;
					bucket.Image.AddExtern(newImageData, new object[] { localObj.ExternalInventoryID, newImageData.Id.ToString() }.KeyCombine(), null, newImageData.DateModifiedAt.ToDate(false));
					UpdateStatus(bucket.Image, BCSyncOperationAttribute.ExternUpdate);
					Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
				}
				catch (Exception ex)
				{
					Log(bucket?.Primary?.SyncID, SyncDirection.Export, ex);
					UpdateStatus(bucket.Image, BCSyncOperationAttribute.ExternFailed, ex.InnerException?.Message ?? ex.Message);
					Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Error, ex));
				}
			}
		}

		/// <inheritdoc/>
		public override async Task<List<SPImageEntityBucket>> GetBucketsExport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			List<SPImageEntityBucket> buckets = new List<SPImageEntityBucket>();

			foreach (ItemImageDetails image in ImageDataProvider.SelectByIds(ids, this))
			{
				SetSyncTime(image);
				MappedProductImage obj = new MappedProductImage(image, image.FileNoteID.Value, image.SyncTime, image.SyncID);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);
				if (Operation.PrepareMode != PrepareMode.Reconciliation && status != EntityStatus.Pending && Operation.SyncMethod != SyncMode.Force) continue;

				buckets.Add(new SPImageEntityBucket() { Image = obj });
			}
			return buckets;

		}
		#endregion
	}
}
