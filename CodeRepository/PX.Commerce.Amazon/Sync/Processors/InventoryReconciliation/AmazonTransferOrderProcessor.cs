#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using PX.Api;
using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.SO;

namespace PX.Commerce.Amazon;

public class AmazonTransferOrderEntityBucket : EntityBucketBase, IEntityBucket
{
	public IMappedEntity Primary => TransferOrder;
	public IMappedEntity[] Entities => [Primary];

	public MappedTransferOrder TransferOrder;

	public Dictionary<string, (InventoryItem inventoryItem, string uom)> InventoryInfoForDetails { get; set; } = new();
}

public class AmazonTransferOrderRestrictor : BCBaseRestrictor, IRestrictor
{
	public FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return null;
	}

	public FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
	{
		return base.Restrict<MappedTransferOrder>(mapped, delegate (MappedTransferOrder obj)
		{
			BCBindingAmazon bcBindingAmazon = processor.GetBindingExt<BCBindingAmazon>();
			if (obj?.Extern != null)
			{
				if (processor.Operation.SyncMethod == SyncMode.None && obj.Extern.Status.IsIn(InboundShipmentStatus.Cancelled, InboundShipmentStatus.Closed, InboundShipmentStatus.Deleted, InboundShipmentStatus.Working,
					InboundShipmentStatus.UnConfirmed, InboundShipmentStatus.Abandoned, InboundShipmentStatus.Mixed) == true)
				{
					return new(FilterStatus.Invalid,
							PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.LogReplenishmentShipmentStatus, obj.Extern.ShipmentId, obj.Extern.Status));
				}

				// Invalid shipment that is created before earliest shipment date
				if (obj.ExternCreatedTS?.ToDate() < processor.GetHelper<InventoryReconciliationHelper>().GetReportStartDate())
				{
					return new(FilterStatus.Invalid,
					PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.LogShipmentBeforeEarliestDate, obj.Extern.ShipmentId));
				}
			}
			return null;
		});
	}
}

