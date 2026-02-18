#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PX.Api;
using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.SO;

namespace PX.Commerce.Amazon;

public class AmazonTransferReceiptEntityBucket : EntityBucketBase, IEntityBucket
{
	public IMappedEntity Primary => InventoryReplenishment;
	public IMappedEntity[] Entities => [Primary];

	public MappedTransferReceipt InventoryReplenishment;

	public Dictionary<MessageType, List<string>> ErrorMessages { get; set; } = new();

	public int Index { get; set; }
}

public enum MessageType
{
	InvalidQty,
	NonStockKit,
	ItemNotFound
}

public class AmazonTransferReceiptRestrictor : BCBaseRestrictor, IRestrictor
{
	public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return null;
	}

	public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return base.Restrict<MappedTransferReceipt>(mapped, delegate (MappedTransferReceipt obj)
		{
			if (obj.Local?.TransferOrderStatus?.Status != BCSyncStatusAttribute.Synchronized)
			{
				return new(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.TROrderNotSynced, obj.ExternID, obj.Local?.OrderNbr));
			}

			if (obj.Extern?.InventoryShipment?.Status.IsNotIn(InboundShipmentStatus.Closed, InboundShipmentStatus.Receiving) == true)
			{
				return new(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.TRShipmentStatusInvalid, obj.ExternID, obj.Local?.OrderNbr, obj.Extern?.InventoryShipment?.Status));
			}

			// Invalid shipment that is created before earliest shipment date
			if (processor.Operation.SyncMethod != SyncMode.None && obj.Local?.TransferOrderStatus?.ExternCreatedTS < processor.GetHelper<InventoryReconciliationHelper>().GetReportStartDate())
			{
				return new(FilterStatus.Invalid,
				PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.LogInventoryReplenishmentBeforeEarliestDate, obj.Extern?.FBAShipmentId, obj.Local?.OrderNbr));
			}

			return null;
		});
	}
}

[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.MarketplaceTransferReceipt, BCCaptions.MarketplaceTransferReceipt, 246,
  IsInternal = false,
  Direction = SyncDirection.Import,
  PrimaryDirection = SyncDirection.Import,
  PrimarySystem = PrimarySystem.Extern,
  PrimaryGraph = typeof(INTransferEntry),
  ExternTypes = [],
  LocalTypes = [],
  AcumaticaPrimaryType = typeof(INRegister),
  AcumaticaPrimarySelect = typeof(Search<INRegister.refNbr>),
  URL = "/fba/inbound-shipment/summary/{0}",
  Requires = [BCEntitiesAttribute.MarketplaceTransferOrder]
)]
[BCProcessorDetail(EntityType = BCEntitiesAttribute.TransferReceipt, EntityName = BCCaptions.TransferReceipt, AcumaticaType = typeof(PX.Objects.PO.POReceipt))]
public class AmazonTransferReceiptProcessor : BCProcessorBulkBase<AmazonTransferReceiptProcessor, AmazonTransferReceiptEntityBucket, MappedTransferReceipt>, IProcessor
{
	private const string ValueSeparator = ", ";

	public IAmazonReportDataProvider AmazonReportDataProvider { get; set; }

	public IReportRunner<LedgerReportData> ReportRunner { get; set; }
	[InjectDependency]
	public Func<IAmazonRestClient, string, string[], IAmazonReportDataProvider> AmazonReportDataProviderFactory { get; set; }

	[InjectDependency]
	public IAmazonReportReader ReportReader { get; set; }

	[InjectDependency]
	public IAmazonReportConverter AmazonReportConverter { get; set; }

	[InjectDependency]
	public IReportRunnerFactory ReportRunnerFactory { get; set; }

	public IInboundPlanDataProvider InboundPlanDataProvider { get; set; }

	[InjectDependency]
	public Func<IAmazonRestClient, IInboundPlanDataProvider> InboundPlanDataProviderFactory { get; set; }

	#region Constructor

	///<inheritdoc/>
	public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
	{
		await base.Initialise(iconnector, operation, cancellationToken);
		IAmazonRestClient client = ((AmazonConnector)iconnector).GetRestClient(GetBindingExt<BCBindingAmazon>(), GetBinding());

		AmazonReportDataProvider = AmazonReportDataProviderFactory(client, ReportTypes.InventoryLedgerReport,
			[GetBindingExt<BCBindingAmazon>().Marketplace]);

		ReportRunner = ReportRunnerFactory.CreateInstance<LedgerReportData>(AmazonReportDataProvider, AmazonReportConverter, ReportReader);
		InboundPlanDataProvider = InboundPlanDataProviderFactory(client);
	}

