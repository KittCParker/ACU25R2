using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// Base class for processing products.
	/// </summary>
	/// <typeparam name="TGraph">The Acumatica graph type used for processing.</typeparam>
	/// <typeparam name="TEntityBucket">The entity bucket type containing product synchronization data.</typeparam>
	/// <typeparam name="TPrimaryMapped">The primary mapped entity type representing the product.</typeparam>
	/// <typeparam name="TExternType">The external product entity type from BigCommerce.</typeparam>
	/// <typeparam name="TLocalType">The local product entity type in Acumatica.</typeparam>
	public abstract class ProductProcessorBase<TGraph, TEntityBucket, TPrimaryMapped, TExternType, TLocalType> : BCProcessorSingleBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
		where TExternType : BCAPIEntity, IExternEntity, new()
		where TLocalType : ProductItem, ILocalEntity, new()
	{

		#region Common

		/// <summary>
		/// Initialize a new object of the entity to be used to Fetch bucket
		/// </summary>
		/// <returns>The initialized entity</returns>
		protected abstract TLocalType CreateEntityForFetch();

		/// <summary>
		/// Creates a mapped entity for the passed entity
		/// </summary>
		/// <param name="entity">The entity to create the mapped entity from</param>
		/// <param name="syncId">The sync id of the entity</param>
		/// <param name="syncTime">The timestamp of the last modification</param>
		/// <returns>The mapped entity</returns>
		protected abstract TPrimaryMapped CreateMappedEntity(TLocalType entity, Guid? syncId, DateTime? syncTime);

		/// <summary>
		/// Updates the local timestamp value for the specified <paramref name="mappedEntity"/> according to the latest stored data.
		/// </summary>
		/// <param name="mappedEntity">The mapped template item that represents the BCSyncStatus.</param>
		/// <remarks>The parent template item is updated when child records are added. The latest timestamp should be populated in BCSyncStatus.LocalTS field.</remarks>
		protected void UpdateMappedEntityTimestamp(IMappedEntity mappedEntity)
		{
			var storedTemplateItem = cbapi.GetByID<TemplateItems>(mappedEntity.LocalID);
			mappedEntity.LocalTimeStamp = storedTemplateItem.LastModifiedDateTime.Value;
		}

		/// <summary>
		/// Marks the product variants as removed.
		/// </summary>
		/// <typeparam name="T">Type of the product item.</typeparam>
		/// <param name="localVariants">The collection of variants already stored.</param>
		/// <param name="externalVariants">The collection of variants at a store.</param>
		protected void MarkRemovedProductVariants<T>(IEnumerable<ProductItem> localVariants, IEnumerable<ProductItem> externalVariants)
			where T : ProductItem, new()
		{
			if (localVariants is null)
				return;

			foreach (ProductItem localVariant in localVariants)
			{
				if (localVariant.ItemStatus.Value == PX.Objects.IN.Messages.ToDelete)
					continue;

				if (externalVariants.Any(productItemVariant => productItemVariant.InventoryID.Value.Equals(localVariant.InventoryID.Value, StringComparison.OrdinalIgnoreCase)))
					continue;

				T productItemVariant = new()
				{
					ItemStatus = PX.Objects.IN.Messages.ToDelete.ValueField(),
					Id = localVariant.Id
				};
				cbapi.Put<T>(productItemVariant, productItemVariant.Id.Value);
			}
		}
		public override object GetAttribute(ILocalEntity impl, string attributeID)
		{
			if (impl is ProductItem item)
				return item?.Attributes?.Where(x => string.Equals(x?.AttributeDescription?.Value, attributeID, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();

			return base.GetAttribute(impl, attributeID);
		}

		/// <summary>  
		/// Validates the consistency of options between the external system and the mapped options in the local system.  
		/// If there are mismatches in the options or their mappings, an exception is thrown.  
		/// </summary>  
		/// <param name="externalOptionNameList">The set of option names from the external system.</param>  
		/// <param name="mappedOptions">The collection of mapped options in the local system.</param>  
		/// <param name="inventoryId">The ERP Inventory ID of the product.</param>  
		/// <param name="externalProductName">The name of the product in the external system.</param>  
		/// <exception cref="PXException">Thrown when the options between the external system and the local system do not match.</exception>
		public virtual void ValidateOptionsAreModified(HashSet<string> externalOptionNameList, IEnumerable<TemplateMappedOptions> mappedOptions, string inventoryId, string externalProductName)
		{
			var mappedOptionSet = new HashSet<string>(mappedOptions.Select(option => option.OptionName));

			if (!mappedOptionSet.Any() || externalOptionNameList.SetEquals(mappedOptionSet))
				return;

			throw new PXException(PXMessages.LocalizeFormat(BCMessages.PITemplateItemOptionModified, externalProductName, inventoryId));
		}

		#endregion

		#region Export
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			TLocalType item = CreateEntityForFetch();
			IEnumerable<TLocalType> impls = cbapi.GetAll(item, minDateTime, maxDateTime, filters, cancellationToken: cancellationToken);

			if (impls != null)
			{
				int countNum = 0;
				List<IMappedEntity> mappedList = new List<IMappedEntity>();
				foreach (TLocalType impl in impls)
				{
					IMappedEntity obj = CreateMappedEntity(impl, impl.SyncID, impl.SyncTime);

					mappedList.Add(obj);
					countNum++;
					if (countNum % BatchFetchCount == 0)
					{
						ProcessMappedListForExport(mappedList);
					}
				}
				if (mappedList.Any())
				{
					ProcessMappedListForExport(mappedList);
				}
			}
		}

		/// <summary>
		/// Creates a <typeparamref name="ProductItemType"/> using <paramref name="inventoryID"/> as filter for <see cref="ProductItem.TemplateItemID"/>.
		/// </summary>
		/// <typeparam name="ProductItemType">Type of the filter to be created.</typeparam>
		/// <param name="inventoryID"></param>
		/// <returns>A new <typeparamref name="ProductItemType"/>.</returns>
		public virtual ProductItemType CreateProductItemFilter<ProductItemType>(string inventoryID) where ProductItemType : ProductItem, new()
		{
			string entityType = typeof(ProductItemType) == typeof(StockItem)
				? BCEntitiesAttribute.StockItem
				: (typeof(ProductItemType) == typeof(NonStockItem)
					? BCEntitiesAttribute.NonStockItem
					: null);
			return new ProductItemType()
			{
				TemplateItemID = new StringSearch() { Value = inventoryID },
				Attributes = new List<AttributeValue>(),
				Custom = GetCustomFieldsForExport(entityType),
				CrossReferences = new List<InventoryItemCrossReference>(),
				ReturnBehavior = ReturnBehavior.All
			};
		}

		/// <summary>
		/// This method checks for deleted mediaUrls in the ERP and deletes them on the external system.
		/// The method checks for product's details and the list of previous images attached to it (before this synchronization)
		/// Any image in the details is not part of the list of media Urls to sync, then it is considered as deleted from the ERP
		/// and therefor, should be deleted on the external system as well.
		/// </summary>
		/// <param name="obj">The mapped entity that is currently synchronized</param>
		/// <param name="imagesUrls">The list of media urls (fileType == BCCaptions.Image)</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		public virtual async Task SyncDeletedMediaUrls(IMappedEntity obj, List<InventoryFileUrls> imagesUrls, CancellationToken cancellationToken)
		{
			var listOfPreviousImages = obj.Details?.Where(i => i.EntityType == BCEntitiesAttribute.ProductImage);
			if (listOfPreviousImages == null || !listOfPreviousImages.Any())
				return;

			HashSet<string> imageIdsToDelete = [];

			foreach (DetailInfo image in listOfPreviousImages)
			{
				var existingUrl = imagesUrls?.Where(i => i.Id == image.LocalID).FirstOrDefault();

				if (existingUrl != null)
					continue;

				imageIdsToDelete.Add(image.ExternID);
			}

			await DeleteImageFromExternalSystem(obj.ExternID, imageIdsToDelete, cancellationToken);
		}

		/// <summary>
		/// Calls the API of the external system to actually delete the image.
		/// </summary>
		/// <param name="parentId">The Id of the parent product on the external system.</param>
		/// <param name="imageId">The Id of the image to be deleted</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <exception cref="PXException">In case of a REST error (other than 404), it raises an exception and stops the synchronization for the current object</exception>
		protected virtual async Task DeleteImageFromExternalSystem(string parentId, string imageId, CancellationToken cancellationToken) { }

		/// <summary>
		/// Calls the API of the external system to actually delete the image.
		/// </summary>
		/// <param name="parentId">The Id of the parent product on the external system.</param>
		/// <param name="imageIds">The list of ids of the images to be deleted</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <exception cref="PXException">In case of a REST error (other than 404), it raises an exception and stops the synchronization for the current object</exception>
		protected virtual async Task DeleteImageFromExternalSystem(string parentId, IEnumerable<string> imageIds, CancellationToken cancellationToken)
		{
			foreach (string imageId in imageIds)
				await DeleteImageFromExternalSystem(parentId, imageId, cancellationToken);
		}
		#endregion
	}
}
