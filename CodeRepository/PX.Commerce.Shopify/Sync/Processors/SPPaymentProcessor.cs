using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.Common;
using PX.Objects.GL;
using System.Threading.Tasks;
using System.Threading;
using PX.Commerce.Shopify.API.GraphQL;
using Serilog;
using System;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.SO;
using PX.Objects.Common.Extensions;
using AutoMapper;
using PX.Objects.CS;
using PX.Commerce.Objects.Model;
using PX.Commerce.Core.Logging;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify payment between local and external systems.
	/// </summary>
	public class SPPaymentEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Payment;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => [Primary];

		/// <summary>
		/// Gets or sets the mapped payment entity.
		/// </summary>
		public MappedPayment Payment { get; set; }

		/// <summary>
		/// Gets or sets the mapped order entity.
		/// </summary>
		public MappedOrder Order { get; set; }
	}

	/// <summary>
	/// Represents a restrictor for Shopify payment synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPPaymentsRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Payments
			return base.Restrict<MappedPayment>(mapped, delegate (MappedPayment obj)
			{
				string transactionId = obj.Extern.GetNumericId();
				string orderId = obj.Extern.Order.GetNumericId();
				if (obj.Extern != null)
				{
					if (obj.Extern.Kind == OrderTransactionTypeGQL.Void)
					{
						// we should skip void payments
						return new FilterResult(FilterStatus.Ignore, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedVoid, transactionId));
					}

					if (obj.Extern.Kind == OrderTransactionTypeGQL.Refund)
					{
						// we should skip refund payments now, and we will support later
						return new FilterResult(FilterStatus.Ignore,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedMethodNotSupported, transactionId, OrderTransactionTypeGQL.Refund.CapitalizeFirstAndLowerRest()));
					}

					if (obj.Extern.Kind == OrderTransactionTypeGQL.Capture)
					{
						// we should skip Capture to avoid the duplicated processing
						return new FilterResult(FilterStatus.Ignore,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedMethodNotSupported, transactionId, OrderTransactionTypeGQL.Capture.CapitalizeFirstAndLowerRest()));
					}

					if (obj.Extern.ParentId != null && processor.SelectStatus(BCEntitiesAttribute.Payment, new Object[] { orderId, obj.Extern.ParentTransaction?.GetNumericId() }.KeyCombine()) != null)
					{
						return new FilterResult(FilterStatus.Ignore,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedParentSynced, transactionId, obj.Extern.ParentTransaction?.GetNumericId()));
					}


					var orderStatus = (BCSyncStatus)processor.SelectStatus(BCEntitiesAttribute.Order, orderId, false);

					//If the Sales order sync record is not in Synchronized, Pending status, then the Payment Entity should not be processed as it depends on the Sales Order entity.
					bool shouldSkipIfOrderNotSync = orderStatus == null || (processor is SPPaymentProcessor && orderStatus.LocalID == null) ||
													(orderStatus.LocalID != null && orderStatus.Status.IsNotIn(BCSyncStatusAttribute.Synchronized, BCSyncStatusAttribute.Pending, BCSyncStatusAttribute.Failed));
					if (shouldSkipIfOrderNotSync)
					{
						return new FilterResult(FilterStatus.Invalid,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedOrderNotSynced, transactionId, orderId));
					}

					if (obj.Extern.Status == OrderTransactionStatusGQL.Pending)
					{
						return new FilterResult(FilterStatus.Filtered,
							PXMessages.LocalizeFormatNoPrefixNLA(
								BCMessages.LogPaymentFilteredByStatus, transactionId, OrderTransactionStatusGQL.Pending.CapitalizeFirstAndLowerRest()));
					}

					if (obj.Extern.Status.IsNotIn(OrderTransactionStatusGQL.Success, OrderTransactionStatusGQL.Pending))
					{
						string errorMessage = obj.Extern.Status == OrderTransactionStatusGQL.Failure
												? PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedFailed, orderId)
												: PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedError, transactionId);
						// we should skip payments with error
						return new FilterResult(FilterStatus.Invalid, PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedError, transactionId));
					}

					//skip if active is not true
					IEnumerable<BCPaymentMethods> paymentMethod = BCPaymentMethodsMappingSlot.Get(processor.Operation.Binding).Where(x => x.StorePaymentMethod == obj.Extern.Gateway.ReplaceEmptyString(BCConstants.NoneGateway).ToUpper());
					BCPaymentMethods matchedMethod = paymentMethod?.FirstOrDefault();
					if (mode != FilterMode.Merge
						&& matchedMethod != null && matchedMethod.Active != true)
					{
						return new FilterResult(FilterStatus.Filtered,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogPaymentSkippedNotConfigured, obj.Extern.Gateway.ReplaceEmptyString(BCConstants.NoneGateway)));
					}
				}

				return null;
			});
			#endregion
		}
	}

	/// <summary>
	/// Processes payment in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.Payment, BCCaptions.Payment, 90,
		IsInternal = false,
		Direction = SyncDirection.Import,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.AR.ARPaymentEntry),
		ExternTypes = [typeof(OrderTransactionGQL)],
		LocalTypes = [typeof(Payment)],
		AcumaticaPrimaryType = typeof(PX.Objects.AR.ARPayment),
		URL = "orders/{0}",
		Requires = [BCEntitiesAttribute.Order]
	)]
	[BCProcessorRealtime(PushSupported = false, HookSupported = false)]
	public class SPPaymentProcessor : PaymentProcessorBase<SPPaymentProcessor, SPPaymentEntityBucket, MappedPayment>
	{
		/// <summary>
		/// The GraphQL data provider for order data.
		/// </summary>
		protected IOrderGQLDataProvider OrderDataGQLProvider;

		/// <summary>
		/// Gets or sets the GQL shop data provider.
		/// </summary>
		protected IShopGQLDataProvider ShopGQLDataProvider { get; set; }

		/// <summary>
		/// The current binding configuration.
		/// </summary>
		protected BCBinding CurrentBinding;

		/// <summary>
		/// The extended current binding configuration.
		/// </summary>
		protected BCBindingExt CurrentBindingExt;

		/// <summary>
		/// The current Shopify settings.
		/// </summary>
		protected BCBindingShopify CurrentShopifySettings;

		/// <summary>
		/// Gets or sets the <see cref="ShopGQL"/> class, which represents information about the Shopify shop.
		/// </summary>
		protected ShopGQL CurrentShopDataGQL;

		/// <summary>
		/// Gets or sets the payment charge service.
		/// </summary>
		protected IPaymentChargeService<ChargeServiceParameters<IEnumerable<OrderTransactionFeeGQL>>, IEnumerable<OrderTransactionFeeGQL>> PaymentChargeService { get; private set; }

		/// <inheritdoc />
		protected override bool UseAutoMapper => true;

		#region Factories
		/// <summary>
		/// Gets or sets the factory for creating GraphQL API clients for Shopify.
		/// </summary>
		[InjectDependency]
		public ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		/// <summary>
		/// Gets or sets the factory for creating GraphQL data providers for orders.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IOrderGQLDataProvider> OrderDataGQLProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets the GQL shop data provider factory.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IShopGQLDataProvider> ShopGQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a new instance of the charge payment service factory that creates a new instance of the <see cref="IPaymentChargeService{TParameter, TExternal}"/>.
		/// </summary>
		[InjectDependency]
		protected Func<ILogger, IPaymentMethodFeeTypeService, IPaymentChargeService<ChargeServiceParameters<IEnumerable<OrderTransactionFeeGQL>>, IEnumerable<OrderTransactionFeeGQL>>> OrderPaymentChargeServiceFactory { get; set; }

		/// <summary>
		/// Gets or sets a new instance of the fee type service factory that creates a new instance of the <see cref="IPaymentMethodFeeTypeService"/>.
		/// </summary>
		[InjectDependency]
		protected Func<int, PXCache<BCFeeMapping>, IPaymentMethodFeeTypeService> PaymentMethodFeeTypeServiceFactory { get; set; }
		#endregion

		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			CurrentBinding = GetBinding();
			CurrentBindingExt = GetBindingExt<BCBindingExt>();
			CurrentShopifySettings = GetBindingExt<BCBindingShopify>();

			var graphQLClient = ShopifyGraphQLClientFactory.GetClient(CurrentShopifySettings);
			OrderDataGQLProvider = OrderDataGQLProviderFactory(graphQLClient, Mapper);
			ShopGQLDataProvider = ShopGQLDataProviderFactory(graphQLClient, this.Mapper);
            var feeTypeService = PaymentMethodFeeTypeServiceFactory(CurrentBinding.BindingID.Value, (PXCache<BCFeeMapping>)Caches[typeof(BCFeeMapping)]);
            PaymentChargeService = OrderPaymentChargeServiceFactory(Logger, feeTypeService);
            CurrentShopDataGQL = await GetShopDataGQL(CurrentShopifySettings, cancellationToken);
		}

		/// <summary>
		/// Retrieves the shop data from Shopify using the provided settings and cancellation token.
		/// </summary>
		/// <param name="currentShopifySettings">The current Shopify settings to use for retrieving the shop data.</param>
		/// <param name="cancellationToken">A cancellation token to observe while waiting for the task to complete.</param>
		/// <returns>A task that represents the asynchronous operation. The task result contains the <see cref="ShopGQL"/> object with the shop data.</returns>
		protected virtual async Task<ShopGQL> GetShopDataGQL(BCBindingShopify currentShopifySettings, CancellationToken cancellationToken)
		{
			ShopGQL shopData = BCExtensions.GetSharedSlot<ShopGQL>(currentShopifySettings.ShopifyStoreUrl);
			if (shopData is not null)
				return shopData;

			shopData = await ShopGQLDataProvider.GetShop(GraphQLQueryBuilderConfig.WithSubFields, cancellationToken);
			BCExtensions.SetSharedSlot(this.GetType(), currentShopifySettings.ShopifyStoreUrl, shopData);

			return shopData;
		}

		#endregion

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedPayment>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			OrderTransactionGQL externEntity = (OrderTransactionGQL)entity;

			string uniqueFieldValue = externEntity.GetNumericId();

			if (string.IsNullOrEmpty(uniqueFieldValue))
				return null;
			List<MappedPayment> result = new List<MappedPayment>();
			foreach (PX.Objects.AR.ARRegister item in GetHelper<SPHelper>().PaymentByExternalRef.Select(uniqueFieldValue))
			{
				Payment data = new Payment() { SyncID = item.NoteID, SyncTime = item.LastModifiedDateTime };
				result.Add(new MappedPayment(data, data.SyncID, data.SyncTime));
			}
			return new PullSimilarResult<MappedPayment>() { UniqueField = uniqueFieldValue, Entities = result };
		}

		/// <inheritdoc/>
		public override void ControlDirection(SPPaymentEntityBucket bucket, BCSyncStatus status, ref bool shouldImport, ref bool shouldExport, ref bool skipSync, ref bool skipForce)
		{
			MappedPayment payment = bucket.Payment;
			if (payment?.IsNew == true) return;

			bool? shouldSkipSync = payment.Local?.Status?.Value == PX.Objects.AR.Messages.Voided
				|| (!AllowsPaymentUpdate(payment.IsNew, payment.Local)
					&& payment.Extern?.Action.IsIn(OrderTransactionTypeGQL.Capture, OrderTransactionTypeGQL.Sale) == true);

			if (shouldSkipSync == true)
			{
				shouldImport = false;
				skipForce = true;
				skipSync = true;
				string operation = status.Status == BCSyncStatusAttribute.Synchronized ? status.LastOperation : BCSyncOperationAttribute.LocalUpdate;
				UpdateSyncStatusSucceeded(payment, operation, status.LastErrorMessage);
			}
		}

		/// <summary>
		/// Determines whether the payment can be updated based on its local status and whether it is a new sync.
		/// </summary>
		/// <param name="isNewSync">Indicates if the payment is being synchronized for the first time.</param>
		/// <param name="payment">The payment entity to check.</param>
		/// <returns><c>true</c> if the payment can be updated; otherwise, <c>false</c>.</returns>
		protected virtual bool AllowsPaymentUpdate(bool isNewSync, Payment payment)
		{
			return isNewSync || payment.Status?.Value.IsIn(
				PX.Objects.AR.Messages.CCHold,
				PX.Objects.AR.Messages.Hold,
				PX.Objects.AR.Messages.Balanced
			) == true;
		}

		#region Pull
		/// <inheritdoc/>
		public override async Task<MappedPayment> PullEntity(Guid? localID, Dictionary<string, object> fields, CancellationToken cancellationToken = default)
		{
			Payment impl = cbapi.GetByID<Payment>(localID);
			if (impl == null) return null;

			MappedPayment obj = new MappedPayment(impl, impl.SyncID, impl.SyncTime);

			return obj;
		}
		
		///<inheritdoc/>
		public override async Task<MappedPayment> PullEntity(String externID, String jsonObject, CancellationToken cancellationToken = default)		
		{
			string orderID = externID.KeySplit(0);
			string transactionID = externID.KeySplit(1);

			IEnumerable<OrderTransactionGQL> orderTransactions = await OrderDataGQLProvider.GetOrderTransactionsAsync(
				orderID, BuildGraphQLQueryOptionsForGettingImport(), cancellationToken);
			OrderTransactionGQL data = orderTransactions.FirstOrDefault(transaction => string.Equals(transaction.GetNumericId(), transactionID));
			if (data == null) return null;

			MappedPayment obj = new MappedPayment(data, new Object[] { data.OrderId, data.Id }.KeyCombine(), null, data.DateModifiedAt.ToDate(false), data.CalculateHash());

			return obj;
		}
		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			var delaySecs = -CurrentShopifySettings.ApiDelaySeconds ?? 0;
			SPHelper spHelper = GetHelper<SPHelper>();

			var queryOptions = BuildGraphQLQueryOptionsForFetchingImport();
			var filter = spHelper.PrepareDateFilter(minDateTime, maxDateTime, CurrentBindingExt.SyncOrdersFrom, delaySecs);

			await Task.Yield();
			await foreach (OrderDataGQL orderData in OrderDataGQLProvider.GetOrdersAsync(filter, queryOptions, cancellationToken: cancellationToken))
			{
				if (SelectStatus(BCEntitiesAttribute.Order, orderData.GetNumericId()) == null)
					continue; //Skip if order not synced

				if (orderData.Transactions.IsNullOrEmpty())
					continue;

				//Only process the successful Transaction
				foreach (OrderTransactionGQL data in orderData.Transactions)
				{
					List<OrderTransactionGQL> invalidTransactions = orderData.Transactions.Where(externTransaction =>
						externTransaction.Id == data.ParentId
						&& externTransaction.Status == OrderTransactionStatusGQL.Success
						&& externTransaction.Kind.IsIn(OrderTransactionTypeGQL.Sale, OrderTransactionTypeGQL.Refund)
						&& externTransaction.AmountPresentment == data.AmountPresentment
						&& data.ProcessedAt.HasValue
						&& data.ProcessedAt.Value.Subtract(externTransaction.ProcessedAt.Value).TotalSeconds < 10)?
						.ToList() ?? [];
					bool hasInvalidRefundPayment = data.Status == OrderTransactionStatusGQL.Success
						&& data.Kind == OrderTransactionTypeGQL.Sale
						&& invalidTransactions.Any(externTransaction => externTransaction.Kind == OrderTransactionTypeGQL.Refund);
					bool hasInvalidPayment = data.Status == OrderTransactionStatusGQL.Success
						&& data.Kind == OrderTransactionTypeGQL.Refund
						&& data.ParentId != null
						&& invalidTransactions.Any(externTransaction => externTransaction.Kind == OrderTransactionTypeGQL.Sale);

					if (hasInvalidRefundPayment || hasInvalidPayment)
					{
						//Skip successful payment and its refund payment to avoid payment amount greater than order total amount issue if another payment is unsuccessful and system rolls back all payments 
						continue;
					}
					SPPaymentEntityBucket bucket = CreateBucket();

					MappedOrder order = bucket.Order = bucket.Order.Set(
						orderData, orderData.GetNumericId(), orderData.Name, orderData.DateModifiedAt.ToDate(false));
					EntityStatus orderStatus = EnsureStatus(order);

					string paymentFormattedID = new Object[] { orderData.GetNumericId(), data.GetNumericId() }.KeyCombine();
					spHelper.PopulateAction(orderData.Transactions, data);
					MappedPayment obj = bucket.Payment = bucket.Payment
						.Set(data, paymentFormattedID, orderData.Name, data.DateModifiedAt.ToDate(false), data.CalculateHash())
						.With(_ => { _.ParentID = order.SyncID; return _; });
					EntityStatus status = EnsureStatus(obj, SyncDirection.Import);
				}
			}
		}

		/// <summary>
		/// Configures the GraphQL query options to specify which fields should be fetched for the order.
		/// </summary>
		/// <returns>
		/// A new instance of <see cref="GraphQLQueryOptions"/> containing the selected fields to be included in the query.
		/// </returns>
		protected virtual GraphQLQueryOptions BuildGraphQLQueryOptionsForFetchingImport()
		{
			return GraphQLQueryOptions.CreateOptions()
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
				.WithFields<OrderDataGQL>(
					order => order.Id,
					order => order.Name,
					order => order.SourceName,
					order => order.FinancialStatus,
					order => order.DateCreatedAt,
					order => order.DateModifiedAt,
					order => order.CancelledAt,
					order => order.ClosedAt)
				.WithFields<OrderDataGQL, OrderTransactionGQL>(
					order => order.Transactions, transaction => transaction.Id,
					transaction => transaction.Kind,
					transaction => transaction.Status,
					transaction => transaction.AmountSet,
					transaction => transaction.ProcessedAt,
					transaction => transaction.DateCreatedAt,
					transaction => transaction.ParentTransaction)
				.WithFields<OrderDataGQL, OrderTransactionGQL, OrderTransactionGQL>(
					order => order.Transactions, transaction => transaction.ParentTransaction,
					parentTransaction => parentTransaction.DateCreatedAt,
					parentTransaction => parentTransaction.Id,
					parentTransaction => parentTransaction.AmountSet,
					parentTransaction => parentTransaction.Status,
					parentTransaction => parentTransaction.Kind);
		}

		/// <summary>
		/// Configures the GraphQL query options to specify which fields should be fetched for the order.
		/// </summary>
		/// <returns>
		/// A new instance of <see cref="OrderQueryOptions"/> containing the selected fields to be included in the query.
		/// </returns>
		public virtual OrderQueryOptions BuildGraphQLQueryOptionsForGettingImport()
		{
			bool shouldAddStaffFields = CommerceFeaturesHelper.ShopifyPOSEnabled
				&& ImportMappings.Select().RowCast<BCEntityImportMapping>()
					.Any(x => x.SourceField.Contains(nameof(OrderTransactionGQL.UserId)));

			return OrderQueryOptions.GetOrderQueryOptionsForOrderDetails(shouldAddStaffFields : shouldAddStaffFields);
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPPaymentEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			string orderId = syncstatus.ExternID.KeySplit(0);
			string transactionId = syncstatus.ExternID.KeySplit(1);
			
			OrderDataGQL orderData = BCExtensions.GetSharedSlot<OrderDataGQL>(orderId)
				?? await OrderDataGQLProvider.GetOrderWithDetailsAsync(orderId, BuildGraphQLQueryOptionsForGettingImport());

			OrderTransactionGQL data = orderData?.Transactions?.FirstOrDefault(x => x?.GetNumericId() == transactionId);
			if (data == null)
				return EntityStatus.None;

			string lastKind = GetHelper<SPHelper>().PopulateAction(orderData.Transactions, data);
			string paymentFormattedID = new Object[] { orderData.GetNumericId(), data.GetNumericId() }.KeyCombine();
			MappedPayment obj = bucket.Payment = bucket.Payment
				.Set(data, paymentFormattedID, orderData.Name, data.DateModifiedAt.ToDate(false), data.CalculateHash());
			EntityStatus status = EnsureStatus(obj, SyncDirection.Import);

			//Used to determine transaction type in case of credit card
			data.LastKind = lastKind;

			MappedOrder order = bucket.Order = bucket.Order
				.Set(orderData, orderData.GetNumericId(), orderData.Name, orderData.DateModifiedAt.ToDate(false));
			EntityStatus orderStatus = EnsureStatus(order);

			return status;
		}

		/// <summary>
		/// Determines if the given order data represents a Point of Sale (POS) order.
		/// </summary>
		/// <param name="data">The order data to evaluate.</param>
		/// <returns><c>true</c> if the order data represents a POS order; otherwise, <c>false</c>.</returns>
		protected virtual bool IsPOSOrder(OrderDataGQL data)
		{
			return string.Equals(data?.SourceName, ShopifyConstants.POSSource, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Determines if the given transaction ID corresponds to a Point of Sale (POS) exchange payment.
		/// </summary>
		/// <param name="data">The order data to evaluate.</param>
		/// <param name="transactionId">The transaction ID to check.</param>
		/// <returns><c>true</c> if the transaction ID corresponds to a POS exchange payment; otherwise, <c>false</c>.</returns>
		protected virtual bool IsPOSExchangePayment(OrderDataGQL data, string transactionId)
		{
			if (!IsPOSOrder(data))
				return false;

			IEnumerable<OrderTransactionGQL> exchangePayments = data?.ExchangeV2sList?.SelectMany(x => x?.Transactions) ?? [];
			return exchangePayments.Any(transaction => string.Equals(transaction.Id?.ConvertGidToId(), transactionId));
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPPaymentEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedPayment obj = bucket.Payment;
			OrderDataGQL orderData = bucket.Order.Extern;
			SPHelper spHelper = GetHelper<SPHelper>();
			OrderTransactionGQL data = obj.Extern;
			Payment impl = obj.Local = new Payment();
			Payment presented = existing?.Local as Payment;
			Branch branch = Branch.PK.Find(this, CurrentBinding.BranchID);

			PXResult<PX.Objects.SO.SOOrder, PX.Objects.AR.Customer, PX.Objects.CR.Location, BCSyncStatus> result = PXSelectJoin<PX.Objects.SO.SOOrder,
				InnerJoin<PX.Objects.AR.Customer, On<PX.Objects.AR.Customer.bAccountID, Equal<SOOrder.customerID>>,
				InnerJoin<PX.Objects.CR.Location, On<PX.Objects.CR.Location.locationID, Equal<SOOrder.customerLocationID>>,
				InnerJoin<BCSyncStatus, On<PX.Objects.SO.SOOrder.noteID, Equal<BCSyncStatus.localID>>>>>,
				Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
					And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
					And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
					And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>
				.Select(this, BCEntitiesAttribute.Order, data.Order.GetNumericId())
				.Select(r => (PXResult<SOOrder, PX.Objects.AR.Customer, PX.Objects.CR.Location, BCSyncStatus>)r)
				.FirstOrDefault()
				?? throw new PXException(BCMessages.OrderNotSyncronized, data.OrderId);

			PX.Objects.SO.SOOrder order = result.GetItem<PX.Objects.SO.SOOrder>();
			PX.Objects.AR.Customer customer = result.GetItem<PX.Objects.AR.Customer>();
			PX.Objects.CR.Location location = result.GetItem<PX.Objects.CR.Location>();

			//For POS exchange MO order Payment
			if(IsPOSExchangePayment(orderData, data.GetNumericId()))
			{
				string relatedRefundId = orderData.ExchangeV2sList
					.Where(x => x.Transactions.Any(t => t.GetNumericId() == data.GetNumericId()))?
					.Select(x => x.Refunds.FirstOrDefault())
					.FirstOrDefault()?.Id?.ConvertGidToId();
				order = SelectFrom<PX.Objects.SO.SOOrder>
							.InnerJoin<BCSyncDetail>
								.On<SOOrder.noteID.IsEqual<BCSyncDetail.localID>>
							.Where<BCSyncDetail.entityType.IsEqual<@P.AsString>
								.And<BCSyncDetail.externID.IsEqual<@P.AsString>>>
							.View.Select(this, BCEntitiesAttribute.CustomerRefundOrder, relatedRefundId);
				if(order == null) { throw new PXException(BCMessages.LogPaymentSkippedOrderNotSynced, data.GetNumericId(), relatedRefundId); }
			}

			string operationCurrency = order.CuryID;
			spHelper.SetMoneyToUsePropertiesByCurrency(data, operationCurrency);

			//if payment already exists and then no need to map fields just call action, except by NeedRelease field.
			BCPaymentMethods methodMapping = GetHelper<SPHelper>().GetPaymentMethodMapping(
				gateway: data.Gateway.ReplaceEmptyString(BCConstants.NoneGateway),
				currency: operationCurrency,
				out string cashAcount);

			if (IsShopifyPayments(data.Gateway))
			{
				IEnumerable<OrderTransactionFeeGQL> fees = FindFeesToImport(orderData.Transactions, data, operationCurrency);
				PopulatePaymentCharges(fees, impl, methodMapping);

				//THIS IS A WORKAROUND because updating charges are not working.
				//This method SHOULD BE REMOVED once AC-348043 is fixed.
				RemoveDuplicateChargesByEntryTypeID(impl.Charges, presented?.Charges);
			}

			impl.NeedRelease = methodMapping?.ReleasePayments ?? false;

			if (AllowsPaymentUpdate(obj.IsNew, presented)
				&& spHelper.GetPaymentReciprocalRate(data, orderData.Transactions, branch.BaseCuryID) is decimal rate
				&& rate != decimal.One)
			{
				impl.ReciprocalRate = rate.ValueField();
				decimal? truncatedRate = Decimal.Round(rate, ShopifyConstants.ShopifyCurrencyRateDecimals);
				Logger.LogCommerceInfo(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Payment), LogMessages.LogExchangePaymentRateOverride,
					operationCurrency, branch.BaseCuryID, truncatedRate, GetBinding().BindingName, bucket.Order.ExternID, data.GetNumericId());
			}

			if (presented?.Id != null && obj.Extern.Action.IsIn(OrderTransactionTypeGQL.Void, OrderTransactionTypeGQL.Capture))
			{
				return;
			}

			impl.Type = presented?.Type ?? PX.Objects.AR.Messages.Prepayment.ValueField();
			impl.CustomerID = customer.AcctCD.ValueField();
			impl.CustomerLocationID = location.LocationCD.ValueField();
			impl.CurrencyID = operationCurrency.ValueField();
			var date = data.DateCreatedAt.ToDate(false, PXTimeZoneInfo.FindSystemTimeZoneById(CurrentBindingExt.OrderTimeZone));
			if (date.HasValue)
				impl.ApplicationDate = (new DateTime(date.Value.Date.Ticks)).ValueField();
			impl.PaymentAmount = data.AmountSet.MoneyToUse.Amount.ValueField();
			impl.BranchID = branch?.BranchCD?.ValueField();
			impl.Hold = false.ValueField();

			bool isExistentMethodValid = presented != null && presented.PaymentMethod != methodMapping?.PaymentMethodID?.Trim()?.ValueField();
			impl.PaymentMethod = isExistentMethodValid ? presented.PaymentMethod : methodMapping?.PaymentMethodID?.Trim()?.ValueField();
			impl.CashAccount = isExistentMethodValid ? presented.CashAccount : cashAcount?.Trim()?.ValueField();
			impl.ExternalRef = data.GetNumericId().ValueField();

			impl.PaymentRef = GetHelper<SPHelper>().ParseTransactionNumber(data, out bool isCreditCardTransaction).ValueField();

			string lastStatus = bucket.Order.Extern.Transactions
				.LastOrDefault(x => x.ParentId == data.Id && x.Status == OrderTransactionStatusGQL.Success)?.Status ?? data.Status;
			string paymentDescription = PXMessages.LocalizeFormat(ShopifyMessages.PaymentDescription, CurrentBinding.BindingName,
				bucket.Order?.Extern?.Name, data.Kind.CapitalizeFirstAndLowerRest(), lastStatus.CapitalizeFirstAndLowerRest(),
				GetHelper<SPHelper>().GetGatewayDescription(data));
			impl.Description = paymentDescription.ValueField();

			if ((presented?.Id is null || obj.Extern.Action.IsNotIn(OrderTransactionTypeGQL.Void, OrderTransactionTypeGQL.Capture))
				&& methodMapping?.ProcessingCenterID != null && isCreditCardTransaction)
			{
				GetHelper<SPHelper>().AddCreditCardProcessingInfo(methodMapping, impl, data.LastKind);
			}

			//Calculated Unpaid Balance
			decimal curyUnpaidBalance = order.CuryOrderTotal ?? 0m;
			foreach (SOAdjust adj in PXSelect<SOAdjust,
				Where<SOAdjust.adjdOrderType, Equal<Required<SOOrder.orderType>>,
					And<SOAdjust.adjdOrderNbr, Equal<Required<SOOrder.orderNbr>>>>>
				.Select(this, order.OrderType, order.OrderNbr))
			{
				curyUnpaidBalance -= adj.CuryAdjdAmt ?? 0m;
			}

			decimal remainingAmount = data.AmountSet.MoneyToUse.Amount ?? decimal.Zero;

			//First try to attach Invoice if payment is not fully invoiced then try to attach SO
			if (presented?.DocumentsToApply == null || (presented != null && presented?.AppliedToDocuments?.Value != curyUnpaidBalance))
			{
				foreach (PXResult<SOOrderShipment, ARInvoice> pXResult in PXSelectJoin<SOOrderShipment,
						 InnerJoin<ARInvoice, On<SOOrderShipment.invoiceType, Equal<ARInvoice.docType>, And<SOOrderShipment.invoiceNbr, Equal<ARInvoice.refNbr>>>>,
						 Where<SOOrderShipment.orderType, Equal<Required<SOOrderShipment.orderType>>,
						 And<SOOrderShipment.orderNbr, Equal<Required<SOOrderShipment.orderNbr>>>>>.
						 Select(this, order.OrderType, order.OrderNbr))
				{
					var shipment = pXResult.GetItem<SOOrderShipment>();
					var invoice = pXResult.GetItem<ARInvoice>();
					if (!string.IsNullOrEmpty(shipment.InvoiceNbr) && invoice.CuryDocBal > 0)
					{
						if (remainingAmount == 0) break;
						//if there is already invoice attached to payment then make sure both payment and invoice are released otherwise cannot attach new payment to invoice
						foreach (ARAdjust adjust in PXSelect<ARAdjust, Where<ARAdjust.adjgDocType, Equal<ARDocType.prepayment>,
								And<Where<ARAdjust.adjdDocType, Equal<Required<ARAdjust.adjdDocType>>, And<ARAdjust.adjdRefNbr, Equal<Required<ARAdjust.adjdRefNbr>>>>>>>.
								Select(this, invoice.DocType, invoice.RefNbr))
						{
							if (adjust.Released != true || invoice.Released != true) throw new PXException(BCMessages.PaymentAndInvoiceNotReleased, invoice.RefNbr, adjust.AdjgRefNbr);
						}

						Core.API.PaymentDetail detail = new Core.API.PaymentDetail();
						detail.DocType = PX.Objects.AR.Messages.Invoice.ValueField();
						detail.ReferenceNbr = shipment.InvoiceNbr.ValueField();
						//if invoice balance is less than remain amount then apply invoice balance to payment
						decimal amountToApply = remainingAmount > (invoice.CuryDocBal ?? 0) ? (invoice.CuryDocBal ?? 0) : remainingAmount;
						remainingAmount -= amountToApply;
						detail.AmountPaid = amountToApply.ValueField();

						if (impl.DocumentsToApply == null) impl.DocumentsToApply = new List<Core.API.PaymentDetail>();
						impl.DocumentsToApply.Add(detail);

					}
				}
			}
			//If we have applied already, or if fully invoiced than skip
			if ((order.CuryUnbilledOrderTotal > 0 || (order.CuryUnbilledOrderTotal == 0 && order.Status == SOOrderStatus.Cancelled)) && ((existing as MappedPayment) == null
				|| ((MappedPayment)existing).Local == null
				|| ((MappedPayment)existing).Local.OrdersToApply == null
				|| !((MappedPayment)existing).Local.OrdersToApply.Any(d => d.OrderType?.Value == order.OrderType && d.OrderNbr?.Value == order.OrderNbr)))
			{
				var applicationAmount = remainingAmount;
				//Validation of unpaid balance
				if (applicationAmount > curyUnpaidBalance) applicationAmount = curyUnpaidBalance;

				//validation of payment balance
				decimal? balance = presented?.AvailableBalance?.Value;
				if (balance != null && applicationAmount > balance) applicationAmount = balance.Value;

				//validation of Unbilled balance. If any invoice is created/released for the order, we cannot apply more than the left unbilled amount.
				if ((order.BilledCntr != null && order.BilledCntr > 0) || (order.ReleasedCntr != null && order.ReleasedCntr > 0))
				{
					if (applicationAmount > order.CuryUnbilledOrderTotal) applicationAmount = order.CuryUnbilledOrderTotal ?? 0m;
				}
				if (applicationAmount < 0) applicationAmount = 0m;

				//If order is refunded or canceled we still link payment with the order, so we pass 0 to AppliedToOrder.
				//Even openDoc is false, we removed the validation from the OrderToApply field  to support it.
				if (orderData.FinancialStatus == OrderFinancialStatusGQL.Refunded)
				{
					applicationAmount = 0m;
				}

				//Order to Apply
				PaymentOrderDetail detail = new PaymentOrderDetail();
				detail.OrderType = order.OrderType.ValueField();
				detail.OrderNbr = order.OrderNbr.ValueField();
				detail.AppliedToOrder = applicationAmount.ValueField();
				impl.OrdersToApply = new List<PaymentOrderDetail>(new[] { detail });
			}
		}

		//THIS IS A WORKAROUND because updating charges are not working.
		//This method SHOULD BE REMOVED once AC-348043 is fixed.
		/// <summary>
		/// Removes duplicate payment charges from the list of implementation charges based on EntryTypeID.
		/// Only charges with unique EntryTypeID values (not present in the existing charges) are retained in <paramref name="implCharges"/>.
		/// </summary>
		/// <param name="implCharges">The list of payment charges to be filtered (typically the new or current charges).</param>
		/// <param name="existingCharges">The list of existing payment charges to compare against.</param>
		protected virtual void RemoveDuplicateChargesByEntryTypeID(List<PaymentCharge> implCharges, List<PaymentCharge> existingCharges)
		{
			if (implCharges.IsNullOrEmpty() || existingCharges.IsNullOrEmpty())
				return;

			HashSet<string> seenEntryTypes = [.. existingCharges
				.Where(existingCharge => !string.IsNullOrEmpty(existingCharge.EntryTypeID?.Value))
				.Select(existingCharge => existingCharge.EntryTypeID?.Value)];

			implCharges
				.RemoveAll(implCharge => seenEntryTypes.Contains(implCharge.EntryTypeID?.Value));
		}

		/// <summary>
		/// Finds the fees to import for a specific order transaction.
		/// </summary>
		/// <param name="allExternTransactions">A collection of all external transactions for the order.</param>
		/// <param name="currentOrderTransaction">The current order transaction for which fees are being retrieved.</param>
		/// <param name="operationCurrency">The currency in which the operation is being performed.</param>
		/// <returns>
		/// A collection of <see cref="OrderTransactionFeeGQL"/> objects representing the fees associated with the specified transaction.
		/// </returns>
		/// <exception cref="ArgumentNullException">
		/// Thrown when <paramref name="currentOrderTransaction"/> is <c>null</c>.
		/// </exception>
		/// <exception cref="ArgumentException">
		/// Thrown when <paramref name="allExternTransactions"/> is null or empty.
		/// </exception>
		protected virtual IEnumerable<OrderTransactionFeeGQL> FindFeesToImport(
			IEnumerable<OrderTransactionGQL> allExternTransactions, OrderTransactionGQL currentOrderTransaction, string operationCurrency)
		{
			if (currentOrderTransaction is null)
				throw new ArgumentNullException(nameof(currentOrderTransaction));
			if (allExternTransactions.IsNullOrEmpty())
				throw new ArgumentException(nameof(allExternTransactions));

			if (currentOrderTransaction.LastKind.IsNullOrWhiteSpace())
				return currentOrderTransaction.Fees;

			OrderTransactionGQL transactionToGetFees = allExternTransactions.First(transaction =>
									transaction.Kind.Equals(currentOrderTransaction.LastKind)
									&& (string.IsNullOrEmpty(transaction.LastKind) || transaction.LastKind.Equals(currentOrderTransaction.LastKind)));

			GetHelper<SPHelper>().SetMoneyToUsePropertiesByCurrency(transactionToGetFees, operationCurrency);

			return transactionToGetFees.Fees;
		}

		/// <summary>
		/// Populates payment charges.
		/// </summary>
		/// <param name="orderTransactionFees">The order transaction fees.</param>
		/// <param name="payment">The newly created payment.</param>
		/// <param name="paymentMethod">The payment method mapping the fees belong to.</param>
		protected virtual void PopulatePaymentCharges(IEnumerable<OrderTransactionFeeGQL> orderTransactionFees, Payment payment, BCPaymentMethods paymentMethod)
		{
			ChargeServiceParameters<IEnumerable<OrderTransactionFeeGQL>> chargeServiceParameter = new()
			{
				FeeChargeContainer = orderTransactionFees,
				PaymentHolder = payment,
				PaymentMethodMapping = paymentMethod
			};

			PaymentChargeService!.PopulatePaymentCharges(chargeServiceParameter);
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPPaymentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedPayment obj = bucket.Payment;
			Boolean needRelease = obj.Local.NeedRelease;
			Payment impl = (Payment)existing?.Local;
			bool wasUpserted = false;

			// when payment is Shopify payment we need to update it first to add charges to the payment before perform Capture
			if (existing?.IsNew != false || IsShopifyPayments(obj.Extern.Gateway))
			{
				impl = UpsertPayment(obj, obj.Local);
				wasUpserted = true;
			}

			impl = await ReleasePayment(obj, impl, needRelease);

			//Executing actions or updating existing payment.
			string transactionNumber = GetHelper<SPHelper>().ParseTransactionNumber(obj.Extern, out bool isCreditCard);
			//If we import an inexistent credit card payment with a Capture Action, it is already created when we create payment, we don't need to do it again.
			bool shouldCapture = obj.Extern.Action.IsIn(OrderTransactionTypeGQL.Capture, OrderTransactionTypeGQL.Sale)
									&& isCreditCard && existing?.IsNew == false
									&& impl?.CCProcessingStatus?.Value != PX.Objects.AR.Messages.CCCaptured
									&& impl.ProcessingCenterID?.Value != null;
			//It is not needed to void a payment again if it has been already voided.
			bool shouldVoid = obj.Extern.Action == OrderTransactionTypeGQL.Void && impl?.Type.Value.IsNotIn(PX.Objects.AR.Messages.VoidPayment, PX.Objects.AR.Messages.Voided) == true;
			//Lastly, we have to update the payment in cases where it wasn't created before.
			bool shouldUpdate = existing?.IsNew == false && impl?.Status?.Value.IsIn(PX.Objects.AR.Messages.Balanced, PX.Objects.AR.Messages.Hold) == true && !wasUpserted;

			if (shouldCapture)
			{
				impl = CapturePayment(obj, impl, transactionNumber, obj.Extern.AmountPresentment ?? 0m);
			}
			else if (shouldVoid)
			{
				bool cannotVoid = impl.Status?.Value.IsIn(PX.Objects.AR.Messages.Balanced, PX.Objects.AR.Messages.Hold) == true && impl.IsCCPayment?.Value != true;
				if (cannotVoid) throw new PXException(BCMessages.PaymentNeedsToBeReleased, impl.ReferenceNbr.Value, impl.PaymentMethod.Value);

				impl = VoidTransaction(obj, impl, transactionNumber);
			}
			else if (shouldUpdate)
			{
				impl = UpsertPayment(obj, obj.Local);
			}

			await ReleasePayment(obj, impl, needRelease);
			UpdateStatus(obj, operation);

			BCSyncStatus orderStatus = SelectFrom<BCSyncStatus>
										.InnerJoin<SOOrder>.On<SOOrder.noteID.IsEqual<BCSyncStatus.localID>>
										.Where<BCSyncStatus.syncID.IsEqual<@P.AsInt>>
										.View.SelectSingleBound(this, null, bucket.Order.SyncID);

			if (orderStatus?.LocalID != null) //Payment save updates the order, we need to change the saved timestamp.
			{
				orderStatus.LocalTS = BCSyncExactTimeAttribute.SelectDateTime<SOOrder.lastModifiedDateTime>(orderStatus.LocalID.Value);
				orderStatus = (BCSyncStatus)Statuses.Cache.Update(orderStatus);
			}
		}

		/// <summary>
		/// Checks the existence of Fees not saved in store settings of ERP and saves them if found.
		/// </summary>
		/// <param name="existingFees"></param>
		/// <param name="externFeesTypes"></param>
		/// <param name="paymentMappingID"></param>
		/// <param name="cache"></param>
		/// <returns>List of not defined fees</returns>
		public virtual List<string> GetUndefinedFees(IEnumerable<string> existingFees, IEnumerable<string> externFeesTypes, int? paymentMappingID, PXCache cache)
		{
			List<string> undefinedFees = externFeesTypes.Except(existingFees).ToList();
			if (undefinedFees.Any())
				SaveFeesMapping(undefinedFees, paymentMappingID, cache);

			return undefinedFees;
		}

		/// <summary>
		/// Creates new <see cref="BCFeeMapping"/> for each <paramref name="feesToSave"/> and saves them in database.
		/// </summary>
		/// <param name="feesToSave"></param>
		/// <param name="paymentMappingID"></param>
		/// <param name="cache"></param>
		public virtual void SaveFeesMapping(IEnumerable<string> feesToSave, int? paymentMappingID, PXCache cache)
		{
			foreach (string fee in feesToSave)
			{
				BCFeeMapping newFee = new BCFeeMapping()
				{
					BindingID = CurrentBinding.BindingID,
					PaymentMappingID = paymentMappingID,
					FeeType = fee
				};
				cache.Insert(newFee);
			}
			cache.Persist(PXDBOperation.Insert);
			cache.Persisted(false);
		}

		/// <summary>
		/// Checks if the <paramref name="gateway"/> is <see cref="ShopifyConstants.ShopifyPayments"/>.
		/// </summary>
		/// <param name="gateway"></param>
		/// <returns>A boolean representing the result of the operation.</returns>
		public virtual bool IsShopifyPayments(string gateway) => gateway == ShopifyConstants.ShopifyPayments;
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(SPPaymentEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			Payment impl = cbapi.GetByID<Payment>(syncstatus.LocalID);
			if (impl == null) return EntityStatus.None;

			MappedPayment obj = bucket.Payment = bucket.Payment.Set(impl, impl.SyncID, impl.SyncTime);
			EntityStatus status = EnsureStatus(bucket.Payment, SyncDirection.Export);

			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPPaymentEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPPaymentEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
		}
		#endregion
	}
}
