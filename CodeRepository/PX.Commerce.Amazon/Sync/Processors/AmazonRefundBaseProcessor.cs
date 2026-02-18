#nullable enable
using PX.Api.ContractBased.Models;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Commerce.Amazon.Sync.Utility;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CA;
using PX.Objects.Common.Extensions;
using PX.Objects.SO;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon
{
	/// <summary>
	/// A base container for objects necessary to synchronize Amazon refund between local and external systems.
	/// </summary>
	/// <typeparam name="TMapped">The mapped refund entity type.</typeparam>
	/// <typeparam name="TOrderReturnData">The order return data type.</typeparam>
	public class AmazonRefundBucketBase<TMapped, TOrderReturnData> : EntityBucketBase, IEntityBucket
		where TMapped : MappedRefundBase<TOrderReturnData>, new()
		where TOrderReturnData : OrderReturnData, new()
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Refunds;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => new IMappedEntity[] { Refunds };

		/// <inheritdoc/>
		public TMapped Refunds { get; set; }
		public BCSyncStatus OriginalOrderSyncStatus { get; set; }
		public SalesInvoice OriginalInvoice { get; set; }
		public bool IsRefundForInvoice => OriginalInvoice != null;
	}

	/// <summary>
	/// Base class for Amazon Refund processors.
	/// </summary>
	/// <typeparam name="TBucket">The bucket type containing refund-related entities.</typeparam>
	/// <typeparam name="TMapped">The mapped refund entity type.</typeparam>
	/// <typeparam name="TOrderReturnData">The order return data type.</typeparam>
	public abstract class AmazonRefundBaseProcessor<TBucket, TMapped, TOrderReturnData> : BCProcessorBulkBase<PXGraph, TBucket, TMapped>, IProcessor
		where TBucket : AmazonRefundBucketBase<TMapped, TOrderReturnData>, new()
		where TMapped : MappedRefundBase<TOrderReturnData>, new()
		where TOrderReturnData : OrderReturnData, new()
	{
		protected IReportRunner<TOrderReturnData> _reportRunner;

		protected IOrderFinanceEventsDataProvider _orderFinanceEventsDataProvider;

		private IOrderDataProvider? _orderDataProvider;

		/// <summary>
		/// Gets or sets the finance events data provider factory that creates a new instance of the <see cref="IOrderFinanceEventsDataProvider"/>.
		/// </summary>
		[InjectDependency]
		public Func<IAmazonRestClient, IPeriodIterator, IOrderFinanceEventsDataProvider>? FinanceEventsDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets the period iterator.
		/// </summary>
		[InjectDependency]
		public IPeriodIterator? PeriodIterator { get; set; }

		[InjectDependency]
		public IAmazonReportConverterFactory ReportConverterFactory { get; set; }

		[InjectDependency]
		public IAmazonReportReaderFactory ReportReaderFactory { get; set; }

		[InjectDependency]
		public IReportRunnerFactory ReportRunnerFactory { get; set; }

		[InjectDependency]
		public IReportDataProviderFactory ReportDataProviderFactory { get; set; }

		/// <inheritdoc/>
		/// <summary>
		/// Gets or sets the payment method fee type service factory that creates a new instance of the <see cref="IPaymentChargeService{TParameter, TExternal}"/>.
		/// </summary>
		[InjectDependency]
		protected Func<int, PXCache<BCFeeMapping>, IAmazonPaymentMethodRefundFeeTypeService>? FeeTypeServiceFactory { get; set; }

		private IAmazonRefundPaymentChargeService? PaymentChargeService { get; set; }

		/// <summary>
		/// Gets or sets the payment charge service factory that creates a new instance of the <see cref="IPaymentChargeService{TParameter, TExternal}"/>.
		/// </summary>
		[InjectDependency]
		protected Func<ILogger, IPaymentMethodFeeTypeService, IAmazonRefundPaymentChargeService>? PaymentChargeServiceFactory { get; set; }

		/// <summary>
		/// Gets or sets the order data provider factory that creates a new instance of the <see cref="IOrderDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IAmazonRestClient, IOrderDataProvider>? OrderDataProviderFactory { get; set; }

		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);

			BCBindingAmazon bCBindingAmazon = GetBindingExt<BCBindingAmazon>();
			IAmazonRestClient client = ((AmazonConnector)iconnector).GetRestClient(bCBindingAmazon, GetBinding());

			IAmazonReportDataProvider reportDataProvider = ReportDataProviderFactory.CreateInstance(client, null, [bCBindingAmazon.Marketplace]);
			IAmazonReportConverter reportConverter = ReportConverterFactory.CreateInstance();
			IAmazonReportReader reportReader = ReportReaderFactory.CreateInstance();

			_reportRunner = ReportRunnerFactory.CreateInstance<TOrderReturnData>(reportDataProvider, reportConverter, reportReader);
			_orderFinanceEventsDataProvider = this.FinanceEventsDataProviderFactory!(client, PeriodIterator!);
			var feeTypeService = FeeTypeServiceFactory!(bCBindingAmazon.BindingID!.Value, (PXCache<BCFeeMapping>)Caches[typeof(BCFeeMapping)]);
			PaymentChargeService = PaymentChargeServiceFactory!(Logger, feeTypeService);
			_orderDataProvider = OrderDataProviderFactory!(client);
		}

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsImport(CancellationToken cancellationToken = default)
		{
			CreateReportSpecification reportFilter = CreateReportFileterForFetchImport();
			foreach (var returnData in (await GetApprovedReturnDataFromReport(reportFilter, cancellationToken)))
			{
				var orderStatus = GetOriginalOrderStatus(returnData.Key);
				if (orderStatus == null) continue;

				TMapped mappedExternObj = CreateMappedExternObj(returnData.Key, returnData.ToList(), orderStatus, reportFilter.DataStartTime);

				EntityStatus status = EnsureStatus(mappedExternObj, SyncDirection.Import, filter: false);
			}
		}

		/// <inheritdoc/>
		public override async Task<List<TBucket>> GetBucketsImport(List<BCSyncStatus> syncStatuses, CancellationToken cancellationToken = default)
		{
			List<TBucket> buckets = new();

			//We don't know when the return data is created in the report, so we can only assume it is created during 60 days after the return request date or last fetch date.
			int extendDateRange = 60;
			CreateReportSpecification reportDateFilter = CreateReportSpecificationFilter(syncStatuses.Min(x => x.ExternCreatedTS), syncStatuses.Max(x => x.ExternCreatedTS), extendDateRange);
			var returnDataByOrderId = (await GetApprovedReturnDataFromReport(reportDateFilter, cancellationToken))
										.ToDictionary(x => x.Key, v => v.ToList());
			Dictionary<string, BCSyncStatus> originalOrderStatusDict = GetOriginalOrderStatusList(syncStatuses.Select(x => x.ExternID)).ToDictionary(x => x.ExternID);

			foreach (var syncStatus in originalOrderStatusDict)
			{
				TBucket bucket = CreateBucket();
				bool hasReturnDataInReport = returnDataByOrderId.TryGetValue(syncStatus.Key, out var returnReports);

				bucket.Refunds = CreateMappedExternObj(syncStatus.Key, returnReports, syncStatus.Value, reportDateFilter.DataStartTime);
				bucket.OriginalOrderSyncStatus = syncStatus.Value;

				if (hasReturnDataInReport)
				{
					await Task.Yield();
					var financialEvents = await _orderFinanceEventsDataProvider
												.GetFinancialEventsWithReturnByOrderAsync(new() { OrderId = syncStatus.Key }, cancellationToken)
												.ToListAsync();

					if (!financialEvents.IsNullOrEmpty())
					{
						bucket.Refunds.Extern.FinancialEventList.AddRange(financialEvents);
						bucket.Refunds.Extern.OriginalOrder = await _orderDataProvider!.GetById(syncStatus.Key);
					}
				}

				EntityStatus status = EnsureStatus(bucket.Refunds, SyncDirection.Import);

				buckets.Add(bucket);
			}

			SetOriginalOrderToBuckets(buckets);

			return buckets;
		}

		#region Report date filter for Import

		protected virtual CreateReportSpecification CreateReportFileterForFetchImport()
		{
			BCEntityStats entityStats = BCEntityStats.PK.Find(this, Operation.ConnectorType, Operation.Binding, Operation.EntityType);
			DateTime endDate = DateTime.Now.Date;
			DateTime? startDate = GetBindingExt<BCBindingExt>().SyncOrdersFrom?.Date;

			if (Operation.PrepareMode == PrepareMode.Incremental && entityStats?.LastIncrementalImportDateTime.HasValue == true)
			{
				startDate = entityStats.LastIncrementalImportDateTime.Value.Date;
			}
			else if (Operation.StartDate.HasValue)
			{
				startDate = Operation.StartDate < startDate ? startDate : Operation.StartDate.Value.Date;
			}

			endDate = Operation.EndDate.HasValue && Operation.EndDate > startDate ? Operation.EndDate.Value.Date : endDate;
			int dayOffset = 1; //Cannot fetch the same day report
			if (startDate == endDate)
			{
				endDate = endDate.AddDays(dayOffset);
			}

			return CreateReportSpecificationFilter(startDate, endDate);
		}

		protected virtual CreateReportSpecification CreateReportSpecificationFilter(DateTime? minDate, DateTime? maxDate, int extendDayRange = 0)
		{
			DateTime dateNow = DateTime.Now.Date;
			DateTime startDate = minDate?.Date ?? dateNow.Date.AddDays(-AmazonConstants.MaxReturnReportDays);
			DateTime endDate = maxDate?.Date ?? dateNow;

			if (extendDayRange != 0)
			{
				endDate = endDate.AddDays(extendDayRange) > dateNow ? dateNow : endDate.AddDays(extendDayRange);
			}

			return new() { DataStartTime = startDate, DataEndTime = endDate };
		}

		#endregion

		protected virtual TMapped CreateMappedExternObj(string externId, List<TOrderReturnData> orderReturnData, BCSyncStatus parentOrderStatus, DateTime? fetchTime)
		{
			TMapped mappedObj = new();
			DateTime? createdTime = orderReturnData?.Min(x => x.ReturnDate);
			//There's no related report Date information in the report itself, in order to fetch the return data in the Process Data step,
			//we have to save the latest date that should be as close as possible to the date of the return data is added to the report.
			if (fetchTime != null && createdTime < fetchTime)
			{
				createdTime = fetchTime;
			}

			OrderRetuns<TOrderReturnData> orderReturns = new() { OrderId = externId, ReturnDate = orderReturnData?.Max(x => x.ReturnDate), OrderReturnList = orderReturnData };

			mappedObj = mappedObj.Set(orderReturns, orderReturns.OrderId, externId, orderReturns.ReturnDate, createdTime)
												.With(mapped => { mapped.ParentID = parentOrderStatus.SyncID; return mapped; });

			return mappedObj;
		}

		public virtual BCSyncStatus GetOriginalOrderStatus(string externOrderId)
		{
			return GetOriginalOrderStatusList(new[] { externOrderId }).FirstOrDefault();
		}

		public virtual List<BCSyncStatus> GetOriginalOrderStatusList(IEnumerable<string> externOrderIds)
		{
			return SelectFrom<BCSyncStatus>
					.Where<BCSyncStatus.connectorType.IsEqual<AmazonConnector.azConnectorType>
						.And<BCSyncStatus.bindingID.IsEqual<P.AsInt>>
						.And<BCSyncStatus.entityType.IsIn<P.AsString.ASCII.Fixed>>
						.And<BCSyncStatus.externID.IsIn<P.AsString>>>
					.View.Select(this, Operation.Binding,
								new[] { BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice, BCEntitiesAttribute.SOInvoice }, externOrderIds.ToArray())
					.Select(x => x.GetItem<BCSyncStatus>())
					.ToList();
		}

		protected virtual void SetOriginalOrderToBuckets(List<TBucket> buckets)
		{
			if (buckets.IsEmpty())
				return;

			foreach (var bucket in buckets)
			{
				if (bucket.OriginalOrderSyncStatus?.LocalID is null)
					continue;

				if (bucket.OriginalOrderSyncStatus?.EntityType == BCEntitiesAttribute.SOInvoice)
				{
					SalesInvoice originalInvoice = cbapi.GetByID<SalesInvoice>(bucket.OriginalOrderSyncStatus.LocalID);
					if (originalInvoice == null)
						throw new PXException(BCMessages.OrderNotSyncronized, bucket.OriginalOrderSyncStatus.ExternID);

					bucket.OriginalInvoice = originalInvoice;
					bucket.Refunds.Local = new();
				}
				else
				{
					SalesOrder originalOrder = cbapi.GetByID<SalesOrder>(bucket.OriginalOrderSyncStatus.LocalID);
					if (originalOrder == null)
						throw new PXException(BCMessages.OrderNotSyncronized, bucket.OriginalOrderSyncStatus.ExternID);

					bucket.Refunds.Local = originalOrder;
				}
			}
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(TBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			string returnOrderType = GetRefundOrderType(bucket, GetBindingExt<BCBindingAmazon>());
			SOOrderType orderTypeClass = SOOrderType.PK.Find(this, returnOrderType);
			List<SalesOrder> presentRefundOrders = GetExistingRefundOrders(returnOrderType, bucket.Refunds.Extern.OrderId, cancellationToken);

			List<(SalesOrder, List<TOrderReturnData>, List<ShipmentEvent>)> refundOrderList = SplitRefundData(bucket, presentRefundOrders);

			CreateRefundOrders(bucket, orderTypeClass, refundOrderList);
		}

		protected virtual void CreateRefundOrders(TBucket bucket, SOOrderType refundOrderType, List<(SalesOrder existedCROrder, List<TOrderReturnData> refundReportData, List<ShipmentEvent> associatedRefundEvents)> refundOrderList)
		{
			SalesOrder origOrder = bucket.Refunds.Local;
			origOrder.RefundOrders = new();

			foreach (var refundOrder in refundOrderList)
			{
				OrderReturnItems orderReturnItems = new(AmazonRefundPaymentChargeService.GetRefundShipmentAdjustments(refundOrder.associatedRefundEvents));
				string externalRef = GetExternalRefundOrderRef(refundOrder.refundReportData, refundOrder.associatedRefundEvents);

				SalesOrder impl = new()
				{
					ExternalRef = externalRef.ValueField(),
					OrderType = refundOrderType.OrderType.ValueField(),
					Id = refundOrder.existedCROrder?.Id,
					RefundID = externalRef,
					Description = GetMappedOrderDescription(refundOrder.refundReportData).ValueField(),
					Note = GetMappedOrderNote(refundOrder.refundReportData)
				};

				#region Generial Information

				MapGenerialInfo(bucket, impl, refundOrder.refundReportData, refundOrderType.HoldEntry, refundOrder.existedCROrder);

				#endregion

				#region ShipTo & BillTo Addresses

				if (bucket.IsRefundForInvoice)
				{
					MapShippingAddress(impl, bucket.OriginalInvoice);
					MapBillingAddress(impl, bucket.OriginalInvoice);
				}
				else
				{
					MapShippingAddress(impl, origOrder);
					MapBillingAddress(impl, origOrder);
				}

				#endregion

				#region SalesOrder Details

				MapRefundDetails(bucket, impl, refundOrder.refundReportData, orderReturnItems, refundOrder.existedCROrder);

				#endregion

				#region Discounts

				MapRefundDiscounts(impl, orderReturnItems, refundOrder.existedCROrder);

				#endregion

				#region Taxes

				MapTaxes(bucket, impl, orderReturnItems);

				#endregion

				#region Refund Payment

				var grouppedByDateRefundData = refundOrder.associatedRefundEvents.GroupBy(shipmentEvent => shipmentEvent.PostedDate);
				foreach (var assosiatedEventsByDate in grouppedByDateRefundData)
				{
					DateTime? eventsDate = assosiatedEventsByDate.Key;
					orderReturnItems = new(AmazonRefundPaymentChargeService.GetRefundShipmentAdjustments(assosiatedEventsByDate));

					//
					// The externalRef and the paymentReference values should be get from the grouped events.
					//
					externalRef = GetExternalRefundOrderRef(refundOrder.refundReportData, assosiatedEventsByDate.ToList());
					string paymentReference = GetRefundOrderPaymentReference(refundOrder.refundReportData, assosiatedEventsByDate);
					MapRefundPayment(bucket, impl, externalRef, paymentReference, orderReturnItems, refundOrder.existedCROrder);
				}

				#endregion

				origOrder.RefundOrders.Add(impl);
			}
		}

		#region Mapping Details for Refund Order

		protected virtual void MapGenerialInfo(TBucket bucket, SalesOrder newRefundOrder, List<TOrderReturnData> returnData, bool? holdEntry, SalesOrder existingRefundOrder)
		{
			newRefundOrder.Status = (existingRefundOrder?.Status?.Value ?? (holdEntry == true ? PX.Objects.SO.Messages.Hold : PX.Objects.SO.Messages.Open)).ValueField();

			var returnRequestDate = returnData.Min(x => x.ReturnDate).ToDate(false, PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<BCBindingExt>()?.OrderTimeZone));
			if (returnRequestDate.HasValue)
				newRefundOrder.Date = (new DateTime(returnRequestDate.Value.Date.Ticks)).ValueField();
			newRefundOrder.RequestedOn = newRefundOrder.Date;
			newRefundOrder.FinancialSettings = new FinancialSettings();
			newRefundOrder.ExternalOrderOrigin = GetBinding().BindingName.ValueField();

			if (bucket.IsRefundForInvoice)
			{
				newRefundOrder.FinancialSettings.Branch = bucket.OriginalInvoice.FinancialDetails.Branch;
				newRefundOrder.CustomerID = bucket.OriginalInvoice.CustomerID;
				newRefundOrder.CurrencyID = bucket.OriginalInvoice.Currency;
				newRefundOrder.LocationID = bucket.OriginalInvoice.LocationID;
			}
			else
			{
				newRefundOrder.FinancialSettings.Branch = bucket.Refunds.Local.FinancialSettings.Branch;
				newRefundOrder.CustomerID = bucket.Refunds.Local.CustomerID;
				newRefundOrder.CurrencyID = bucket.Refunds.Local.CurrencyID;
				newRefundOrder.LocationID = bucket.Refunds.Local.LocationID;
			}

		}

		protected virtual void MapRefundDetails(TBucket bucket, SalesOrder newRefundOrder, List<TOrderReturnData> returnData, OrderReturnItems orderRetunItems, SalesOrder existingRefundOrder)
		{
			newRefundOrder.Details = new List<SalesOrderDetail>();
			string warehouseInStore = GetWarehouseFromStore();
			string warehouseLocationInStore = GetWarehouseLocationFromStore();

			// Add Return Items
			foreach ((string ItemSKU, decimal ItemQty, decimal ItemUnitPrice, decimal ItemSubTotal) item in orderRetunItems.GetReturnItemsPriceQtyInfo())
			{
				TOrderReturnData returnItemInReport = returnData.FirstOrDefault(x => string.Equals(item.ItemSKU, x.SKU, StringComparison.OrdinalIgnoreCase));

				SalesOrderDetail detail = AddOneRefundDetail(newRefundOrder.FinancialSettings.Branch?.Value, returnItemInReport, item, warehouseInStore, warehouseLocationInStore);
				CheckExistingDetails(bucket, newRefundOrder, existingRefundOrder, detail);

				newRefundOrder.Details.Add(detail);
			}

			PX.Objects.IN.InventoryItem nonStockForReturnCharges =
				PX.Objects.IN.InventoryItem.PK.Find(this, GetBindingExt<BCBindingAmazon>().ReturnChargeItem);

			// Add Additional Return Charges
			foreach (AdditionalReturnCharge additionalReturnCharge in orderRetunItems.GetAdditionalReturnCharges())
			{
				SalesOrderDetail detail = new()
				{
					DiscountAmount = decimal.Zero.ValueField(),
					InventoryID = nonStockForReturnCharges.InventoryCD.ValueField(),
					Branch = newRefundOrder.FinancialSettings.Branch.Value.ValueField(),
					OrderQty = additionalReturnCharge.Qty.ValueField(),
					UnitPrice = additionalReturnCharge.Amount.ValueField(),
					LineDescription = additionalReturnCharge.ChargeType.ValueField(),
					ManualPrice = true.ValueField(),
					ExternalRef = additionalReturnCharge.Key.ValueField()
				};
				CheckExistingDetails(bucket, newRefundOrder, existingRefundOrder, detail);

				newRefundOrder.Details.Add(detail);
			}
		}

		protected virtual void CheckExistingDetails(TBucket bucket, SalesOrder newRefundOrder, SalesOrder existingRefundOrder, SalesOrderDetail detail)
		{
			DetailInfo matchedDetail = bucket.Refunds.Details?.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine && detail.ExternalRef.Value == d.ExternID);
			if (matchedDetail != null)
			{
				detail.Id = matchedDetail.LocalID; //Search by Details
			}
			else if (existingRefundOrder?.Details.Any() == true) //Serach by Existing line
			{
				SalesOrderDetail matchedLine = existingRefundOrder.Details.FirstOrDefault(soDetail =>
					soDetail.ExternalRef?.Value != null && soDetail.ExternalRef?.Value == detail.ExternalRef.Value
					|| soDetail.InventoryID?.Value?.Trim() == detail.InventoryID?.Value?.Trim() && (detail.UOM == null || detail.UOM.Value == soDetail.UOM?.Value));

				if (matchedLine != null && !newRefundOrder.Details.Any(i => i.Id == matchedLine.Id))
					detail.Id = matchedLine.Id;
			}
		}

		protected virtual SalesOrderDetail AddOneRefundDetail(string? branch, TOrderReturnData returnData, (string ItemSKU, decimal ItemQty, decimal ItemUnitPrice, decimal ItemSubTotal) itemPriceInfo,
			string warehouse, string warehouseLocation)
		{
			SearchInventoryItemOption searchInventoryItemOption = new()
			{
				ExternSku = itemPriceInfo.ItemSKU,
				ExternName = returnData?.ASIN,
				NotFoundMessage = AmazonMessages.ItemNotFound
			};
			SearchInventoryItemResult searchResult = GetHelper<AmazonHelper>().GetInventoryCDByExternID(searchInventoryItemOption);

			SalesOrderDetail detail = new()
			{
				DiscountAmount = Decimal.Zero.ValueField(),
				InventoryID = searchResult.InventoryCD.ValueField(),
				UOM = searchResult.UOM.ValueField(),
				Branch = branch.ValueField(),
				OrderQty = itemPriceInfo.ItemQty.ValueField(),
				UnitPrice = itemPriceInfo.ItemUnitPrice.ValueField(),
				LineDescription = returnData.ItemName.ValueField(),
				ManualPrice = true.ValueField(),
				ExternalRef = GetExternalReturnItemRef(returnData).ValueField(),
				ReasonCode = GetBindingExt<BCBindingExt>().ReasonCode.ValueField(),
				WarehouseID = warehouse.ValueField(),
				Location = warehouseLocation.ValueField(),
				Note = $"{returnData.ReturnType} || {returnData.ReturnReason}"
			};

			return detail;
		}

		protected virtual List<SalesOrder> GetExistingRefundOrders(string orderType, string externalRef, CancellationToken cancellationToken = default)
		{
			List<SalesOrder> existingRefundOrders = cbapi.GetAll<SalesOrder>(new SalesOrder()
			{
				OrderType = orderType.SearchField(),
				ExternalRef = externalRef.SearchField(StringCondition.StartsWith),
				OrderNbr = new StringReturn(),
				Status = new StringReturn(),
				CustomerID = new StringReturn(),
				CreatedDate = new DateTimeReturn(),
				Details = new List<SalesOrderDetail>() {
					new SalesOrderDetail() {
						ReturnBehavior = ReturnBehavior.OnlySpecified, InventoryID = new StringReturn(), ExternalRef = new StringReturn(), UOM = new StringReturn() } },
				DiscountDetails = new List<SalesOrdersDiscountDetails>() { new SalesOrdersDiscountDetails() { ExternalDiscountCode = new StringReturn() } },
			}, cancellationToken: cancellationToken).ToList() ?? new();

			return existingRefundOrders;
		}

		protected virtual string GetRefundOrderType(TBucket bucket, BCBindingAmazon bindingAmazon)
		{
			switch (bucket.OriginalOrderSyncStatus.EntityType)
			{
				case BCEntitiesAttribute.SOInvoice:
					{
						if (string.IsNullOrEmpty(bindingAmazon.AmazonReturnOrderType))
							throw new PXException(AmazonMessages.NoOrderTypeForFBAReturn);

						return bindingAmazon.AmazonReturnOrderType;
					}
				case BCEntitiesAttribute.OrderOfTypeInvoice:
					{
						if (string.IsNullOrEmpty(bindingAmazon.AmazonReturnOrderType))
							throw new PXException(AmazonMessages.NoOrderTypeForFBAReturn);

						return bindingAmazon.AmazonReturnOrderType;
					}
				case BCEntitiesAttribute.Order:
					{
						if (string.IsNullOrEmpty(bindingAmazon.SellerReturnOrderType))
							throw new PXException(AmazonMessages.NoOrderTypeForFBMReturn);

						return bindingAmazon.SellerReturnOrderType;
					}
				default: throw new PXArgumentException(bucket.OriginalOrderSyncStatus.EntityType);
			}
		}

		#region Map Shipping and Billing data from original SalesOrder/Invoice
		protected virtual Core.API.Address CreateAddressFrom(SalesInvoiceAddress address)
		{
			if (address == null)
				return null;

			return new()
			{
				AddressLine1 = address.AddressLine1,
				AddressLine2 = address.AddressLine2,
				City = address.City,
				Country = address.Country,
				PostalCode = address.PostalCode,
				State = address.State
			};
		}

		protected virtual Core.API.Address CreateAddressFrom(Core.API.Address address)
		{
			if (address == null)
				return null;

			return new()
			{
				AddressLine1 = address.AddressLine1,
				AddressLine2 = address.AddressLine2,
				City = address.City,
				Country = address.Country,
				PostalCode = address.PostalCode,
				State = address.State
			};
		}

		protected virtual Core.API.DocContact CreateContactFrom(SalesInvoiceDocContact contact)
		{
			if (contact == null)
				return null;

			return new()
			{
				Attention = contact.Attention,
				BusinessName = contact.BusinessName,
				Email = contact.Email,
				Phone1 = contact.Phone1
			};
		}

		protected virtual Core.API.DocContact CreateContactFrom(Core.API.DocContact contact)
		{
			if (contact == null)
				return null;

			return new()
			{
				Attention = contact.Attention,
				BusinessName = contact.BusinessName,
				Email = contact.Email,
				Phone1 = contact.Phone1
			};
		}

		protected virtual void MapShippingAddress(SalesOrder newRefundOrder, SalesInvoice originalInvoice)
		{
			newRefundOrder.ShipToAddressOverride = originalInvoice.ShipToAddressOverride;
			newRefundOrder.ShipToAddress = CreateAddressFrom(originalInvoice.ShipToAddress);

			newRefundOrder.ShipToContactOverride = originalInvoice.ShipToContactOverride;
			newRefundOrder.ShipToContact = CreateContactFrom(originalInvoice.ShipToContact);
		}

		protected virtual void MapShippingAddress(SalesOrder newRefundOrder, SalesOrder originalOrder)
		{
			newRefundOrder.ShipToAddressOverride = originalOrder.ShipToAddressOverride;
			newRefundOrder.ShipToAddress = CreateAddressFrom(originalOrder.ShipToAddress);

			newRefundOrder.ShipToContactOverride = originalOrder.ShipToContactOverride;
			newRefundOrder.ShipToContact = CreateContactFrom(originalOrder.ShipToContact);
		}

		protected virtual void MapBillingAddress(SalesOrder newRefundOrder, SalesInvoice originalInvoice)
		{
			newRefundOrder.BillToAddressOverride = originalInvoice.BillToAddressOverride;
			newRefundOrder.BillToAddress = CreateAddressFrom(originalInvoice.BillToAddress);

			newRefundOrder.BillToContactOverride = originalInvoice.BillToContactOverride;
			newRefundOrder.BillToContact = CreateContactFrom(originalInvoice.BillToContact);
		}

		protected virtual void MapBillingAddress(SalesOrder newRefundOrder, SalesOrder originalOrder)
		{
			newRefundOrder.BillToAddressOverride = originalOrder.BillToAddressOverride;
			newRefundOrder.BillToAddress = CreateAddressFrom(originalOrder.BillToAddress);

			newRefundOrder.BillToContactOverride = originalOrder.BillToContactOverride;
			newRefundOrder.BillToContact = CreateContactFrom(originalOrder.BillToContact);
		}

		#endregion

		protected virtual void MapTaxes(TBucket bucket, SalesOrder newRefundOrder, OrderReturnItems orderRetunItems)
		{
			StringValue taxID = null;
			StringValue taxZone = null;

			if (GetBindingExt<BCBindingExt>().TaxSynchronization == true)
			{
				if (bucket.IsRefundForInvoice)
				{
					var salesInvoice = bucket.OriginalInvoice;
					taxID = salesInvoice.TaxDetails.FirstOrDefault()?.TaxID;
					taxZone = salesInvoice.FinancialDetails.CustomerTaxZone;
				}
				else
				{
					var salesOrder = bucket.Refunds.Local;
					taxID = salesOrder.TaxDetails.FirstOrDefault()?.TaxID;
					taxZone = salesOrder.FinancialSettings.CustomerTaxZone;
				}
			}

			if (string.IsNullOrEmpty(taxID?.Value))
				return;


			newRefundOrder.IsTaxValid = true.ValueField();
			newRefundOrder.TaxDetails = new List<TaxDetail>()
			{
				new()
				{
					TaxID = taxID,
					TaxAmount = orderRetunItems.TotalTaxAmount.ValueField(),
					TaxableAmount = orderRetunItems.TotalTaxableAmount.ValueField()
				}
			};
			newRefundOrder.FinancialSettings.OverrideTaxZone = true.ValueField();
			newRefundOrder.FinancialSettings.CustomerTaxZone = taxZone;

			//Set tax calculation to default mode
			newRefundOrder.TaxCalcMode = PX.Objects.TX.TaxCalculationMode.TaxSetting.ValueField();
		}

		protected virtual void MapRefundPayment(TBucket bucket, SalesOrder newRefundOrder, string externReference, string paymentReference, OrderReturnItems orderReturnItems, SalesOrder existingRefundOrder)
		{
			ARPayment existingRefundPayment = SelectFrom<ARPayment>.Where<ARPayment.extRefNbr.IsEqual<@P.AsString>.
				And<ARPayment.docType.IsEqual<@P.AsString>.
				And<ARPayment.status.IsNotEqual<@P.AsString>>>>
				.View.Select(this, paymentReference, ARDocType.Refund, ARDocStatus.Voided)
				.Select(resultSet => resultSet.GetItem<ARPayment>())
				.FirstOrDefault();

			if (existingRefundPayment is not null)
			{
				Payment refundPayment = new()
				{
					Type = PX.Objects.AR.Messages.Refund.ValueField(),
					ReferenceNbr = existingRefundPayment.RefNbr.ValueField(),
					PaymentAmount = existingRefundPayment.CuryOrigDocAmt.ValueField(),
				};
				newRefundOrder.PaymentsToLink.Add(refundPayment);

				return;
			}
			else
			{
				SalesOrderPayment refundPayment = PopulateRefundPayment(bucket, newRefundOrder, externReference, paymentReference, orderReturnItems);
				PopulatePaymentCharges(orderReturnItems, refundPayment, bucket.Primary);
				PopulatePaymentNoteID(bucket, existingRefundOrder, refundPayment);

				if (newRefundOrder.Payments == null)
					newRefundOrder.Payments = new() { refundPayment };
				else
					newRefundOrder.Payments.Add(refundPayment);
			}
		}

		private SalesOrderPayment PopulateRefundPayment(TBucket bucket, SalesOrder newRefundOrder, string externReference, string paymentReference, OrderReturnItems orderReturnItems)
		{
			List<PXResult<ARPayment, CashAccount>> result = PXSelectJoin<ARPayment,
					InnerJoin<CashAccount, On<CashAccount.cashAccountID, Equal<ARPayment.cashAccountID>>,
					InnerJoin<BCSyncDetail, On<ARPayment.noteID, Equal<BCSyncDetail.localID>>,
					InnerJoin<BCSyncStatus, On<BCSyncStatus.syncID, Equal<BCSyncDetail.syncID>,
						And<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
						And<BCSyncStatus.parentSyncID, Equal<Required<BCSyncStatus.parentSyncID>>,
						And<BCSyncStatus.localID.IsNotNull>>>>>>>>>>
					.Select(this, BCEntitiesAttribute.Payment, bucket.Refunds.ParentID).AsEnumerable()
					.Cast<PXResult<ARPayment, CashAccount>>()
					.ToList();

			ARPayment arPayment = result.FirstOrDefault()?.GetItem<ARPayment>();
			CashAccount cashAccount = result.FirstOrDefault()?.GetItem<CashAccount>();

			//
			// The query supports the PaymentObsolete entity.
			// Should be removed when the PaymentObsolete entity is removed.
			//
			if (arPayment is null)
			{
				result = PXSelectJoin<ARPayment,
					InnerJoin<CashAccount, On<CashAccount.cashAccountID, Equal<ARPayment.cashAccountID>>,
					InnerJoin<BCSyncStatus, On<ARPayment.noteID, Equal<BCSyncStatus.localID>>>>,
					Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
						And<BCSyncStatus.parentSyncID, Equal<Required<BCSyncStatus.parentSyncID>>,
						And<BCSyncStatus.localID.IsNotNull>
					>>>>>.Select(this, BCEntitiesAttribute.PaymentObsolete, bucket.Refunds.ParentID).AsEnumerable()
					.Cast<PXResult<ARPayment, CashAccount>>()
					.ToList();

				arPayment = result.FirstOrDefault()?.GetItem<ARPayment>();
				cashAccount = result.FirstOrDefault()?.GetItem<CashAccount>();
			}

			if (arPayment == null)
				throw new PXException(AmazonMessages.OriginalPaymentNotImported, bucket.Refunds.ExternID);
			if (arPayment.Released != true)
				throw new PXException(BCMessages.OriginalPaymentNotReleased, arPayment.RefNbr, bucket.Refunds.ExternID);

			decimal? paymentRefundAmount = orderReturnItems.TotalTaxableAmount + orderReturnItems.TotalTaxAmount - orderReturnItems.TotalPromotionAmount;

			// The length of the SOAdjust::ExtRefNbr field.
			const int ExtRefNbrFieldLength = 40;
			return new SalesOrderPayment()
			{
				DocType = PX.Objects.AR.Messages.Refund.ValueField(),
				ExternalRef = externReference.TruncateString(ExtRefNbrFieldLength).ValueField(),
				PaymentRef = paymentReference.ValueField(),
				ApplicationDate = newRefundOrder.Date,
				Description = GetRefundPaymentDescription(bucket.Refunds.ExternID, externReference.KeySplit(1, bucket.Refunds.ExternID), GetBinding().BindingName).ValueField(),
				PaymentAmount = paymentRefundAmount.ValueField(),
				Hold = false.ValueField(),
				Refund = false.ValueField(),
				ValidateCCRefundOrigTransaction = false.ValueField(),
				AppliedToOrder = paymentRefundAmount.ValueField(),
				Currency = orderReturnItems.CurrencyCode.ValueField(),
				CashAccount = cashAccount.CashAccountCD.Trim().ValueField(),
				PaymentMethod = arPayment.PaymentMethodID.ValueField(),
				NeedRelease = true
			};
		}

		/// <summary>
		/// Populates the specified <paramref name="refundPayment"/> with payment charges.
		/// </summary>
		/// <param name="orderReturnItems">The order returns data that contains refund payment charge information.</param>
		/// <param name="refundPayment">The refund payment to fill up with payment newCharge data.</param>
		/// <param name="mappedEntity">The mapped entity.</param>
		protected virtual void PopulatePaymentCharges(OrderReturnItems orderReturnItems, SalesOrderPayment refundPayment, IMappedEntity mappedEntity)
		{
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			BCBindingAmazon bindingAmazon = GetBindingExt<BCBindingAmazon>();

			if (mappedEntity.Extern is not IReturnOriginalOrder orderReturns
				|| orderReturns.OriginalOrder is null)
				throw new ArgumentException($"The {nameof(orderReturns.OriginalOrder)} must have been fetched in {nameof(GetBucketsImport)}.");

			string externalOrderPaymentMethod = orderReturns.OriginalOrder.PaymentMethod;

			BCPaymentMethods paymentMethod = SelectFrom<BCPaymentMethods>
				.Where<BCPaymentMethods.bindingID.IsEqual<@P.AsInt>
					.And<BCPaymentMethods.storeCurrency.IsEqual<@P.AsString>>
					.And<BCPaymentMethods.storePaymentMethod.IsEqual<@P.AsString>>>
				.View.Select(this, bindingAmazon.BindingID, refundPayment.Currency.Value, externalOrderPaymentMethod);

			ChargeServiceParameters<IEnumerable<ShipmentItem>> chargeServiceParameter = new()
			{
				FeeChargeContainer = orderReturnItems.ReturnItems,
				PaymentHolder = refundPayment,
				PaymentMethodMapping = paymentMethod
			};

			PaymentChargeService!.PopulatePaymentCharges(chargeServiceParameter);
		}

		protected virtual void PopulatePaymentNoteID(TBucket bucket, SalesOrder existingRefundOrder, SalesOrderPayment refundPayment)
		{
			if (bucket.Refunds?.Details?.Any() == true)
			{
				bucket.Refunds?.Details.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.Payment && d.ExternID == refundPayment.ExternalRef?.Value)
										.With(p => refundPayment.NoteID = p.LocalID.ValueField());
			}

			if (refundPayment.NoteID?.Value != null)
				return;

			ARPayment existedCRPayment = PXSelect<PX.Objects.AR.ARPayment,
							Where<ARPayment.docType, Equal<Required<ARPayment.docType>>,
								And<ARPayment.externalRef, Equal<Required<ARPayment.externalRef>>>>>
							.Select(this, ARDocType.Refund, refundPayment.ExternalRef?.Value);
			if (existedCRPayment != null)
			{
				refundPayment.NoteID = existedCRPayment.NoteID.ValueField();
				refundPayment.ReferenceNbr= existedCRPayment.RefNbr.ValueField();
			}
		}

		protected virtual void MapRefundDiscounts(SalesOrder newRefundOrder, OrderReturnItems orderRetunItems, SalesOrder existingRefundOrder)
		{
			newRefundOrder.DisableAutomaticDiscountUpdate = true.ValueField();
			newRefundOrder.DiscountDetails = new();

			foreach (Promotion promotion in orderRetunItems.GetReturnPromotions())
			{
				int lengthExtDiscCodeField = GetExtDiscCodeFieldLength();
				string promotionType = promotion.PromotionType;

				SalesOrdersDiscountDetails discountDetail = new()
				{
					ExternalDiscountCode = promotionType.Length > lengthExtDiscCodeField
						? promotionType.Substring(0, lengthExtDiscCodeField).ValueField()
						: promotionType.ValueField(),

					Description = promotion.PromotionId.ValueField(),
					Type = PX.Objects.Common.Discount.DiscountType.ExternalDocument.ValueField(),
					DiscountAmount = promotion.PromotionAmount.CurrencyAmount.ValueField(),
					ManualDiscount = true.ValueField(),
				};

				newRefundOrder.DiscountDetails.Add(discountDetail);

				if (existingRefundOrder != null)
				{
					newRefundOrder.Id = existingRefundOrder
						.DiscountDetails
						.FirstOrDefault(existingDiscount => existingDiscount.ExternalDiscountCode?.Value == discountDetail.ExternalDiscountCode?.Value)?
						.Id;

					var deletedDiscountDetails = existingRefundOrder.DiscountDetails?.
						Where(existingOrderRefund => newRefundOrder.DiscountDetails == null || !newRefundOrder.DiscountDetails.Any(n => existingOrderRefund.Id == n.Id)).
						Select(n => new SalesOrdersDiscountDetails() { Id = n.Id, Delete = true })
						?? Enumerable.Empty<SalesOrdersDiscountDetails>();

					newRefundOrder.DiscountDetails?.AddRange(deletedDiscountDetails);
				}
			}
		}

		/// <summary>
		/// Retrieves the length of the SOOrderDiscountDetail.ExtDiscCode field from PXDBStringAttribute.
		/// </summary>
		/// <returns>The length of the SOOrderDiscountDetail.ExtDiscCode field</returns>
		protected virtual int GetExtDiscCodeFieldLength()
		{
			const int defaultLength = 15;

			return typeof(SOOrderDiscountDetail)
					.GetProperty(nameof(SOOrderDiscountDetail.ExtDiscCode))?
					.GetCustomAttribute<PXDBStringAttribute>()?
					.Length ?? defaultLength;
		}

		#endregion

		/// <inheritdoc/>
		public override async Task SaveBucketsImport(List<TBucket> buckets, CancellationToken cancellationToken = default)
		{
			foreach (var bucket in buckets)
			{
				await SaveBucketImport(bucket, cancellationToken);
			}
		}

		/// <inheritdoc/>
		protected async Task SaveBucketImport(TBucket bucket, CancellationToken cancellationToken = default)
		{
			TMapped obj = bucket.Refunds;
			SalesOrder order = obj.Local;

			try
			{
				DateTime? refundOrderCreatedTime = DateTime.Now;
				foreach (var refundOrder in order.RefundOrders ?? Enumerable.Empty<SalesOrder>())
				{
					var localID = refundOrder.Id;
					SalesOrder impl = refundOrder;

					if (refundOrder.Id == null)
					{
						using (var transaction = new PXTransactionScope())
						{
							#region Taxes
							//Logging for taxes
							GetHelper<AmazonHelper>().LogTaxDetails(bucket.Refunds.SyncID, refundOrder);
							#endregion

							impl = cbapi.Put<SalesOrder>(refundOrder, localID);
							LinkExistedPayments(refundOrder, impl);
							UpsertRefundPaymentCharges(impl, refundOrder.Payments);

							localID = impl.Id;
							refundOrderCreatedTime = impl.LastModified.Value;

							#region Taxes
							await GetHelper<AmazonHelper>().ValidateTaxes(bucket.Refunds.SyncID, impl, refundOrder);
							#endregion

							impl = cbapi.GetByID<SalesOrder>(impl.Id);

							transaction.Complete();
						}
					}

					if (!bucket.Refunds.Details.Any(x => x.LocalID == localID))
					{
						bucket.Refunds.AddDetail(BCEntitiesAttribute.CustomerRefundOrder, localID, refundOrder.RefundID);
					}

					UpdateSyncDetailsWtihOrderDetails(bucket, impl, refundOrder);

					UpdateSyncDetailsWithOrderPayments(bucket, impl, refundOrder);
				}

				bucket.Refunds.AddLocal(order, bucket.IsRefundForInvoice ? bucket.OriginalInvoice.Id : order.Id, refundOrderCreatedTime.ToDate(false));
				UpdateStatus(obj, BCSyncOperationAttribute.ExternInsert);
				Operation.Callback?.Invoke(new SyncInfo(bucket.Refunds?.SyncID ?? 0, SyncDirection.Import, SyncResult.Processed));
			}
			catch (Exception ex)
			{
				UpdateStatus(obj, BCSyncOperationAttribute.LocalInsert, ex.Message);
				Log(bucket.Refunds?.SyncID, SyncDirection.Import, ex);
				Operation.Callback?.Invoke(new SyncInfo(bucket.Refunds?.SyncID ?? 0, SyncDirection.Import, SyncResult.Error, ex));
			}

		}

		private void LinkExistedPayments(SalesOrder preparedRefundOrder, SalesOrder updatedRefundOrder)
		{
			foreach (Payment refundPayment in preparedRefundOrder.PaymentsToLink)
			{
				refundPayment.OrdersToApply =
				[
					new PaymentOrderDetail()
					{
						OrderNbr = updatedRefundOrder.OrderNbr,
						OrderType = updatedRefundOrder.OrderType,
						AppliedToOrder = refundPayment.PaymentAmount
					}
				];
				cbapi.Put<Payment>(refundPayment, refundPayment.Id);
			}
		}

		/// <summary>
		/// Inserts or updates the list of charges related to the payments of the specified <paramref name="updatedSalesOrder"/>.
		/// </summary>
		/// <param name="updatedSalesOrder">The added/updated refund sales order the new charges belong to.</param>
		/// <param name="preparedRefundPayments">The list of refund payments with payment charges to be added/updated.</param>
		protected virtual void UpsertRefundPaymentCharges(SalesOrder updatedSalesOrder, IEnumerable<SalesOrderPayment> preparedRefundPayments)
		{
			if (updatedSalesOrder.Payments is null || preparedRefundPayments is null || preparedRefundPayments.IsEmpty())
				return;

			foreach (SalesOrderPayment storedRefundPayment in updatedSalesOrder.Payments)
			{
				var arPayment = ARPayment.PK.Find(this, ARPaymentType.Refund, storedRefundPayment.ReferenceNbr.Value);
				storedRefundPayment.ExternalRef = arPayment.ExternalRef.ValueField();
				SalesOrderPayment preparedRefundPayment = preparedRefundPayments
					.First(payment => string.Equals(payment.ExternalRef.Value, storedRefundPayment.ExternalRef.Value, StringComparison.OrdinalIgnoreCase));

				if (preparedRefundPayment.Charges.IsNullOrEmpty())
					continue;

				Payment payment = new()
				{
					Type = storedRefundPayment.DocType,
					ReferenceNbr = storedRefundPayment.ReferenceNbr,
					Charges = preparedRefundPayment.Charges
				};

				cbapi.Put<Payment>(payment);
			}
		}

		protected virtual void UpdateSyncDetailsWtihOrderDetails(TBucket bucket, SalesOrder insertedRCOrder, SalesOrder refundOrder)
		{
			List<SalesOrderDetail> details = refundOrder.Id != null ? refundOrder.Details : insertedRCOrder.Details;
			if (details?.Any() != true) return;

			foreach (var lineitem in details)
			{
				if (bucket.Refunds.Details.Any(x => x.LocalID == lineitem.Id))
					continue;

				var matchedLine = refundOrder.Details.FirstOrDefault(x => x.InventoryID?.Value == lineitem.InventoryID.Value || x.ExternalRef?.Value == lineitem.ExternalRef?.Value);
				if (matchedLine == null)
					throw new PXException(BCMessages.CannotMapLines);

				bucket.Refunds.AddDetail(BCEntitiesAttribute.OrderLine, lineitem.Id, matchedLine.ExternalRef?.Value);
			}
		}

		protected virtual void UpdateSyncDetailsWithOrderPayments(TBucket bucket, SalesOrder insertedRCOrder, SalesOrder refundOrder)
		{
			List<SalesOrderPayment> payments = refundOrder.Id != null ? refundOrder.Payments : insertedRCOrder.Payments;
			if (payments?.Any() != true) return;

			foreach (var payment in payments)
			{
				if (string.IsNullOrEmpty(payment.ReferenceNbr?.Value))
					continue;

				var arPayment = ARPayment.PK.Find(this, ARPaymentType.Refund, payment.ReferenceNbr.Value);
				if (arPayment == null) continue;

				payment.ExternalRef = arPayment.ExternalRef.ValueField();
				payment.NoteID = arPayment.NoteID.ValueField();

				bool needRelease = payment.NoteID != null && arPayment.Released != true && arPayment.Status == ARDocStatus.Balanced
								&& (payment.NeedRelease || refundOrder.Payments.Any(pay => pay.ExternalRef.Value == payment?.ExternalRef.Value && pay.NeedRelease));
				if (needRelease)
				{
					try
					{
						cbapi.Invoke<Payment, ReleasePayment>(null, payment.NoteID.Value);
					}
					catch (Exception ex)
					{
						Logger.LogCommerceError(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Refunds), ex);
					}
				}

				if (payment.NoteID?.Value != null && !bucket.Refunds.Details.Any(x => x.LocalID == payment.NoteID?.Value))
				{
					bucket.Refunds.AddDetail(BCEntitiesAttribute.Payment, payment.NoteID?.Value, payment.ExternalRef?.Value);
				}
			}
		}

		/// <summary>
		/// Gets the payment reference for the refund order payment.
		/// </summary>
		/// <param name="refundReportDataList">The refund report data.</param>
		/// <param name="refundFinancialEvents">The refund financial events.</param>
		/// <returns>The payment reference for the refund order payment.</returns>
		protected virtual string GetRefundOrderPaymentReference(List<TOrderReturnData> refundReportDataList, IEnumerable<ShipmentEvent> refundFinancialEvents)
			=> $"{refundReportDataList.First().OrderId}; {refundFinancialEvents.Max(financialEvent => financialEvent.PostedDate)?.ToString(AmazonConstants.BankTransactionDateTimeFormat)}";

		#region abstract methods

		protected abstract Task<IEnumerable<IGrouping<string, TOrderReturnData>>> GetApprovedReturnDataFromReport(CreateReportSpecification reportFilter, CancellationToken cancellationToken = default);

		protected abstract List<(SalesOrder, List<TOrderReturnData>, List<ShipmentEvent>)> SplitRefundData(TBucket bucket, List<SalesOrder> presentCROrders);

		protected abstract string GetExternalRefundOrderRef(List<TOrderReturnData> refundReportDataList, List<ShipmentEvent> refundFinancialEvents);

		protected abstract string GetMappedOrderDescription(List<TOrderReturnData> refundReportDataList);

		protected abstract string GetRefundPaymentDescription(string orderId, string returnId, string storeName);

		protected abstract string GetMappedOrderNote(List<TOrderReturnData> refundReportDataList);

		protected abstract string GetExternalReturnItemRef(TOrderReturnData orderReturnData);

		protected abstract string GetWarehouseFromStore();

		protected abstract string GetWarehouseLocationFromStore();

		#endregion

		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsExport(CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<List<TBucket>> GetBucketsExport(List<BCSyncStatus> syncStatuses, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task SaveBucketsExport(List<TBucket> buckets, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		#endregion

	}
}
