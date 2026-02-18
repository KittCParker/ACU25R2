using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.API.Rest.Constants;
using PX.Commerce.Amazon.Domain.Payments;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Commerce.Amazon.Sync.Utility;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Objects.Model;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.Common.Extensions;
using PX.Objects.SO;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon
{
	/// <summary>
	/// A container for objects necessary to synchronize Amazon payments between local and external systems.
	/// </summary>
	public class AmazonPaymentEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Payment;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => new IMappedEntity[] { Primary };

		public MappedPayment Payment;
	}

	/// <summary>
	/// Represents a restrictor for Amazon payments synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class AmazonPaymentsRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}

		/// <inheritdoc/>
		public FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Payments
			return base.Restrict<MappedPayment>(mapped, delegate (MappedPayment obj)
			{
				if (obj.Extern is ExternalPaymentData externalPaymentData)
				{
					var processingContext = processor.Operation.PrepareMode == PrepareMode.None;

					if (processingContext && obj.Extern.ShipmentEvents.IsEmpty())
						return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.PaymentNotReadyToBeProcessed));
					else if (processingContext && obj.Extern.DiscrepancyBetweenPaymentAndOrderTotalAmounts)
						return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.NotAllPaymentReady));

					BCBindingExt bindingExt = processor.GetBindingExt<BCBindingExt>();
					string amazonOrderID = obj.Extern.ExternalOrder.AmazonOrderId;

					BCSyncStatus orderSyncStatus = obj.Extern.ParentOrderSyncStatus ??
						SelectFrom<BCSyncStatus>.
							Where<BCSyncStatus.connectorType.IsEqual<P.AsString.ASCII.Fixed>.
								And<BCSyncStatus.entityType.IsIn<P.AsString.ASCII.Fixed>>.
								And<BCSyncStatus.externID.IsIn<P.AsString>>>.
							View.Select((PXGraph)processor,
								processor.Operation.ConnectorType,
								new[] { BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice, BCEntitiesAttribute.SOInvoice },
								amazonOrderID);

					if (orderSyncStatus is null)
					{
						//Skip if order not synced
						return new(FilterStatus.Invalid,
								PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedOrderNotSynced, obj.ExternID, amazonOrderID));
					}

					if (HasDeferredPayment(obj.Extern.ExternalOrder, obj.Extern.ShipmentEvents))
						return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeNoPrefix(AmazonMessages.PaymentIsDeferredAndCannotBeImported));

					bool HasDeferredPayment(Order order, List<ShipmentEvent> shipmentEvent) =>
						shipmentEvent.IsEmpty() && order.PaymentMethodDetails?.Contains(Payments.InvoicedOrderPaymentMethod) == true;
				}

				return null;
			});
			#endregion
		}
	}

	/// <summary>
	/// Processes payments in the Amazon connector.
	/// </summary>
	[BCProcessor(typeof(AmazonConnector), BCEntitiesAttribute.PaymentObsolete, BCCaptions.PaymentObsolete, 231,
		IsInternal = false,
		Direction = SyncDirection.Import,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.AR.ARPaymentEntry),
		ExternTypes = new Type[] { typeof(Order) },
		LocalTypes = new Type[] { typeof(Payment) },
		AcumaticaPrimaryType = typeof(PX.Objects.AR.ARPayment),
		AcumaticaPrimarySelect = typeof(Search<PX.Objects.AR.ARPayment.refNbr, Where<PX.Objects.AR.ARPayment.docType, Equal<ARDocType.payment>>>),
		URL = "orders-v3/order/{0}",
		RequiresOneOf = new string[] { BCEntitiesAttribute.Order + "." + BCEntitiesAttribute.SOInvoice + "." + BCEntitiesAttribute.OrderOfTypeInvoice })]
	public class AmazonPaymentProcessor : PaymentProcessorBase<AmazonPaymentProcessor, AmazonPaymentEntityBucket, MappedPayment>, IProcessor
	{
		private IShipmentEventDataProvider _shipmentEventDataProvider;

		private IOrderDataProvider _orderDataProvider;

		/// <summary>
		/// Gets or sets the fee type service factory that creates a new instance of the <see cref="IPaymentMethodFeeTypeService"/>
		/// </summary>
		[InjectDependency]
		protected Func<int, PXCache<BCFeeMapping>, IAmazonPaymentMethodOrderFeeTypeService> FeeTypeServiceFactory { get; set; }

		/// <summary>
		/// Gets or sets the finance events data provider factory that creates a new instance of the <see cref="IOrderFinanceEventsDataProvider"/>.
		/// </summary>
		[InjectDependency]
		public Func<IAmazonRestClient, IPeriodIterator, IOrderFinanceEventsDataProvider> FinanceEventsDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets the period iterator.
		/// </summary>
		[InjectDependency]
		public IPeriodIterator PeriodIterator { get; set; }

		[InjectDependency]
		protected IShipmentEventDataProviderFactory ShipmentEventDataProviderFactory { get; set; }

		[InjectDependency]
		protected IOrderDataProviderFactory OrderDataProviderFactory { get; set; }

		private IAmazonOrderPaymentChargeService PaymentChargeService { get; set; }

		/// <summary>
		/// Gets or sets the payment charge service factory that creates a new instance of the <see cref="IPaymentChargeService{TParameter, TExternal}"/>
		/// </summary>
		[InjectDependency]
		protected Func<ILogger, IPaymentMethodFeeTypeService, IAmazonOrderPaymentChargeService> PaymentChargeServiceFactory { get; set; }

		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			var binding = base.GetBinding();
			var client = ((AmazonConnector)iconnector).GetRestClient(GetBindingExt<BCBindingAmazon>(), binding);
			_orderDataProvider = OrderDataProviderFactory.CreateInstance(client);
			_shipmentEventDataProvider = this.ShipmentEventDataProviderFactory.CreateInstance(this.FinanceEventsDataProviderFactory(client, PeriodIterator));
			var feeTypeService = FeeTypeServiceFactory(binding.BindingID.Value, (PXCache<BCFeeMapping>)Caches[typeof(BCFeeMapping)]);
			PaymentChargeService = PaymentChargeServiceFactory(Logger, feeTypeService);
		}

		/// <inheritdoc/>
		public override async Task<MappedPayment> PullEntity(String externID, String jsonObject, CancellationToken cancellationToken = default)
		{
			return null;
		}

		/// <inheritdoc/>
		public override async Task<MappedPayment> PullEntity(Guid? localID, Dictionary<string, object> fields, CancellationToken cancellationToken = default)
		{
			return null;
		}

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedPayment>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			var externEntity = (ExternalPaymentData)entity;

			string uniqueField = externEntity.ExternalPaymentID.ToString();
			if (string.IsNullOrEmpty(uniqueField))
				return null;

			List<MappedPayment> result = new List<MappedPayment>();
			foreach (PX.Objects.AR.ARRegister item in GetHelper<AmazonHelper>().PaymentByExternalRef.Select(uniqueField))
			{
				Payment data = new Payment() { SyncID = item.NoteID, SyncTime = item.LastModifiedDateTime };
				result.Add(new MappedPayment(data, data.SyncID, data.SyncTime));
			}

			return new PullSimilarResult<MappedPayment>() { UniqueField = uniqueField, Entities = result };
		}

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			throw new PXException(AmazonMessages.FetchIsNotSupportedForAmazonPayments, BCCaptions.PaymentObsolete, AmazonCaptions.Payment);
		}

		private IEnumerable<BCSyncStatus> GetAmazonPaymentSyncHistory(string amazonOrderId) =>
			SelectFrom<BCSyncStatus>.
			Where<BCSyncStatus.connectorType.IsEqual<@P.AsString.Fixed.ASCII>.
				And<BCSyncStatus.bindingID.IsEqual<@P.AsInt>.
				And<BCSyncStatus.entityType.IsEqual<BCEntitiesAttribute.paymentObsolete>.
				And<BCSyncStatus.externID.StartsWith<@P.AsString>>>>>.View.
			Select(this, Operation.ConnectorType, Operation.Binding, string.Format($"{amazonOrderId}")).
			RowCast<BCSyncStatus>();

		public virtual FinancialEventsFilter GenerateFinancialEventFilter(DateTime? minDateTime, DateTime? maxDateTime, DateTime? syncOrdersFrom)
		{
			FinancialEventsFilter filter = new FinancialEventsFilter();
			if (minDateTime.HasValue || maxDateTime.HasValue)
			{
				DateTime? localMinDateTime = minDateTime?.ToDate();
				filter.PostedAfter = localMinDateTime >= syncOrdersFrom ? localMinDateTime : syncOrdersFrom;
				if (maxDateTime.HasValue)
				{
					filter.PostedBefore = maxDateTime.ToDate();
				}
			}
			else if (syncOrdersFrom.HasValue)
			{
				filter.PostedAfter = syncOrdersFrom.Value;
			}

			return filter;
		}

		/// <inheritdoc/>
		public override void ControlDirection(AmazonPaymentEntityBucket bucket, BCSyncStatus status, ref bool shouldImport, ref bool shouldExport, ref bool skipSync, ref bool skipForce)
		{
			Order externalOrder = bucket.Payment.Extern.ExternalOrder;

			//Mark payment as Invalied for ReplacementOrder
			if (externalOrder?.IsReplacementOrder == true)
			{
				skipForce = true;
				skipSync = true;
				SetInvalidStatus(bucket.Primary, PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.PaymentForReplacementOrderIsInvalid, externalOrder?.AmazonOrderId));
				shouldImport = false;
			}

			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			// Mark a payment as filtered for an order that was created before SyncOrdersFrom
			if (Operation.SyncMethod != SyncMode.Force && bindingExt.SyncOrdersFrom != null
				&& ((externalOrder != null && externalOrder?.PurchaseDate?.ToDate(timeZone: PXTimeZoneInfo.FindSystemTimeZoneById(bindingExt.OrderTimeZone)) < bindingExt.SyncOrdersFrom)))
			{
				skipSync = true;
				UpdateSyncStatus(bucket.Payment, null,
					PXMessages.LocalizeFormatNoPrefixNLA(AmazonMessages.LogPaymentSkippedCreatedBeforeSyncOrdersFrom, externalOrder?.AmazonOrderId, bindingExt.SyncOrdersFrom.Value.Date.ToString("d")),
					BCSyncStatusAttribute.Filtered);

				shouldImport = false;
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(AmazonPaymentEntityBucket bucket, BCSyncStatus syncStatus, CancellationToken cancellationToken = default)
		{
			return await EnsurePaymentSyncRecord(bucket, syncStatus, cancellationToken);
		}

		private async Task<EntityStatus> EnsurePaymentSyncRecord(MappedPayment mappedPayment, BCSyncStatus syncStatus, CancellationToken cancellationToken = default)
		{
			if (mappedPayment is null)
				throw new PXArgumentException(nameof(mappedPayment));

			ExternPaymentID externPaymentID = ExternPaymentID.CreateFrom(syncStatus.ExternID);
			ValidateSyncStatus(externPaymentID);

			Order order = await GetExternalOrderData(externPaymentID, cancellationToken);

			if (order?.AmazonOrderId == null)
				return EntityStatus.None;

			BCSyncStatus parentOrderStatus =
				SelectFrom<BCSyncStatus>.
					Where<BCSyncStatus.connectorType.IsEqual<P.AsString.ASCII.Fixed>.
						And<BCSyncStatus.entityType.IsIn<P.AsString.ASCII.Fixed>>.
						And<BCSyncStatus.externID.IsIn<P.AsString>>>.View.Select(this,
							Operation.ConnectorType,
							new[] { BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice, BCEntitiesAttribute.SOInvoice },
							externPaymentID.AmazonOrderID);

			ExternalPaymentData externalPaymentData = new(externPaymentID, order, order.ShipmentEvents, parentOrderStatus);

			mappedPayment
				.Set(externalPaymentData, syncStatus.ExternID, syncStatus.ExternDescription, order.LastUpdateDate.ToDate(), order.LastUpdateDate.ToDate())
				.With(paymentEntity => { paymentEntity.ParentID = parentOrderStatus?.SyncID; return paymentEntity; });

			return EnsureStatus(mappedPayment, SyncDirection.Import);
		}

		protected virtual async Task<Order> GetExternalOrderData(ExternPaymentID externPaymentID, CancellationToken cancellationToken)
		{
			Order order = await _orderDataProvider.GetById(externPaymentID.AmazonOrderID);

			order.ShipmentEvents = await GetShipmentEvents(externPaymentID, cancellationToken);

			return order;
		}

		private Task<EntityStatus> EnsurePaymentSyncRecord(AmazonPaymentEntityBucket bucket, BCSyncStatus syncStatus, CancellationToken cancellationToken = default)
		{
			bucket.Payment ??= new MappedPayment();

			return EnsurePaymentSyncRecord(bucket.Payment, syncStatus, cancellationToken);
		}

		/// <summary>
		/// By default, amazon payments are imported as a singe payments(1 order - 1 payment). But it has to perform some validations:
		/// 1. It's possible to import a payment as a single payment, if it's the first payment for the order or if the order doesn't have any multipayments
		/// 2. It's possible to import a payment as a multipayment only if the order has already had multipayments.
		/// </summary>
		/// <param name="externPaymentID"></param>
		/// <exception cref="PXException"></exception>
		protected virtual void ValidateSyncStatus(ExternPaymentID externPaymentID)
		{
			if(externPaymentID.IsSinglePayment)
			{
				throw new PXException(AmazonMessages.FullPaymentIsExpected, externPaymentID.ToString(), BCCaptions.PaymentObsolete, BCCaptions.Payment);
			}

			IEnumerable<BCSyncStatus> paymentSyncStatuses = GetAmazonPaymentSyncHistory(externPaymentID.AmazonOrderID).ToList();

			bool hasSinglePayment = paymentSyncStatuses.Any(syncStatus => !syncStatus.ExternID.Contains(";"));
			bool hasMultipayments = paymentSyncStatuses.Any(syncStatus => syncStatus.ExternID.Contains(";"));
			bool firstPaymentForOrder = paymentSyncStatuses.Count() == 1;

			if (externPaymentID.IsSinglePayment && hasMultipayments)
			{
				string nextExternID = GetNextExternID(externPaymentID.AmazonOrderID, paymentSyncStatuses);
				throw new PXException(AmazonMessages.OrderHasPartialPayments, externPaymentID.ToString(), externPaymentID.AmazonOrderID, nextExternID);
			}
			else if(!externPaymentID.IsSinglePayment && hasSinglePayment)
			{
				throw new PXException(AmazonMessages.OrderAlreadyHasFullPayment, externPaymentID.AmazonOrderID);
			}
			else if (!externPaymentID.IsSinglePayment && firstPaymentForOrder)
			{
				throw new PXException(AmazonMessages.FullPaymentIsExpected, externPaymentID.ToString(), BCCaptions.PaymentObsolete, BCCaptions.Payment);
			}
		}

		protected virtual string GetNextExternID(string amazonOrderID, IEnumerable<BCSyncStatus> paymentSyncStatuses) =>
			new object[] { amazonOrderID, GetNextPartialPaymentID(paymentSyncStatuses) }.KeyCombine();

		protected virtual int GetNextPartialPaymentID(IEnumerable<BCSyncStatus> paymentSyncStatuses) =>
			int.Parse(paymentSyncStatuses.
				Where(syncStatus => syncStatus.ExternID.Contains(";")).
				Select(x => x.ExternID.Split(';').Last()).
				Max()) + 1;

		/// <summary>
		/// If the payment is imported as a single payment, then it will return a list of shipment events for the order. 
		/// Otherwise (if the payment is imported as a multipayment), it returns a list of shipment events for the specific shipment event ID.
		/// </summary>
		/// <param name="bucket"></param>
		/// <param name="externalPaymentID"></param>
		/// <returns></returns>
		private async Task<List<ShipmentEvent>> GetShipmentEvents(ExternPaymentID externalPaymentID, CancellationToken cancellationToken = default) =>
			externalPaymentID.IsSinglePayment ?
				await _shipmentEventDataProvider.GetListOfShipmentEventsBy(externalPaymentID.AmazonOrderID, cancellationToken).ToListAsync() :
				await GetShipmentEventByOrderAndEventID(externalPaymentID.AmazonOrderID, externalPaymentID.ShipmentEventID, cancellationToken);

		protected virtual async Task<List<ShipmentEvent>> GetShipmentEventByOrderAndEventID(string amazonOrderID, int? shipmentEventID, CancellationToken cancellationToken) =>
			shipmentEventID is null ?
				throw new PXArgumentException(nameof(shipmentEventID), ErrorMessages.ArgumentNullException) :
				new() { await _shipmentEventDataProvider.GetShipmentEventBy(amazonOrderID, (int)shipmentEventID, cancellationToken) };

		/// <inheritdoc/>
		public override async Task MapBucketImport(AmazonPaymentEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedPayment obj = bucket.Payment;
			ExternalPaymentData externalPaymentData = obj.Extern;
			Order externalOrder = externalPaymentData.ExternalOrder;
			List<ShipmentEvent> shipmentEvents = externalPaymentData.ShipmentEvents;
			Payment impl = obj.Local = new Payment();

			Payment presented = existing?.Local as Payment;

			// process data received from Finances API for charges and fees of the order
			impl.Charges = new List<PaymentCharge>();

			// map appropriate payment method (as well as cash account Id)
			string currencyCode = GetCurrencyCode(externalOrder, shipmentEvents.FirstOrDefault());
			BCPaymentMethods methodMapping = GetHelper<AmazonHelper>().GetPaymentMethodMapping(externalOrder.PaymentMethod, currencyCode, out string cashAcount);
			var paymentMappingId = methodMapping.PaymentMappingID;
			var cashAccountId = methodMapping.CashAccountID ?? 0;
			var storePaymentMethod = methodMapping.StorePaymentMethod;
			// if the payment already exists then we neeed to keep the same payment method and cash account
			if (presented != null && presented.PaymentMethod.Value != methodMapping?.PaymentMethodID?.Trim())
			{
				impl.PaymentMethod = presented.PaymentMethod;
				impl.CashAccount = presented.CashAccount;

				// get paymentMappingId and cashAccountId of mappedEntity payment method mapping
				BCPaymentMethods existingPaymentMapping = GetHelper<AmazonHelper>().GetPaymentMethodMapping(presented.PaymentMethod.Value, currencyCode, out _);
				paymentMappingId = existingPaymentMapping.PaymentMappingID;
				cashAccountId = existingPaymentMapping.CashAccountID ?? 0;
				storePaymentMethod = existingPaymentMapping.StorePaymentMethod;
			}
			else
			{
				impl.PaymentMethod = methodMapping?.PaymentMethodID?.Trim()?.ValueField();
				impl.CashAccount = cashAcount?.Trim()?.ValueField();
			}

			decimal calculatedPaymentAmount = externalPaymentData.GetPaymentAmount();

			PopulatePaymentCharges(externalPaymentData, impl, methodMapping);

			if (externalPaymentData.DiscrepancyBetweenPaymentAndOrderTotalAmounts)
				throw new PXException(AmazonMessages.NotAllPaymentReady);

			ARInvoice invoice = null;
			PX.Objects.SO.SOOrder order = null;
			PX.Objects.AR.Customer customer;
			PX.Objects.CR.Location location;
			bool? anyUnreleasedPayments = false;

			bool FBAImportedAsOrder = externalPaymentData.ParentOrderSyncStatus.EntityType.IsIn(BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice);

			if (FBAImportedAsOrder)
			{
				PXResult<PX.Objects.SO.SOOrder, PX.Objects.AR.Customer, PX.Objects.CR.Location, BCSyncStatus> result = PXSelectJoin<PX.Objects.SO.SOOrder,
					   InnerJoin<PX.Objects.AR.Customer, On<PX.Objects.AR.Customer.bAccountID, Equal<SOOrder.customerID>>,
					   InnerJoin<PX.Objects.CR.Location, On<PX.Objects.CR.Location.locationID, Equal<SOOrder.customerLocationID>>,
					   InnerJoin<BCSyncStatus, On<PX.Objects.SO.SOOrder.noteID, Equal<BCSyncStatus.localID>>>>>,
					   Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						   And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						   And<BCSyncStatus.entityType, In<Required<BCEntity.entityType>>,
						   And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>
					   .Select(this, new object[] { BCEntitiesAttribute.Order, BCEntitiesAttribute.OrderOfTypeInvoice }, externalOrder.AmazonOrderId)
					   .Select(r => (PXResult<PX.Objects.SO.SOOrder, PX.Objects.AR.Customer, PX.Objects.CR.Location, BCSyncStatus>)r).FirstOrDefault();

				if (result == null) throw new PXException(BCMessages.LogPaymentSkippedOrderNotSynced, bucket.Payment.ExternID, externalOrder.AmazonOrderId);

				order = result.GetItem<PX.Objects.SO.SOOrder>();
				customer = result.GetItem<PX.Objects.AR.Customer>();
				location = result.GetItem<PX.Objects.CR.Location>();

				// when order status is Completed, check if it has already been invoiced
				// if yes, proceed adding the payment to corresponding invoice as same as for FBA order
				if (order.Status.IsIn(SOOrderStatus.Completed, SOOrderStatus.Invoiced))
				{
					IEnumerable<PXResult<ARInvoice, SOOrderShipment, ARAdjust>> invoiceAndAdjustmentsResult = PXSelectJoin<ARInvoice,
						InnerJoin<SOOrderShipment, On<SOOrderShipment.invoiceType, Equal<ARInvoice.docType>,
							And<SOOrderShipment.invoiceNbr, Equal<ARInvoice.refNbr>>>,
						LeftJoin<ARAdjust, On<ARAdjust.adjdDocType, Equal<ARInvoice.docType>,
							And<ARAdjust.adjdRefNbr, Equal<ARInvoice.refNbr>,
							And<ARAdjust.voided, Equal<False>>>>>>,
						Where<SOOrderShipment.orderType, Equal<Required<SOOrderShipment.orderType>>,
							And<SOOrderShipment.orderNbr, Equal<Required<SOOrderShipment.orderNbr>>>>>
						.Select(this, order.OrderType, order.OrderNbr)
						.Cast<PXResult<ARInvoice, SOOrderShipment, ARAdjust>>();

					invoice = invoiceAndAdjustmentsResult?.FirstOrDefault()?.GetItem<ARInvoice>();
					anyUnreleasedPayments = CheckUnreleasedAdjustments(presented, invoiceAndAdjustmentsResult.RowCast<ARAdjust>());
				}
			}
			else
			{
				IEnumerable<PXResult<ARInvoice, PX.Objects.AR.Customer, PX.Objects.CR.Location, BCSyncStatus, ARAdjust>> result = PXSelectJoin<ARInvoice,
					   InnerJoin<PX.Objects.AR.Customer, On<PX.Objects.AR.Customer.bAccountID, Equal<ARInvoice.customerID>>,
					   InnerJoin<PX.Objects.CR.Location, On<PX.Objects.CR.Location.locationID, Equal<ARInvoice.customerLocationID>>,
					   InnerJoin<BCSyncStatus, On<ARInvoice.noteID, Equal<BCSyncStatus.localID>>,
					   LeftJoin<ARAdjust, On<ARAdjust.adjdDocType, Equal<ARInvoice.docType>,
						   And<ARAdjust.adjdRefNbr, Equal<ARInvoice.refNbr>,
						   And<ARAdjust.voided, Equal<False>>>>>>>>,
					   Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						   And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						   And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
						   And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>
					   .Select(this, BCEntitiesAttribute.SOInvoice, externalOrder.AmazonOrderId)
					   .Cast<PXResult<ARInvoice, PX.Objects.AR.Customer, PX.Objects.CR.Location, BCSyncStatus, ARAdjust>>();

				if (result == null) throw new PXException(BCMessages.LogPaymentSkippedOrderNotSynced, bucket.Payment.ExternID, externalOrder.AmazonOrderId);

				invoice = result.FirstOrDefault()?.GetItem<ARInvoice>();
				customer = result.FirstOrDefault()?.GetItem<PX.Objects.AR.Customer>();
				location = result.FirstOrDefault()?.GetItem<PX.Objects.CR.Location>();
				anyUnreleasedPayments = CheckUnreleasedAdjustments(presented, result.RowCast<ARAdjust>());
			}

			if (invoice == null && order == null) throw new PXException(AmazonMessages.OrderNotSynced, externalOrder.AmazonOrderId);
			if (invoice?.Released == false || anyUnreleasedPayments == true)
			{
				throw new PXException(AmazonMessages.InvoiceOrApplicationsAreNotReleased, invoice.RefNbr);
			}

			//Product
			impl.Type = PX.Objects.AR.Messages.Payment.ValueField();
			impl.CustomerID = customer.AcctCD.ValueField();
			impl.CustomerLocationID = location.LocationCD.ValueField();
			impl.CurrencyID = currencyCode.ValueField();
			var appDate = shipmentEvents.Min(x => x.PostedDate).ToDate(timeZone: PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<BCBindingExt>()?.OrderTimeZone));
			if (appDate.HasValue)
				impl.ApplicationDate = (new DateTime(appDate.Value.Date.Ticks)).ValueField();

			impl.PaymentAmount = calculatedPaymentAmount.ValueField();
			impl.Hold = false.ValueField();

			impl.NeedRelease = methodMapping?.ReleasePayments ?? false;

			var paymentDesc = PXMessages.LocalizeFormat(AmazonMessages.PaymentDescription,
						GetBinding().BindingName,
						externalOrder.AmazonOrderId,
						externalOrder.PaymentMethod.ToString());
			impl.Description = paymentDesc.ValueField();

			impl.ExternalRef = bucket.Payment.Extern.ExternalPaymentID.ToString().ValueField();
			impl.PaymentRef = impl.ExternalRef;

			// TODO: refactor, the logic is the same for FBA and FBM
			/// if there is an invoice, we need to link the payment to the invoice
			if (invoice != null)
			{
				if ((existing as MappedPayment) == null || ((MappedPayment)existing).Local == null ||
				((MappedPayment)existing).Local.DocumentsToApply == null ||
				!((MappedPayment)existing).Local.DocumentsToApply.Any(d => d.DocType?.Value == ARDocType.Invoice && d.ReferenceNbr?.Value == invoice.RefNbr))
				{
					// compare unpaid balance with calculated amount and assign the smaller amount to the payment
					decimal unpaidBalance = invoice.CuryDocBal ?? 0m;
					decimal amount = GetValidAmountToApply(
						externalPaymentData.GetOrderAmout(),
						unpaidBalance,
						calculatedPaymentAmount);

					PaymentDetail detail = new PaymentDetail();
					detail.DocType = ARDocType.Invoice.ValueField();
					detail.ReferenceNbr = invoice.RefNbr.ValueField();
					detail.AmountPaid = amount.ValueField();
					impl.DocumentsToApply = new List<PaymentDetail>(new[] { detail });
				}
			}
			else if (externalOrder.OrderTotal?.Amount != null)
			{
				if ((existing as MappedPayment) == null || ((MappedPayment)existing).Local == null ||
					((MappedPayment)existing).Local.OrdersToApply == null ||
					!((MappedPayment)existing).Local.OrdersToApply.Any(d => d.OrderType?.Value == order.OrderType && d.OrderNbr?.Value == order.OrderNbr))
				{
					//Calculated Unpaid Balance
					decimal curyUnpaidBalance = order.CuryOrderTotal ?? 0m;
					foreach (SOAdjust adj in PXSelect<SOAdjust,
									Where<SOAdjust.adjdOrderType, Equal<Required<SOOrder.orderType>>,
										And<SOAdjust.adjdOrderNbr, Equal<Required<SOOrder.orderNbr>>>>>.Select(this, order.OrderType, order.OrderNbr))
					{
						curyUnpaidBalance -= adj.CuryAdjdAmt ?? 0m;
					}

					decimal applicationAmount = GetValidAmountToApply(
						externalPaymentData.GetOrderAmout(),
						curyUnpaidBalance,
						calculatedPaymentAmount);
					var amount = externalPaymentData.GetOrderAmout();

					//Order to Apply
					PaymentOrderDetail detail = new PaymentOrderDetail();
					detail.OrderType = order.OrderType.ValueField();
					detail.OrderNbr = order.OrderNbr.ValueField();
					detail.AppliedToOrder = applicationAmount.ValueField();
					impl.OrdersToApply = new List<PaymentOrderDetail>(new[] { detail });
				}
			}
		}

		/// <summary>
		/// Populates the specified <paramref name="payment"/> with payment charges.
		/// </summary>
		/// <param name="externalPaymentData">The external payment data that contains order payment charge information.</param>
		/// <param name="payment">The order payment to fill up with payment charge data.</param>
		/// <param name="paymentMethod">The payment method for new fees.</param>
		protected virtual void PopulatePaymentCharges(ExternalPaymentData externalPaymentData, Payment payment, BCPaymentMethods paymentMethod)
		{
			ChargeServiceParameters<IEnumerable<ShipmentEvent>> chargeServiceParameter = new()
			{
				FeeChargeContainer = externalPaymentData.ShipmentEvents,
				PaymentHolder = payment,
				PaymentMethodMapping = paymentMethod
			};

			PaymentChargeService.PopulatePaymentCharges(chargeServiceParameter);
		}

		/// <summary>
		/// Returns a valid value to be used in <see cref="PaymentOrderDetail.AppliedToOrder"/> or <see cref="PaymentDetail.AmountPaid"/>
		/// as these fields can't exceed the external order total, unpaid amount or the current payment paid amount, otherwise the payment creation is aborted.
		/// </summary>
		/// <param name="externalOrderTotal">The external order total.</param>
		/// <param name="unpaidAmount">The local order unpaid amount.</param>
		/// <param name="currentPaidAmount">The current paid amount.</param>
		/// <returns>The valid value among the provided values.</returns>
		protected virtual decimal GetValidAmountToApply(decimal externalOrderTotal, decimal unpaidAmount, decimal currentPaidAmount)
		{
			return Math.Min(externalOrderTotal,Math.Min(unpaidAmount, currentPaidAmount));
		}

		protected virtual bool? CheckUnreleasedAdjustments(Payment presentedPayment, IEnumerable<ARAdjust> adjustments) =>
			presentedPayment != null
				? adjustments
					.Where(x => x.AdjgDocType != presentedPayment.Type.Value && x.AdjgRefNbr != presentedPayment.ReferenceNbr.Value)?
					.Any(x => x.Released == false)
				: adjustments?
					.Any(x => x.Released == false);

		public virtual string GetCurrencyCode(Order externalOrder, ShipmentEvent shipmentEvent)
		{
			//It is possible that the Order Total object doesn't exist, and in this case we have to get the currency code from somewhere else.
			if (string.IsNullOrEmpty(externalOrder?.OrderTotal?.CurrencyCode) == false)
				return externalOrder.OrderTotal.CurrencyCode;

			string currencyCode = shipmentEvent?.ShipmentItemList?
				.SelectMany(x => x?.ItemFeeList)?
				.FirstOrDefault(itemFee => string.IsNullOrEmpty(itemFee?.FeeAmount?.CurrencyCode) != null)?.FeeAmount.CurrencyCode;
			if (string.IsNullOrEmpty(currencyCode))
				throw new PXArgumentException(nameof(currencyCode));

			return currencyCode;
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(AmazonPaymentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedPayment obj = bucket.Payment;
			ExternalPaymentData externalPaymentData = obj.Extern;
			Boolean needRelease = obj.Local.NeedRelease;
			BCSyncStatus parentStatus = obj.Extern.ParentOrderSyncStatus;
			Payment presented = existing?.Local as Payment;

			Payment impl;
			if (presented is null)
			{
				impl = UpsertPayment(obj, obj.Local);
			}
			else
			{
				impl = existing?.Local as Payment;
			}
			await ReleasePayment(obj, impl, needRelease);

			UpdateStatus(obj, operation);

			if (parentStatus?.LocalID != null) //Payment save updates the order, we need to change the saved timestamp.
			{
				parentStatus.LocalTS = BCSyncExactTimeAttribute.SelectDateTime<SOOrder.lastModifiedDateTime>(parentStatus.LocalID.Value);
				parentStatus = (BCSyncStatus)Statuses.Cache.Update(parentStatus);
			}
		}

		#endregion

		#region Export

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(AmazonPaymentEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			Payment impl = cbapi.GetByID<Payment>(syncstatus.LocalID);
			if (impl == null) return EntityStatus.None;

			MappedPayment obj = bucket.Payment = bucket.Payment.Set(impl, impl.SyncID, impl.SyncTime);
			EntityStatus status = EnsureStatus(bucket.Payment, SyncDirection.Export);

			return status;
		}

		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{

		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(AmazonPaymentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{

		}

		#endregion

	}
}