	#endregion

	#region Import

	///<inheritdoc/>
	public override async Task FetchBucketsImport(CancellationToken cancellationToken = default)
	{
		List<LedgerReport> ledgerReports = await FetchReport(cancellationToken);
		List<InboundPlan> inboundPlans = new();
		DateTime? startDate = GetHelper<InventoryReconciliationHelper>().GetReportStartDate();

		foreach (var ledgerReport in ledgerReports)
		{
			string[] externalIDs = { APIHelper.ReferenceMake(ledgerReport.FBAShipmentId, GetBinding().BindingName) };
			List<PXResult<SOOrder, BCSyncStatus, INRegister>> transferOrderList = GetTransferOrderData(externalIDs);

			TransferOrder transferOrder = CreateTransferOrder(ledgerReport, transferOrderList);
			ledgerReport.InventoryShipment = await InitailizeInventoryShipment(transferOrder?.TransferOrderStatus, inboundPlans);

			MappedTransferReceipt mappedInventoryReplenishment = new(ledgerReport, ledgerReport.FBAShipmentId, ledgerReport.FBAShipmentId, ledgerReport.ReceiptDate,
				ledgerReport.ExternCreatedTS);
			mappedInventoryReplenishment.ExternHash = mappedInventoryReplenishment.Extern.CalculateHash();
			mappedInventoryReplenishment.Local = transferOrder;

			if (mappedInventoryReplenishment.Local?.TransferOrderStatus?.LocalID == null || mappedInventoryReplenishment.Local?.TransferOrderStatus?.ExternCreatedTS < startDate)
				continue;

			EnsureStatus(mappedInventoryReplenishment, SyncDirection.Import);
		}
	}


	///<inheritdoc/>
	public override async Task<List<AmazonTransferReceiptEntityBucket>> GetBucketsImport(List<BCSyncStatus> syncStatuses, CancellationToken cancellationToken = default)
	{
		List<AmazonTransferReceiptEntityBucket> buckets = new();
		List<string> externalIDs = new();

		foreach (BCSyncStatus status in syncStatuses)
		{
			externalIDs.Add(APIHelper.ReferenceMake(status.ExternID, GetBinding().BindingName));
		}

		List<PXResult<SOOrder, BCSyncStatus, INRegister>> transferOrderList = GetTransferOrderData(externalIDs.ToArray());
		List<LedgerReport> ledgerReports = await FetchReport(cancellationToken);
		List<InboundPlan> inboundPlans = new();

		foreach (var syncStatus in syncStatuses)
		{
			LedgerReport ledgerReport = ledgerReports.FirstOrDefault(x => string.Equals(x.FBAShipmentId, syncStatus.ExternID, StringComparison.OrdinalIgnoreCase));
			if (ledgerReport == null)
				continue;

			AmazonTransferReceiptEntityBucket bucket = CreateBucket();
			TransferOrder transferOrder = CreateTransferOrder(ledgerReport, transferOrderList);
			ledgerReport.InventoryShipment = await InitailizeInventoryShipment(transferOrder?.TransferOrderStatus, inboundPlans);

			MappedTransferReceipt mappedInventoryReplenishment = bucket.InventoryReplenishment = new(ledgerReport, ledgerReport.FBAShipmentId, ledgerReport.FBAShipmentId, ledgerReport.ReceiptDate,
				ledgerReport.ExternCreatedTS);
			mappedInventoryReplenishment.ExternHash = mappedInventoryReplenishment.Extern.CalculateHash();
			mappedInventoryReplenishment.Local = transferOrder;

			EnsureStatus(mappedInventoryReplenishment, SyncDirection.Import);
			buckets.Add(bucket);
		}

		return buckets;
	}