[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.MarketplaceTransferOrder, BCCaptions.MarketplaceTransferOrder, 245,
  IsInternal = false,
  Direction = SyncDirection.Import,
  PrimaryDirection = SyncDirection.Import,
  PrimarySystem = PrimarySystem.Extern,
  PrimaryGraph = typeof(SOOrderEntry),
  ExternTypes = [typeof(InventoryShipment)],
  LocalTypes = [typeof(SalesOrder)],
  AcumaticaPrimaryType = typeof(SOOrder),
  AcumaticaPrimarySelect = typeof(Search<SOOrder.orderNbr>),
  URL = ""
)]
[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderLine, EntityName = BCCaptions.OrderLine, AcumaticaType = typeof(PX.Objects.SO.SOLine))]
public class AmazonTransferOrderProcessor : BCProcessorSingleBase<AmazonTransferOrderProcessor, AmazonTransferOrderEntityBucket, MappedTransferOrder>,
	IProcessor
{
	private const int BatchCount = 30; //MAX page size for api
	private const string NavigationURL = "/fba/inbound-shipment/summary/{0}";
	private readonly List<string> modifiableOrderStatuses = new()
		{
			PX.Objects.SO.Messages.Open,
			PX.Objects.SO.Messages.Hold,
		};

	private readonly List<string> refetchStatuses = new()
		{
			InboundShipmentStatus.Closed,
			InboundShipmentStatus.Cancelled,
			InboundShipmentStatus.Abandoned,
			InboundShipmentStatus.Deleted
		};

	public PXSelect<State, Where<State.name, Equal<Required<State.name>>, Or<State.stateID, Equal<Required<State.stateID>>>>> states;
	public IInboundPlanDataProvider InboundPlanDataProvider { get; set; }

	[InjectDependency]
	public Func<IAmazonRestClient, IInboundPlanDataProvider> InboundPlanDataProviderFactory { get; set; }

	#region Common

	public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
	{
		await base.Initialise(iconnector, operation);
		IAmazonRestClient client = ((AmazonConnector)iconnector).GetRestClient(GetBindingExt<BCBindingAmazon>(), GetBinding());
		InboundPlanDataProvider = InboundPlanDataProviderFactory(client);
	}

	///<inheritdoc/>
	public override async Task<PullSimilarResult<MappedTransferOrder>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
	{
		InventoryShipment order = (InventoryShipment)entity;
		string uniqueField = order.ShipmentConfirmationId?.ToString();
		if (string.IsNullOrEmpty(uniqueField))
			return null;
		uniqueField = APIHelper.ReferenceMake(uniqueField, GetBinding().BindingName);
		List<string> orderTypes = new() { GetBindingExt<BCBindingAmazon>()?.TransferOrderType };
		List<MappedTransferOrder> result = new();
		foreach (SOOrder item in GetHelper<AmazonHelper>().OrderByTypesAndCustomerRefNbr.Select(orderTypes.ToArray(), uniqueField))
		{
			SalesOrder data = new() { SyncID = item.NoteID, SyncTime = item.LastModifiedDateTime, ExternalRef = item.CustomerRefNbr?.ValueField() };
			result.Add(new(data, data.SyncID, data.SyncTime));
		}
		return new() { UniqueField = uniqueField, Entities = result };
	}

	///<inheritdoc/>
	public override void NavigateExtern(IConnector connector, ISyncStatus status, ISyncDetail detail = null)
	{
		if (status?.ExternID == null) return;

		BCBindingAmazon binding = BCBindingAmazon.PK.Find(this, status.BindingID);
		if (binding == null || string.IsNullOrEmpty(binding.Marketplace) || string.IsNullOrEmpty(binding.Region)) return;

		Region region = AmazonUrlProvider.GetRegionBy(binding.Region);
		if (region != null)
		{
			string marketplaceURL = region.Marketplaces.Where(x => x.MarketplaceValue == binding.Marketplace).FirstOrDefault()?.MarketplaceUrl?.ToString();

			string url = string.Format(NavigationURL, status.ExternDescription);
			string redirectUrl = marketplaceURL.TrimEnd('/') + "/" + url;

			throw new PXRedirectToUrlException(redirectUrl, PXBaseRedirectException.WindowMode.New, string.Empty);
		}
	}

	///<inheritdoc/>
	public override async Task<MappedTransferOrder> PullEntity(string externID, string externalInfo, CancellationToken cancellationToken = default)
	{
		return null;
	}

	///<inheritdoc/>
	public override async Task<MappedTransferOrder> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
	{
		return null;
	}

	public override void ControlDirection(AmazonTransferOrderEntityBucket bucket, BCSyncStatus status, ref bool shouldImport, ref bool shouldExport, ref bool skipSync, ref bool skipForce)
	{
		MappedTransferOrder inventoryShipment = bucket.Primary as MappedTransferOrder;
		if (inventoryShipment != null
			&& (shouldImport || Operation.SyncMethod == SyncMode.Force)
			&& inventoryShipment?.IsNew == false && inventoryShipment?.ExternID != null && inventoryShipment?.LocalID != null
			&& inventoryShipment?.Local?.Status?.Value?.IsNotIn(modifiableOrderStatuses) == true)
		{
			bool isShipmentNotCancelledExternally = !(inventoryShipment?.Local?.Status?.Value != PX.Objects.SO.Messages.Cancelled && inventoryShipment?.Extern?.Status == InboundShipmentStatus.Cancelled);
			string newHash = inventoryShipment.Extern.CalculateHash();
			if ((string.IsNullOrEmpty(status.ExternHash) || newHash == status.ExternHash) && isShipmentNotCancelledExternally)
			{
				skipForce = true;
				skipSync = true;
				status.LastOperation = BCSyncOperationAttribute.ExternChangedWithoutUpdateLocal;
				status.LastErrorMessage = null;
				UpdateStatus(inventoryShipment, status.LastOperation, status.LastErrorMessage);
				shouldImport = false;
			}
		}
	}

	#endregion

	#region Import

	///<inheritdoc/>
	public async override Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
	{
		BCBindingAmazon bCBindingAmazon = GetBindingExt<BCBindingAmazon>();

		FilterInboundPlan activeFilter = FilterInboundPlan.Create(minDateTime?.ToDate(), InboundPlanStatus.Active);
		Task activeShipmentTask = FetchInboundPlans(minDateTime, bCBindingAmazon, activeFilter, cancellationToken);

		FilterInboundPlan shippedFilter = FilterInboundPlan.Create(minDateTime?.ToDate(), InboundPlanStatus.Shipped);
		Task shippedShipmentTask = FetchInboundPlans(minDateTime, bCBindingAmazon, shippedFilter, cancellationToken);

		Task prepareExistingRecordTask = PrepareExistingRecords();

		await Task.WhenAll(activeShipmentTask, shippedShipmentTask, prepareExistingRecordTask);
	}

	///<inheritdoc/>
	public async override Task<EntityStatus> GetBucketForImport(AmazonTransferOrderEntityBucket bucket, BCSyncStatus status, CancellationToken cancellationToken = default)
	{
		string inboundPlanId = status.ExternID.KeySplit(0);
		string shipmentId = status.ExternID.KeySplit(1);

		InboundPlan inboundPlan = await InboundPlanDataProvider.GetByIdAsync(inboundPlanId);
		if (inboundPlan == null) return EntityStatus.None;

		InventoryShipment inventoryShipment = await GetInventoryShipment(shipmentId, inboundPlan, cancellationToken);
		if (inventoryShipment == null) return EntityStatus.None;

		bucket.TransferOrder = bucket.TransferOrder.Set(inventoryShipment, GetExternalKey(inboundPlanId, inventoryShipment.ShipmentId), inventoryShipment.ShipmentConfirmationId,
						   inboundPlan.LastUpdatedAt.ToDate(), inboundPlan.CreatedAt.ToDate());

		return EnsureStatus(bucket.TransferOrder, SyncDirection.Import);
	}

	///<inheritdoc/>
	public async override Task MapBucketImport(AmazonTransferOrderEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
	{
		InventoryShipment inventoryShipment = bucket.TransferOrder.Extern;
		SalesOrder existingSalesOrder = existing?.Local as SalesOrder;

		if (existingSalesOrder?.Status?.Value == PX.Objects.SO.Messages.Cancelled)
			throw new PXException(AmazonMessages.TROrderCancelled, existingSalesOrder.OrderNbr?.Value);

		if (existingSalesOrder?.Status?.Value.IsNotIn(modifiableOrderStatuses) == true)
			throw new PXException(AmazonMessages.InCorrectTROrderStatus, existingSalesOrder.OrderNbr?.Value, existingSalesOrder.Status?.Value);

		SalesOrder transferOrder = bucket.TransferOrder.Local = MapSummary(inventoryShipment);
		MapExternalReferences(inventoryShipment, transferOrder);
		MapShippingSetting(inventoryShipment.TransportationOptions.FirstOrDefault(), transferOrder);
		MapAddress(inventoryShipment, transferOrder);
		transferOrder.Details = MapDetails(bucket.TransferOrder, existing, bucket.InventoryInfoForDetails);
	}

	///<inheritdoc/>
	public async override Task SaveBucketImport(AmazonTransferOrderEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
	{
		MappedTransferOrder obj = bucket.TransferOrder;
		SalesOrder impl;//Due to the saving issue we should delete all needed order lines first with the separate calls.

		obj.ExternID = GetExternalKey(obj.Extern.InboundPlanID, obj.Extern.ShipmentId);
		DetailInfo[] oldDetails = obj.Details.ToArray();
		obj.ClearDetails();

		// If custom mapped orderType, this will prevent attempt to modify existing SO type and following error
		if (existing != null)
			obj.Local.OrderType = ((MappedTransferOrder)existing).Local.OrderType;
		//sort solines by deleted =true first because of api bug  in case if lines are deleted
		obj.Local.Details = obj.Local.Details.OrderByDescending(o => o.Delete).ToList();

		impl = cbapi.Put<SalesOrder>(obj.Local, obj.LocalID);

		//If we need to cancel the order in Acumatica
		if (obj.Extern.Status.IsIn(InboundShipmentStatus.Cancelled, InboundShipmentStatus.Abandoned, InboundShipmentStatus.Deleted) ||
			obj.Extern.InboundPlanStatus == InboundPlanStatus.Voided)
		{
			impl = cbapi.InvokeWithReturn<SalesOrder, CancelSalesOrder>(null, impl.SyncID);
		}

		obj.ExternHash = obj.Extern.CalculateHash();
		obj.AddLocal(impl, impl.SyncID, impl.SyncTime);
		obj.AddDetail(BCEntitiesAttribute.MarketplaceTransferOrder, impl.SyncID, obj.Extern.Status, true);

		SaveDetails(obj, impl, oldDetails, bucket.InventoryInfoForDetails);
		UpdateStatus(obj, operation);
	}

	private void SaveDetails(MappedTransferOrder obj, SalesOrder impl, DetailInfo[] oldDetails, Dictionary<string, (InventoryItem inventoryItem, string uom)> inventoryInfoForDetails)
	{
		foreach (ReplenishmentItem item in obj.Extern.Items)
		{
			SalesOrderDetail detail = impl.Details.FirstOrDefault(x => x.NoteID.Value == oldDetails.FirstOrDefault(o => o.ExternID == item.Msku
			&& o.EntityType == BCEntitiesAttribute.OrderLine)?.LocalID || x.ExternalRef?.Value == item.Msku);
			if (detail == null)
			{
				var inventory = inventoryInfoForDetails[item.Msku];
				if (inventory.inventoryItem != null)
				{
					detail = impl.Details.FirstOrDefault(x => !obj.Details.Any(o => x.NoteID.Value == o.LocalID) && x.InventoryID.Value == inventory.inventoryItem.InventoryCD) ??
						throw new PXException(BCMessages.CannotMapLines);
				}
			}

			obj.AddDetail(BCEntitiesAttribute.OrderLine, detail.NoteID.Value, detail.ExternalRef.Value);
		}
	}

	/// <summary>
	/// To Prepare existing sync record which does not have closed, cancelled , deleted or abondoned status
	/// and whose status is updated in external system
	/// </summary>
	/// <returns>Task</returns>
	protected virtual async Task PrepareExistingRecords()
	{
		var records = GetRecordsToBeRefetched().GroupBy(x => x.Item1.ExternID.KeySplit(0));
		foreach (var record in records)
		{
			var plan = await InboundPlanDataProvider.GetByIdAsync(record.Key);
			if (plan == null) continue;

			foreach (var shipmentStatus in record)
			{
				var externalShipment = plan.Shipments.FirstOrDefault(y => y.ShipmentId == shipmentStatus.Item1.ExternID.KeySplit(1));
				if (plan.Status == InboundPlanStatus.Voided || externalShipment?.Status?.IsNotIn(refetchStatuses) == true)
				{
					InventoryShipment inventoryShipment = new() { ShipmentId = externalShipment.ShipmentId, Status = externalShipment.Status, InboundPlanID = record.Key };
					MappedTransferOrder obj = new(inventoryShipment, shipmentStatus.Item1.ExternID, null,
						DateTime.MaxValue, plan.CreatedAt.ToDate());
					EnsureStatus(obj);
				}
			}
		}
	}

	protected virtual async Task FetchInboundPlans(DateTime? minDateTime, BCBindingAmazon bCBindingAmazon, FilterInboundPlan filter, CancellationToken cancellationToken)
	{
		List<IMappedEntity> mappedList = new();
		int countNum = 0;

		try
		{
			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			await foreach (InboundPlanSummary inboundPlanSummary in InboundPlanDataProvider.GetAllAsync(filter, cancellationToken))
			{
				//filter if it is earlier than earliestshipmentDate
				if (ShouldFilterInboundPlanByDate(minDateTime, bCBindingAmazon.EarliestShipmentDate, inboundPlanSummary.CreatedAt)) continue;
				InboundPlan inboundPlan;
				try
				{
					inboundPlan = await InboundPlanDataProvider.GetByIdAsync(inboundPlanSummary.InboundPlanId);
					if (inboundPlan?.Shipments == null) continue;
				}
				catch (ApiException)
				{
					continue;
				}

				foreach (ShipmentSummary shipment in inboundPlan.Shipments)
				{
					string externKey = GetExternalKey(inboundPlan.InboundPlanId, shipment.ShipmentId);

					InventoryShipment inventoryShipment = new() { ShipmentId = shipment.ShipmentId, Status = shipment.Status, InboundPlanID = inboundPlan.InboundPlanId };
					MappedTransferOrder obj = new(inventoryShipment, externKey, null, inboundPlan.LastUpdatedAt.ToDate(), inboundPlan.CreatedAt.ToDate());
					mappedList.Add(obj);
					countNum++;
					if (countNum % BatchCount == 0)
					{
						ProcessMappedListForImport(mappedList, true);
					}
				}
			}
		}
		finally
		{
			if (mappedList.Any())
			{
				ProcessMappedListForImport(mappedList, true);
			}
		}
	}

	protected virtual string GetExternalKey(string inboundPlanId, string shipmentId) =>
	 new object[] { inboundPlanId, shipmentId }.KeyCombine();

	protected virtual List<(BCSyncStatus, string)> GetRecordsToBeRefetched()
	{
		BqlCommand query = new SelectFrom<BCSyncStatus>
							.InnerJoin<BCSyncDetail>.On<BCSyncStatus.connectorType.IsEqual<@P.AsString.Fixed.ASCII>
							.And<BCSyncStatus.bindingID.IsEqual<@P.AsInt>>
							.And<BCSyncStatus.entityType.IsEqual<@P.AsString.Fixed.ASCII>>
							.And<BCSyncStatus.status.IsEqual<BCSyncStatusAttribute.synchronized>>
							.And<BCSyncStatus.syncID.IsEqual<BCSyncDetail.syncID>>
							.And<BCSyncDetail.entityType.IsEqual<@P.AsString.ASCII.Fixed>>
							.And<BCSyncDetail.externID.IsNotIn<@P.AsString.ASCII.Fixed>>
							>();

		var statuses = query.CreateView(this).SelectMulti(Operation.ConnectorType, Operation.Binding, BCEntitiesAttribute.MarketplaceTransferOrder,
			BCEntitiesAttribute.MarketplaceTransferOrder, refetchStatuses).Cast<PXResult<BCSyncStatus, BCSyncDetail>>().ToList();
		IEnumerable<(BCSyncStatus, string)> records = statuses.Select(x => (x.GetItem<BCSyncStatus>(), x.GetItem<BCSyncDetail>().ExternID));

		return records.ToList();
	}

	protected virtual bool ShouldFilterInboundPlanByDate(DateTime? minDateTime, DateTime? earliestShipmentDate, DateTime? createdDate) =>
	minDateTime == null && createdDate.ToDate() < GetHelper<InventoryReconciliationHelper>().GetReportStartDate();

	protected virtual async Task<InventoryShipment> GetInventoryShipment(string shipmentId, InboundPlan inboundPlan, CancellationToken cancellationToken)
	{
		InventoryShipment inventoryShipment = null;
		//Added through Add New
		if (!inboundPlan.Shipments.Any(x => string.Equals(x.ShipmentId, shipmentId, StringComparison.OrdinalIgnoreCase)))
		{
			foreach (ShipmentSummary shipment in inboundPlan.Shipments)
			{
				inventoryShipment = await InboundPlanDataProvider.GetInboundShipmentAsync(inboundPlan.InboundPlanId, shipment.ShipmentId);
				if (string.Equals(inventoryShipment?.ShipmentConfirmationId, shipmentId, StringComparison.OrdinalIgnoreCase)) break;
			}
		}
		else inventoryShipment = await InboundPlanDataProvider.GetInboundShipmentAsync(inboundPlan.InboundPlanId, shipmentId);

		if (inventoryShipment != null)
		{
			inventoryShipment.InboundPlanID = inboundPlan.InboundPlanId;
			inventoryShipment.InboundPlanStatus = inboundPlan.Status;

			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			inventoryShipment.Items = await InboundPlanDataProvider.GetInboundShipmentItemsAsync(inboundPlan.InboundPlanId, inventoryShipment.ShipmentId, cancellationToken).ToListAsync();

			await Task.Yield();
			inventoryShipment.TransportationOptions = await InboundPlanDataProvider.GetInboundTransportationOptionsAsync(new FilterInboundTransportationOption()
			{ ShipmentId = inventoryShipment.ShipmentId }, inboundPlan.InboundPlanId, cancellationToken).ToListAsync();
		}

		return inventoryShipment;
	}

	protected virtual void MapShippingSetting(TransportationOption transportationOption, SalesOrder data)
	{
		data.ShippingSettings = new();
		string externalCarrier = string.IsNullOrWhiteSpace(transportationOption?.Carrier?.AlphaCode) ? transportationOption?.Carrier?.Name : transportationOption?.Carrier?.AlphaCode;

		PX.Objects.CS.Carrier erpCarrier = PX.Objects.CS.Carrier.PK.Find(this, externalCarrier);
		if (erpCarrier == null)
			data.ShippingSettings.ShipVia = GetHelper<AmazonHelper>().GetSubstituteLocalByExtern(GetBindingExt<BCBindingAmazon>().CarriersToShipViaCodes,
				externalCarrier, null)?.ValueField();
		else
			data.ShippingSettings.ShipVia = externalCarrier?.ValueField();
	}

	protected virtual void MapAddress(InventoryShipment data, SalesOrder order)
	{
		API.Rest.Address shippingAddress = data.Destination?.Address;
		if (shippingAddress != null)
		{
			order.ShipToAddressOverride = true.ValueField();
			order.ShipToContactOverride = true.ValueField();
			order.ShipToAddress = new()
			{
				AddressLine1 = shippingAddress.AddressLine1?.ValueField(),
				AddressLine2 = (shippingAddress.AddressLine2 ?? string.Empty).ValueField(),
				City = shippingAddress.City?.ValueField(),
				Country = shippingAddress?.CountryCode?.ValueField(),
				State = shippingAddress.StateOrProvinceCode.ValueField(),
				PostalCode = shippingAddress.PostalCode?.ToUpperInvariant()?.ValueField(),
			};

			order.ShipToContact = new()
			{
				Phone1 = (shippingAddress.PhoneNumber ?? string.Empty).ValueField(),
				Email = (shippingAddress.Email ?? string.Empty).ValueField(),
				Attention = (shippingAddress.Name ?? string.Empty).ValueField()
			};

			MapState(order);
		}

		order.BillToAddressOverride = true.ValueField();
		order.BillToContactOverride = true.ValueField();
		order.BillToContact = new()
		{
			Attention = order.ShipToContact.Attention,
			Email = order.ShipToContact.Email,
			Phone1 = order.ShipToContact.Phone1
		};

		order.BillToAddress = new()
		{
			AddressLine1 = order.ShipToAddress.AddressLine1,
			AddressLine2 = order.ShipToAddress.AddressLine2,
			City = order.ShipToAddress.City,
			State = order.ShipToAddress.State,
			PostalCode = order.ShipToAddress.PostalCode
		};
	}

	protected virtual void MapState(SalesOrder order)
	{
		string externalState = order.ShipToAddress.State?.Value;
		State stateData = states.Select(externalState, externalState);
		if (!string.IsNullOrEmpty(externalState))
		{
			if (stateData == null)
			{
				string stateSubstitution = GetHelper<AmazonHelper>().GetSubstituteLocalByExtern(BCSubstitute.GetValue(Operation.ConnectorType, BCSubstitute.State),
					externalState, externalState);
				order.ShipToAddress.State = stateSubstitution.ValueField();
			}
			else
				order.ShipToAddress.State = stateData.StateID?.ValueField();
		}
		else
			order.ShipToAddress.State = string.Empty.ValueField();
	}

	protected virtual SalesOrder MapSummary(InventoryShipment data)
	{
		BCBinding binding = GetBinding();
		DateTimeValue date = GetOrderDate(data.Name).ValueField();
		PX.Objects.GL.Branch branch = PX.Objects.GL.Branch.PK.Find(this, binding.BranchID);
		BCBindingAmazon bCBindingAmazon = GetBindingExt<BCBindingAmazon>();
		return new()
		{
			DestinationWarehouseID = GetWarehouseCD(bCBindingAmazon.Warehouse).ValueField(),
			FinancialSettings = new() { Branch = branch.BranchCD.ValueField() },
			OrderType = bCBindingAmazon.TransferOrderType.ValueField(),
			RequestedOn = date,
			Date = date,
			Description = PXMessages.LocalizeFormat(AmazonMessages.TROrderDescription, data.Name, binding.BindingName).ValueField()
		};
	}

	protected virtual void MapExternalReferences(InventoryShipment data, SalesOrder order)
	{
		string bindingName = GetBinding().BindingName;
		string externalRef = APIHelper.ReferenceMake(data.ShipmentConfirmationId, bindingName);
		order.ExternalRef = externalRef.ValueField();
		order.ExternalOrderOriginal = true.ValueField();
		order.ExternalOrderOrigin = bindingName.ValueField();
	}

	protected virtual List<SalesOrderDetail> MapDetails(MappedTransferOrder mappedTransferOrder, IMappedEntity existing, Dictionary<string, (InventoryItem inventoryItem, string uom)> inventoryInfoForDetails)
	{
		SalesOrder existingOrder = (SalesOrder)existing?.Local;
		List<SalesOrderDetail> details = new();
		List<ReplenishmentItem> items = mappedTransferOrder.Extern.Items;

		inventoryInfoForDetails.AddRange(GetHelper<InventoryReconciliationHelper>().GetInventoryInfo(items.Select(item => (item.Msku, item.Asin, item.Fnsku)), AmazonMessages.TROrderItemNotFound, mappedTransferOrder));
		foreach (ReplenishmentItem item in items)
		{
			decimal? quantity = item.Quantity;
			SalesOrderDetail detail = new()
			{
				InventoryID = inventoryInfoForDetails[item.Msku].inventoryItem.InventoryCD.ValueField(),
				UOM = inventoryInfoForDetails[item.Msku].uom.ValueField(),
				OrderQty = quantity.ValueField(),
				LineDescription = $"{item.Fnsku} | {inventoryInfoForDetails[item.Msku].inventoryItem.Descr}".ValueField(),
				ExternalRef = item.Msku.ValueField(),
				WarehouseID = GetWarehouseCD(GetBindingExt<BCBindingAmazon>().SourceWarehouse).ValueField()
			};

			//Check for existing				
			DetailInfo matchedDetail = existing?.Details?.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine && item.Msku == d.ExternID);
			if (matchedDetail != null && existing?.Details != null && existingOrder?.Details.Any(x => x.Id == matchedDetail.LocalID) == true)
				detail.Id = matchedDetail.LocalID; //Search by Details
			else if (existingOrder?.Details?.Count() > 0) //Serach by Existing line
			{
				SalesOrderDetail matchedLine = existingOrder.Details.FirstOrDefault(x =>
					x.ExternalRef?.Value != null && x.ExternalRef?.Value == item.Msku
					||
					x.InventoryID?.Value?.Trim() == detail.InventoryID?.Value?.Trim() && (detail.UOM == null || detail.UOM.Value == x.UOM?.Value));
				if (matchedLine != null && !details.Any(i => i.Id == matchedLine.Id)) detail.Id = matchedLine.Id;
			}

			details.Add(detail);
		}

		details?.AddRange(existingOrder?.Details == null ? Enumerable.Empty<SalesOrderDetail>()
					: existingOrder.Details.Where(e => details == null || !details.Any(n => e.Id == n.Id)).Select(n => new SalesOrderDetail() { Id = n.Id, Delete = true }));

		return details;
	}

	protected virtual DateTime? GetOrderDate(string Name)
	{
		string date = Regex.Match(Name, @"\d{2}\/\d{2}\/\d{4}")?.Value;
		if (DateTime.TryParse(date, out DateTime result)) return result;
		return null;
	}

	protected virtual string GetWarehouseCD(int? warehouse) =>
		(warehouse.HasValue) ? INSite.PK.Find(this, warehouse)?.SiteCD?.Trim() : null;

	#endregion

	#region Export

	///<inheritdoc/>
	public async override Task<EntityStatus> GetBucketForExport(AmazonTransferOrderEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
	{
		SalesOrder impl = cbapi.GetByID<SalesOrder>(syncstatus.LocalID);
		if (impl == null) return EntityStatus.None;

		MappedTransferOrder obj = bucket.TransferOrder = bucket.TransferOrder.Set(impl, impl.SyncID, impl.SyncTime);
		return EnsureStatus(bucket.TransferOrder, SyncDirection.Export);
	}

	///<inheritdoc/>
	public override Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}

	///<inheritdoc/>
	public override Task SaveBucketExport(AmazonTransferOrderEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}

	#endregion
}
