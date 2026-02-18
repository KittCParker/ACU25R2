using PX.Commerce.BigCommerce.API.REST;
using PX.Commerce.BigCommerce.API.WebDAV;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Data;
using PX.SM;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce
{
	/// <summary>
	/// A container for objects necessary to synchronize Big Commerce image between local and external systems.
	/// </summary>
	public class BCImageEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Image;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };

		public MappedProductImage Image;
	}

	/// <summary>
	/// Processes image in the Big Commerce connector.
	/// </summary>
	[BCProcessor(typeof(BCConnector), BCEntitiesAttribute.ProductImage, BCCaptions.ProductImage, 100,
		IsInternal = false,
		Direction = SyncDirection.Export,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		PrimaryGraph = typeof(PX.SM.WikiFileMaintenance),
		ExternTypes = new Type[] { },
		LocalTypes = new Type[] { },
		AcumaticaPrimaryType = typeof(PX.SM.UploadFileWithIDSelector),
		URL = "products/{0}/edit",
		Requires = new string[] { },
		RequiresOneOf = new string[] { BCEntitiesAttribute.StockItem + "." + BCEntitiesAttribute.NonStockItem + "." + BCEntitiesAttribute.ProductWithVariant }
	)]
	public class BCImageProcessor : ImageProcessorBase<BCImageProcessor, BCImageEntityBucket, MappedStockItem>
	{
		protected IChildRestDataProvider<ProductsImageData> productImageDataProvider;
		protected IVariantImageDataProvider variantImageDataProvider;
		protected IBigCommerceWebDAVClient webDavClient;
		protected UploadFileMaintenance uploadGraph;

		[InjectDependency]
		protected IImageDataProvider<BCImageProcessor> ImageDataProvider { get; set; }

		#region Factories
		[InjectDependency]
		protected IBCRestClientFactory bcRestClientFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IChildRestDataProvider<ProductsImageData>> productImageDataProviderFactory { get; set; }
		[InjectDependency]
		protected IBCRestDataProviderFactory<IVariantImageDataProvider> variantImageDataProviderFactory { get; set; }
		#endregion

		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			var client = bcRestClientFactory.GetRestClient(GetBindingExt<BCBindingBigCommerce>());
			productImageDataProvider = productImageDataProviderFactory.CreateInstance(client);
			variantImageDataProvider = variantImageDataProviderFactory.CreateInstance(client);
			uploadGraph = PXGraph.CreateInstance<UploadFileMaintenance>();

			webDavClient = BCConnector.GetWebDavClient(GetBindingExt<BCBindingBigCommerce>());
		}
		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task SaveBucketsImport(List<BCImageEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task FetchBucketsImport(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<List<BCImageEntityBucket>> GetBucketsImport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task SaveBucketsExport(List<BCImageEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			Dictionary<string, List<ProductsImageData>> existingImages = new Dictionary<string, List<ProductsImageData>>();
			foreach (BCImageEntityBucket bucket in buckets)
			{
				try
				{
					var localObj = bucket.Image.Local;
					if (string.IsNullOrEmpty(localObj.TemplateItemID?.Value))//for product
					{
						// to avoid duplication of image linking to product
						#region Check if Exists
						ProductsImageData productsImageData = null;
						List<ProductsImageData> files = new List<ProductsImageData>();

						if (!existingImages.TryGetValue(localObj.ExternalInventoryID, out files))
						{
							IList<ProductsImageData> productImages = new List<ProductsImageData>();
							try
							{
								// to force the code to run asynchronously and keep UI responsive.
								//In some case it runs synchronously especially when using IAsyncEnumerable
								await Task.Yield();
								await foreach (var item in productImageDataProvider.GetAll(localObj.ExternalInventoryID, cancellationToken))
									productImages.Add(item);
							}
							catch (RestException ex)
							{
								BCImageEntityBucket failBucket = new BCImageEntityBucket() { Image = bucket.Image };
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
							if (productImages != null && productImages.Count() > 0)
							{

								files = productImages.ToList();
								existingImages.Add(localObj.ExternalInventoryID, files);
							}
						}
						if (files != null && files.Count() > 0)
						{
							productsImageData = files.Where(x => x.ImageFile.Contains(localObj.FileID?.Value?.ToString())).FirstOrDefault();
							if (productsImageData != null)
							{
								//to update default image
								var imageUploadData = UploadFile(localObj);
								if (imageUploadData != null)
								{
									// Link image to product
									if (localObj.IsDefault.Value.Value)
									{
										imageUploadData.IsThumbnail = true;
										imageUploadData.UrlThumbnail = imageUploadData.ImageUrl;
									}
									await productImageDataProvider.Delete(productsImageData.Id.ToString(), localObj.ExternalInventoryID);
									productsImageData = await productImageDataProvider.Create(imageUploadData, localObj.ExternalInventoryID);

									bucket.Image.ExternID = null;
									bucket.Image.AddExtern(productsImageData, new object[] { localObj.ExternalInventoryID, productsImageData.Id.ToString() }.KeyCombine(), null, productsImageData.DateModified.ToDate());
									UpdateStatus(bucket.Image, BCSyncOperationAttribute.ExternUpdate);
									Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
								}
								continue;
							}
						};
						#endregion

						if (bucket.Image.ExternID != null && Operation.SyncMethod != SyncMode.Force)
						{
							DeleteStatus(bucket.Image, BCSyncOperationAttribute.ExternDelete, BCMessages.RecordDeletedInExternalSystem);
							Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Deleted));
							continue;
						}
						//Get File Content
						var data = UploadFile(localObj);
						if (data != null)
						{
							// Link image to product
							if (localObj.IsDefault.Value.Value)
							{
								data.IsThumbnail = true;
								data.UrlThumbnail = data.ImageUrl;
							}

							productsImageData = await productImageDataProvider.Create(data, localObj.ExternalInventoryID);
							bucket.Image.ExternID = null;
							bucket.Image.AddExtern(productsImageData, new object[] { localObj.ExternalInventoryID, productsImageData.Id.ToString() }.KeyCombine(), null, productsImageData.DateModified.ToDate());
							UpdateStatus(bucket.Image, BCSyncOperationAttribute.ExternUpdate);
							Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
						}
					}
					else// for variants
					{
						//Get File Content
						var data = UploadFile(localObj);
						var productsImageData = await variantImageDataProvider.Create(data, localObj.ExternalInventoryID, localObj.ExternalVarientID);
						bucket.Image.ExternID = null;
						var externId = new object[] { localObj.ExternalInventoryID, localObj.ExternalVarientID }.KeyCombine();
						BCSyncStatus status = PXSelect<BCSyncStatus, Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						And<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>,
						And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>.Select(this, BCEntitiesAttribute.ProductImage, externId);
						if (status != null) Statuses.Delete(status);
						bucket.Image.AddExtern(productsImageData, new object[] { localObj.ExternalInventoryID, localObj.ExternalVarientID }.KeyCombine(), null, productsImageData.CalculateHash());
						UpdateStatus(bucket.Image, BCSyncOperationAttribute.ExternUpdate);
						Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Processed));
					}
				}
				catch (Exception ex)
				{
					Log(bucket?.Primary?.SyncID, SyncDirection.Export, ex);
					UpdateStatus(bucket.Image, BCSyncOperationAttribute.ExternFailed, ex.InnerException?.Message ?? ex.Message);
					Operation.Callback?.Invoke(new SyncInfo(bucket?.Primary?.SyncID ?? 0, SyncDirection.Export, SyncResult.Error, ex));
				}
			}
		}

		public virtual ProductsImageData UploadFile(ItemImageDetails localObj)
		{
			int retryCount = 0;
			FileInfo file = uploadGraph.GetFile(localObj.FileID.Value.Value);
			if (file == null)
				return null;

			localObj.Content = file.BinData;
			string fileName = string.Format("{0}_{1}.{2}", localObj.FileID?.Value, localObj.InventoryID?.Value, localObj.Extension?.Value);
			fileName = string.Join("_", fileName.Split(System.IO.Path.GetInvalidFileNameChars()));

			ProductsImageData data = null;
			while (retryCount < 3)//certain files are uploaded in 2-3 attempts
			{
				try
				{
					retryCount++;
					//Upload File to Web dav
					data = webDavClient.Upload<ProductsImageData>(localObj.Content, fileName);
					break;
				}
				catch (Exception)
				{
					if (retryCount == 3)
						throw;
				}

			}
			return data;
		}

		/// <inheritdoc/>
		public override async Task FetchBucketsExport(CancellationToken cancellationToken = default)
		{
			List<ItemImageDetails> itemImageDetails = ImageDataProvider.Select(this).ToList();
			if (itemImageDetails == null || itemImageDetails.Count == 0) return;

			var results = FilterImages(itemImageDetails);

			BCEntityStats entityStats = GetEntityStats();
			foreach (var image in results)
			{
				if (image.ExternalInventoryID == null) continue;
				SetSyncTime(image);
				if (Operation.PrepareMode == PrepareMode.Incremental)
				{
					if (entityStats?.LastIncrementalExportDateTime != null && image.SyncTime < entityStats.LastIncrementalExportDateTime)
						continue;
				}
				MappedProductImage obj = new MappedProductImage(image, image.FileNoteID.Value, image.SyncTime, image.SyncID);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);
			}
		}

		/// <inheritdoc/>
		public override async Task<List<BCImageEntityBucket>> GetBucketsExport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			List<BCImageEntityBucket> buckets = new List<BCImageEntityBucket>();

			foreach (var image in ImageDataProvider.SelectByIds(ids, this))
			{
				if (image.ExternalInventoryID == null) continue;
				image.SyncTime = new DateTime?[] { image.LastModifiedDateTime?.Value, image.InventoryLastModifiedDateTime?.Value }.Where(d => d != null).Select(d => d.Value).Max();
				MappedProductImage obj = new MappedProductImage(image, image.FileNoteID.Value, image.SyncTime, image.SyncID);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

				buckets.Add(new BCImageEntityBucket() { Image = obj });

			}

			return buckets;
		}
		#endregion
	}
}