	///<inheritdoc/>
	public override async Task MapBucketImport(AmazonTransferReceiptEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
	{
		LedgerReport ledgerReport = bucket.Primary.Extern as LedgerReport;
		TransferOrder twoStepTransfer = bucket.Primary.Local as TransferOrder;

		if (twoStepTransfer?.Released != true)
		{
			throw new PXException(AmazonMessages.TwoStepDocNotPresentOrReleased, twoStepTransfer?.OrderNbr ?? ledgerReport.FBAShipmentId);
		}

		//Link existing transfer receipts for new sync
		List<string> receiptNbrs = new();
		bucket.InventoryReplenishment.ClearDetails();
		foreach (PX.Objects.PO.POReceipt receipt in GetTransferReceiptData(twoStepTransfer?.OrderType, twoStepTransfer?.OrderNbr))
		{
			if (receipt.Released != true) receiptNbrs.Add(receipt.ReceiptNbr);
			bucket.InventoryReplenishment.AddDetail(BCEntitiesAttribute.TransferReceipt, receipt.NoteID, ConstruckKey(ledgerReport.FBAShipmentId, ++bucket.Index));

		}

		if (receiptNbrs.Any())
		{
			throw new PXException(AmazonMessages.TransferReceiptNotReleased, ledgerReport.FBAShipmentId, receiptNbrs.JoinToString(ValueSeparator));
		}


		bucket.InventoryReplenishment.Local = twoStepTransfer = cbapi.GetByID<TransferOrder>(twoStepTransfer.Id);
		if (twoStepTransfer == null)
			return;

		BCSyncStatus status = SelectStatus(bucket.Primary);
		twoStepTransfer.SyncStatus = status;

		if (ledgerReport.CalculateHash() == status?.ExternHash && bucket.Primary.IsNew == false && status.Status == BCSyncStatusAttribute.Synchronized)
			return;

		MapSummary(twoStepTransfer, ledgerReport.ReceiptDate);
		bucket.ErrorMessages = MapDetails(ledgerReport, twoStepTransfer);
	}

	protected string ConstruckKey(string externId, int index) => new object[] { externId, index }.KeyCombine();

	///<inheritdoc/>
	public override async Task SaveBucketsImport(List<AmazonTransferReceiptEntityBucket> buckets, CancellationToken cancellationToken = default)
	{
		foreach (AmazonTransferReceiptEntityBucket bucket in buckets)
		{
			MappedTransferReceipt inventoryReplenishment = bucket.InventoryReplenishment;

			try
			{
				if (ShouldSkipSave(inventoryReplenishment))
					continue;

				List<string> syncMessages = ConstructMessages(bucket);
				TransferOrder twoStepTransfer = inventoryReplenishment?.Local;
				PurchaseReceipt purchaseReceipt;

				purchaseReceipt = cbapi.Put(twoStepTransfer.TransferReceipt);

				bucket.InventoryReplenishment.ExternHash = inventoryReplenishment.Extern.CalculateHash();
				if (purchaseReceipt.Status.Value != PX.Objects.PO.Messages.Hold)
					purchaseReceipt = cbapi.InvokeWithReturn<PurchaseReceipt, ReleasePurchaseReceipt>(null, purchaseReceipt.SyncID);

				inventoryReplenishment.AddDetail(BCEntitiesAttribute.TransferReceipt, purchaseReceipt.Id, ConstruckKey(inventoryReplenishment.ExternID, ++bucket.Index));
				inventoryReplenishment.AddLocal(twoStepTransfer, twoStepTransfer.Id, inventoryReplenishment.Extern.ReceiptDate);

				UpdateSyncStatusSucceeded(inventoryReplenishment, BCSyncOperationAttribute.LocalInsert, syncMessages.JoinToString(ValueSeparator));
				Operation.Callback?.Invoke(new SyncInfo(inventoryReplenishment?.SyncID ?? 0, SyncDirection.Import, SyncResult.Processed));
			}
			catch (Exception ex)
			{
				UpdateStatus(inventoryReplenishment, BCSyncOperationAttribute.LocalInsert, ex.Message);
				Log(inventoryReplenishment?.SyncID, SyncDirection.Import, ex);
				Operation.Callback?.Invoke(new SyncInfo(inventoryReplenishment?.SyncID ?? 0, SyncDirection.Import, SyncResult.Error, ex));
			}
		}
	}

	protected virtual async Task<ShipmentSummary> InitailizeInventoryShipment(BCSyncStatus transferOrderStatus, List<InboundPlan> inboundPlans)
	{
		if (transferOrderStatus?.ExternID != null)
		{
			InboundPlan inboundPlan = await GetInboundPlan(inboundPlans, transferOrderStatus.ExternID.KeySplit(0));
			return inboundPlan.Shipments.FirstOrDefault(x => string.Equals(x.ShipmentId, transferOrderStatus.ExternID.KeySplit(1)));
		}

		return null;
	}

	protected virtual TransferOrder CreateTransferOrder(LedgerReport ledgerReport, List<PXResult<SOOrder, BCSyncStatus, INRegister>> transferOrderList)
	{
		var result = transferOrderList.FirstOrDefault(x => string.Equals(x.GetItem<SOOrder>().CustomerRefNbr,
												APIHelper.ReferenceMake(ledgerReport.FBAShipmentId, GetBinding().BindingName)));
		INRegister inRegister = result?.GetItem<INRegister>();
		BCSyncStatus transferOrderStatus = result?.GetItem<BCSyncStatus>();

		return new()
		{
			Id = inRegister?.NoteID,
			Released = inRegister?.Released,
			OrderType = inRegister?.SOOrderType,
			OrderNbr = inRegister?.SOOrderNbr,
			TransferOrderStatus = transferOrderStatus
		};
	}

	protected virtual List<LedgerReport> CreateLedgerReports(IEnumerable<LedgerReportData>? ledgerReportDataList)
	{
		return ledgerReportDataList.GroupBy(s => s.FBAShipmentId).
									Select(l => new LedgerReport()
									{
										FBAShipmentId = l.Key,
										ReceiptDate = l.OrderByDescending(d => d.ReceiptDate).FirstOrDefault().ReceiptDate?.ToDate(),
										ExternCreatedTS = l.OrderBy(d => d.ReceiptDate.ToDate()).FirstOrDefault().ExternCreatedTS?.ToDate(),
										LegderReportDataByInventory = l.GroupBy(x => x.Sku).
													Select(r => new LedgerReportData
													{
														Sku = r.Key,
														Asin = r.FirstOrDefault()?.Asin,
														FnSku = r.FirstOrDefault()?.FnSku,
														Quantity = r.Sum(e => e.Quantity)
													}).ToList()
									}).ToList();
	}

	protected virtual bool ShouldSkipSave(MappedTransferReceipt inventoryReplenishment)
	{
		TransferOrder transferOrder = inventoryReplenishment.Local;

		if (transferOrder.TransferReceipt == null || transferOrder.TransferReceipt?.Details?.Any() == false)
		{
			inventoryReplenishment.AddLocal(inventoryReplenishment?.Local, inventoryReplenishment?.Local.Id, inventoryReplenishment.Extern.ReceiptDate);
			UpdateStatus(inventoryReplenishment, transferOrder.SyncStatus.LastOperation);
			Operation.Callback?.Invoke(new SyncInfo(inventoryReplenishment?.SyncID ?? 0, SyncDirection.Import, SyncResult.Processed));
			return true;
		}

		return false;
	}

	protected virtual List<string> ConstructMessages(AmazonTransferReceiptEntityBucket bucket)
	{
		List<string> syncMessages = new();
		if (bucket.ErrorMessages.Any())
		{
			string message = null;
			string trimmedMessage = null;
			foreach (var error in bucket.ErrorMessages)
			{
				switch (error.Key)
				{
					case MessageType.ItemNotFound:
						message = AmazonMessages.ItemNotFound2StepTransfer;
						break;
					case MessageType.InvalidQty:
						message = AmazonMessages.InvalidReceivedQty;
						break;
					case MessageType.NonStockKit:
						message = AmazonMessages.NonStockKitReceivedQty;
						break;
				}

				syncMessages.Add(PXMessages.LocalizeFormatNoPrefixNLA(message, bucket.InventoryReplenishment?.ExternID, GetHelper<InventoryReconciliationHelper>().TrimMessage(error.Value, ValueSeparator)));
				Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Primary), message, bucket.InventoryReplenishment?.ExternID, error.Value.JoinToString(ValueSeparator));
			}

			if (bucket.InventoryReplenishment?.Local?.TransferReceipt?.Details.Any() == false)
				throw new PXException(syncMessages.JoinToString(ValueSeparator));
		}

