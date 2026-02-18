#nullable enable

using PX.Api;
using PX.Commerce.Amazon.API;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Commerce.Objects.Model.ProductAvailabilityServices;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.Processors.ProductAvailability
{
	public class AmazonAvailabilityEntityBucket : EntityBucketBase, IEntityBucket
	{
		public IMappedEntity Primary => Product;
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };
		public MappedAvailability Product;
	}

	[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.ProductAvailability, BCCaptions.ProductAvailability, sortOrder: 60,
		IsInternal = false,
		Direction = SyncDirection.Export,
		PrimaryDirection = SyncDirection.Export,
		PrimarySystem = PrimarySystem.Local,
		PrimaryGraph = typeof(PX.Objects.IN.InventorySummaryEnq),
		ExternTypes = new Type[] { },
		LocalTypes = new Type[] { },
		AcumaticaPrimaryType = typeof(PX.Objects.IN.InventoryItem),
		URL = "/skucentral?mSku={0}",
		Requires = new string[] { BCEntitiesAttribute.ProductLinkingOnly }
	)]
	public class AmazonAvailabilityProcessor : AvailabilityProcessorBase<AmazonAvailabilityProcessor, AmazonAvailabilityEntityBucket, MappedAvailability>, IProcessor
	{

		[InjectDependency]
		public Func<IAmazonRestClient, JsonFeedData, IJsonFeedDataProvider> JsonFeedDataProviderFactory { get; set; }

		public IJsonFeedDataProvider JsonFeedDataProvider;
		[InjectDependency]
		public IAmazonReportReader ReportReader { get; set; }

		public async override Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation);
			var client = ((AmazonConnector)iconnector).GetRestClient(GetBindingExt<BCBindingAmazon>(), GetBinding());
			JsonFeedData feedData = new()
			{
				Marketplace = GetBindingExt<BCBindingAmazon>().Marketplace,
				SellerId = GetBindingExt<BCBindingAmazon>().SellerPartnerId,
				FeedType = FeedTypes.JSON_LISTINGS_FEED
			};
			JsonFeedDataProvider = JsonFeedDataProviderFactory(client, feedData);
		}

		#region Export

		public override async Task FetchBucketsExport(CancellationToken cancellationToken = default)
		{
			DateTime? startDateTime = Operation.PrepareMode == PrepareMode.Incremental ? GetEntityStats()?.LastIncrementalExportDateTime : Operation.StartDate;
			DateTime? endDateTime = Operation.EndDate;

			IEnumerable<StorageDetailsResult> stockItemAvailavilityResult = Enumerable.Empty<StorageDetailsResult>();
			if (GetEntity(BCEntitiesAttribute.ProductLinkingOnly)?.IsActive == true)
			{
				stockItemAvailavilityResult = base.FindImplementation<IStockItemFetchAvailabilityService<StorageDetailsResult>>().Select(startDateTime, endDateTime);
			}

			foreach (StorageDetailsResult lineItem in stockItemAvailavilityResult)
			{
				if (lineItem.IsTemplate.Value == true)
					continue;

				MappedAvailability obj = CreateMappedObject(lineItem);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);
				if (status == EntityStatus.Deleted) EnsureStatus(obj, SyncDirection.Export, resync: true);
			}
		}

		public override MappedAvailability CreateMappedObject(StorageDetailsResult storageDetailsResult) =>
			new(storageDetailsResult, storageDetailsResult.InventoryNoteID.Value, storageDetailsResult.LastModifiedDateTime.Value, storageDetailsResult.ParentSyncId.Value);

		// This logic is fully taken from the BC availability processor
		public override async Task<List<AmazonAvailabilityEntityBucket>> GetBucketsExport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			List<AmazonAvailabilityEntityBucket> buckets = new();
			WarehouseMappingInfo warehouseMappingInfo = GetWarehouseMappingInfo(bindingExt);

			var localIDs = ids.Select(status => status.LocalID);
			IEnumerable<StorageDetailsResult> storageDetailsResult =
				base.FindImplementation<IDetailedAvailabilityService<StorageDetailsResult>>().GetGroupedByResult(localIDs, warehouseMappingInfo);

			foreach (StorageDetailsResult storageDetail in storageDetailsResult)
			{
				if (storageDetail.IsTemplate?.Value == true)
					continue;

				AmazonAvailabilityEntityBucket bucket = new();
				MappedAvailability obj = bucket.Product = CreateMappedObject(storageDetail);
				EntityStatus status = EnsureStatus(obj, SyncDirection.Export);

				obj.ParentID = storageDetail.ParentSyncId.Value;
				if (Operation.PrepareMode != PrepareMode.Reconciliation && Operation.PrepareMode != PrepareMode.Full && status != EntityStatus.Pending && Operation.SyncMethod != SyncMode.Force)
				{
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
			Dictionary<int, INSite> warehouses = new();
			List<BCLocations> locationMappings = BCLocationSlot.GetBCLocations(bindingExt.BindingID);
			Dictionary<int, Dictionary<int, INLocation>> siteLocationIDs = BCLocationSlot.GetWarehouseLocations(bindingExt.BindingID);
			if (bindingExt.WarehouseMode == BCWarehouseModeAttribute.SpecificWarehouse)
			{
				warehouses = BCLocationSlot.GetWarehouses(bindingExt.BindingID);
			}
			bool anyLocation = locationMappings.Any(x => x.LocationID != null);

			return new WarehouseMappingInfo()
			{
				SiteLocationIDs = siteLocationIDs,
				Warehouses = warehouses,
				LocationMappings = locationMappings,
				AnyLocation = anyLocation
			};
		}

		public override async Task MapBucketExport(AmazonAvailabilityEntityBucket entity, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			StorageDetailsResult storageDetailsResult = entity.Product.Local;
			InventoryMessageData inventoryFulfillmentData = entity.Product.Extern = new InventoryMessageData();

			int productQty = GetStorageQty(GetBindingExt<BCBindingExt>(), storageDetailsResult);
			InventoryMessage inventoryFulfillment = new(storageDetailsResult.ProductExternID.Value, productQty);

			inventoryFulfillmentData.InventoryMessages.Add(inventoryFulfillment);

		}

		public override async Task SaveBucketsExport(List<AmazonAvailabilityEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrEmpty(GetBindingExt<BCBindingAmazon>().SellerPartnerId))
				throw new PXException(PXMessages.Localize(AmazonMessages.ProductAvailabilityCannotBeProcessedBecauseOfSellingPartnerId));

			List<InventoryMessage> feedMessages = CreateListOfMessages(buckets);
			await ProcessFeed(buckets, feedMessages);
		}

		/// <summary>
		/// only proceed further to attempt exporting shipments if there's any feed message
		/// </summary>
		/// <param name="buckets"></param>
		/// <param name="feedMessages"></param>
		private async Task ProcessFeed(List<AmazonAvailabilityEntityBucket> buckets, List<InventoryMessage> feedMessages)
		{
			if (!feedMessages.Any())
				return;

			// create and submit feed to export Availabilties
			var feedProcessingResults = await JsonFeedDataProvider.SendFeedAsync<InventoryMessage>(feedMessages);

			Dictionary<Guid, MappedAvailability> bucketDict = buckets.ToDictionary(keySelector: x => x.Product.LocalID.Value, elementSelector: x => x.Product);

			//// process export processing results
			//// create a dictionary that has inventory CD as key and errors (if there's any) as value
			//// a record that has an empty list as value means availabilty  feed was  was processed sucessfully
			var availabilityProcessingResults = new Dictionary<string, List<string>>();
			foreach (JsonFeedProcessingResult<InventoryMessage> result in feedProcessingResults)
			{
				List<InventoryMessage> processedMessages = result.FeedMessages;
				JsonProcessingReport processingReport = result.ProcessingReport;

				//select errors from the processing results
				List<Issues> errorResults = processingReport.Issues.Where(x => x.Severity == Severity.Error).ToList();
				foreach (var message in processedMessages)
				{
					MappedAvailability availability = bucketDict[message.OriginalInventotyNoteId];
					if (!availabilityProcessingResults.ContainsKey(availability.Local.InventoryCD.Value))
						availabilityProcessingResults[availability.Local.InventoryCD.Value] = new List<string>();

					List<string> availabilityErrors = errorResults.Where(x => x.MessageId == message.MessageID).Select(x => x.Message).ToList();
					if (availabilityErrors.Count == 0)
					{
						availabilityErrors = errorResults.Where(x => x.MessageId == null).Select(x => x.Message).ToList();
					}
					availabilityProcessingResults[availability.Local.InventoryCD.Value].AddRange(availabilityErrors);
				}
			}

			bool hasErrors = false;
			foreach (var availability in buckets)
			{
				MappedAvailability obj = availability.Product;

				if (obj.Extern.InventoryMessages == null || obj.Extern.InventoryMessages.Count() == 0) continue;

				string inventoryCD = obj.Local.InventoryCD.Value;
				List<string> availabilityErrors = availabilityProcessingResults[inventoryCD];

				// if the dictionary has no record of the inventory availability then it means, for some reason, the availability has never been sent to Amazon
				// thus, continue without modifying sync status of the availability
				if (availabilityErrors == null) continue;

				obj.AddExtern(obj.Extern, obj.Extern.InventoryMessages.FirstOrDefault()?.SKU, obj.Extern.InventoryMessages.FirstOrDefault()?.SKU, DateTime.Now);

				if (availabilityErrors.Count == 0)
				{
					UpdateStatus(obj, BCSyncOperationAttribute.ExternUpdate);
				}
				else
				{
					Log(obj.SyncID, SyncDirection.Export, new Exception(string.Join(" ", availabilityErrors)));
					UpdateStatus(obj, BCSyncOperationAttribute.ExternFailed,
						PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.ProductAvailabilityExternError, inventoryCD, string.Join(" ", availabilityErrors)));
					Operation.Callback?.Invoke(new SyncInfo(obj.SyncID ?? 0, SyncDirection.Export, SyncResult.Error, new Exception(string.Join(" ", availabilityErrors))));
				}
			}
		}

		// TODO: Move it to a separate class
		private List<InventoryMessage> CreateListOfMessages(List<AmazonAvailabilityEntityBucket> buckets)
		{
			List<InventoryMessage> inventoryAvailabilities = new List<InventoryMessage>();
			int messageIdInc = 1;
			foreach (var availabilityBucket in buckets)
			{
				MappedAvailability obj = availabilityBucket.Product;
				var fulfillments = obj.Extern.InventoryMessages;
				// mark availability as invalid when there's nothing in Fulfillments
				if (fulfillments == null || fulfillments?.Count() == 0)
				{
					SynchronizeStatus(obj, BCSyncOperationAttribute.Skipped, BCSyncStatusAttribute.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.InventoryIsEmpty, obj.Local.InventoryID.Value));
					continue;
				}

				foreach (var fulfillment in fulfillments)
				{
					fulfillment.MessageID = messageIdInc;
					fulfillment.OriginalInventotyNoteId = obj.LocalID.Value;
					inventoryAvailabilities.Add(fulfillment);
					messageIdInc++;
				}
			}

			return inventoryAvailabilities;
		}
		#endregion

		#region Import
		public override Task FetchBucketsImport(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		public override Task<List<AmazonAvailabilityEntityBucket>> GetBucketsImport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		public override Task SaveBucketsImport(List<AmazonAvailabilityEntityBucket> buckets, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}
		#endregion

		protected virtual int GetStorageQty(BCBindingExt bindingExt, StorageDetailsResult storageDetailsResult)
		{
			int qty = GetInventoryLevel(bindingExt, storageDetailsResult);
			qty = ReplaceNegativeValueByZero(qty);
			return qty;
		}

		protected virtual int ReplaceNegativeValueByZero(int qty) => qty < 0 ? 0 : qty;
	}
}
