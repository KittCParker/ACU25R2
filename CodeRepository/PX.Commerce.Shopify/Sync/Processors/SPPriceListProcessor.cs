using AutoMapper;
using PX.Api;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.Common.Extensions;
using PX.Objects.CS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PublicationUpdateInput = PX.Commerce.Shopify.API.GraphQL.PublicationUpdateInput;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify price list between local and external systems.
	/// </summary>
	public class SPPriceListEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => PriceList;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };

		/// <inheritdoc/>
		public override IMappedEntity[] PreProcessors { get => Companies.ToArray(); }

		public MappedPriceList PriceList;

		public List<PriceListGQL> ExistingPriceList = new();

		public List<PriceListMutationPackage> PriceListMutationPackages { get; set; } = new();

		public List<MappedCompany> Companies { get; set; } = new();

		public List<string> SyncMessage { get; set; } = new();

		public EntityStatus? SyncStatus { get; set; }
		/// <summary>
		/// The list of <see cref="CustomerLocation"/>s belonging to the customer.
		/// </summary>
		public List<CustomerLocation> CustomerLocations = new();

		public PriceListsErrors PriceListsErrors = new();
	}

	/// <summary>
	/// Error at Price List level
	/// </summary>
	public class PriceListsErrors
	{
		public HashSet<string> PriceListCannotBeImported = new();

		public HashSet<string> NotSupportCurrencies = new();

		public HashSet<string> InventoriesExceedingBrkqtyLimit = new();

		public List<PriceListsDetailsErrors> PriceListsDetailsErrors { get; set; } = new();
	}

	/// <summary>
	/// Enum defining type of error thrown by connector
	/// </summary>
	public enum PriceListErrorType
	{
		/// <summary>
		/// If break qty are fractional
		/// </summary>
		Fractional,

		/// <summary>
		/// If break qty isnot multiple of Increment
		/// </summary>
		Incremental,

		/// <summary>
		/// If break qty is greater than Max qunatity
		/// </summary>
		Maximum,
	}

	/// <summary>
	/// Error at Price Details level
	/// </summary>
	public class PriceListsDetailsErrors
	{
		public PriceListErrorType PriceListErrorType { get; set; }

		public string IncrementalValue { get; set; }

		public string PriceListName { get; set; }

		public HashSet<string> Inventories = new();
	}

	/// <summary>
	/// Determines whether the PriceList entity is eligible for synchronization and restricts invalid entities.
	/// </summary>
	public class SPPriceListRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <summary>
		/// Determines whether <paramref name="mapped"/> should be exported.
		/// </summary>
		/// <param name="processor">The processor performing the synchronization.</param>
		/// <param name="mapped">The entity being synchronized.</param>
		/// <param name="mode">Specifies the filtering mode of the operation.</param>
		/// <returns>Returns <see cref="FilterResult"/> of <see cref="FilterStatus.Invalid"/>, <see cref="FilterStatus.Filtered"/>,
		/// or <see cref="FilterStatus.Ignore"/> if the object is restricted. Otherwise null indicating it should not be filtered.</returns>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict(mapped, delegate (MappedPriceList obj)
			{
				var customerPriceClass = obj.Local;

				//Ignore the PriceList if no price details,
				if (obj.IsNew && customerPriceClass is { CountForDetails: 0 })
				{
					return new FilterResult(FilterStatus.Ignore);
				}

				return null;
			});
		}

		/// <summary>
		/// Determines whether <paramref name="mapped"/> should be imported.
		/// </summary>
		/// <param name="processor">The processor performing the synchronization.</param>
		/// <param name="mapped">The entity being synced.</param>
		/// <param name="mode">Specifies the filtering mode of the operation.</param>
		/// <returns>Returns <see cref="FilterResult"/> of <see cref="FilterStatus.Invalid"/>, <see cref="FilterStatus.Filtered"/>,
		/// or <see cref="FilterStatus.Ignore"/> if the object is restricted. Otherwise null indicating it should not be filtered.</returns>
		public FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}
	}

	/// <summary>
	/// Processes price list in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.PriceList, BCCaptions.PriceList, 120,
		IsInternal = false,
		Direction = SyncDirection.Export,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		ExternTypes = new Type[] { typeof(PriceListGQL) },
		LocalTypes = new Type[] { typeof(PriceListSalesPrice) },
		AcumaticaPrimaryType = typeof(ARPriceClass),
		AcumaticaFeaturesSet = typeof(FeaturesSet.commerceB2B),
		EntityMappingMode = EntityMappingMode.ExportFiltering,
		URL = "catalogs/",
		RequiresOneOf = new string[] { BCEntitiesAttribute.StockItem + "." + BCEntitiesAttribute.NonStockItem + "." + BCEntitiesAttribute.ProductWithVariant }
	)]
	public class SPPriceListProcessor : BCProcessorSingleBase<SPPriceListProcessor, SPPriceListEntityBucket, MappedPriceList>
	{
		private const string MessageSeparator = " ";
		private const string ValueSeparator = ", ";

		protected IPriceListDataGQLProvider priceListDataGQLProvider;
		protected ICompanyGQLDataProvider companyGQLDataProvider;

		[InjectDependency]
		protected IPriceListInternalDataProvider priceListInternalDataProvider { get; set; }

		/// <inheritdoc />
		protected override bool UseAutoMapper => true;

		#region Factories
		[InjectDependency]
		public ISPGraphQLAPIClientFactory shopifyGraphQLClientFactory { get; set; }

		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IPriceListDataGQLProvider> PriceListGQLDataProviderFactory { get; set; }

		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, ICompanyGQLDataProvider> CompanyGQLDataProviderFactory { get; set; }

		#endregion

		#region Constructor

		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			var graphQLClient = shopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());
			priceListDataGQLProvider = PriceListGQLDataProviderFactory(graphQLClient, this.Mapper);
			companyGQLDataProvider = CompanyGQLDataProviderFactory(graphQLClient, this.Mapper);
		}
		#endregion

		#region Common

		/// <inheritdoc/>
		public override void NavigateLocal(IConnector connector, ISyncStatus status, ISyncDetail detail = null)
		{
			ARSalesPriceMaint extGraph = PXGraph.CreateInstance<ARSalesPriceMaint>();
			ARSalesPriceFilter filter = extGraph.Filter.Current;
			filter.PriceType = PriceTypes.CustomerPriceClass;
			ARPriceClass priceClass = PXSelect<ARPriceClass, Where<ARPriceClass.noteID, Equal<Required<ARPriceClass.noteID>>>>.Select(this, status?.LocalID);
			filter.PriceCode = priceClass?.PriceClassID?.Trim();

			throw new PXRedirectRequiredException(extGraph, "Navigation") { Mode = PXBaseRedirectException.WindowMode.NewWindow };
		}

		/// <inheritdoc/>
		public override async Task<MappedPriceList> PullEntity(string externID, string externalInfo, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<MappedPriceList> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		protected virtual async Task<PriceListGQL> GetPriceListByID(string priceListId, CancellationToken cancellationToken = default)
		{
			return await priceListDataGQLProvider.GetPriceListByID(priceListId, true, true, cancellationToken, nameof(PriceListGQL.Id), nameof(PriceListGQL.Currency), nameof(PriceListGQL.Name),
				nameof(PriceListGQL.Catalog), nameof(PriceListGQL.QuantityRules), nameof(PriceListGQL.Prices), nameof(PriceListPriceGQL.Variant), nameof(ProductVariantGQL.Product),
				nameof(PriceListPriceGQL.QuantityPriceBreaks), nameof(CompanyLocationCatalogGQL.Publication));

		}

		protected virtual async Task<List<string>> GetStoreCurrencies()
		{
			List<string> currencies = new List<string>();

			var shopInfo = await priceListDataGQLProvider.GetShop();
			currencies.Add(shopInfo.CurrencyCode);
			if (shopInfo?.CurrencySettings?.Nodes?.Count() > 0)
			{
				currencies.AddRange(shopInfo.CurrencySettings.Nodes.Where(x => x.Enabled).Select(x => x.CurrencyCode));
			}

			return currencies;
		}

		#endregion

		#region Import

		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPPriceListEntityBucket bucket, BCSyncStatus status, CancellationToken cancellationToken = default)
		{
			var externIds = status.ExternID.Split(',');
			foreach (var externID in externIds)
			{
				var priceList = await GetPriceListByID(externID.KeySplit(1, externID));
				if (priceList != null)
					bucket.ExistingPriceList.Add(priceList);
			}
			bucket.PriceList = bucket.PriceList.Set(new PriceListGQL(), status.ExternID, null, DateTime.Now);
			return EntityStatus.None;
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPPriceListEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		#endregion

		#region Export

		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			var existingSyncRecords = GetBCSyncStatusResult(Operation.EntityType, (int?)null).Select(x => x.GetItem<BCSyncStatus>())?.ToList();

			var priceClassRecords = priceListInternalDataProvider.GetPriceClasses(this);
			foreach (var priceClassItem in priceClassRecords)
			{
				//The data in existingRecord may change after EnsureStatus, we should save the Status first to do the comparison later
				var existingRecord = existingSyncRecords?.FirstOrDefault(x => x.LocalID == priceClassItem.NoteID);
				var existingRecordStatus = existingRecord?.Status;
				MappedPriceList mapped = new MappedPriceList(priceClassItem, priceClassItem.NoteID, (new[] { priceClassItem.LastModifiedDateTime, priceClassItem.LastModifiedDateTimeForDetails }).Max());
				EntityStatus status = EnsureStatus(mapped, SyncDirection.Export);

				//Update the graph timestamp first, ensure the timestamp is up-to-date;
				this.SelectTimeStamp();

				if (status == EntityStatus.Deleted) status = EnsureStatus(mapped, SyncDirection.Export, resync: true);

				if (existingRecord != null)
				{
					//For filtered record, if it has synced before, we should change its status to Prepared and set the Catalog status to Archived in Shopify, and then change its status back to Filtered
					if (status == EntityStatus.Filtered && existingRecordStatus.IsIn(BCSyncStatusAttribute.Pending, BCSyncStatusAttribute.Synchronized) && existingRecord.ExternID != null)
					{

						EnsureStatus(mapped, SyncDirection.Export, filter: false, resync: true);
					}
					existingSyncRecords.Remove(existingRecord);
				}
			}

			if (existingSyncRecords?.Count > 0)
			{
				//For the records that don't exist in the above fetching result, we should force re-sync them in case to delete the associated exported records in Shopify
				foreach (var existingStatus in existingSyncRecords.Where(x => x.Status.IsIn(BCSyncStatusAttribute.Pending, BCSyncStatusAttribute.Synchronized) && x.ExternID != null))
				{
					MappedPriceList mapped = new MappedPriceList(null, existingStatus.LocalID, existingStatus.LastModifiedDateTime);
					EntityStatus status = EnsureStatus(mapped, SyncDirection.Export, filter: false, resync: true);
				}
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(SPPriceListEntityBucket bucket, BCSyncStatus status, CancellationToken cancellationToken = default)
		{
			MappedPriceList mapped = null;
			var existingStatus = status.Status;

			var matchedPriceClass = priceListInternalDataProvider.GetPriceClass(this, status.LocalID.Value);
			//For the price class doesn't exist in the filter list, we should delete the exported data in Shopify
			if (matchedPriceClass == null)
			{
				PriceListSalesPrice deletedPriceList = new PriceListSalesPrice() { NoteID = status.LocalID, Deleted = true };
				mapped = bucket.PriceList = new MappedPriceList(deletedPriceList, status.LocalID, status.LastModifiedDateTime);
				return EnsureStatus(mapped, SyncDirection.Export, filter: false, resync: true);
			}

			var salesPriceList = priceListInternalDataProvider.GetSalesPrices(this, status.LocalID.Value);
			matchedPriceClass.SalesPriceDetails = salesPriceList?.ToList();

			mapped = bucket.PriceList = bucket.PriceList.Set(matchedPriceClass, matchedPriceClass.NoteID, (new[] { matchedPriceClass.LastModifiedDateTime, matchedPriceClass.LastModifiedDateTimeForDetails }).Max());
			var ensureStatus = EnsureStatus(mapped, SyncDirection.Export);

			//Update the graph timestamp first, ensure the timestamp is up-to-date;
			this.SelectTimeStamp();

			if (ensureStatus == EntityStatus.Filtered && Operation.SyncMethod != SyncMode.Force)
			{
				//If record is filtered out but it has synced to Shopify, we should update the PriceList status to Archive in Shopify
				if (status?.ExternID != null && (existingStatus == BCSyncStatusAttribute.Pending || existingStatus == BCSyncStatusAttribute.Synchronized))
				{
					matchedPriceClass.Filtered = true;
					return EnsureStatus(mapped, SyncDirection.Export, filter: false, resync: true);
				}
				else
				{
					//If record has been filtered and not in the force sync mode, skip the CustomerLocation part to improve the performance
					return ensureStatus;
				}
			}

			EnsureAssociatedCompanyStatus(bucket, matchedPriceClass.PriceClassID);

			return ensureStatus;
		}

		/// <summary>
		/// Check the Locations that involves in the PriceClass, If the location doesn't sync before, should add to the list and sync it first
		/// </summary>
		/// <param name="bucket"></param>
		/// <param name="priceClassID"></param>
		protected virtual void EnsureAssociatedCompanyStatus(SPPriceListEntityBucket bucket, string priceClassID)
		{
			var customerLocations = priceListInternalDataProvider.GetCustomerLocationsWithPriceClass(this, priceClassID);
			foreach (var location in customerLocations ?? Enumerable.Empty<CustomerLocation>())
			{
				var companyStatus = BCSyncStatus.LocalIDIndex.Find(this, Operation.ConnectorType, Operation.Binding, BCEntitiesAttribute.Company, location.CustomerNoteID);

				//If the parent Company is not in the correct status, skip the locations in the PriceList.
				if (companyStatus != null && (companyStatus.Deleted == true || companyStatus.Status == BCSyncStatusAttribute.Deleted || companyStatus.Status == BCSyncStatusAttribute.Skipped || companyStatus.Status == BCSyncStatusAttribute.Invalid ||
					companyStatus.Status == BCSyncStatusAttribute.Aborted || companyStatus.Status == BCSyncStatusAttribute.Filtered))
				{
					continue;
				}

				BCSyncDetail locationStatus = null;
				if (companyStatus != null && location.NoteID?.Value != null)
				{
					locationStatus = BCSyncDetail.LocalIndex.Find(this, companyStatus.SyncID, BCEntitiesAttribute.CompanyLocation, location.NoteID.Value.Value);
				}

				if (companyStatus == null || string.IsNullOrEmpty(companyStatus.ExternID) || locationStatus?.ExternID == null)
				{
					MappedCompany company = new MappedCompany(new Core.API.Customer() { NoteID = location.CustomerNoteID.ValueField() }, location.CustomerNoteID, location.LastModifiedDateTime.Value);
					EnsureStatus(company, SyncDirection.Export, filter: true, resync: true);
					bucket.Companies.Add(company);
				}

				bucket.CustomerLocations.Add(location);
			}
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPPriceListEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			var local = (PriceListSalesPrice)bucket.Primary.Local;
			List<string> currencies = await GetStoreCurrencies();

			//If PriceClass has been removed in the export list, or no SalesPrice in the PriceClass, should delete the previous exported data in Shopify
			if (local.Deleted == true)
			{
				HandleDeletedPriceList(bucket);
			}
			else if (local.Filtered == true)
			{
				HandleFilteredPriceList(bucket);
			}
			else
			{
				var associatedLocations = priceListInternalDataProvider.GetBCSyncDetailsForLocations(this, Operation, bucket.CustomerLocations?.Select(x => x.NoteID.Value)?.ToArray()).ToList();
				var notSupportCurrencies = new List<string>();
				var groupByCurrency = local.SalesPriceDetails.GroupBy(x => x.CurrencyID.Value);

				foreach (var groupItem in groupByCurrency)
				{
					var currencyCode = groupItem.Key;
					var priceListName = $"{local.PriceClassID}-{currencyCode}";

					if (!groupItem.IsEmpty())
					{
						if (groupItem.All(x => x.BreakQty.Value % 1 != 0))
						{
							bucket.PriceListsErrors.PriceListCannotBeImported.Add(priceListName);
							continue;
						}

					}

					if (currencies.Any(x => string.Equals(x, currencyCode, StringComparison.OrdinalIgnoreCase)) != true)
					{
						bucket.PriceListsErrors.NotSupportCurrencies.Add(currencyCode);
						continue;
					}

					PriceListGQL matchedExistingItem = bucket.ExistingPriceList?.FirstOrDefault(x => x != null && (string.Equals(x.Name, priceListName, StringComparison.OrdinalIgnoreCase) || string.Equals(x.Currency, currencyCode, StringComparison.OrdinalIgnoreCase)));
					//If no existing record, try to use title to search the record in Shopify side
					if (matchedExistingItem == null)
					{
						CatalogsQueryFilter queryFilter = new() { Title = FilterArgument<string>.New(priceListName) };
						var similarCatalog = (await priceListDataGQLProvider.GetCatalogs(queryFilter, true)).FirstOrDefault();
						if (similarCatalog?.PriceList != null)
						{
							matchedExistingItem = await GetPriceListByID(similarCatalog.PriceList.Id);
						}
					}

					var mutationPackage = new PriceListMutationPackage();
					mutationPackage.PriceListName = priceListName;
					bool isExistingItem = matchedExistingItem != null;

					//For new PriceList creation
					if (!isExistingItem)
					{
						mutationPackage.CatalogCreation = new()
						{
							Context = new CatalogContextInput() { CompanyLocationIds = associatedLocations?.Select(x => x.ExternID?.ConvertIdToGid(ShopifyGraphQLConstants.Objects.CompanyLocation)).ToList() ?? new List<string>() },
							Status = CatalogStatusGQL.Active,
							Title = priceListName
						};

						mutationPackage.PriceListCreation = new()
						{
							Currency = currencyCode,
							Name = priceListName
						};
					}
					else //For PriceList update
					{
						mutationPackage.CatalogUpdate = new()
						{
							Context = new CatalogContextInput() { CompanyLocationIds = associatedLocations?.Select(x => x.ExternID?.ConvertIdToGid(ShopifyGraphQLConstants.Objects.CompanyLocation)).ToList() ?? new List<string>() },
							Status = matchedExistingItem.Catalog?.Status == CatalogStatusGQL.Draft ? CatalogStatusGQL.Draft : CatalogStatusGQL.Active,
							PublicationId = matchedExistingItem.Catalog.Publication?.Id,
							Title = priceListName
						};
						mutationPackage.CatalogId = matchedExistingItem.Catalog.Id;
						mutationPackage.PriceListId = matchedExistingItem.Id;
						mutationPackage.ExistingPriceListData = matchedExistingItem;

						if (!string.IsNullOrWhiteSpace(matchedExistingItem.Catalog?.Publication?.Id))
						{
							var publication =
								await priceListDataGQLProvider.GetPublicationById(
									matchedExistingItem.Catalog.Publication.Id, cancellationToken: cancellationToken);

							mutationPackage.ProductIdsAlreadyPresent.AddRange(publication.ProductsList.Select(x => x.Id));
						}
					}

					mutationPackage.CustomerPriceClass = local.PriceClassID;

					HandleSalesPriceDetails(mutationPackage, groupItem, bucket.PriceListsErrors);

					//delete external prices that are delted in ERP
					HandleExistingItemToDelete(mutationPackage);

					//if no SalesPrice items can be exported, skip it.
					if (!isExistingItem && mutationPackage.QuantityPricingByVariantUpdateInput == null)
						continue;

					bucket.PriceListMutationPackages.Add(mutationPackage);
				}

				ConstructWarningMessages(bucket, groupByCurrency);

				//Delete existing records if they are all deleted from ERP
				if (groupByCurrency.Count() == 0)
					HandleRestExistingPriceList(bucket, associatedLocations);

				if(bucket.PriceListMutationPackages.Any())
					await ValidateCompanyLocations(associatedLocations, cancellationToken);
			}
		}


		#region Mapping methods

		/// <summary>
		/// Validate the Company Locations that associated with the current PriceList
		/// </summary>
		/// <param name="associatedLocations">The List of CompanyLocation sync record</param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns></returns>
		public virtual async Task ValidateCompanyLocations(IEnumerable<BCSyncDetail> associatedLocations, CancellationToken cancellationToken = default)
		{
			if (associatedLocations.IsNullOrEmpty())
				return;

			IEnumerable<string> locationIds = associatedLocations.Select(x => x.ExternID);
			CompanyLocationsQueryFilter filterQuery = new()
			{
				Ids = FilterArgument<string>.New(string.Join(", ", locationIds))
			};
			List<CompanyLocationDataGQL> locations = (await companyGQLDataProvider.GetCompanyLocationsAsync(filterQuery, cancellationToken)).ToList();

			//If location qty from Shopify store are the same, that means all locations are activated and we can use them in the PriceList
			if (locations?.Count() == locationIds.Count())
				return;

			List<int?> missingLocationSyncIds = associatedLocations
				.Where(syncDetail => locations.Any(loc => loc.Id.ConvertGidToId() == syncDetail.ExternID) == false)
				.Select(syncDetail => syncDetail.SyncID)
				.ToList();
			var assciatedCompanyIds = SelectFrom<BCSyncStatus>
				.Where<BCSyncStatus.syncID.IsIn<PX.Data.BQL.P.AsInt>>
				.View
				.Select(this, missingLocationSyncIds)
				.RowCast<BCSyncStatus>()
				.Select(syncRecord => syncRecord.ExternID)
				.ToList();

			throw new PXException(ShopifyMessages.PriceListWithInvalidLocations, string.Join(BCConstants.Comma, assciatedCompanyIds));
		}

		/// <summary>
		/// Construct list of warning messages
		/// </summary>
		/// <param name="bucket"></param>
		/// <param name="groupByCurrency"></param>
		protected virtual void ConstructWarningMessages(SPPriceListEntityBucket bucket, IEnumerable<IGrouping<string, SalesPriceDetail>> groupByCurrency)
		{
			PriceListSalesPrice local = (PriceListSalesPrice)bucket.Primary.Local;
			PriceListsErrors messageHelper = bucket.PriceListsErrors;
			string priceClassID = local.PriceClassID;
			string storeName = GetBinding().BindingName;
			if (messageHelper.PriceListCannotBeImported.Any())
			{
				bucket.SyncMessage.Add(PXMessages.LocalizeFormatNoPrefixNLA(ShopifyMessages.PriceListNoItemExported, string.Join(ValueSeparator, messageHelper.PriceListCannotBeImported), priceClassID));
				bucket.PriceListMutationPackages.RemoveAll(x => messageHelper.PriceListCannotBeImported.Contains(x.PriceListName));
			}
			else if (local.SalesPriceDetails.Any() // Make Sync record invalid if  all the price records are invalid
				&& bucket.PriceListMutationPackages.SelectMany(x => x.QuantityPricingByVariantUpdateInput.QuantityRulesToAdd).Count() == 0
				&& bucket.PriceListMutationPackages.SelectMany(x => x.QuantityPricingByVariantUpdateInput.QuantityPriceBreaksToDelete).Count() == 0
				&& bucket.PriceListMutationPackages.SelectMany(x => x.QuantityPricingByVariantUpdateInput.QuantityRulesToDeleteByVariantId).Count() == 0
				&& bucket.PriceListMutationPackages.SelectMany(x => x.QuantityPricingByVariantUpdateInput.PricesToDeleteByVariantId).Count() == 0)
			{
				bucket.SyncMessage.Add(PXMessages.LocalizeFormatNoPrefixNLA(ShopifyMessages.PriceListNoItemExported, priceClassID));
				bucket.SyncStatus = EntityStatus.Invalid;
				bucket.PriceListMutationPackages.Clear();
			}

			// warning for not supported currencies
			if (messageHelper.NotSupportCurrencies.Count > 0)
			{
				bucket.SyncMessage.Add(PXMessages.LocalizeFormatNoPrefixNLA(ShopifyMessages.PriceListNotSupportCurrency, priceClassID, string.Join(ValueSeparator, messageHelper.NotSupportCurrencies), storeName));
				if (messageHelper.NotSupportCurrencies.Count == groupByCurrency.Count())
				{
					bucket.SyncStatus = EntityStatus.Invalid;
				}
			}

			// warning if all inventories exceeds break qty limit of 11
			if (messageHelper.InventoriesExceedingBrkqtyLimit.Any())
			{
				bucket.SyncMessage.Add(PXMessages.LocalizeFormatNoPrefixNLA(ShopifyMessages.MoreThan11TierPriceList, priceClassID));
				Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Primary), ShopifyMessages.MoreThan11TierPriceListLog, storeName, priceClassID, string.Join(ValueSeparator, messageHelper.InventoriesExceedingBrkqtyLimit));
			}

			string pricelists;

			// warning for min max range and fractional breakqty detail for specific inventories
			foreach (var error in messageHelper.PriceListsDetailsErrors.GroupBy(x => x.PriceListErrorType))
			{
				var filteredPriceLists = error.Where(x => !messageHelper.PriceListCannotBeImported.Contains(x.PriceListName));
				if (filteredPriceLists.Any())
				{

					string warningMessage = null;
					pricelists = string.Join(ValueSeparator, filteredPriceLists.Select(x => x.PriceListName).Distinct());
					switch (error.Key)
					{
						case PriceListErrorType.Fractional:
							{
								warningMessage = ShopifyMessages.PriceListBrkQtyFractional;
								LogMessages(priceClassID, storeName, filteredPriceLists, ShopifyMessages.PriceListBrkQtyFractionalLog);

								break;
							}
						case PriceListErrorType.Incremental:
							{
								warningMessage = ShopifyMessages.PriceListNotMultipleOfIncrement;
								foreach (var pricelist in filteredPriceLists.GroupBy(x => new { x.PriceListName, x.IncrementalValue }))
								{
									if (!pricelist.Any()) continue;
									Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Primary), ShopifyMessages.PriceListNotMultipleOfIncrementLog, storeName, pricelist.Key.PriceListName, priceClassID, pricelist.Key.IncrementalValue, string.Join(ValueSeparator, pricelist.SelectMany(x => x.Inventories).Distinct()));
								}

								break;
							}
						case PriceListErrorType.Maximum:
							{
								warningMessage = ShopifyMessages.PriceListBrkQtyGreaterThanMax;
								LogMessages(priceClassID, storeName, filteredPriceLists, ShopifyMessages.PriceListBrkQtyGreaterThanMaxLog);

								break;
							}
					}
					bucket.SyncMessage.Add(PXMessages.LocalizeFormatNoPrefixNLA(warningMessage, pricelists, priceClassID));

				}
			}

			void LogMessages(string priceClassID, string storeName, IEnumerable<PriceListsDetailsErrors> filteredPriceLists, string logMessage)
			{
				foreach (var pricelist in filteredPriceLists)
				{
					Logger.LogCommerceInfo(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Primary), logMessage, storeName, pricelist.PriceListName, priceClassID, string.Join(ValueSeparator, pricelist.Inventories));
				}
			}
		}

		protected virtual void HandleDeletedPriceList(SPPriceListEntityBucket bucket)
		{
			if (bucket.ExistingPriceList?.Count() > 0)
			{
				bucket.PriceListMutationPackages.AddRange(bucket.ExistingPriceList.Select(x => new PriceListMutationPackage()
				{
					PriceListToDelete = true,
					CatalogId = x.Catalog.Id,
					PriceListId = x.Id,
					ExistingPriceListData = x
				}));
			}
		}

		protected virtual void HandleFilteredPriceList(SPPriceListEntityBucket bucket)
		{
			if (bucket.ExistingPriceList?.Count() > 0)
			{
				//If PriceClass has been filtered out, set the Catalog status to Archived in Shopify.
				bucket.PriceListMutationPackages.AddRange(bucket.ExistingPriceList.Select(x => new PriceListMutationPackage()
				{
					PriceListToArchived = true,
					CatalogId = x.Catalog.Id,
					PriceListId = x.Id,
					CatalogUpdate = new CatalogUpdateInput()
					{
						Status = CatalogStatusGQL.Archived
					},
					ExistingPriceListData = x
				}));
			}
		}

		/// <summary>
		/// Handle the rest existing PriceLists that exported before but no more exist in the current sync
		/// </summary>
		/// <param name="bucket"></param>
		/// <param name="associatedLocations"></param>
		protected virtual void HandleRestExistingPriceList(SPPriceListEntityBucket bucket, IEnumerable<BCSyncDetail> associatedLocations)
		{
			if (bucket.ExistingPriceList.Count > 0)
			{
				foreach (var oneExistingPriceList in bucket.ExistingPriceList)
				{
					if (bucket.PriceListMutationPackages.Any(x => x.ExistingPriceListData?.Id == oneExistingPriceList.Id) != true &&
						oneExistingPriceList.QuantityRulesList.Count() > 0)
					{
						PriceListMutationPackage mutationPackage = new()
						{
							CatalogId = oneExistingPriceList.Catalog?.Id,
							PriceListId = oneExistingPriceList.Id,
							ExistingPriceListData = oneExistingPriceList
						};
						mutationPackage.CatalogUpdate = new()
						{
							Context = new() { CompanyLocationIds = associatedLocations?.Select(x => x.ExternID?.ConvertIdToGid(ShopifyGraphQLConstants.Objects.CompanyLocation)).ToList() ?? new List<string>() },
							Status = oneExistingPriceList.Catalog?.Status ?? CatalogStatusGQL.Active,
							PublicationId = oneExistingPriceList.Catalog.Publication?.Id,
							Title = oneExistingPriceList.Catalog?.Title
						};

						bucket.PriceListMutationPackages.Add(mutationPackage);
						HandleExistingItemToDelete(mutationPackage);

					}
				}
			}
		}

		protected virtual void HandleSalesPriceDetails(PriceListMutationPackage mutationPackage, IGrouping<string, SalesPriceDetail> groupedItems, PriceListsErrors messageHelper)
		{
			mutationPackage.QuantityPricingByVariantUpdateInput = new();
			Dictionary<int, HashSet<string>> inventoriesNotMultipleOfIncrement = new();
			HashSet<string> inventorieswithBrkQtyFractional = new();
			HashSet<string> inventoriesGreaterThanMax = new();
			int invalidDetailsCounter = 0;
			int counter;
			var now = CreateTime.Date;

			var bcSyncDetailsForItems = priceListInternalDataProvider.GetBCSyncDetailsForInventoryItem(this, Operation, groupedItems.Select(x => x?.InventoryNoteID).Distinct().ToArray());
			string pricelistName = mutationPackage.PriceListName;

			var groupByItem = groupedItems.GroupBy(x => x.InventoryNoteID.Value);
			foreach (var sameInventoryItems in groupByItem)
			{
				counter = 0;
				List<SalesPriceDetail> salesPriceDetails = sameInventoryItems.Where(x => x.Isvariant != true).ToList();
				if (salesPriceDetails.IsEmpty())
					salesPriceDetails = sameInventoryItems.ToList();

				if (salesPriceDetails.IsEmpty()) continue;

				var pair = bcSyncDetailsForItems.FirstOrDefault(x => x.Detail.LocalID == sameInventoryItems.Key);

				//Should skip this SalesPriceItem if the associated inventory item doesn't export to Shopify.
				if (pair?.Detail == null)
				{
					continue;
				}

				var existingExportedItem = pair.Detail;

				var externProductId = pair.ExternalProductId;
				string externVariantID = existingExportedItem.ExternID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.ProductVariant);
				var existingMinimumQuantity = mutationPackage.ExistingPriceListData?.QuantityRulesList?.FirstOrDefault(x => x.ProductVariant?.Id == externVariantID);
				var existingVolumePricing = mutationPackage.ExistingPriceListData?.PricesList?.Where(x => x.Variant.Id == externVariantID).SelectMany(x => x.QuantityPriceBreaksList);

				var FilteredSalesPriceDetails = GetMostMatchedSalesPriceItem(salesPriceDetails);
				string inventoryId = FilteredSalesPriceDetails.FirstOrDefault()?.InventoryID?.Value;
				if (FilteredSalesPriceDetails.Count > ShopifyGraphQLConstants.BreakQtyLimit)
				{
					messageHelper.InventoriesExceedingBrkqtyLimit.Add(inventoryId);
				}
				FilteredSalesPriceDetails = FilteredSalesPriceDetails.OrderBy(x => x.BreakQty.Value).ToList();
				mutationPackage.SalesPriceMappings[externVariantID] = new();
				mutationPackage.ExternalProductIdsToPersist.Add(externProductId);

				if (salesPriceDetails.All(x => x.ExpirationDate?.Value < now))
					mutationPackage.ProductIdsWithExpiredPrices.Add(externProductId);

				foreach (var salesPriceDetail in FilteredSalesPriceDetails)
				{

					if (++counter > ShopifyGraphQLConstants.BreakQtyLimit) break;

					//validations on sales Price details
					if (!IsValidFractionalBrkQty(salesPriceDetail.BreakQty.Value.Value, inventoryId, inventorieswithBrkQtyFractional))
					{
						invalidDetailsCounter++;
						continue;
					}

					if (!salesPriceDetail.BreakQty.Value.Value.TryConvertToInt32(out int min)) continue;

					if (!IsValidBrkQtyRange(min, existingMinimumQuantity, inventoryId, inventoriesGreaterThanMax, inventoriesNotMultipleOfIncrement))
					{
						invalidDetailsCounter++;
						continue;
					}

					// map minimum qty  else map it to break quantity
					if (!mutationPackage.QuantityPricingByVariantUpdateInput.QuantityRulesToAdd.Any(x => x.VariantId == externVariantID))
					{
						MapQuantityRulesToAdd(mutationPackage, externVariantID, existingMinimumQuantity, min);
						MapPricesToAdd(mutationPackage, externVariantID, salesPriceDetail);
					}
					else
					{
						MapQuantityPriceBreaks(mutationPackage, externVariantID, min, salesPriceDetail.CurrencyID.Value, salesPriceDetail.Price.Value);
					}

					mutationPackage.SalesPriceMappings[externVariantID].Add(salesPriceDetail);
				}

				// reset minimum to 1 in case if salesprice is expired
				if (!mutationPackage.QuantityPricingByVariantUpdateInput.QuantityRulesToAdd.Any(x => x.VariantId == externVariantID) && existingMinimumQuantity != null)
				{
					int expiredCount = salesPriceDetails.Count(salesPriceDetail => salesPriceDetail.ExpirationDate?.Value != null && salesPriceDetail.ExpirationDate?.Value < DateTime.Now.Date);
					if (expiredCount > 0 && expiredCount == salesPriceDetails.Count())
					{
						ResetMinQuantity(mutationPackage, externVariantID, existingMinimumQuantity);
					}
				}

				if (existingVolumePricing != null)
					MapQuantityPriceBreaksToDelete(mutationPackage, existingVolumePricing);
			}

			if (invalidDetailsCounter != 0 && invalidDetailsCounter == groupedItems.Count())
				messageHelper.PriceListCannotBeImported.Add(pricelistName);

			if (inventoriesNotMultipleOfIncrement.Any())
				foreach (var item in inventoriesNotMultipleOfIncrement)
					messageHelper.PriceListsDetailsErrors.Add(CreatePriceListError(PriceListErrorType.Incremental,
						 item.Value, pricelistName, item.Key.ToString()));

			if (inventoriesGreaterThanMax.Any())
				messageHelper.PriceListsDetailsErrors.Add(CreatePriceListError(PriceListErrorType.Maximum,
					 inventoriesGreaterThanMax, pricelistName));

			if (inventorieswithBrkQtyFractional.Any())
				messageHelper.PriceListsDetailsErrors.Add(CreatePriceListError(PriceListErrorType.Fractional
					, inventorieswithBrkQtyFractional, pricelistName));
		}

		/// <summary>
		/// reset min quantity in case of expired or delted items in Erp to either 1 or to existing values in SP if breakqty
		/// does not comply with increment
		/// </summary>
		/// <param name="mutationPackage"></param>
		/// <param name="externVariantID"></param>
		/// <param name="existingMinimumQuantity"></param>
		protected virtual void ResetMinQuantity(PriceListMutationPackage mutationPackage, string externVariantID, QuantityRulesGQL existingMinimumQuantity)
		{
			int min = 1;

			if (existingMinimumQuantity != null)
			{
				if (existingMinimumQuantity.Increment > min ||
				min % existingMinimumQuantity.Increment != 0)
				{
					min = existingMinimumQuantity.Minimum.Value;
				}
				else
					mutationPackage.QuantityPricingByVariantUpdateInput.PricesToDeleteByVariantId.Add(externVariantID);
			}
			else
				mutationPackage.QuantityPricingByVariantUpdateInput.PricesToDeleteByVariantId.Add(externVariantID);
			MapQuantityRulesToAdd(mutationPackage, externVariantID, existingMinimumQuantity, min);
		}

		/// <summary>
		/// Validate  fractional break qty
		/// </summary>
		/// <param name="breakQty"></param>
		/// <param name="inventoryID"></param>
		/// <param name="inventorieswithBrkQtyFractional"></param>
		/// <returns></returns>
		protected virtual bool IsValidFractionalBrkQty(decimal breakQty, string inventoryID, HashSet<string> inventorieswithBrkQtyFractional)
		{
			// if break qty is fractional then ignore the record
			if (breakQty % 1 != 0)
			{
				inventorieswithBrkQtyFractional.Add(inventoryID);
				return false;
			}

			return true;
		}

		/// <summary>
		/// validate min and maximum range of break qty
		/// </summary>
		/// <param name="breakQty"></param>
		/// <param name="existingMinimumQuantity"></param>
		/// <param name="inventoryID"></param>
		/// <param name="inventoriesGreaterThanMax"></param>
		/// <param name="inventoriesNotMultipleOfIncrement"></param>
		/// <returns></returns>
		protected virtual bool IsValidBrkQtyRange(int breakQty, QuantityRulesGQL existingMinimumQuantity, string inventoryID,
			HashSet<string> inventoriesGreaterThanMax, Dictionary<int, HashSet<string>> inventoriesNotMultipleOfIncrement)
		{
			if (existingMinimumQuantity != null)
			{
				breakQty = breakQty == 0 ? 1 : breakQty;
				if (existingMinimumQuantity.Increment > breakQty ||
				breakQty % existingMinimumQuantity.Increment != 0)
				{
					if (!inventoriesNotMultipleOfIncrement.ContainsKey(existingMinimumQuantity.Increment))
						inventoriesNotMultipleOfIncrement[existingMinimumQuantity.Increment] = new();
					inventoriesNotMultipleOfIncrement[existingMinimumQuantity.Increment].Add(inventoryID);
					return false;
				}

				if (existingMinimumQuantity.Maximum < breakQty)
				{
					inventoriesGreaterThanMax.Add(inventoryID);
					return false;
				}
			}
			return true;
		}

		/// <summary>
		/// Construct PriceListError object
		/// </summary>
		/// <param name="priceListErrorType"></param>
		/// <param name="inventories"></param>
		/// <param name="pricelistName"></param>
		/// <param name="incrementalValue"></param>
		/// <returns></returns>
		protected virtual PriceListsDetailsErrors CreatePriceListError(PriceListErrorType priceListErrorType, HashSet<string> inventories, string pricelistName, string incrementalValue = null)
		{
			PriceListsDetailsErrors priceListErrors = new()
			{
				IncrementalValue = incrementalValue,
				PriceListName = pricelistName,
				PriceListErrorType = priceListErrorType,
				Inventories = inventories
			};
			return priceListErrors;
		}

		/// <summary>
		/// Map QuantityPriceBreaksToDelete to remove the break quantity that are not present ERP
		/// </summary>
		/// <param name="mutationPackage"></param>
		/// <param name="existingVolumePricing"></param>
		protected virtual void MapQuantityPriceBreaksToDelete(PriceListMutationPackage mutationPackage, IEnumerable<QuantityPriceBreakGQL> existingVolumePricing)
		{
			var toDeleteBreaks = existingVolumePricing.Where(x => !mutationPackage.QuantityPricingByVariantUpdateInput.QuantityPriceBreaksToAdd.Where(b => b.VariantId == x.Id)
								.Select(y => y.MinimumQuantity).Contains(x.MinimumQuantity));
			foreach (var item in toDeleteBreaks)
			{
				mutationPackage.QuantityPricingByVariantUpdateInput.QuantityPriceBreaksToDelete.Add(item.Id);
			}
		}

		/// <summary>
		/// Map MapQuantityRulesToAdd needed to set volume pricing
		/// </summary>
		/// <param name="mutationPackage"></param>
		/// <param name="externVariantID"></param>
		/// <param name="min"></param>
		/// <param name="currency"></param>
		/// <param name="price"></param>
		protected virtual void MapQuantityPriceBreaks(PriceListMutationPackage mutationPackage, string externVariantID, int min, string currency, decimal? price)
		{
			QuantityPriceBreakInput quantityPriceBreakInput = new()
			{
				MinimumQuantity = min,
				Price = new()
				{
					Amount = price,
					CurrencyCode = currency
				},
				VariantId = externVariantID
			};

			mutationPackage.QuantityPricingByVariantUpdateInput.QuantityPriceBreaksToAdd.Add(quantityPriceBreakInput);
		}

		/// <summary>
		/// Map quantityRulesToAdd object needed to set min qty
		/// </summary>
		/// <param name="mutationPackage"></param>
		/// <param name="externVariantID"></param>
		/// <param name="existingMinimumQuantity"></param>
		/// <param name="min"></param>
		protected virtual void MapQuantityRulesToAdd(PriceListMutationPackage mutationPackage, string externVariantID, QuantityRulesGQL existingMinimumQuantity, int min)
		{
			QuantityRuleInput quantityRuleInput = new()
			{
				Maximum = existingMinimumQuantity?.Maximum,
				Increment = existingMinimumQuantity?.Increment ?? 1,
				Minimum = min == 0 ? 1 : min,
				VariantId = externVariantID
			};

			//check if already synced and then Removed from ERp
			mutationPackage.QuantityPricingByVariantUpdateInput.QuantityRulesToAdd.Add(quantityRuleInput);
		}

		/// <summary>
		/// Map prices to add needed to set min qty price
		/// </summary>
		/// <param name="mutationPackage"></param>
		/// <param name="externVariantID"></param>
		/// <param name="salesPriceItem"></param>
		protected virtual void MapPricesToAdd(PriceListMutationPackage mutationPackage, string externVariantID, SalesPriceDetail salesPriceItem)
		{
			PriceListPriceInput priceListPriceInput = new()
			{
				Price = new() { Amount = salesPriceItem.Price.Value.Value, CurrencyCode = salesPriceItem.CurrencyID.Value },
				VariantId = externVariantID
			};
			mutationPackage.QuantityPricingByVariantUpdateInput.PricesToAdd.Add(priceListPriceInput);
		}

		protected virtual List<SalesPriceDetail> GetMostMatchedSalesPriceItem(List<SalesPriceDetail> mainSalesPriceItems)
		{
			// first filter by promotional sales prices
			List<SalesPriceDetail> salesPriceDetails = mainSalesPriceItems.Where(x => x.Promotion.Value == true && !ShouldFilterSalesPriceItem(x)).ToList();


			//then look for  non promotional sales price details 
			salesPriceDetails.AddRange(mainSalesPriceItems.Where(x => x.Promotion.Value == false && !salesPriceDetails.Any(y => y.BreakQty.Value == x.BreakQty.Value)
							&& !ShouldFilterSalesPriceItem(x)));


			//Prioritize break quantity 1 if both non promotional else priortize promotional
			if (salesPriceDetails.Any(x => x.BreakQty.Value == 0) && salesPriceDetails.Any(x => x.BreakQty.Value == 1))
			{
				if (salesPriceDetails.Any(x => x.BreakQty.Value == 0 && x.Promotion.Value == true)
								&& salesPriceDetails.Any(x => x.BreakQty.Value == 1 && x.Promotion.Value == false))
					salesPriceDetails.Remove(salesPriceDetails.FirstOrDefault(x => x.BreakQty.Value == 1));
				else
					salesPriceDetails.Remove(salesPriceDetails.FirstOrDefault(x => x.BreakQty.Value == 0));
			}

			return salesPriceDetails;
		}

		/// <summary>
		/// Handle deletion of breakqty and setting the min quantity to product base price
		/// </summary>
		/// <param name="mutationPackage"></param>
		protected virtual void HandleExistingItemToDelete(PriceListMutationPackage mutationPackage)
		{
			var existingData = mutationPackage?.ExistingPriceListData;
			if (mutationPackage.PriceListId != null)
			{
				var shouldPublishVariantIDs = mutationPackage.QuantityPricingByVariantUpdateInput?.QuantityRulesToAdd.Select(x => x.VariantId).ToList() ?? new();
				var shouldRemoveVariantIDs = existingData.PricesList?.Where(x => x != null && shouldPublishVariantIDs.Contains(x.Variant?.Id) == false).Select(x => x.Variant).ToList();
				if (shouldRemoveVariantIDs?.Count > 0)
				{
					mutationPackage.QuantityPricingByVariantUpdateInput = mutationPackage.QuantityPricingByVariantUpdateInput ?? new();
					foreach (var toRemoveVariantId in shouldRemoveVariantIDs)
					{
						if (mutationPackage.SalesPriceMappings.ContainsKey(toRemoveVariantId.Id)) continue;
						var existingMinimumQuantity = mutationPackage.ExistingPriceListData.QuantityRulesList.FirstOrDefault(x => x.ProductVariant.Id == toRemoveVariantId.Id);
						if (existingMinimumQuantity == null) continue;

						ResetMinQuantity(mutationPackage, toRemoveVariantId.Id, existingMinimumQuantity);


						var existingVolumePricing = mutationPackage.ExistingPriceListData.PricesList.Where(x => x.Variant.Id == toRemoveVariantId.Id).SelectMany(x => x.QuantityPriceBreaksList);
						MapQuantityPriceBreaksToDelete(mutationPackage, existingVolumePricing);
					}
				}
			}
		}

		/// <summary>
		/// Validate the SalesPriceDetail. If the condition doesn't match, system will ignore it; otherwise will export to Shopify
		/// </summary>
		/// <param name="salesPriceDetail"></param>
		/// <returns></returns>
		protected virtual bool ShouldFilterSalesPriceItem(SalesPriceDetail salesPriceDetail)
		{
			//Only Sales UOM can be exported. If the Sales UOM is not used, these records will be ignored if not already present, if it is already present, then would be removed from the Price list on Shopify store side.
			if (salesPriceDetail.UOM?.Value == null || !string.Equals(salesPriceDetail.UOM.Value, salesPriceDetail.SalesUnit, StringComparison.OrdinalIgnoreCase))
				return true;

			//Warehouse should be null.If the warehouse is specified, these records will be ignored if not already present, if it is already present, then would be removed.
			if (salesPriceDetail.Warehouse != null)
				return true;

			//If effective date is in a future, then the record will be ignored if not already present, if it is already present, then would be removed.
			if (salesPriceDetail.EffectiveDate?.Value != null && salesPriceDetail.EffectiveDate?.Value > DateTime.Now.Date)
				return true;

			//If the expired date is specified, the Connector should process and export these records, when the date becomes expired, ERP will delete such records
			if (salesPriceDetail.ExpirationDate?.Value != null && salesPriceDetail.ExpirationDate?.Value < DateTime.Now.Date)
			{
				return true;
			}

			return false;
		}

		#endregion

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPPriceListEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			MappedPriceList obj = bucket.PriceList;
			int deletedPackages = 0; //If all PriceLists have been deleted, should change the sync record to Deleted status.
			int filteredPackages = 0; //If all PriceLists have been filtered, should change the sync record to Filtered status.
			if (bucket.PriceListMutationPackages?.Count > 0)
			{
				foreach (var oneMutationPackage in bucket.PriceListMutationPackages)
				{
					if (oneMutationPackage.PriceListToDelete)
					{
						//We will delete the catalog
						await priceListDataGQLProvider.DeleteCatalog(oneMutationPackage.CatalogId, true, cancellationToken);
						deletedPackages++;

						continue;
					}

					if (oneMutationPackage.PriceListId == null)
					{
						await CreatePriceList(oneMutationPackage, cancellationToken);
					}
					else
					{
						if (oneMutationPackage.PriceListToArchived)
						{
							filteredPackages++;
						}
						await UpdatePriceList(oneMutationPackage, cancellationToken);
					}
				}

				obj.ClearDetails();
				//Handle externalID and sync status/details
				obj.ExternID = GetCombinedExternID(bucket, out string description);
				obj.AddExtern(null, obj.ExternID, description, DateTime.Now);

				HandleExportedDetails(bucket);
			}

			if (deletedPackages > 0 && deletedPackages == bucket.PriceListMutationPackages.Count)
			{
				DeleteStatus(obj, BCSyncOperationAttribute.LocalDelete, null);
			}
			else if (filteredPackages > 0 && filteredPackages == bucket.PriceListMutationPackages.Count)
			{
				SynchronizeStatus(obj, BCSyncOperationAttribute.LocalUpdate, BCSyncStatusAttribute.Filtered, bucket.SyncMessage.JoinToString(MessageSeparator));
			}
			else if (bucket.SyncStatus != null && bucket.SyncStatus == EntityStatus.Invalid)
			{
				SetInvalidStatus(obj, bucket.SyncMessage.JoinToString(MessageSeparator));
			}
			else
				UpdateSyncStatusSucceeded(obj, operation, bucket.SyncMessage.JoinToString(MessageSeparator));
		}

		protected virtual async Task CreatePriceList(PriceListMutationPackage mutationPackage, CancellationToken cancellationToken = default)
		{
			var publication = await priceListDataGQLProvider.CreatePublication(new PublicationCreateInput(), cancellationToken);
			if (publication != null)
			{
				mutationPackage.CatalogCreation.PublicationId = publication.Id;

				await UpdatePublication(publication.Id, mutationPackage, cancellationToken);
			}
			mutationPackage.CatalogData = await priceListDataGQLProvider.CreateCatalog(mutationPackage.CatalogCreation, cancellationToken);
			if (mutationPackage.CatalogData?.Id != null)
			{
				mutationPackage.CatalogId = mutationPackage.CatalogData.Id;
				mutationPackage.PriceListCreation.CatalogId = mutationPackage.CatalogId;
				mutationPackage.PriceListData = await priceListDataGQLProvider.CreatePriceList(mutationPackage.PriceListCreation, cancellationToken);
				mutationPackage.PriceListId = mutationPackage.PriceListData?.Id;
				if (mutationPackage.PriceListId != null && mutationPackage.QuantityPricingByVariantUpdateInput != null)
				{
					mutationPackage.PriceListPriceDetails = await priceListDataGQLProvider.UpdateQuantityPricingByVariant(mutationPackage.PriceListId, mutationPackage.QuantityPricingByVariantUpdateInput, cancellationToken);
				}
			}
		}

		protected virtual async Task UpdatePriceList(PriceListMutationPackage mutationPackage, CancellationToken cancellationToken = default)
		{
			mutationPackage.PriceListData = mutationPackage.ExistingPriceListData;

			await UpdatePublication(mutationPackage.CatalogUpdate.PublicationId, mutationPackage, cancellationToken);

			await UpdateCatalog(mutationPackage, cancellationToken);

			//Update the price from SalesPrice 
			if (mutationPackage.QuantityPricingByVariantUpdateInput != null)
			{
				mutationPackage.PriceListPriceDetails = await priceListDataGQLProvider.UpdateQuantityPricingByVariant(mutationPackage.PriceListId, mutationPackage.QuantityPricingByVariantUpdateInput, cancellationToken);
			}
		}

		protected virtual async Task UpdateCatalog(PriceListMutationPackage mutationPackage, CancellationToken cancellationToken = default)
		{
			//Update the Catalog
			if (mutationPackage.CatalogUpdate != null)
			{
				mutationPackage.CatalogData = await priceListDataGQLProvider.UpdateCatalog(mutationPackage.CatalogId, mutationPackage.CatalogUpdate, cancellationToken);
			}
		}

		/// <summary>
		/// Perform a call to Shopify GQL API with publicationUpdate payload filled with items to include and exclude
		/// from the price list
		/// </summary>
		/// <param name="publicationId">Publication to amend.</param>
		/// <param name="mutationPackage">Internal container with all changes to persist on Shopify side.</param>
		/// <param name="cancellationToken">Cancellation token.</param>
		protected virtual async Task UpdatePublication(
			string publicationId,
			PriceListMutationPackage mutationPackage,
			CancellationToken cancellationToken)
		{
			(List<string> itemsToAdd, List<string> itemsToRemove) = GetPublicationUpdatePayload(mutationPackage);

			await priceListDataGQLProvider.UpdatePublication(publicationId, itemsToAdd, itemsToRemove, cancellationToken);
		}

		/// <summary>
		/// Determine items to include and exclude on Shopify side
		/// </summary>
		/// <param name="mutationPackage">Internal container with all changes to persist on Shopify side</param>
		/// <returns>A pair of GIDs for items to include and exclude</returns>
		protected virtual (List<string> itemsToAdd, List<string> itemsToRemove) GetPublicationUpdatePayload(PriceListMutationPackage mutationPackage)
		{
			var itemsWithExpiredPrices = mutationPackage.ProductIdsWithExpiredPrices.Distinct()
				.Select(x => x.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product))
				.ToArray();
			// consider existing only items that have non-expired price
			var itemsInPriceList = mutationPackage.ExternalProductIdsToPersist.Distinct()
				.Select(x => x.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Product))
				.Except(itemsWithExpiredPrices)
				.ToArray();

			var itemsToRemove = mutationPackage.ProductIdsAlreadyPresent
				.Except(itemsInPriceList)
				.Distinct().ToList();

			var itemsToAdd = itemsInPriceList
				.Except(mutationPackage.ProductIdsAlreadyPresent)
				.Distinct().ToList();

			return (itemsToAdd, itemsToRemove);
		}

		protected virtual string GetCombinedExternID(SPPriceListEntityBucket bucket, out string description)
		{
			description = string.Join(",", bucket.PriceListMutationPackages.Where(x => x.PriceListToDelete != true && x.CatalogId != null && x.PriceListId != null).Select(x => x.PriceListData?.Name).ToArray());
			var externIdList = bucket.PriceListMutationPackages.Where(x => x.PriceListToDelete != true && x.CatalogId != null && x.PriceListId != null).Select(x => $"{x.CatalogId.ConvertGidToId()};{x.PriceListId.ConvertGidToId()}").ToList();

			return externIdList.Count > 0 ? string.Join(",", externIdList) : string.Empty;
		}

		/// <summary>
		/// Check all exported price details, add each price detail to BCSyncDetail and return the exportedSummaries.
		/// </summary>
		/// <param name="bucket"></param>
		/// <returns></returns>
		protected virtual void HandleExportedDetails(SPPriceListEntityBucket bucket)
		{
			MappedPriceList obj = bucket.PriceList;
			List<string> exportedSummaries = new List<string>();
			foreach (var onePackage in bucket.PriceListMutationPackages.Where(x => x.PriceListToDelete != true && x.PriceListToArchived != true && x.CatalogId != null && x.PriceListId != null))
			{
				int exportedItems = 0;
				if (onePackage.PriceListPriceDetails?.Count() > 0)
				{
					Dictionary<Guid, List<SalesPriceDetail>> matrixItemsCollection = new Dictionary<Guid, List<SalesPriceDetail>>();
					foreach (var oneDetail in onePackage.PriceListPriceDetails)
					{
						if (oneDetail.Id != null && onePackage.SalesPriceMappings.TryGetValue(oneDetail.Id, out var salesPriceList))
						{
							var salesPriceDetail = salesPriceList?.FirstOrDefault();

							if (salesPriceDetail == null) continue;
							var externalKey = new PriceListExternalKey() { PriceListId = onePackage.PriceListId.ConvertGidToId(), ProductID = oneDetail.Product.Id?.ConvertGidToId(), VariantID = oneDetail.Id.ConvertGidToId() };

							obj.AddDetail(BCEntitiesAttribute.BulkPrice, salesPriceDetail.NoteID.Value, externalKey.ToString(), true, salesPriceDetail.InventoryNoteID);
							exportedItems++;
						}
					}

				}

				exportedSummaries.Add($"{onePackage.PriceListData?.Name}: {exportedItems}");
			}
			if (exportedSummaries.Any())
				bucket.SyncMessage.Add(PXMessages.LocalizeFormatNoPrefixNLA(ShopifyMessages.PriceListExportResultMsg, string.Join(ValueSeparator, exportedSummaries)));
		}

		#endregion
	}
}