		return syncMessages;
	}

	public void Log()
	{

	}

	public virtual CreateReportSpecification CreateReportSpecificationFilter() =>
		 new()
		 {
			 DataStartTime = GetHelper<InventoryReconciliationHelper>().GetReportStartDate(),
			 DataEndTime = DateTime.UtcNow,
			 reportType = ReportTypes.InventoryLedgerReport,
			 ReportOptions = new()
			 {
				 EventType = AmazonConstants.ReceiptEventType
			 }
		 };

	protected virtual Dictionary<MessageType, List<string>> MapDetails(LedgerReport ledgerReport, TransferOrder twoStepTransfer)
	{
		Dictionary<MessageType, List<string>> messages = new();
		Dictionary<string, (InventoryItem inventory, string uom)> inventoryInfoForDetails = GetHelper<InventoryReconciliationHelper>().GetInventoryInfo(ledgerReport.LegderReportDataByInventory.Select(i => (i.Sku, i.Asin, i.FnSku)), null, null);
		foreach (LedgerReportData lineDetail in ledgerReport.LegderReportDataByInventory)
		{
			InventoryItem inventoryItem = inventoryInfoForDetails[lineDetail.Sku].inventory;
			if (inventoryItem == null)
				continue;

			TransferOrderDetail twoStepLineDetail = twoStepTransfer.Details.FirstOrDefault(x => string.Equals(inventoryItem.InventoryCD.Trim(), x.InventoryID.Value));
			if (SkipInventoryItem(messages, inventoryItem, twoStepLineDetail))
				continue;

			DecimalValue calculatedQty = CalculateQuantity(lineDetail, twoStepLineDetail);

			if (SkipCalculatedQty(messages, inventoryItem.InventoryCD, calculatedQty, ledgerReport.InventoryShipment.Status))
				continue;

			PurchaseReceiptDetail detail = new()
			{
				Branch = twoStepTransfer.Branch,
				InventoryID = twoStepLineDetail.InventoryID,
				Location = twoStepLineDetail.ToLocationID,
				TransactionDescription = twoStepLineDetail.Description,
				Project = twoStepLineDetail.Project,
				ReceiptQty = calculatedQty,
				TransferOrderType = twoStepLineDetail.OrderType,
				TransferOrderNbr = twoStepLineDetail.OrderNumber,
				TransferOrderLineNbr = twoStepLineDetail.OrderLineNbr,
				TransferShipmentNbr = twoStepLineDetail.ShipmentNumber
			};

			twoStepTransfer.TransferReceipt.Details.Add(detail);
		}

		return messages;
	}

	protected virtual bool SkipCalculatedQty(Dictionary<MessageType, List<string>> messages, string inventoryID, DecimalValue calculatedQty, string status)
	{
		if (calculatedQty == null)
		{
			if (status == InboundShipmentStatus.Closed)
			{
				if (!messages.ContainsKey(MessageType.InvalidQty))
					messages[MessageType.InvalidQty] = new();
				messages[MessageType.InvalidQty].Add(inventoryID);
			}
			return true;
		}
		else if (calculatedQty.Value == decimal.Zero)
			return true;

		return false;
	}

	protected virtual bool SkipInventoryItem(Dictionary<MessageType, List<string>> messages, InventoryItem inventoryItem, TransferOrderDetail twoStepLineDetail)
	{

		if (inventoryItem.KitItem == true && inventoryItem.StkItem != true) // Nonstsock Kit
		{
			if (!messages.ContainsKey(MessageType.NonStockKit))
				messages[MessageType.NonStockKit] = new();
			messages[MessageType.NonStockKit].Add(inventoryItem.InventoryCD);
			return true;
		}
		// extra inventory in receipt or inventory missing from 2step transfer
		else if (twoStepLineDetail == null)
		{
			if (!messages.ContainsKey(MessageType.ItemNotFound))
				messages[MessageType.ItemNotFound] = new();
			messages[MessageType.ItemNotFound].Add(inventoryItem.InventoryCD);
			return true;
		}

		return false;
	}

	protected virtual async Task<InboundPlan> GetInboundPlan(List<InboundPlan> inboundPlans, string inboundPlanId)
	{
		InboundPlan inboundPlan = inboundPlans.FirstOrDefault(x => string.Equals(x.InboundPlanId, inboundPlanId));

		if (inboundPlan == null)
		{
			inboundPlan = await InboundPlanDataProvider.GetByIdAsync(inboundPlanId);
			inboundPlans.Add(inboundPlan);
		}

		return inboundPlan;
	}

	protected virtual void MapSummary(TransferOrder twoStepTransfer, DateTime? date)
	{
		twoStepTransfer.TransferReceipt = new()
		{
			Type = PX.Objects.PO.Messages.TransferReceipt.ValueField(),
			Warehouse = twoStepTransfer.ToWarehouseID,
			Branch = Branch.PK.Find(this, GetBinding().BranchID).BranchCD?.ValueField(),
			Details = new(),
		};
	}

	protected virtual DecimalValue CalculateQuantity(LedgerReportData data, TransferOrderDetail detail)
	{
		if (data.Quantity == decimal.Zero)
			return decimal.Zero.ValueField();
		else if (data.Quantity > 0 && data.Quantity <= detail.Qty.Value && data.Quantity >= detail.RecivedQty.Value)
			return (data.Quantity - detail.RecivedQty.Value).ValueField();
		else
			return null;
	}

	protected virtual async Task<List<LedgerReport>> FetchReport(CancellationToken cancellationToken)
	{
		CreateReportSpecification reportFilter = CreateReportSpecificationFilter();

		await Task.Yield();
		IEnumerable<LedgerReportData> ledgerReportdataList = await ReportRunner.GetRecordsFromReport(reportFilter, AmazonConstants.MaxLedgerReportDays, false, cancellationToken);
		return CreateLedgerReports(ledgerReportdataList);
	}

	protected virtual List<PXResult<SOOrder, BCSyncStatus, INRegister>> GetTransferOrderData(string[] externalIDs)
	{
		BqlCommand query = new SelectFrom<SOOrder>
					.InnerJoin<BCSyncStatus>.On<BCSyncStatus.connectorType.IsEqual<@P.AsString.Fixed.ASCII>
											.And<BCSyncStatus.bindingID.IsEqual<@P.AsInt>>
											.And<BCSyncStatus.entityType.IsEqual<@P.AsString.Fixed.ASCII>>
											.And<BCSyncStatus.localID.IsEqual<SOOrder.noteID>>
											.And<SOOrder.orderType.IsEqual<@P.AsString.ASCII.Fixed>>
											.And<SOOrder.customerRefNbr.IsIn<@P.AsString>>>
					.LeftJoin<INRegister>.On<SOOrder.orderType.IsEqual<INRegister.sOOrderType>
											.And<SOOrder.orderNbr.IsEqual<INRegister.sOOrderNbr>>
											.And<INRegister.docType.IsEqual<INDocType.transfer>>
											.And<INRegister.transferType.IsEqual<INTransferType.twoStep>>
											.And<INRegister.released.IsEqual<True>>
											>();

		var transferOrderList = query.CreateView(this).SelectMulti(Operation.ConnectorType, Operation.Binding, BCEntitiesAttribute.MarketplaceTransferOrder,
			GetBindingExt<BCBindingAmazon>().TransferOrderType,
			externalIDs).Cast<PXResult<SOOrder, BCSyncStatus, INRegister>>().ToList();

		return transferOrderList;
	}

	protected virtual List<PX.Objects.PO.POReceipt> GetTransferReceiptData(string orderType, string orderNbr)
	{
		BqlCommand query = new SelectFrom<POReceiptLine>
								.InnerJoin<PX.Objects.PO.POReceipt>.On<PX.Objects.PO.POReceipt.receiptNbr.IsEqual<POReceiptLine.receiptNbr>
											.And<PX.Objects.PO.POReceipt.receiptType.IsEqual<POReceiptLine.receiptType>>>
											.Where<POReceiptLine.sOOrderType.IsEqual<@P.AsString>
											 .And<POReceiptLine.sOOrderNbr.IsEqual<@P.AsString>>
											.And<POReceiptLine.receiptType.IsEqual<POReceiptType.transferreceipt>>>();

		List<PX.Objects.PO.POReceipt> transferReceiptList = query.CreateView(this).SelectMulti(orderType, orderNbr).RowCast<PX.Objects.PO.POReceipt>().Distinct(x => x.ReceiptNbr).ToList();

		return transferReceiptList;
	}

	#endregion

	#region Export

	///<inheritdoc/>
	public override Task FetchBucketsExport(CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}

	///<inheritdoc/>
	public override Task<List<AmazonTransferReceiptEntityBucket>> GetBucketsExport(List<BCSyncStatus> ids, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}

	///<inheritdoc/>
	public override Task SaveBucketsExport(List<AmazonTransferReceiptEntityBucket> buckets, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}

	#endregion
}
