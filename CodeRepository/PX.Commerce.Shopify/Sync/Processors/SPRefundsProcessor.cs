using Newtonsoft.Json;
using PX.Api;
using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.Utilities;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CA;
using PX.Objects.Common.Extensions;
using PX.Objects.GL;
using PX.Objects.SO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify refund between local and external systems.
	/// </summary>
	public class SPRefundsBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary { get => Refunds; }

		/// <inheritdoc/>
		public IMappedEntity[] Entities => [Refunds];

		/// <inheritdoc/>
		public override IMappedEntity[] PostProcessors { get => [Order, .. Payments]; }

		/// <summary>
		/// Represents the mapped refund entity.
		/// </summary>
		public MappedRefunds Refunds { get; set; }

		/// <summary>
		/// Represents the mapped sales order entity.
		/// </summary>
		public MappedOrder Order { get; set; }

		/// <summary>
		/// Represents the mapped payments associated with the refund order.
		/// </summary>
		public List<MappedPayment> Payments { get; set; } = [];
	}

	/// <summary>
	/// Represents a restrictor for Shopify refund synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPRefundsRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return null;
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict<MappedRefunds>(mapped, delegate (MappedRefunds obj)
			{
				if (obj.Extern != null)
				{
					List<OrderRefundGQL> externRefunds = obj.Extern.Refunds ?? [];
					bool hasAnyTransaction = externRefunds.Any(refund => refund.TransactionsList.CheckedAny());

					if (hasAnyTransaction && !externRefunds.Any(refund =>
						refund.TransactionsList?.Any(transaction =>
							transaction.Kind.IsIn(OrderTransactionTypeGQL.Refund, OrderTransactionTypeGQL.Void)
							&& transaction.Status == OrderTransactionStatusGQL.Success) == true))
					{
						return new FilterResult(FilterStatus.Filtered,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogRefundSkippedStatus, obj.Extern.GetNumericId()));
					}

					var helper = ((SPRefundsProcessor)processor).Helper;
					//If all transactions have kind refund and receipt action as void then with no item refund then filter
					if (hasAnyTransaction && externRefunds.All(refund =>
						refund.RefundLineItemsList.IsNullOrEmpty()
						&& refund.TransactionsList.All(transaction =>
							transaction.Kind == OrderTransactionTypeGQL.Refund
							&& helper.GetReceiptAction(transaction).IsIn(OrderTransactionTypeGQL.Void, OrderTransactionTypeGQL.Void.ToLower()))))
					{
						return new FilterResult(FilterStatus.Filtered,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogRefundVoidSkippedStatus, obj.Extern.GetNumericId()));
					}
				}
				var orderStatus = (BCSyncStatus)processor.SelectStatus(BCEntitiesAttribute.Order, obj.Extern.GetNumericId(), false);

				//If the Sales order sync record is not in Synchronized, Pending status, then the Refund Entity should not be processed as it depends on the Sales Order entity.
				bool shouldSkipIfOrderNotSync = orderStatus == null || orderStatus.LocalID == null ||
												(orderStatus.LocalID != null && orderStatus.Status.IsNotIn(BCSyncStatusAttribute.Synchronized, BCSyncStatusAttribute.Pending, BCSyncStatusAttribute.Failed));
				if (shouldSkipIfOrderNotSync)
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogRefundSkippedOrderNotSynced, obj.Extern.GetNumericId()));
				}

				bool shouldFilterRefund = false;
				string filterRefundMessage = string.Empty;
				foreach (OrderTransactionGQL transaction in obj.Extern?.Refunds?.SelectMany(r => r.TransactionsList ?? []) ?? [])
				{
					string parentId = transaction.ParentId.ConvertGidToId();
					if (transaction.Status == OrderTransactionStatusGQL.Success && parentId != null && !((SPRefundsProcessor)processor).IsPOSExchangePayment(obj.Extern, parentId))
					{
						var paymentStatus = (BCSyncStatus)processor.SelectStatus(BCEntitiesAttribute.Payment, new Object[] { obj.Extern.GetNumericId(), parentId }.KeyCombine(), false);
						//If the Payment sync record is not in Synchronized, Pending status, then the Refund Entity should not be processed as it depends on the Payment entity.
						bool hasLocalID = paymentStatus?.LocalID is not null;

						if (paymentStatus is not null
							&& (!hasLocalID || (hasLocalID && paymentStatus.Status.IsNotIn(BCSyncStatusAttribute.Synchronized, BCSyncStatusAttribute.Pending))))
						{
							shouldFilterRefund = true;
							filterRefundMessage = PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.PaymentStatusNotValidForRefund, parentId, BCSyncStatusAttribute.Convert(paymentStatus.Status));
						}
						else if (hasLocalID && paymentStatus?.Status?.IsIn(BCSyncStatusAttribute.Synchronized, BCSyncStatusAttribute.Pending) == true)
						{
							//if there are multiple refunds in the order, and one of them is synced successfully, don't filter this refund out.
							shouldFilterRefund = false;
							break;
						}
					}
				}

				if (shouldFilterRefund)
				{
					return new FilterResult(FilterStatus.Invalid, filterRefundMessage);
				}

				return null;
			});
		}
	}

	/// <summary>
	/// Processes refund in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.OrderRefunds, BCCaptions.Refunds, 110,
		IsInternal = false,
		Direction = SyncDirection.Import,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.SO.SOOrderEntry),
		ExternTypes = [],
		LocalTypes = [],
		AcumaticaPrimaryType = typeof(PX.Objects.SO.SOOrder),
		//AcumaticaPrimarySelect = typeof(Search<PX.Objects.SO.SOOrder.orderNbr>), //Entity Requires Parent Selection, which is not possible in Add/Edit Panel now.
		URL = "orders/{0}",
		Requires = [BCEntitiesAttribute.Order, BCEntitiesAttribute.Payment]
	)]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderLine, EntityName = BCCaptions.OrderLine, AcumaticaType = typeof(PX.Objects.SO.SOLine))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.OrderAddress, EntityName = BCCaptions.OrderAddress, AcumaticaType = typeof(PX.Objects.SO.SOOrder))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.CustomerRefundOrder, EntityName = BCCaptions.CustomerRefundOrder, AcumaticaType = typeof(PX.Objects.SO.SOOrder))]
	[BCProcessorDetail(EntityType = BCEntitiesAttribute.Payment, EntityName = BCCaptions.Payment, AcumaticaType = typeof(PX.Objects.AR.ARPayment))]
	[BCProcessorRealtime(PushSupported = false, HookSupported = true,
		WebHookType = typeof(WebHookMessage),
		WebHooks =
		[
			WebhooksTopics.RefundsCreate,
		])]
	public class SPRefundsProcessor : SPOrderBaseProcessor<SPRefundsProcessor, SPRefundsBucket, MappedRefunds>
	{
		#region Initialization
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation);
		}
		#endregion

		#region Pull Entity

		/// <inheritdoc/>
		public override async Task<MappedRefunds> PullEntity(Guid? localID, Dictionary<string, object> fields, CancellationToken cancellationToken = default)
		{
			SalesOrder impl = cbapi.GetByID<SalesOrder>(localID);
			if (impl == null) return null;

			var orderStatus = this.SelectStatus(BCEntitiesAttribute.Order, impl.Id.ToString(), false);
			if (orderStatus == null) return null;

			MappedRefunds obj = new MappedRefunds(impl, impl.SyncID, impl.SyncTime).With(mapped => { mapped.ParentID = orderStatus.SyncID; return mapped; });

			return obj;
		}

		/// <inheritdoc/>
		public override async Task<MappedRefunds> PullEntity(string externID, string jsonObject, CancellationToken cancellationToken = default)
		{
			dynamic msg = JsonConvert.DeserializeObject(jsonObject);

			string orderId = (string)msg.order_id;
			if (orderId == null) return null;

			GraphQLQueryOptions options = CreateOptimizedOrderQueryOptions();
			OrderDataGQL orderData = await OrderDataGQLProvider.GetOrderByIDAsync(orderId, options, cancellationToken);
			if (orderData == null || orderData.Refunds.IsNullOrEmpty()) return null;

			var date = orderData.Refunds.FirstOrDefault(x => x.GetNumericId() == externID.ConvertGidToId())?.DateCreatedAt.ToDate(false);
			if (date == null) return null;

			MappedRefunds obj = new(orderData, orderData.GetNumericId(), orderData.Name, date);

			var orderStatus = this.SelectStatus(BCEntitiesAttribute.Order, orderData.GetNumericId(), false);
			obj.ParentID = orderStatus?.SyncID;

			return obj;
		}
		#endregion

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedRefunds>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			string uniqueFieldvalue = ((OrderDataGQL)entity)?.GetNumericId();
			if (string.IsNullOrEmpty(uniqueFieldvalue))
				return null;
			uniqueFieldvalue = APIHelper.ReferenceMake(uniqueFieldvalue, GetBinding().BindingName);
			List<MappedRefunds> result = [];
			List<string> orderTypes = [GetBindingExt<BCBindingExt>()?.OrderType];

			if (IsPOSOrder((OrderDataGQL)entity))
			{
				BCBindingShopify bidningShopify = GetBindingExt<BCBindingShopify>();
				//Support POS order type searching
				if (!string.IsNullOrEmpty(bidningShopify.POSDirectOrderType) && !orderTypes.Contains(bidningShopify.POSDirectOrderType))
					orderTypes.Add(bidningShopify.POSDirectOrderType);
				if (!string.IsNullOrEmpty(bidningShopify.POSShippingOrderType) && !orderTypes.Contains(bidningShopify.POSShippingOrderType))
					orderTypes.Add(bidningShopify.POSShippingOrderType);
			}
			Helper.TryGetCustomOrderTypeMappings(ref orderTypes);

			foreach (SOOrder item in Helper.OrderByTypesAndCustomerRefNbr.Select(orderTypes.ToArray(), uniqueFieldvalue))
			{
				SalesOrder data = new() { SyncID = item.NoteID, SyncTime = item.LastModifiedDateTime, ExternalRef = item.CustomerRefNbr?.ValueField() };
				result.Add(new MappedRefunds(data, data.SyncID, data.SyncTime));
			}
			return new PullSimilarResult<MappedRefunds>() { UniqueField = uniqueFieldvalue, Entities = result };
		}

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(SPRefundsBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			SalesOrder impl = cbapi.GetByID<SalesOrder>(syncstatus.LocalID, GetCustomFieldsForExport());
			if (impl == null) return EntityStatus.None;

			bucket.Order = bucket.Order.Set(impl, impl.SyncID, impl.SyncTime);
			bucket.Refunds = bucket.Refunds.Set(impl, impl.SyncID, impl.SyncTime);
			EntityStatus status = EnsureStatus(bucket.Refunds, SyncDirection.Export);

			return status;
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPRefundsBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
			=> throw new NotImplementedException();

		#endregion

		#region Import

		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			BCBindingExt currentBindingExt = GetBindingExt<BCBindingExt>();
			BCBindingShopify bidningShopify = GetBindingExt<BCBindingShopify>();
			var delaySecs = -bidningShopify.ApiDelaySeconds ?? 0;

			DateQueryFilter queryFilter = Helper.PrepareDateFilter(minDateTime, maxDateTime, currentBindingExt.SyncOrdersFrom, delaySecs);
			OrderQueryOptions options = CreateOptimizedOrderQueryOptions();

			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			await foreach (OrderDataGQL data in OrderDataGQLProvider.GetOrdersAsync(queryFilter, options, cancellationToken: cancellationToken))
			{
				if (data.Refunds.IsNullOrEmpty())
					continue;

				SPRefundsBucket bucket = CreateBucket();
				var orderStatus = this.SelectStatus(BCEntitiesAttribute.Order, data.GetNumericId(), false);

				if (orderStatus == null)
					continue;

				var date = data.Refunds.Max(x => x.DateCreatedAt.ToDate(false));
				MappedRefunds obj = bucket.Refunds = bucket.Refunds.Set(data, data.GetNumericId(), data.Name, date).Apply(refund => { refund.ParentID = orderStatus.SyncID; });
				EntityStatus status = EnsureStatus(obj, SyncDirection.Import);
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPRefundsBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			EntityStatus status = EntityStatus.None;

			OrderQueryOptions options = GetOrderQueryOptionsForOrderDetails();

			OrderDataGQL orderData = await OrderDataGQLProvider.GetOrderWithDetailsAsync(syncstatus.ExternID, options, cancellationToken);

			if (orderData is null || orderData.Refunds.IsNullOrEmpty())
				return status;

			var orderStatus = (BCSyncStatus)SelectStatus(BCEntitiesAttribute.Order, orderData.GetNumericId(), false);

			if (orderStatus is null)
				return status;

			if (orderStatus.LastOperation == BCSyncOperationAttribute.Skipped)
				throw new PXException(BCMessages.OrderStatusSkipped, orderData.GetNumericId());

			if (ShouldGetPOSExchangeData(orderData))
			{
				var exchangeOrders = await OrderDataGQLProvider.GetOrderExchangesAsync(orderData.Id, cancellationToken);
				orderData.ExchangeV2s = new() { Nodes = (List<OrderExchangeGQL>)exchangeOrders };

				if (orderData.ExchangeV2sList != null && orderData.ExchangeV2sList.Any(x => x.Transactions.CheckedAny()))
				{
					var exchangeTrans = orderData.ExchangeV2sList.SelectMany(x => x.Transactions).ToList();
					foreach (var trans in orderData.Transactions.Where(t => exchangeTrans.Any(e => e != null && e.GetNumericId() == t.GetNumericId() && t.Kind != OrderTransactionTypeGQL.Refund)))
					{
						var lastKind = Helper.PopulateAction(orderData.Transactions, trans);
						MappedPayment paymentObj = new MappedPayment(trans, new object[] { orderData.GetNumericId(), trans.GetNumericId() }.KeyCombine(), orderData.Name, trans.DateModifiedAt.ToDate(false), trans.CalculateHash())
							.Apply(syncRecord => { syncRecord.ParentID = orderStatus.SyncID; });
						PXResult<BCSyncStatus> pxresult = GetBCSyncStatusResult(paymentObj.EntityType, paymentObj.SyncID, paymentObj.LocalID, paymentObj.ExternID);
						var currentPaymentStatus = pxresult == null ? null : pxresult.GetItem<BCSyncStatus>();

						var hasBeenVoidedTransaction = orderData.Transactions.Any(x =>
							x.ParentId == trans.Id && x.Status == OrderTransactionStatusGQL.Success && x.Kind == OrderTransactionTypeGQL.Void && x.AmountPresentment == trans.AmountPresentment);
						//If Payment has been voided and never synced before, then we  skip it.
						if (trans.Status == OrderTransactionStatusGQL.Success && (trans.Kind == OrderTransactionTypeGQL.Void || hasBeenVoidedTransaction) && currentPaymentStatus == null)
						{
							continue;
						}

						EntityStatus paymentStatus = EnsureStatus(paymentObj, SyncDirection.Import);

						trans.LastKind = lastKind;

						if (paymentStatus == EntityStatus.Pending)
						{
							bucket.Payments.Add(paymentObj);
						}
					}
				}
			}

			VerifyAuthToken(orderData);

			bucket.Order = bucket.Order.Set(orderData, orderData.GetNumericId(), orderData.Name, orderData.DateModifiedAt.ToDate(false));

			var date = orderData.Refunds.Max(x => x.DateCreatedAt.ToDate(false));
			bucket.Refunds = bucket.Refunds.Set(orderData, orderData.GetNumericId(), orderData.Name, date);
			status = EnsureStatus(bucket.Refunds, SyncDirection.Import);

			BCExtensions.SetSharedSlot(GetType(), orderData.GetNumericId(), orderData);
			return status;
		}

		/// <inheritdoc/>
		protected override OrderQueryOptions CreateOptimizedOrderQueryOptions()
		{
			OrderQueryOptions options = base.CreateOptimizedOrderQueryOptions()
				.WithFields<OrderDataGQL, OrderRefundGQL>(
						order => order.Refunds,
						refund => refund.Id,
						refund => refund.Transactions,
						refund => refund.UpdatedAt,
						refund => refund.DateCreatedAt)
				.WithFields<OrderRefundGQL, OrderTransactionGQL>(
					order => order.Transactions, transaction => transaction.Id,
					transaction => transaction.Kind,
					transaction => transaction.Status,
					transaction => transaction.AmountSet,
					transaction => transaction.ProcessedAt,
					transaction => transaction.DateCreatedAt,
					transaction => transaction.ParentTransaction)
				.WithFields<OrderRefundGQL, OrderTransactionGQL, OrderTransactionGQL>(
					order => order.Transactions, transaction => transaction.ParentTransaction,
					parentTransaction => parentTransaction.DateCreatedAt,
					parentTransaction => parentTransaction.Id,
					parentTransaction => parentTransaction.AmountSet,
					parentTransaction => parentTransaction.Status,
					parentTransaction => parentTransaction.Kind)
				.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields);

			return options;
		}

		/// <summary>
		/// Checks the <see cref="OrderTransactionGQL.AuthorizationCode"/> field from order transactions and set values if null or empty.
		/// </summary>
		/// <param name="orderData">The external order data</param>
		protected virtual void VerifyAuthToken(OrderDataGQL orderData)
		{
			//This code only use for TikTok and shop_cash gateway, because there is no Authorization info in the respective payment gateway, it will cause the void paid action failed issue.
			//So, we manually add the TransactionId as Authorization code if Authorization is empty.
			List<string> gateways = [ShopifyConstants.TikTokPayments, ShopifyConstants.ShopCashPayments];

			foreach (var transaction in orderData?.Transactions ?? [])
			{
				if (string.IsNullOrEmpty(transaction.AuthorizationCode)
					&& gateways.Any(x => string.Equals(transaction.Gateway, x, StringComparison.OrdinalIgnoreCase)))
					transaction.AuthorizationCode = transaction.GetNumericId();
			}
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPRefundsBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedRefunds obj = bucket.Refunds;
			OrderDataGQL orderData = obj.Extern;
			MappedRefunds mappedRefunds = existing as MappedRefunds;
			if (mappedRefunds?.Local == null) throw new PXException(BCMessages.OrderNotSyncronized, orderData.GetNumericId());

			string operationCurrency = Helper
				.GetCurrencyCodeToBeUsed(orderData, bucket.Refunds.Local, GetBindingExt<BCBindingExt>().UseExternalCurrencyForOrderImport ?? false);
			Helper.SetMoneyToUsePropertiesByCurrency(orderData, operationCurrency);

			bucket.Refunds.Local = new SalesOrder();
			//Create refund payment in all refund scenarios if there is successful transaction in refund part
			CreateRefundPayment(bucket, mappedRefunds);

			//POS exchange order will be handled in RC order
			if (!IsPOSExchangeOrder(orderData) && mappedRefunds.Local.Status.Value.IsNotIn(PX.Objects.SO.Messages.Completed, PX.Objects.SO.Messages.Invoiced))
			{
				bucket.Refunds.Local.EditSO = true;
			}

			if (mappedRefunds.Local.Status.Value.IsIn(PX.Objects.SO.Messages.Completed, PX.Objects.SO.Messages.Invoiced)
				|| orderData.Refunds.Any(x => x.RefundLineItemsList?.Any(r => r.RestockType != OrderRefundRestockTypeGQL.Cancel) == true))
			{
				await CreateRefundOrders(bucket, mappedRefunds, cancellationToken);
			}
		}

		/// <summary>
		/// Creates refund orders asynchronously
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
		/// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
		public virtual async Task CreateRefundOrders(SPRefundsBucket bucket, MappedRefunds existing, CancellationToken cancellationToken = default)
		{
			SalesOrder origOrder = bucket.Refunds.Local;
			OrderDataGQL orderData = bucket.Refunds.Extern;
			List<OrderRefundGQL> refunds = orderData.Refunds;
			origOrder.RefundOrders = [];
			BCBinding binding = GetBinding();
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			Branch branch = Branch.PK.Find(this, binding.BranchID);

			//Use for calculating how many RC order should be created by line item.
			//The key represents for line item ID, the 1st value represents for the total RC order items should be created, the 2nd one represents for the RC order items have been created,
			//the 3rd one represents for total return type items
			Dictionary<string, Tuple<int, int, int>> rcOrderPerItem = new Dictionary<string, Tuple<int, int, int>>();

			var operation = PXSelectJoin<SOOrderType,
								InnerJoin<SOOrderTypeOperation,
									On<SOOrderType.orderType, Equal<SOOrderTypeOperation.orderType>,
									And<SOOrderType.defaultOperation, Equal<SOOrderTypeOperation.operation>>>>,
								Where<SOOrderType.orderType, Equal<Required<SOOrderType.orderType>>>>.
								Select(this, bindingExt.ReturnOrderType).AsEnumerable().
								Cast<PXResult<SOOrderType, SOOrderTypeOperation>>().FirstOrDefault();
			if (string.IsNullOrWhiteSpace(bindingExt.ReasonCode) && operation.GetItem<SOOrderTypeOperation>()?.RequireReasonCode == true)
				throw new PXException(ShopifyMessages.ReasonCodeRequired);

			foreach (OrderRefundGQL data in refunds)
			{
				//When the restock_type = no_restock or return, we should create the RC order
				//When Tansaction kind= Refund and Receipt action = void and refund is not on line item then skip refund order creation.
				bool hasAllTransactionsRefundedWithoutItems = data.TransactionsList.All(transaction =>
					transaction.Kind == OrderTransactionTypeGQL.Refund
					&& Helper.GetReceiptAction(transaction).IsIn(OrderTransactionTypeGQL.Void, OrderTransactionTypeGQL.Void.ToLower()))
					&& data.RefundLineItemsList.IsNullOrEmpty();
				bool shouldChangeOriginalOrder = existing.Local.Status.Value.IsNotIn(PX.Objects.SO.Messages.Completed, PX.Objects.SO.Messages.Invoiced)
					&& data.RefundLineItemsList.All(x => x.RestockType == OrderRefundRestockTypeGQL.Cancel);

				if (data.RefundLineItemsList == null || hasAllTransactionsRefundedWithoutItems || shouldChangeOriginalOrder)
					continue;

				SalesOrder impl = new SalesOrder
				{
					ExternalRef = APIHelper.ReferenceMake(data.GetNumericId(), GetBinding().BindingName).ValueField()
				};

				var presentCROrder = GetExistingCROrder(bucket, impl, data, cancellationToken);

				// check if refund is already imported as CRPayment
				if (existing != null && existing?.Details?.Any() == true)
				{
					if (existing.Details.Any(d => d.EntityType == BCEntitiesAttribute.Payment && d.ExternID.KeySplit(0) == data.GetNumericId()) && presentCROrder == null)
						continue;
				}

				var orderType = GetOrderType(orderData, isRefundOrder: true);
				var orderTypeClass = SOOrderType.PK.Find(this, orderType);
				OrderTypeValidation(orderTypeClass, orderData);
				//If order type is RC, positive qty means return item(Receipt), negative qty means additional item(Issue); This order type is using in the normal refund process, and Shipping POS exchange order.
				//If order type is MO, positive qty means additional item(Issue), negative qty means return item(Receipt), this type will be used in Counter POS Exchange order.
				//So if order type is MO, we should reverse the qty or amount
				//DefaultOperation is critical for reversing the quantity. For example, if the DefaultOperation is changed from 'Receipt' to 'Issue' in the RC type, the quantity must be reversed accordingly.
				decimal reverseQty = orderTypeClass.DefaultOperation == SOOperation.Issue ? -1 : 1;
				impl.Id = presentCROrder?.Id;
				impl.CanHaveRefundPayment = orderTypeClass.CanHaveRefunds;

				origOrder.RefundOrders.Add(impl);

				impl.RefundID = data.GetNumericId();
				impl.OrderType = (presentCROrder?.OrderType?.Value ?? orderType).ValueField();
				impl.Status = (presentCROrder?.Status?.Value ?? (orderTypeClass?.HoldEntry == true ? PX.Objects.SO.Messages.Hold : PX.Objects.SO.Messages.Open)).ValueField();
				impl.CustomerOrder = orderData.Name.ValueField();
				impl.FinancialSettings = new FinancialSettings();
				impl.FinancialSettings.Branch = existing.Local.FinancialSettings.Branch;
				impl.ExternalOrderOrigin = GetBinding().BindingName.ValueField();

				var refundPayment = PXSelectJoin<BCPaymentMethods,
										InnerJoin<CashAccount,
											On<CashAccount.cashAccountID, Equal<BCPaymentMethods.cashAccountID>>>,
										Where<BCPaymentMethods.bindingID, Equal<Required<BCPaymentMethods.bindingID>>,
											And<BCPaymentMethods.storePaymentMethod, Equal<Required<BCPaymentMethods.storePaymentMethod>>>>>.
										Select(this, GetBinding().BindingID, data.TransactionsList.FirstOrDefault(x => x.Status == OrderTransactionStatusGQL.Success)?.Gateway).AsEnumerable().
										Cast<PXResult<BCPaymentMethods, CashAccount>>().FirstOrDefault();
				if (refundPayment != null)
				{
					impl.PaymentMethod = refundPayment.GetItem<BCPaymentMethods>()?.PaymentMethodID.ValueField();
					impl.CashAccount = refundPayment.GetItem<CashAccount>()?.CashAccountCD.ValueField();

					if (GetRefundOrderReciprocalRate(branch.BaseCuryID, data) is decimal rate && rate != decimal.One)
					{
						decimal truncatedRate = Decimal.Round(rate,ShopifyConstants.ShopifyCurrencyRateDecimals);
						Logger.LogCommerceInfo(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Refunds), LogMessages.LogExchangeRateOverride,
							orderData.PresentmentCurrencyCode, branch.BaseCuryID, truncatedRate, binding.BindingName, bucket.Order.ExternID);
						impl.ReciprocalRate = rate.ValueField();
					}
				}

				var date = data.DateCreatedAt.ToDate(false, PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<BCBindingExt>()?.OrderTimeZone));
				if (date.HasValue)
					impl.Date = (new DateTime(date.Value.Date.Ticks)).ValueField();
				impl.RequestedOn = impl.Date;
				impl.CustomerID = existing.Local.CustomerID;
				impl.CurrencyID = existing.Local.CurrencyID;
				impl.LocationID = existing.Local.LocationID;
				impl.ContactID = existing.Local.ContactID;
				impl.Description = CreateLocalOrderDescription(orderData.Name, orderData.FinancialStatus).ValueField();
				impl.Details = [];
				impl.Totals = new Totals();
				impl.Totals.OverrideFreightAmount = existing.Local.Totals?.OverrideFreightAmount;
				impl.ShipVia = existing.Local.ShipVia;
				impl.ShippingSettings = new ShippingSettings();
				impl.ShippingSettings.ShippingTerms = existing.Local.ShippingSettings?.ShippingTerms;
				impl.ShippingSettings.ShippingZone = existing.Local.ShippingSettings?.ShippingZone;

				(decimal shippingRefundAmt, decimal shippingRefundAmtTax) = GetShippingRefundAmounts(data.RefundShippingLinesList);
				decimal freight = orderData.TaxesIncluded == true
					? shippingRefundAmt + shippingRefundAmtTax
					: shippingRefundAmt;

				if ((existing.Local.Totals?.Freight?.Value == null || existing.Local.Totals?.Freight?.Value == 0) && existing.Local.Totals?.PremiumFreight?.Value > 0)
				{
					impl.Totals.PremiumFreight = freight.ValueField();
				}
				else
				{
					impl.Totals.Freight = freight.ValueField();
				}

				#region OrderAdjustments

				AddOrderAdjustments(bucket, impl, data, existing, presentCROrder, reverseQty);

				#endregion

				#region ShipTo & BillTo Addresses

				MapShippingBillingAddress(bucket, impl, data, existing);

				#endregion

				#region SOLine

				decimal? totalDiscount = decimal.Zero;
				if (data.RefundLineItemsList.CheckedAny())
				{
					totalDiscount = AddSOLine(bucket, impl, data, existing, presentCROrder, reverseQty, ref rcOrderPerItem);
					AddExchangeItems(bucket, impl, data, existing, presentCROrder, reverseQty);
				}

				if (impl.Details.IsEmpty())
				{
					if (freight == decimal.Zero)
					{
						//If Details is empty, that means RefundLineItems should be adjusted in original SO.
						//Should skip creating RC order without details.
						origOrder.RefundOrders.Remove(impl);
						continue;
					}

					impl.Details.Add(InsertRefundAmountItem(decimal.Zero, existing.Local.FinancialSettings.Branch)); //To allow close payment.
				}
				#endregion

				#region Discounts

				MapDiscounts(bucket, impl, data, existing, presentCROrder, totalDiscount);

				#endregion

				#region Tax

				await MapTaxes(bucket, impl, data, existing, reverseQty, totalDiscount);

				#endregion`

				#region CR Payment

				//The payment cannot create with MO/RC order together if there is an Issue operation in the order type(POS refund order has both Issue and Receipt operations), should be created and link to the MO order after MO order created
				//If order type doesn't allow refund payment, we cannot insert the refund with RC order
				if (impl.CanHaveRefundPayment == true && orderTypeClass.CanHavePayments != true && !IsPOSExchangeOrder(orderData))
					CreateCRPaymentWithOrder(bucket, impl, data, existing, refundPayment?.GetItem<BCPaymentMethods>()?.ReleasePayments ?? false);

				#endregion
			}
		}

		/// <summary>
		/// Retrieves the exchange rate between the external order currency and the ERP branch currency.
		/// </summary>
		/// <param name="branchCurrency">The currency used in the ERP system.</param>
		/// <param name="targetRefund">The external refund containing amounts in two currencies and transactions.</param>
		/// <returns>
		/// The exchange rate; otherwise, <c>null</c>.
		/// </returns>
		public virtual decimal? GetRefundOrderReciprocalRate(string branchCurrency, OrderRefundGQL targetRefund)
		{
			if (!Helper.ShouldCalculateReciprocalRate(targetRefund.TotalRefundedSet, branchCurrency))
				return null;

			IEnumerable<OrderTransactionGQL> transactionWithoutParent = targetRefund.TransactionsList?
				.Where(transaction => transaction.Status == OrderTransactionStatusGQL.Success && transaction.Kind == OrderTransactionTypeGQL.Refund)
				?? [];
			bool onlyUsesShopifyPayments = transactionWithoutParent
				.All(transaction => transaction.Gateway == ShopifyConstants.ShopifyPayments);

			if (onlyUsesShopifyPayments && transactionWithoutParent.CheckedAny())
			{
				HashSet<decimal?> calculatedRates = [];

				foreach (OrderTransactionGQL parentTransactionGQL in transactionWithoutParent)
				{
					calculatedRates.Add(Helper.GetPaymentReciprocalRate(parentTransactionGQL, targetRefund.TransactionsList, branchCurrency));

					if (calculatedRates.Count > 1)
						break;
				}

				if (calculatedRates.Count == 1)
					return calculatedRates.First();
			}

			return targetRefund.TotalRefundedSet.MoneyToUse.Amount / targetRefund.TotalRefundedSet.ShopMoney.Amount;
		}

		/// <summary>
		/// Calculates and returns the shipping refund amount and its tax for a given refund.
		/// </summary>
		/// <param name="orderRefundShippingLines">The sequence containing <see cref="OrderRefundShippingLineGQL"/> to iterate.</param>
		/// <returns>A tuple containing the shipping refund amount and its tax.</returns>
		protected virtual (decimal shippingRefundAmount, decimal shippingRefundAmountTax) GetShippingRefundAmounts(
			IEnumerable<OrderRefundShippingLineGQL> orderRefundShippingLines)
		{
			decimal shippingRefundAmt = orderRefundShippingLines?
				.Sum(shippingLine => shippingLine.SubtotalAmountSet?.MoneyToUse?.Amount) ?? decimal.Zero;

			decimal shippingRefundAmtTax = orderRefundShippingLines?
				.Sum(shippingLine => shippingLine.TaxAmountSet?.MoneyToUse?.Amount) ?? decimal.Zero;

			return (shippingRefundAmt, shippingRefundAmtTax);
		}

		#region Methods for populating sub items to RC order

		/// <summary>
		/// Checks if refund is already imported as CR Order and returns first result or default.
		/// </summary>
		/// <param name="bucket"></param>
		/// <param name="newCROrder"></param>
		/// <param name="data">External Object</param>
		/// <param name="cancellationToken"></param>
		/// <returns>First Sales order or default.</returns>
		/// <exception cref="PXException">Throws if Refund Order is not found.</exception>
		public virtual SalesOrder GetExistingCROrder(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, CancellationToken cancellationToken = default)
		{
			//Check if refund is already imported as CR Order
			var existingCR = cbapi.GetAll<SalesOrder>(new SalesOrder()
			{
				OrderType = GetOrderType(bucket.Order.Extern, isRefundOrder: true).SearchField(),
				ExternalRef = newCROrder.ExternalRef.Value.SearchField(),
				Details = [new SalesOrderDetail() { InventoryID = new StringReturn() }],
				DiscountDetails = [new SalesOrdersDiscountDetails() { ExternalDiscountCode = new StringReturn() }]
			},
			filters: GetFilter(Operation.EntityType).LocalFiltersRows.Cast<PXFilterRow>(), cancellationToken: cancellationToken);
			if (existingCR?.Count() > 1)
			{
				throw new PXException(BCMessages.MultipleEntitiesWithUniqueField,
					PXMessages.LocalizeNoPrefix(BCCaptions.SyncDirectionImport),
					Connector.GetEntities().First(e => e.EntityType == Operation.EntityType).EntityName,
					data.GetNumericId());
			}

			return existingCR?.FirstOrDefault();
		}

		/// <summary>
		/// Validate the Operation in the orderType whether is active
		/// </summary>
		protected virtual void OrderTypeValidation(SOOrderType orderType, OrderDataGQL orderData)
		{
			if (orderType?.Template == BCBindingExt.orderRCType.OrderRCType && IsPOSOrder(orderData))
			{
				//If there is an exchange order and additonal item, we will use the "Issue" operation in the refund order type
				//If Issue operation is inactive, it will cause an error when we create an Issue item later, so we need to check before we import it.
				if (orderData.ExchangeV2sList?.Any(x => x.Additions != null) == true)
				{
					foreach (SOOrderTypeOperation operation in PXSelect<SOOrderTypeOperation,
																Where<SOOrderTypeOperation.orderType, Equal<Required<SOOrderTypeOperation.orderType>>>>.
																Select(this, orderType.OrderType))
					{
						if (operation.Operation == SOOperation.Issue && operation.Active != true)
						{
							throw new PXSetPropertyException<BCBindingShopify.pOSShippingExchangeOrderType>(BCMessages.OperationInactiveInRefundOrderType, orderType.OrderType);
						}
					}
				}
			}
		}

		/// <summary>
		/// Maps the shipping and billing addresses for a new refund order 
		/// based on the original sales order data.
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		public virtual void MapShippingBillingAddress(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing)
		{
			newCROrder.BillToAddressOverride = existing.Local.BillToAddressOverride;
			newCROrder.BillToAddress = new Address()
			{
				AddressLine1 = existing.Local.BillToAddress.AddressLine1,
				AddressLine2 = existing.Local.BillToAddress.AddressLine2,
				City = existing.Local.BillToAddress.City,
				Country = existing.Local.BillToAddress.Country,
				PostalCode = existing.Local.BillToAddress.PostalCode,
				State = existing.Local.BillToAddress.State,
			};

			newCROrder.BillToContactOverride = existing.Local.BillToContactOverride;
			newCROrder.BillToContact = new DocContact()
			{
				Attention = existing.Local.BillToContact.Attention,
				BusinessName = existing.Local.BillToContact.BusinessName,
				Email = existing.Local.BillToContact.Email,
				Phone1 = existing.Local.BillToContact.Phone1
			};

			newCROrder.ShipToAddressOverride = existing.Local.ShipToAddressOverride;
			newCROrder.ShipToAddress = new Address()
			{
				AddressLine1 = existing.Local.ShipToAddress.AddressLine1,
				AddressLine2 = existing.Local.ShipToAddress.AddressLine2,
				City = existing.Local.ShipToAddress.City,
				Country = existing.Local.ShipToAddress.Country,
				PostalCode = existing.Local.ShipToAddress.PostalCode,
				State = existing.Local.ShipToAddress.State,
			};

			newCROrder.ShipToContactOverride = existing.Local.ShipToContactOverride;
			newCROrder.ShipToContact = new DocContact()
			{
				Attention = existing.Local.ShipToContact.Attention,
				BusinessName = existing.Local.ShipToContact.BusinessName,
				Email = existing.Local.ShipToContact.Email,
				Phone1 = existing.Local.ShipToContact.Phone1
			};
		}

		private bool HasTaxes(OrderRefundGQL orderRefund, OrderDataGQL externOrder)
		{
			bool isRefundHasTaxes =
				orderRefund.RefundLineItemsList != null
				&& orderRefund.RefundLineItemsList.Any(refundLineItem => refundLineItem.TotalTaxSet.MoneyToUse.Amount > decimal.Zero);

			bool isShippingFeeHasTaxes =
				orderRefund.RefundShippingLinesList != null
				&& orderRefund.RefundShippingLinesList.Any(shippingLine => shippingLine.TaxAmountSet.MoneyToUse.Amount > decimal.Zero);

			bool isPOSExchangeNonTaxableItemToTaxable = IsPOSExchangeOrder(externOrder)
				&& orderRefund.RefundLineItemsList.All(refundItem => refundItem.TotalTaxSet.MoneyToUse.Amount == decimal.Zero)
				&& externOrder.TotalTaxSet.MoneyToUse.Amount > decimal.Zero;

			return isRefundHasTaxes || isShippingFeeHasTaxes || isPOSExchangeNonTaxableItemToTaxable;
		}

		/// <summary>
		/// Maps the taxes for a new refund order 
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="reverseQty">The reverse qty</param>
		[Obsolete(BCMessages.ItemIsObsoleteAndWillBeRemoved2026R1)]
		public virtual async Task MapTaxes(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing, decimal reverseQty)
		{
			OrderDataGQL externOrderData = bucket.Order.Extern;

			if (!this.HasTaxes(data, externOrderData))
				return;

			var salesOrderDetails = PXSelect<BCSyncDetail,
										Where<BCSyncDetail.syncID, Equal<Required<BCSyncDetail.syncID>>,
											And<BCSyncDetail.entityType, Equal<Required<BCSyncDetail.entityType>>>>>.
										Select(this, bucket.Refunds.ParentID, BCEntitiesAttribute.TaxSynchronization);
			if (salesOrderDetails.Any()
					&& salesOrderDetails.FirstOrDefault()?.GetItem<BCSyncDetail>().ExternID == BCObjectsConstants.BCSyncDetailTaxSynced)
			{
				var taxes = PXSelect<SOTaxTran,
								Where<SOTaxTran.orderType, Equal<Required<SOTaxTran.orderType>>,
									And<SOTaxTran.orderNbr, Equal<Required<SOTaxTran.orderNbr>>>>>.
								Select(this, existing.Local.OrderType.Value, existing.Local.OrderNbr.Value).
								RowCast<SOTaxTran>();
				if (taxes.CheckedAny())
				{
					newCROrder.TaxDetails = [];
					if (externOrderData.TaxLines.CheckedAny())
					{
						newCROrder.IsTaxValid = true.ValueField();
						BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();

						//For new exchange items
						IEnumerable<OrderLineItemGQL> lineItemsWithTax = [];
						HashSet<string> exchangeAdditionLineItemIds = [];
						HashSet<string> exchangeReturnLineItemIds = [];
						if (IsPOSExchangeOrder(externOrderData))
						{
							lineItemsWithTax = externOrderData.LineItemsList.Where(x => IsRefundWithPOSExchangeNewItem(externOrderData, data.GetNumericId(), x.GetNumericId()) && x.TaxLines.CheckedAny());
							exchangeAdditionLineItemIds = externOrderData.ExchangeV2sList
								.SelectMany(exchange => exchange.Additions.LineItems)
								.Where(lineItem => lineItem.LineItem is not null)
								.Select(lineItem => lineItem.LineItem.GetNumericId())
								.ToHashSet();
							exchangeReturnLineItemIds = externOrderData.ExchangeV2sList
								.SelectMany(exchange => exchange.Returns.LineItems)
								.Where(lineItem => lineItem.LineItem is not null)
								.Select(lineItem => lineItem.LineItem.GetNumericId())
								.ToHashSet();
						}

						HashSet<string> fulfilledExternalRefundLineItemIds = newCROrder.Details
							.Where(detail => detail.ExternalRef is not null)
							.Select(detail => detail.ExternalRef.Value)
							.ToHashSet();

						Dictionary<string, List<string>> taxableAmountProcessedIds = new();
						foreach (var tax in bucket.Refunds.Extern.TaxLines)
						{
							string countryCode = externOrderData.ShippingAddress?.CountryCode ?? externOrderData.BillingAddress?.CountryCode;
							string provinceCode = externOrderData.ShippingAddress?.ProvinceCode ?? externOrderData.BillingAddress?.ProvinceCode;

							if (countryCode == null && provinceCode == null)
							{
								var firstFulfillmentOrder = externOrderData.FulfillmentOrdersList?.FirstOrDefault();
								countryCode = firstFulfillmentOrder?.AssignedLocation?.CountryCode;
								provinceCode = firstFulfillmentOrder?.AssignedLocation?.Province;
							}

							TaxNameSubstitutionFilter filter = new()
							{
								CountryCode = countryCode,
								ProvinceCode = provinceCode,
								TaxID = tax.Title,
								TaxRate = tax.Rate ?? decimal.Zero,
								TaxSubstitutionListID = bindingExt.TaxSubstitutionListID
							};
							bool isTaxNameSubstitutionValueFound = Helper.TryGetSubstituteTaxName(filter, out string mappedTaxName);

							decimal? taxable = decimal.Zero;
							decimal? taxAmount = decimal.Zero;

							if (lineItemsWithTax?.Any() == true)
							{
								LineItemsWithCurrentTaxGQL lineItemsWithCurrent = new(lineItemsWithTax, tax);
								taxable += (-lineItemsWithCurrent.TotalPricesAmount + lineItemsWithCurrent.TotalDiscountsAmount) * reverseQty;
								taxAmount += (-lineItemsWithCurrent.GetTaxAmount) * reverseQty;
							}

							IEnumerable<OrderRefundLineItemGQL> refundItemsWithTaxes = Enumerable.Empty<OrderRefundLineItemGQL>();
							ShippingItemsWithTax shippingRefundItemsWithTax = new(data.RefundShippingLinesList, tax);

							if (tax.Rate != decimal.Zero)
							{
								IEnumerable<OrderRefundLineItemGQL> fulfilledRefundLineItems = data.RefundLineItemsList
									.Where(lineItem => fulfilledExternalRefundLineItemIds.Contains(lineItem.GetNumericId()));

								refundItemsWithTaxes = fulfilledRefundLineItems.Where(lineItem =>
									lineItem.TotalTaxSet.MoneyToUse.Amount != decimal.Zero
									&& ContainsMatchingTaxLine(lineItem.LineItem.TaxLines, tax));

								//
								// We have to go through all refund line items and already created refund order lines
								// to verify which particular line item was fulfilled or not in case of non_stock refund.
								// This is mainly in order to cover the case when a refund contains more than one fulfilled item with no_restock.
								//
								bool isPOSExchangeMixedOrder = reverseQty == -1;
								HashSet<SalesOrderDetail> processedOrderDetails = new(newCROrder.Details.Count);
								foreach (OrderRefundLineItemGQL refundLineItem in refundItemsWithTaxes)
								{
									string refundLineItemId = refundLineItem.LineItem.GetNumericId();
									foreach (SalesOrderDetail salesOrderDetail in newCROrder.Details)
									{
										bool hasMatchingID = IsDetailMatchedByID(salesOrderDetail, refundLineItem.LineItem.Sku)
											|| IsDetailMatchedByCrossReference(salesOrderDetail, refundLineItem.LineItem.Sku);

										if (!hasMatchingID || processedOrderDetails.Contains(salesOrderDetail))
										{
											continue;
										}

										if (this.IsPOSExchangeOrder(externOrderData))
										{
											bool isDetailBelongToPOSExchange = salesOrderDetail.OrderQty.Value.Value < decimal.Zero;

											if (this.IsDirectPosOrder(externOrderData))
											{
												if (isPOSExchangeMixedOrder && !isDetailBelongToPOSExchange)
													continue;
											}
											else
											{
												if (isDetailBelongToPOSExchange)
													continue;
											}

											bool isExchangeToItemHasOrderTax = lineItemsWithTax
												.SelectMany(lineItemWithTax => lineItemWithTax.TaxLines)
												.Any(taxLine => taxLine.Title == tax.Title);

											bool isReturnWithoutExchange = !exchangeAdditionLineItemIds.Contains(refundLineItemId)
																		&& !exchangeReturnLineItemIds.Contains(refundLineItemId);

											if (!isExchangeToItemHasOrderTax && !isReturnWithoutExchange)
												continue;
										}

										taxable += salesOrderDetail.UnitPrice.Value.Value * salesOrderDetail.OrderQty.Value.Value;
										processedOrderDetails.Add(salesOrderDetail);
									}
								}
								decimal? discountsAmount = newCROrder.DiscountDetails?.Sum(discount => discount.DiscountAmount.Value) ?? decimal.Zero;
								taxable = await Helper.RoundToCurrencyPrecision(taxable - discountsAmount, newCROrder.CurrencyID.Value);
								taxAmount = await Helper.RoundToCurrencyPrecision(taxable * tax.Rate, newCROrder.CurrencyID.Value);
							}

							if (shippingRefundItemsWithTax.RefundShippingLineTaxAmount > decimal.Zero)
							{
								taxAmount += (await Helper.RoundToCurrencyPrecision(shippingRefundItemsWithTax.RefundShippingLineTaxAmount, newCROrder.CurrencyID.Value)) * reverseQty;
								taxable += shippingRefundItemsWithTax.RefundShippingLineTaxableAmount * reverseQty;
							}

							if (taxAmount == decimal.Zero || taxable == decimal.Zero)
								continue;

							TaxDetail inserted = GetInsertedTaxDetail(
								Helper.GetSOOrderType(newCROrder.OrderType.Value)?.DisableAutomaticTaxCalculation,
								newCROrder.TaxDetails,
								tax.Rate,
								mappedTaxName,
								isTaxNameSubstitutionValueFound);

							//collect item ids that are already added in taxable amount for specific taxname
							List<string> itemIds = refundItemsWithTaxes.Select(x => x.GetNumericId()).ToList();
							itemIds.AddRange(shippingRefundItemsWithTax.ShippingLinesWithTaxes?.Select(x => x.GetNumericId()) ?? []);

							if (inserted == null)
							{
								if (string.IsNullOrWhiteSpace(mappedTaxName)) 
										throw new PXException(BCObjectsMessages.TaxNameDoesntExist);

								newCROrder.TaxDetails.Add(new TaxDetail()
								{
									TaxID = mappedTaxName.ValueField(),
									TaxAmount = (taxAmount ?? decimal.Zero).ValueField(),
									TaxRate = (tax.Rate * 100).ValueField(),
									TaxableAmount = (taxable).ValueField()
								});

								taxableAmountProcessedIds[mappedTaxName] = itemIds;
							}
							else
							{
								if (inserted.TaxAmount is not null)
								{
									inserted.TaxAmount.Value += taxAmount;
									if (!itemIds.All(item => taxableAmountProcessedIds[mappedTaxName].Contains(item)))// if item amount not added to taxable then add
									{
										inserted.TaxableAmount.Value += taxable;
										taxableAmountProcessedIds[mappedTaxName].AddRange(itemIds);
									}
								}
							}
						}
					}
				}
			}

			if (newCROrder.TaxDetails?.Count > 0)
			{
				newCROrder.FinancialSettings.OverrideTaxZone = existing.Local.FinancialSettings.OverrideTaxZone;
				newCROrder.FinancialSettings.CustomerTaxZone = existing.Local.FinancialSettings.CustomerTaxZone;
			}
			//Calculate tax mode
			newCROrder.TaxCalcMode = existing.Local.TaxCalcMode;

			string[] tooLongTaxIDs = ((newCROrder.TaxDetails ?? []).Select(x => x.TaxID?.Value).Where(x => (x?.Length ?? 0) > PX.Objects.TX.Tax.taxID.Length).ToArray());
			if (tooLongTaxIDs != null && tooLongTaxIDs.Length > 0)
			{
				throw new PXException(BCObjectsMessages.CannotFindSaveTaxIDs, string.Join(BCConstants.Comma, tooLongTaxIDs), PX.Objects.TX.Tax.taxID.Length);
			}
		}

		/// <summary>
		/// Maps the taxes for a new refund order 
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="reverseQty">The reverse qty</param>
		/// <param name="totalDiscount">The summary discount of all items</param>
		public virtual async Task MapTaxes(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing, decimal reverseQty, decimal? totalDiscount)
		{
			OrderDataGQL externOrderData = bucket.Order.Extern;

			if (!this.HasTaxes(data, externOrderData))
				return;

			var salesOrderDetails = PXSelect<BCSyncDetail,
										Where<BCSyncDetail.syncID, Equal<Required<BCSyncDetail.syncID>>,
											And<BCSyncDetail.entityType, Equal<Required<BCSyncDetail.entityType>>>>>.
										Select(this, bucket.Refunds.ParentID, BCEntitiesAttribute.TaxSynchronization);
			if (salesOrderDetails.Any()
					&& salesOrderDetails.FirstOrDefault()?.GetItem<BCSyncDetail>().ExternID == BCObjectsConstants.BCSyncDetailTaxSynced)
			{
				var taxes = PXSelect<SOTaxTran,
								Where<SOTaxTran.orderType, Equal<Required<SOTaxTran.orderType>>,
									And<SOTaxTran.orderNbr, Equal<Required<SOTaxTran.orderNbr>>>>>.
								Select(this, existing.Local.OrderType.Value, existing.Local.OrderNbr.Value).
								RowCast<SOTaxTran>();
				if (taxes.CheckedAny())
				{
					newCROrder.TaxDetails = [];
					if (externOrderData.TaxLines.CheckedAny())
					{
						newCROrder.IsTaxValid = true.ValueField();
						BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();

						//For new exchange items
						IEnumerable<OrderLineItemGQL> lineItemsWithTax = [];
						HashSet<string> exchangeAdditionLineItemIds = [];
						HashSet<string> exchangeReturnLineItemIds = [];
						if (IsPOSExchangeOrder(externOrderData))
						{
							lineItemsWithTax = externOrderData.LineItemsList.Where(x => IsRefundWithPOSExchangeNewItem(externOrderData, data.GetNumericId(), x.GetNumericId()) && x.TaxLines.CheckedAny());
							exchangeAdditionLineItemIds = externOrderData.ExchangeV2sList
								.SelectMany(exchange => exchange.Additions.LineItems)
								.Where(lineItem => lineItem.LineItem is not null)
								.Select(lineItem => lineItem.LineItem.GetNumericId())
								.ToHashSet();
							exchangeReturnLineItemIds = externOrderData.ExchangeV2sList
								.SelectMany(exchange => exchange.Returns.LineItems)
								.Where(lineItem => lineItem.LineItem is not null)
								.Select(lineItem => lineItem.LineItem.GetNumericId())
								.ToHashSet();
						}

						HashSet<string> fulfilledExternalRefundLineItemIds = newCROrder.Details
							.Where(detail => detail.ExternalRef is not null)
							.Select(detail => detail.ExternalRef.Value)
							.ToHashSet();

						Dictionary<string, List<string>> taxableAmountProcessedIds = new();
						foreach (var tax in bucket.Refunds.Extern.TaxLines)
						{
							string countryCode = externOrderData.ShippingAddress?.CountryCode ?? externOrderData.BillingAddress?.CountryCode;
							string provinceCode = externOrderData.ShippingAddress?.ProvinceCode ?? externOrderData.BillingAddress?.ProvinceCode;

							if (countryCode == null && provinceCode == null)
							{
								var firstFulfillmentOrder = externOrderData.FulfillmentOrdersList?.FirstOrDefault();
								countryCode = firstFulfillmentOrder?.AssignedLocation?.CountryCode;
								provinceCode = firstFulfillmentOrder?.AssignedLocation?.Province;
							}

							TaxNameSubstitutionFilter filter = new()
							{
								CountryCode = countryCode,
								ProvinceCode = provinceCode,
								TaxID = tax.Title,
								TaxRate = tax.Rate ?? decimal.Zero,
								TaxSubstitutionListID = bindingExt.TaxSubstitutionListID
							};
							bool isTaxNameSubstitutionValueFound = Helper.TryGetSubstituteTaxName(filter, out string mappedTaxName);

							decimal? taxable = decimal.Zero;
							decimal? taxAmount = decimal.Zero;

							if (lineItemsWithTax?.Any() == true)
							{
								LineItemsWithCurrentTaxGQL lineItemsWithCurrent = new(lineItemsWithTax, tax);
								taxable += (-lineItemsWithCurrent.TotalPricesAmount + lineItemsWithCurrent.TotalDiscountsAmount) * reverseQty;
								taxAmount += (-lineItemsWithCurrent.GetTaxAmount) * reverseQty;
							}

							IEnumerable<OrderRefundLineItemGQL> refundItemsWithTaxes = Enumerable.Empty<OrderRefundLineItemGQL>();
							ShippingItemsWithTax shippingRefundItemsWithTax = new(data.RefundShippingLinesList, tax);

							if (tax.Rate != decimal.Zero)
							{
								IEnumerable<OrderRefundLineItemGQL> fulfilledRefundLineItems = data.RefundLineItemsList
									.Where(lineItem => fulfilledExternalRefundLineItemIds.Contains(lineItem.GetNumericId()));

								refundItemsWithTaxes = fulfilledRefundLineItems.Where(lineItem =>
									lineItem.TotalTaxSet.MoneyToUse.Amount != decimal.Zero
									&& ContainsMatchingTaxLine(lineItem.LineItem.TaxLines, tax));

								//
								// We have to go through all refund line items and already created refund order lines
								// to verify which particular line item was fulfilled or not in case of non_stock refund.
								// This is mainly in order to cover the case when a refund contains more than one fulfilled item with no_restock.
								//
								bool isPOSExchangeMixedOrder = reverseQty == -1;
								HashSet<SalesOrderDetail> processedOrderDetails = new(newCROrder.Details.Count);
								foreach (OrderRefundLineItemGQL refundLineItem in refundItemsWithTaxes)
								{
									string refundLineItemId = refundLineItem.LineItem.GetNumericId();
									foreach (SalesOrderDetail salesOrderDetail in newCROrder.Details)
									{
										bool hasMatchingID = IsDetailMatchedByID(salesOrderDetail, refundLineItem.LineItem.Sku)
											|| IsDetailMatchedByCrossReference(salesOrderDetail, refundLineItem.LineItem.Sku);

										if (!hasMatchingID || processedOrderDetails.Contains(salesOrderDetail))
										{
											continue;
										}

										if (this.IsPOSExchangeOrder(externOrderData))
										{
											bool isDetailBelongToPOSExchange = salesOrderDetail.OrderQty.Value.Value < decimal.Zero;

											if (this.IsDirectPosOrder(externOrderData))
											{
												if (isPOSExchangeMixedOrder && !isDetailBelongToPOSExchange)
													continue;
											}
											else
											{
												if (isDetailBelongToPOSExchange)
													continue;
											}

											bool isExchangeToItemHasOrderTax = lineItemsWithTax
												.SelectMany(lineItemWithTax => lineItemWithTax.TaxLines)
												.Any(taxLine => taxLine.Title == tax.Title);

											bool isReturnWithoutExchange = !exchangeAdditionLineItemIds.Contains(refundLineItemId)
																		&& !exchangeReturnLineItemIds.Contains(refundLineItemId);

											if (!isExchangeToItemHasOrderTax && !isReturnWithoutExchange)
												continue;
										}

										taxable += salesOrderDetail.UnitPrice.Value.Value * salesOrderDetail.OrderQty.Value.Value;
										processedOrderDetails.Add(salesOrderDetail);
									}
								}

								taxable = await Helper.RoundToCurrencyPrecision(taxable - totalDiscount, newCROrder.CurrencyID.Value);
								taxAmount = await Helper.RoundToCurrencyPrecision(taxable * tax.Rate, newCROrder.CurrencyID.Value);
							}

							if (shippingRefundItemsWithTax.RefundShippingLineTaxAmount > decimal.Zero)
							{
								taxAmount += (await Helper.RoundToCurrencyPrecision(shippingRefundItemsWithTax.RefundShippingLineTaxAmount, newCROrder.CurrencyID.Value)) * reverseQty;
								taxable += shippingRefundItemsWithTax.RefundShippingLineTaxableAmount * reverseQty;
							}

							if (taxAmount == decimal.Zero || taxable == decimal.Zero)
								continue;

							TaxDetail inserted = GetInsertedTaxDetail(
								Helper.GetSOOrderType(newCROrder.OrderType.Value)?.DisableAutomaticTaxCalculation,
								newCROrder.TaxDetails,
								tax.Rate,
								mappedTaxName,
								isTaxNameSubstitutionValueFound);

							//collect item ids that are already added in taxable amount for specific taxname
							List<string> itemIds = refundItemsWithTaxes.Select(x => x.GetNumericId()).ToList();
							itemIds.AddRange(shippingRefundItemsWithTax.ShippingLinesWithTaxes?.Select(x => x.GetNumericId()) ?? []);

							if (inserted == null)
							{
								if (string.IsNullOrWhiteSpace(mappedTaxName))
									throw new PXException(BCObjectsMessages.TaxNameDoesntExist);

								newCROrder.TaxDetails.Add(new TaxDetail()
								{
									TaxID = mappedTaxName.ValueField(),
									TaxAmount = (taxAmount ?? decimal.Zero).ValueField(),
									TaxRate = (tax.Rate * 100).ValueField(),
									TaxableAmount = (taxable).ValueField()
								});

								taxableAmountProcessedIds[mappedTaxName] = itemIds;
							}
							else
							{
								if (inserted.TaxAmount is not null)
								{
									inserted.TaxAmount.Value += taxAmount;
									if (!itemIds.All(item => taxableAmountProcessedIds[mappedTaxName].Contains(item)))// if item amount not added to taxable then add
									{
										inserted.TaxableAmount.Value += taxable;
										taxableAmountProcessedIds[mappedTaxName].AddRange(itemIds);
									}
								}
							}
						}
					}
				}
			}

			if (newCROrder.TaxDetails?.Count > 0)
			{
				newCROrder.FinancialSettings.OverrideTaxZone = existing.Local.FinancialSettings.OverrideTaxZone;
				newCROrder.FinancialSettings.CustomerTaxZone = existing.Local.FinancialSettings.CustomerTaxZone;
			}
			//Calculate tax mode
			newCROrder.TaxCalcMode = existing.Local.TaxCalcMode;

			string[] tooLongTaxIDs = ((newCROrder.TaxDetails ?? []).Select(x => x.TaxID?.Value).Where(x => (x?.Length ?? 0) > PX.Objects.TX.Tax.taxID.Length).ToArray());
			if (tooLongTaxIDs != null && tooLongTaxIDs.Length > 0)
			{
				throw new PXException(BCObjectsMessages.CannotFindSaveTaxIDs, string.Join(BCConstants.Comma, tooLongTaxIDs), PX.Objects.TX.Tax.taxID.Length);
			}
		}

		/// <summary>
		/// Determines whether the specified tax line exists in the given list of order tax lines.
		/// </summary>
		/// <param name="orderTaxLines">A list of <see cref="OrderTaxLineGQL"/> objects representing the order's tax lines.</param>
		/// <param name="tax">The <see cref="OrderTaxLineGQL"/> object to search for in the list.</param>
		/// <returns>
		/// <c>true</c> if the specified tax line exists in the list; otherwise, <c>false</c>.
		/// </returns>
		protected virtual bool ContainsMatchingTaxLine(List<OrderTaxLineGQL> orderTaxLines, OrderTaxLineGQL tax)
		{
			foreach (OrderTaxLineGQL taxLine in orderTaxLines ?? [])
			{
				if (taxLine.Title == tax.Title && taxLine.Rate == tax.Rate && taxLine.PriceSet.MoneyToUse.Amount > decimal.Zero)
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Determines whether an entity matches the specified <paramref name="referenceValue"/> by Inventory ID.
		/// </summary>
		/// <param name="salesOrderDetail">The item to be evaluated.</param>
		/// <param name="referenceValue"> The string representing either reference value to validate. </param>
		/// <returns><c>true</c> if a match is found; otherwise, <c>false</c>.</returns>
		/// <exception cref="PXArgumentException">Thrown when <paramref name="salesOrderDetail"/> is null.</exception>
		protected virtual bool IsDetailMatchedByID(SalesOrderDetail salesOrderDetail, string referenceValue)
		{
			if (salesOrderDetail is null) throw new PXArgumentException(nameof(salesOrderDetail));

			return string.Equals(referenceValue, salesOrderDetail.InventoryID?.Value, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Determines whether an entity matches the specified <paramref name="referenceValue"/> by cross-reference value.
		/// </summary>
		/// <param name="salesOrderDetail">The item to be evaluated.</param>
		/// <param name="referenceValue"> The string representing either reference value to validate. </param>
		/// <returns><c>true</c> if a match is found; otherwise, <c>false</c>.</returns>
		/// <exception cref="PXArgumentException">Thrown when <paramref name="salesOrderDetail"/> is null.</exception>
		protected virtual bool IsDetailMatchedByCrossReference(SalesOrderDetail salesOrderDetail, string referenceValue)
		{
			if (salesOrderDetail is null) throw new PXArgumentException(nameof(salesOrderDetail));

			return string.Equals(referenceValue, salesOrderDetail.AlternateID?.Value, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Add the exchange items to the RC order
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="presentCROrder">The <see cref="SalesOrder"/> representing existing refund order in ERP.</param>
		/// <param name="reverseQty">The reverse qty</param>
		public virtual void AddExchangeItems(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing, SalesOrder presentCROrder, decimal reverseQty)
		{
			//Exchange only uses in POS order.
			if (!IsPOSOrder(bucket.Order.Extern)) return;

			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			var exchangeAdditions = bucket.Order.Extern.ExchangeV2sList?.Where(x => x?.Refunds?.Any(r => r.GetNumericId() == data.GetNumericId()) == true)?.Select(eo => eo?.Additions).ToList();
			if (exchangeAdditions.IsNullOrEmpty()) return;

			foreach (var item in exchangeAdditions?.SelectMany(x => x.LineItems)?.ToList() ?? [])
			{
				var orderLineItem = bucket.Order.Extern.LineItemsList.FirstOrDefault(x => x.GetNumericId() == item.LineItem?.GetNumericId());
				if (orderLineItem == null) continue;

				SearchInventoryItemOption searchInventoryItemOption = new()
				{
					ExternProductId = orderLineItem.ProductId,
					ExternVariantId = orderLineItem.VariantId,
					ExternSku = orderLineItem.Sku,
					ExternName = orderLineItem.Name,
					IsGiftCard = orderLineItem.IsGiftCard
				};
				SearchInventoryItemResult inventoryItemResult = Helper.GetInventoryCDByExternID(searchInventoryItemOption);

				(string WarehouseCD, string LocationCD) mappedWarehouseLocation = GetWarehouseLocationMappingForImport(orderLineItem.LocationId.ConvertGidToId());
				SalesOrderDetail detail = new()
				{
					Branch = existing.Local.FinancialSettings.Branch,
					InventoryID = inventoryItemResult.InventoryCD.ValueField(),
					OrderQty = ((-(decimal)item.Quantity) * reverseQty).ValueField(),
					UOM = inventoryItemResult.UOM.ValueField(),
					UnitPrice = orderLineItem.OriginalUnitPriceSet.MoneyToUse.Amount.ValueField(),
					ManualPrice = true.ValueField(),
					ReasonCode = bindingExt.ReasonCode?.ValueField(),
					ExternalRef = orderLineItem.GetNumericId().ValueField(),
					AlternateID = inventoryItemResult.AlternateID?.ValueField(),
					WarehouseID = mappedWarehouseLocation.WarehouseCD?.ValueField(),
					Location = mappedWarehouseLocation.LocationCD?.ValueField(),
				};

				DetailInfo matchedDetail = existing?.Details?.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine
																					&& orderLineItem.GetNumericId() == d.ExternID.KeySplit(1)
																					&& data.GetNumericId() == d.ExternID.KeySplit(0));
				if (matchedDetail != null)
				{
					detail.Id = matchedDetail.LocalID; //Search by Details
				}
				else if (presentCROrder?.Details.CheckedAny() == true) //Serach by Existing line
				{
					SalesOrderDetail matchedLine = presentCROrder.Details.FirstOrDefault(x => x.ExternalRef?.Value != null && x.ExternalRef?.Value == orderLineItem.GetNumericId());
					if (matchedLine != null) detail.Id = matchedLine.Id;
				}

				if (orderLineItem.DiscountAllocations.CheckedAny())
				{
					decimal itemDiscount = orderLineItem.DiscountAllocations.Sum(x => x.AllocatedAmountSet.MoneyToUse.Amount) ?? decimal.Zero;
                    //Discount should have the same symbol (+/-) as the quantity.
                    detail.DiscountAmount = (-itemDiscount * reverseQty).ValueField();
				}

				newCROrder.Details.Add(detail);
			}
		}

		private string GetSkuFromExistingOrder(SalesOrder existingSalesOrder, string lineItemId)
		{
			if (existingSalesOrder is null
				|| existingSalesOrder.Details.IsNullOrEmpty()
				|| lineItemId.IsNullOrEmpty())
				return string.Empty;

			SalesOrderDetail salesOrderDetail = existingSalesOrder.Details.FirstOrDefault(salesOrderDetail =>
				salesOrderDetail.ExternalRef != null
				&& string.Equals(salesOrderDetail.ExternalRef.Value, lineItemId.ToString()));

			return salesOrderDetail?.InventoryID.Value;
		}
		
		/// <summary>
		/// Add the refund items to the RC order
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="presentCROrder">The <see cref="SalesOrder"/> representing existing refund order in ERP.</param>
		/// <param name="reverseQty">The reverse qty</param>
		/// <param name="rcOrderPerItem">The dictionary for calculating the refund item quantity</param>
		public virtual decimal? AddSOLine(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing, SalesOrder presentCROrder,
											decimal reverseQty, ref Dictionary<string, Tuple<int, int, int>> rcOrderPerItem)

		{
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			decimal? totalDiscount = decimal.Zero;
			List<SOShipLine> shipLines = Helper.FetchOrderShippingLines(existing.Local?.OrderType?.Value, existing.Local?.OrderNbr?.Value);
			List<ARTran> relatedInvoicesEntries = Helper.FetchRelatedOrderInvoicesEntries(existing.Local?.OrderType?.Value, existing.Local?.OrderNbr?.Value);
			bool isPOSExchangeOrder = IsPOSExchangeOrder(bucket.Refunds.Extern);

			foreach (var item in data.RefundLineItemsList)
			{
				//Only add items with no_restock/return type to the CR order if order status is not Completed, the cancel items can modify in order directly in this case
				if (item.RestockType == OrderRefundRestockTypeGQL.Cancel && existing.Local.Status.Value.IsNotIn(PX.Objects.SO.Messages.Completed, PX.Objects.SO.Messages.Invoiced))
					continue;

				item.LineItem.Sku = string.IsNullOrWhiteSpace(item.LineItem.Sku)
					? GetSkuFromExistingOrder(existing.Local, item.LineItemId)
					: item.LineItem.Sku;
				SearchInventoryItemOption searchInventoryItemOption = new()
				{
					ExternProductId = item.LineItem.ProductId,
					ExternVariantId = item.LineItem.VariantId,
					ExternSku = item.LineItem.Sku,
					ExternName = item.LineItem.Name,
					IsGiftCard = item.LineItem.IsGiftCard
				};
				SearchInventoryItemResult inventoryItemResult = Helper.GetInventoryCDByExternID(searchInventoryItemOption);

				SalesOrderDetail detail = new()
				{
					Branch = existing.Local.FinancialSettings.Branch,
					InventoryID = inventoryItemResult.InventoryCD.ValueField(),
					OrderQty = ((decimal)item.Quantity * reverseQty).ValueField(),
					UOM = inventoryItemResult.UOM.ValueField(),
					UnitPrice = FindMatchingOriginalUnitPriceSetByLineItemID(
						bucket.Order.Extern.LineItemsList, item.LineItem.GetNumericId()).ValueField(),
					ManualPrice = true.ValueField(),
					ReasonCode = bindingExt.ReasonCode?.ValueField(),
					ExternalRef = item.GetNumericId().ValueField(),
					AlternateID = inventoryItemResult.AlternateID?.ValueField(),
					//get warehouse from original SO Line
					WarehouseID = existing.Local.Details.FirstOrDefault(x => x.ExternalRef.Value == item.LineItem.GetNumericId())?.WarehouseID
				};

				var shipline = shipLines?.FirstOrDefault(x => x.OrigLineNbr == existing.Local.Details.FirstOrDefault(y => y.NoteID.Value == bucket.Order.Details.FirstOrDefault(
								z => z.EntityType == BCEntitiesAttribute.OrderLine && z.ExternID == item.LineItem.GetNumericId())?.LocalID)?.LineNbr?.Value);
				if (shipline == null)
				{
					PX.Objects.IN.InventoryItem inventory = PXSelectReadonly<PX.Objects.IN.InventoryItem,
						Where<PX.Objects.IN.InventoryItem.inventoryCD, Equal<Required<PX.Objects.IN.InventoryItem.inventoryCD>>>>.Select(this, inventoryItemResult.InventoryCD);
					shipline = shipLines?.FirstOrDefault(x => x.InventoryID == inventory.InventoryID);
				}
				if (shipline != null)
				{
					//should match the Lot serial Nbr and/or Location in original order
					detail.LotSerialNbr = shipline?.LotSerialNbr.ValueField();
					detail.Location = PX.Objects.IN.INLocation.PK.Find(this, shipline?.LocationID)?.LocationCD?.Trim().ValueField();
				}

				DetailInfo matchedDetail = existing?.Details?.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine && item.GetNumericId() == d.ExternID.KeySplit(1) && data.GetNumericId() == d.ExternID.KeySplit(0));
				if (matchedDetail != null)
				{
					detail.Id = matchedDetail.LocalID; //Search by Details
				}
				else if (presentCROrder?.Details.CheckedAny() == true) //Serach by Existing line
				{
					SalesOrderDetail matchedLine = presentCROrder.Details.FirstOrDefault(x =>
						(x.ExternalRef?.Value != null && x.ExternalRef?.Value == item.GetNumericId())
						|| (x.InventoryID?.Value == detail.InventoryID?.Value && (detail.UOM == null || detail.UOM.Value == x.UOM?.Value)));
					if (matchedLine != null) detail.Id = matchedLine.Id;
				}

				var allowedRefundItemQty = GetAllowedRefundItemQty(bucket, item, ref rcOrderPerItem);

				if (allowedRefundItemQty == 0 && shipline != null && existing.Local.Status?.Value == PX.Objects.SO.Messages.Completed)//If item is shipped in ERP and not in Shopify
					detail.OrderQty = ((decimal)item.Quantity * reverseQty).ValueField();
				else if (allowedRefundItemQty == 0) //if item is not shipped locally and externally
					continue;

				detail.OrderQty = ((decimal)allowedRefundItemQty * reverseQty).ValueField();
				
				if (item.LineItem.DiscountAllocations.CheckedAny())
				{
					//Discount should have the same symbol (+/-) as the quantity.
					decimal itemDiscount = CalculateRefundItemDiscount(item) * reverseQty;
					totalDiscount += itemDiscount;

					detail.DiscountAmount = bindingExt?.PostDiscounts == BCPostDiscountAttribute.LineDiscount
						? itemDiscount.ValueField()
						: decimal.Zero.ValueField();
				}

				if (relatedInvoicesEntries.Any() && ShouldAddAsInvoice(inventoryItemResult.InventoryID.Value, relatedInvoicesEntries, isPOSExchangeOrder, existing.Local))
				{
					ValidateRelatedInvoicesDetails(existing.Local, relatedInvoicesEntries);

					List<SalesOrderDetail> detailsToAdd = (reverseQty < decimal.Zero)
						? ConvertReverseRefundDetailAsInvoiceType(relatedInvoicesEntries, detail, inventoryItemResult.InventoryID, existing.Local)
						: ConvertRefundDetailAsInvoiceType(relatedInvoicesEntries, detail, inventoryItemResult.InventoryID, existing.Local);

					decimal remainderDetailQuantity = detailsToAdd.Sum(x => x.OrderQty?.Value ?? decimal.Zero) - detail.OrderQty?.Value ?? decimal.Zero;
					if (remainderDetailQuantity != decimal.Zero)
					{
						SalesOrderDetail salesOrderDetailRemainder = SalesOrderDetail.CreateCopyFrom(detail);
						salesOrderDetailRemainder.OrderQty = remainderDetailQuantity.ValueField();
						detailsToAdd.Add(salesOrderDetailRemainder);
					}

					newCROrder.Details.AddRange(detailsToAdd);
				}
				else
					newCROrder.Details.Add(detail);
			}

			return totalDiscount;
		}

		/// <summary>
		/// Finds the matching line item by its ID in the provided list of line items.
		/// </summary>
		/// <param name="lineItemsToSearch">The list of line items to search through.</param>
		/// <param name="idToFind">The ID of the line item to find.</param>
		/// <returns>
		/// The original unit price of the matching line item if found; otherwise, <c>null</c>.
		/// </returns>
		protected static decimal? FindMatchingOriginalUnitPriceSetByLineItemID(List<OrderLineItemGQL> lineItemsToSearch, string idToFind)
		{
			foreach (OrderLineItemGQL orderLineItem in lineItemsToSearch ?? [])
			{
				if (orderLineItem.GetNumericId().Equals(idToFind))
					return orderLineItem.OriginalUnitPriceSet.MoneyToUse.Amount;
			}

			return null;
		}

		/// <summary>
		/// Evaluates if the <paramref name="detailInventoryID"/> should be added to refund order as invoice type.
		/// </summary>
		/// <param name="detailInventoryID"></param>
		/// <param name="invoiceEntries"></param>
		/// <param name="isPOSExchangeOrder"></param>
		/// <param name="originalSalesOrder"></param>
		/// <returns>True if the item should be added as Invoice. Otherwise False.</returns>
		public virtual bool ShouldAddAsInvoice(int detailInventoryID, List<ARTran> invoiceEntries, bool isPOSExchangeOrder, SalesOrder originalSalesOrder)
		{
			return isPOSExchangeOrder || invoiceEntries?.Any(invoiceLine =>
				invoiceLine.SOOrderNbr == originalSalesOrder.OrderNbr.Value
				&& invoiceLine.SOOrderType == originalSalesOrder.OrderType.Value
				&& invoiceLine.InventoryID == detailInventoryID) == true;
		}

		/// <summary>
		/// Add the adjustment items to the RC order
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="presentCROrder">The <see cref="SalesOrder"/> representing existing refund order in ERP.</param>
		/// <param name="reverseQty">The reverse qty</param>
		public virtual void AddOrderAdjustments(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing, SalesOrder presentCROrder, decimal reverseQty)
		{
			decimal totalOrderRefundAmout = decimal.Zero;
			//Skip order adjustment, the Order Adjustment value should be applied directly to the Original Sales Order if order is not completed or cancelled.
			//If order adjustment comes from the fulfilled items only, should import these adjustment in customer refund payment
			if (existing.Local.Status.Value.IsIn(PX.Objects.SO.Messages.Completed, PX.Objects.SO.Messages.Cancelled, PX.Objects.SO.Messages.Invoiced) ||
				(data.RefundLineItemsList != null && data.RefundLineItemsList.All(x => x.RestockType != OrderRefundRestockTypeGQL.Cancel)))
			{
				totalOrderRefundAmout = data.OrderAdjustmentsList?
					.Sum(orderAdjustment => orderAdjustment.AmountSet.MoneyToUse.Amount) ?? decimal.Zero;
				
				//if there are mulitple order adjustments and some of them adjusted after order completed in AC, we should reduce the order adjustment that already applied to order itself.
				if (TryFindRefundItemInSalesOrder(data, existing, out SalesOrderDetail refundLineItem))
				{
					totalOrderRefundAmout -= refundLineItem.ExtendedPrice.Value ?? decimal.Zero;
				}
			}

			//Add orderAdjustments
			//If there is no Transactions in the refund, we should ignore the order adjustments
			if (totalOrderRefundAmout != decimal.Zero && data.TransactionsList.CheckedAny())
			{
				//When Order Adjustments are imported into RC order in ERP, then the symbol (+, -) from Shopify API should be opposite with RC Order Line in ERP.
				SalesOrderDetail detail = InsertRefundAmountItem(-totalOrderRefundAmout, existing.Local.FinancialSettings.Branch);
				detail.ExternalRef = data.GetNumericId().ValueField();

				if (presentCROrder?.Details != null)
					presentCROrder.Details.FirstOrDefault(x => string.Equals(x.ExternalRef.Value, data.GetNumericId()) && string.Equals(x.InventoryID.Value, detail.InventoryID.Value, StringComparison.OrdinalIgnoreCase))
						.With(e => detail.Id = e.Id);

				detail.OrderQty = (detail.OrderQty.Value * reverseQty).ValueField();
				newCROrder.Details.Add(detail);
			}
		}

		/// <summary>
		/// Attempts to find a refund line item in the existing sales order details that matches the current refund and refund inventory item.
		/// </summary>
		/// <param name="refundData">The external refund data to match against.</param>
		/// <param name="existing">The mapped refund entity containing local sales order details.</param>
		/// <param name="foundRefundLineItem">
		/// When this method returns, contains the matching <see cref="SalesOrderDetail"/> if found; otherwise, <c>null</c>.
		/// </param>
		/// <returns>
		/// <c>true</c> if a matching refund line item is found; otherwise, <c>false</c>.
		/// </returns>
		protected virtual bool TryFindRefundItemInSalesOrder(
			OrderRefundGQL refundData, MappedRefunds existing, out SalesOrderDetail foundRefundLineItem)
		{
			if (existing?.Local?.Details.IsNullOrEmpty() == true || RefundItem is null || refundData is null)
			{
				foundRefundLineItem = null;
				return false;
			}

			foundRefundLineItem = existing.Local.Details
				.FirstOrDefault(salesOrderDetail =>
					string.Equals(salesOrderDetail.ExternalRef?.Value, refundData.GetNumericId()) &&
					string.Equals(salesOrderDetail.InventoryID?.Value, RefundItem.InventoryCD?.TrimEnd(), StringComparison.OrdinalIgnoreCase));

			return foundRefundLineItem is not null;
		}

		/// <summary>
		/// Add the discounts to the RC order
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="presentCROrder">The <see cref="SalesOrder"/> representing existing refund order in ERP.</param>
		/// <param name="totalDiscount">The summary discount of all items</param>
		public virtual void MapDiscounts(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing, SalesOrder presentCROrder, decimal? totalDiscount)
		{
			if (GetBindingExt<BCBindingExt>()?.PostDiscounts == BCPostDiscountAttribute.DocumentDiscount && totalDiscount > 0)
			{
				newCROrder.DisableAutomaticDiscountUpdate = true.ValueField();
				newCROrder.DiscountDetails = [];

				SalesOrdersDiscountDetails discountDetail = new()
				{
					Type = PX.Objects.Common.Discount.DiscountType.ExternalDocument.ValueField(),
					DiscountAmount = totalDiscount.ValueField(),
					Description = ShopifyMessages.RefundDiscount.ValueField(),
					ExternalDiscountCode = ShopifyMessages.RefundDiscount.ValueField()
				};
				newCROrder.DiscountDetails.Add(discountDetail);

				if (presentCROrder != null)
				{
					presentCROrder.DiscountDetails?.ForEach(e => newCROrder.DiscountDetails?.FirstOrDefault(n => n.ExternalDiscountCode.Value == e.ExternalDiscountCode.Value).With(n => n.Id = e.Id));
					newCROrder.DiscountDetails?.AddRange(presentCROrder.DiscountDetails == null ? []
						: presentCROrder.DiscountDetails.Where(e => newCROrder.DiscountDetails == null
																	|| !newCROrder.DiscountDetails.Any(n => e.Id == n.Id)).
														Select(n => new SalesOrdersDiscountDetails() { Id = n.Id, Delete = true }));
				}
			}
		}

		/// <summary>
		/// Add the refund payment to the RC order, it will be created with the same order API
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="newCROrder">The <see cref="SalesOrder"/> representing the new refund order.</param>
		/// <param name="data">The <see cref="OrderRefundGQL"/> containing the external order refund data.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		/// <param name="needRelease">Indicate whether release the refund payment in the same process</param>
		public virtual void CreateCRPaymentWithOrder(SPRefundsBucket bucket, SalesOrder newCROrder, OrderRefundGQL data, MappedRefunds existing, bool needRelease = false)
		{
			SalesOrder origOrder = bucket.Refunds.Local;
			newCROrder.Payments = [];
			var payments = origOrder.Payment?.Where(x => x.CreateWithRC == true && x.TransactionID.KeySplit(0) == data.GetNumericId())?.ToList();

			//if any restock type is NoRestock, if item has reduced in original SO, the RC order may not equal to transaction amount, should create Payment separately and apply to both RC order and Payment.
			bool allowCRPaymentWithOrder = payments.CheckedAny()
				&& ((data.RefundLineItemsList.CheckedAny() && data.RefundLineItemsList.Any(x => x.RestockType == OrderRefundRestockTypeGQL.NoRestock) == false)
					|| (data.RefundLineItemsList.IsNullOrEmpty() && data.RefundShippingLinesList.CheckedAny())
					|| existing?.Local?.Status?.Value == PX.Objects.SO.Messages.Completed || existing.Local.Status?.Value != PX.Objects.SO.Messages.Invoiced);
			if (!allowCRPaymentWithOrder)
				return;

			foreach (var transaction in payments)
			{
				SalesOrderPayment payment = new()
				{
					DocType = PX.Objects.AR.Messages.Refund.ValueField(),
					ExternalRef = transaction.ExternalRef,
					PaymentRef = transaction.PaymentRef,
					ApplicationDate = transaction.ApplicationDate,
					Description = transaction.Description,
					PaymentAmount = transaction.PaymentAmount,
					Hold = transaction.Hold ?? false.ValueField(),
					Refund = false.ValueField(),
					ValidateCCRefundOrigTransaction = false.ValueField(),
					AppliedToOrder = transaction.PaymentAmount,
					OrigTransactionNbr = transaction.OrigTransaction,
					ProcessingCenterID = transaction.ProcessingCenterID,
					Currency = transaction.CurrencyID,
					CashAccount = transaction.CashAccount,
					PaymentMethod = transaction.PaymentMethod,
					NoteID = transaction.NoteID,
					NeedRelease = needRelease,
					ReciprocalRate = transaction.ReciprocalRate?.Value,
				};

				if (transaction.CreditCardTransactionInfo.CheckedAny())
				{
					payment.CreditCardTransactionInfo = [];
					foreach (var detail in transaction.CreditCardTransactionInfo)
					{
						SalesOrderCreditCardTransactionDetail creditCardDetail = new()
						{
							TranNbr = detail.TranNbr,
							TranDate = detail.TranDate,
							TranType = detail.TranType,
							ExtProfileId = detail.ExtProfileId
						};
						payment.CreditCardTransactionInfo.Add(creditCardDetail);
					}
				}
				newCROrder.Payments.Add(payment);
				origOrder.Payment.Remove(transaction);
			}
		}

		/// <summary>
		/// Check the refund item quantity and ensure the quantity is correct
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="item">The <see cref="OrderRefundLineItemGQL"/> representing the refund item added to the RC order.</param>
		/// <param name="rcOrderPerItem">The dictionary for calculating the refund item quantity</param>
		public virtual int GetAllowedRefundItemQty(SPRefundsBucket bucket, OrderRefundLineItemGQL item, ref Dictionary<string, Tuple<int, int, int>> rcOrderPerItem)
		{
			//if item is not imported and refund type is NoRestock, should check the item is from Unfulfilled item or fulfilled item
			//if it's from unfulfilled item, should modify original SO instead of creating RC order, we should not allow to create refund item with its Qty
			//if it's from fulfilled item, should create refund item with its Qty
			int allowedQty = 0;
			//If data existed, calculate how many item should be created in RC based on current data.
			if (rcOrderPerItem.TryGetValue(item.LineItem.GetNumericId(), out Tuple<int, int, int> rcData) && rcData != null)
			{
				var totalRCExceptReturn = rcData.Item1;
				var createdRC = rcData.Item2;
				var returnRC = rcData.Item3;

				if (item.RestockType == OrderRefundRestockTypeGQL.Return)
				{
					allowedQty = item.Quantity;
				}
				else if (createdRC >= totalRCExceptReturn)
				{
					allowedQty = 0;
				}
				else
				{
					allowedQty = (item.Quantity + createdRC) > totalRCExceptReturn ? (totalRCExceptReturn - createdRC) : item.Quantity;
				}
				//Update data
				rcOrderPerItem[item.LineItem.GetNumericId()] = new Tuple<int, int, int>(totalRCExceptReturn, (createdRC + (item.RestockType == OrderRefundRestockTypeGQL.Return ? 0 : allowedQty)), returnRC);
			}
			else
			{
				IEnumerable<OrderRefundLineItemGQL> refundItems = bucket.Refunds.Extern.Refunds?
					.SelectMany(x => x.RefundLineItemsList)?
					.Where(r => r.LineItem.GetNumericId() == item.LineItem.GetNumericId());
				//Get the total Cancel type quantity for current item
				int totalCancelledRefundItems = refundItems?.Where(x => x?.RestockType != null && x.RestockType == OrderRefundRestockTypeGQL.Cancel)?.Sum(x => x.Quantity) ?? 0;
				//Get the total No restock type quantity for current item
				int totalNoRestockRefundItems = refundItems?.Where(x => x?.RestockType != null && x.RestockType == OrderRefundRestockTypeGQL.NoRestock)?.Sum(x => x.Quantity) ?? 0;
				//Get the total return type quantity for current item
				int totalReturnRefundItems = refundItems?.Where(x => x?.RestockType != null && x.RestockType == OrderRefundRestockTypeGQL.Return)?.Sum(x => x.Quantity) ?? 0;
				//Get the total fulfilled item quantity from Shopify side
				int totalFulfilledItems = bucket.Refunds.Extern.LineItemsList.Where(x => x.Id == item.LineItem.Id).Sum(x => x.Quantity - x.UnfulfilledQuantity);
				//If FulfillableQty + total refund items + totalFulfilledItems equals to original total item qty, that means all refund items are from unfulfilled item, we should not create RC order
				//If FulfillableQty + total refund items + totalFulfilledItems greater than original total item qty, that means refund items are from both unfulfilled and fulfilled items, we should use the discrepancies to create RC order 
				int totalRCExceptReturn = item.LineItem.UnfulfilledQuantity + totalCancelledRefundItems + totalNoRestockRefundItems + totalFulfilledItems - item.LineItem.Quantity;

				//return type should be always created RC order item
				if (item.RestockType == OrderRefundRestockTypeGQL.Return)
					allowedQty = item.Quantity;
				else
					allowedQty = item.Quantity > totalRCExceptReturn ? totalRCExceptReturn : item.Quantity;

				//Update data
				rcOrderPerItem[item.LineItem.GetNumericId()] = new Tuple<int, int, int>(totalRCExceptReturn, (item.RestockType == OrderRefundRestockTypeGQL.Return ? 0 : allowedQty), totalReturnRefundItems);
			}

			return allowedQty;
		}

		#endregion

		/// <summary>
		/// There are 2 refunds created by POS exchange, one refund with transaction only, it will be used to create the refund payment;
		/// another one with refundItems only, it will be used to create the refund order.
		/// To link the refund payment with the correct associated refund order, when we create the refund payment, we will find the refund with refundItems record,
		/// and use its refund ID instead of the ID of itself to create the relationship
		/// </summary>
		protected virtual string FindAssociatedRefundIdForPOSExchangeTransaction(OrderDataGQL orderData, string currentRefundId, string transactionId)
		{
			if (IsPOSExchangePayment(orderData, transactionId))
			{
				string anotherRefundId = orderData.ExchangeV2sList.Where(x => x.Refunds.Any(r => r.GetNumericId() == currentRefundId))?
																	.SelectMany(x => x.Refunds)
																	.FirstOrDefault(x => x.GetNumericId() != currentRefundId)?.GetNumericId();
				if (anotherRefundId != null
					&& orderData.Refunds.FirstOrDefault(x => string.Equals(x.GetNumericId(), currentRefundId))?.RefundLineItemsList.IsNullOrEmpty() == true
					&& orderData.Refunds.FirstOrDefault(x => string.Equals(x.GetNumericId(), anotherRefundId))?.RefundLineItemsList.CheckedAny() == true)
				{
					return anotherRefundId;
				}
			}

			return currentRefundId;
		}

		/// <summary>
		/// Create the refund payment
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund details.</param>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data.</param>
		public virtual void CreateRefundPayment(SPRefundsBucket bucket, MappedRefunds existing)
		{
			BCBinding binding = GetBinding();
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			ARSetup arSetup = PXSelect<ARSetup>.Select(this);

			SalesOrder impl = bucket.Refunds.Local;
			OrderDataGQL orderData = bucket.Refunds.Extern;
			List<OrderRefundGQL> refunds = orderData.Refunds;
			impl.Payment = new List<Payment>();

			List<PXResult<PX.Objects.AR.ARPayment, BCSyncStatus>> result = PXSelectJoin<PX.Objects.AR.ARPayment,
					InnerJoin<BCSyncStatus, On<PX.Objects.AR.ARPayment.noteID, Equal<BCSyncStatus.localID>>>,
					Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
						And<BCSyncStatus.parentSyncID, Equal<Required<BCSyncStatus.parentSyncID>>
					>>>>>.Select(this, BCEntitiesAttribute.Payment, bucket.Refunds.ParentID).AsEnumerable().
					Cast<PXResult<PX.Objects.AR.ARPayment, BCSyncStatus>>().ToList();

			IEnumerable<(OrderRefundGQL Refund, OrderTransactionGQL TransactionStatus)> refundsWithSuccessfulTransactionsPairs = refunds?
				.SelectMany(refunds => refunds.TransactionsList
					.Where(transaction => transaction?.Status == OrderTransactionStatusGQL.Success),
				(refund, transaction) => (Refund: refund, TransactionStatus: transaction)) ?? [];

			int refundsWithSuccessfulTransactionsPairsCount = refundsWithSuccessfulTransactionsPairs.Select(pair => pair.Refund)?.Distinct().Count() ?? 0;

			//Usually it's Authorized status if no transactions in refund, we will skip it now until we find a solution to solve Authorized payment issue.
			//Without transactions, we cannot know the original payment reference information, we cannot link to a Prepayment.
			foreach ((OrderRefundGQL refund, OrderTransactionGQL transaction) in refundsWithSuccessfulTransactionsPairs)
			{
				//If all transaction have kind refund and receipt action as void then skip
				if (transaction.Kind == OrderTransactionTypeGQL.Refund
					&& Helper.GetReceiptAction(transaction).IsIn(OrderTransactionTypeGQL.Void, OrderTransactionTypeGQL.Void.ToLower()))
					continue;

				var origPayment = orderData.Transactions.FirstOrDefault(x => x.Id == transaction.ParentId);
				Payment refundPayment = new();
				BCPaymentMethods currentPayment = new();
				ARPayment arPayment = new();

				string refundId = FindAssociatedRefundIdForPOSExchangeTransaction(orderData, refund.GetNumericId(), transaction.GetNumericId());
				string branchCurrency = PX.Objects.GL.Branch.PK.Find(this, binding.BranchID).BaseCuryID;
				refundPayment.TransactionID = new object[] { refundId, transaction.GetNumericId() }.KeyCombine();

				var ccrefundTransactions = orderData.Transactions.Where(x => (x.Kind.IsIn(OrderTransactionTypeGQL.Refund, OrderTransactionTypeGQL.Void))
																			&& x.AuthorizationCode != null && x.Status == OrderTransactionStatusGQL.Success);
				if (orderData.FinancialStatus.IsIn(OrderFinancialStatusGQL.Refunded, OrderFinancialStatusGQL.Voided)
					&& (refundsWithSuccessfulTransactionsPairsCount == 1 && ccrefundTransactions?.Count() == 1)
					&& ((existing.Local?.Status?.Value != PX.Objects.SO.Messages.Completed && transaction.Kind != OrderTransactionTypeGQL.Refund)
						|| (existing.Local?.Status?.Value == PX.Objects.SO.Messages.Completed && transaction.Kind == OrderTransactionTypeGQL.Void))
					&& origPayment.AuthorizationCode != null)
				{
					/*call voidCardPayment Action
						* In case fully refunded and open AC order with authorize/Captured(settled/unsettled) CC type payment or
						* In case fully refunded and completed AC order with authorize cctype payment
					*/
					currentPayment = Helper.GetPaymentMethodMapping(transaction.Gateway.ReplaceEmptyString(BCConstants.NoneGateway), transaction.AmountSet.MoneyToUse.CurrencyCode, out String cashAcount, false);
					if (currentPayment?.ProcessRefunds != true)
					{
						Logger.LogCommerceWarning(BCLogScopeFactory.ForSyncRecord(Operation, bucket.Refunds.SyncID),
							LogMessages.LogRefundPaymentSkipped, orderData.GetNumericId(), refund.GetNumericId(), transaction.GetNumericId(), transaction.Gateway.ReplaceEmptyString(BCConstants.NoneGateway));
						continue; // void payment if only ProcessRefunds is checked
					}

					var parentID = ((origPayment.Kind == OrderTransactionTypeGQL.Capture && origPayment.ParentId != null) ? origPayment.ParentId : transaction.ParentId).ConvertGidToId();// to handle seperate capture transaction
					arPayment = result.FirstOrDefault(x => x.GetItem<BCSyncStatus>()?.ExternID.KeySplit(1) == parentID)?.GetItem<ARPayment>();
					if (Helper.GetPaymentReciprocalRate(transaction, orderData.Transactions, branchCurrency) is decimal rate && rate != decimal.One)
					{
						refundPayment.ReciprocalRate = rate.ValueField();
						Logger.LogCommerceInfo(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Refunds), LogMessages.LogExchangePaymentRateOverride,
							transaction.AmountSet.MoneyToUse.CurrencyCode, branchCurrency, rate, binding.BindingName, bucket.Order.ExternID, transaction.GetNumericId());
					}

					if (transaction.Kind == OrderTransactionTypeGQL.Refund)
					{
						if (arPayment == null) throw new PXException(BCMessages.OriginalPaymentNotImported, parentID, orderData.GetNumericId());
						if (arPayment?.Released != true) throw new PXException(BCMessages.OriginalPaymentNotReleased, parentID, orderData.GetNumericId());

						if (existing != null)
						{
							PopulateNoteID(existing, refundPayment, ARPaymentType.VoidPayment, arPayment.RefNbr);
							if (refundPayment.NoteID != null)
							{
								refundPayment.NeedRelease = currentPayment?.ReleasePayments ?? false;
								impl.Payment.Add(refundPayment);
								continue;
							}
						}
					}
					else
					{
						if (arPayment == null) throw new PXException(BCMessages.OriginalPaymentNotImported, parentID, orderData.GetNumericId());
						if (arPayment.IsCCCaptured == true) throw new PXException(BCMessages.OriginalPaymentStatusMismatch, parentID, orderData.GetNumericId());

						if (arPayment.Voided == true)
						{
							refundPayment.NoteID = arPayment.NoteID.ValueField();
							impl.Payment.Add(refundPayment);
							continue;
						}

					}
					refundPayment.Type = ARDocType.GetDisplayName(arPayment?.DocType ?? ARDocType.Prepayment).ValueField();
					refundPayment.ReferenceNbr = arPayment.RefNbr.ValueField();

					// if that is not CC payment we should not do CC Void.
					// ProcessingCenterID is used in the SaveBucketImport to identify if it is CC Void or Normal Void
					if (arPayment.ProcessingCenterID != null && arPayment.IsCCPayment == true)
					{
						refundPayment.ProcessingCenterID = arPayment.ProcessingCenterID?.ValueField();
					}

					refundPayment.VoidCardParameters = new VoidCardPayment()
					{
						TranType = (ccrefundTransactions.FirstOrDefault()?.Kind == OrderTransactionTypeGQL.Void ? CCTranTypeCode.VoidTran : CCTranTypeCode.Unknown).ValueField(),
						TranNbr = Helper.ParseTransactionNumber(
									ccrefundTransactions.FirstOrDefault()?.Kind == OrderTransactionTypeGQL.Void ? origPayment : ccrefundTransactions.FirstOrDefault(),
									out bool isCreditCardTran).ValueField(),
					};

					refundPayment.NeedRelease = currentPayment?.ReleasePayments ?? false;
				}
				else// create CR payment
				{
					OrderTransactionGQL orderTransactionGQL = orderData.Transactions.FirstOrDefault(orderTransaction =>
						orderTransaction.GetNumericId() == transaction.GetNumericId());

					string operationCurrency = Helper.GetCurrencyCodeToBeUsed(
						orderTransactionGQL, bucket.Order.Local, GetBindingExt<BCBindingExt>().UseExternalCurrencyForOrderImport ?? false);
					Helper.SetMoneyToUsePropertiesByCurrency(orderTransactionGQL, operationCurrency);

					if (Helper.GetPaymentReciprocalRate(transaction, orderData.Transactions, branchCurrency) is decimal rate && rate != decimal.One)
					{
						refundPayment.ReciprocalRate = rate.ValueField();
						Logger.LogCommerceInfo(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Refunds), LogMessages.LogExchangePaymentRateOverride,
							transaction.AmountSet.MoneyToUse.CurrencyCode, branchCurrency, rate, binding.BindingName, bucket.Order.ExternID, transaction.GetNumericId());
					}

					bool criteriaForCreatingPaymentWithRC = (existing.Local?.Status?.Value == PX.Objects.SO.Messages.Completed
						&& !(existing.Local.ExternalRefundRef?.Value != null && (existing.Local.ExternalRefundRef.Value.Split([';']).Contains(refund.GetNumericId()))))
						|| (refund.RefundLineItemsList.CheckedAny() && refund.RefundLineItemsList.All(r => r.RestockType != OrderRefundRestockTypeGQL.Cancel))
						|| (refund.RefundLineItemsList.IsNullOrEmpty() && refund.RefundShippingLinesList.CheckedAny());
					decimal transactionAmount = orderTransactionGQL.AmountSet.MoneyToUse.Amount ?? decimal.Zero;
					if (criteriaForCreatingPaymentWithRC)// then create Cr payment with RC order 
					{
						refundPayment.CreateWithRC = true;
						refundPayment.PaymentAmount = transactionAmount.ValueField();
					}

					refundPayment.ExternalRef = transaction.GetNumericId().ValueField();
					refundPayment.PaymentRef = Helper.ParseTransactionNumber(transaction, out bool isCreditCardTran).ValueField();
					currentPayment = Helper.GetPaymentMethodMapping(
						transaction.Gateway.ReplaceEmptyString(BCConstants.NoneGateway),
						operationCurrency,
						out String cashAcount, false);
					refundPayment.NeedRelease = currentPayment?.ReleasePayments ?? false;

					//check if existing CR Payment
					if (existing != null)
					{
						PopulateNoteID(existing, refundPayment, ARPaymentType.Refund, refundPayment.ExternalRef.Value);
						if (refundPayment.NoteID != null)
						{
							impl.Payment.Add(refundPayment);
							continue;
						}
					}

					//mapy summary section
					refundPayment.Type = PX.Objects.AR.Messages.Refund.ValueField();
					refundPayment.CustomerID = existing.Local.CustomerID;
					refundPayment.CustomerLocationID = existing.Local.LocationID;

					var date = refund.DateCreatedAt.ToDate(false, PXTimeZoneInfo.FindSystemTimeZoneById(GetBindingExt<BCBindingExt>().OrderTimeZone));
					if (date.HasValue)
						refundPayment.ApplicationDate = (new DateTime(date.Value.Date.Ticks)).ValueField();

					refundPayment.BranchID = existing.Local.FinancialSettings.Branch;
					refundPayment.Description = CreateRefundPaymentDescription(binding.BindingName, orderData?.Name, refund.GetNumericId(), transaction).ValueField();
					refundPayment.PaymentAmount = transactionAmount.ValueField();

					//map paymentmethod
					if (currentPayment?.ProcessRefunds != true)
					{
						Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, bucket.Refunds),
							LogMessages.LogRefundPaymentSkipped, orderData.GetNumericId(), refund.GetNumericId(), transaction.GetNumericId(), transaction.Gateway.ReplaceEmptyString(BCConstants.NoneGateway));
						continue; // create CR payment if only ProcessRefunds is checked
					}
					var parentID = ((origPayment.Kind == OrderTransactionTypeGQL.Capture && origPayment.ParentId != null) ? origPayment.ParentId : transaction.ParentId).ConvertGidToId();// to handle seperate capture transaction
					arPayment = result.FirstOrDefault(x => x.GetItem<BCSyncStatus>().ExternID.KeySplit(1) == parentID);
					if (currentPayment?.ProcessingCenterID != null && isCreditCardTran)
					{
						Helper.AddCreditCardProcessingInfo(currentPayment, refundPayment, transaction.Kind);
						if (arPayment?.IsCCPayment == true)
						{
							refundPayment.OrigTransaction = ExternalTransaction.PK.Find(this, arPayment?.CCActualExternalTransactionID)?.TranNumber.ValueField();
						}
					}

					refundPayment.CashAccount = cashAcount?.Trim()?.ValueField();
					refundPayment.PaymentMethod = currentPayment?.PaymentMethodID?.ValueField();

					//Payment and Refund should depend on AR Pref.
					refundPayment.Hold = (arSetup?.HoldEntry == true).ValueField();

					if (arPayment == null) throw new PXException(BCMessages.OriginalPaymentNotImported, parentID, orderData.GetNumericId());
					if (arPayment?.Released != true) throw new PXException(BCMessages.OriginalPaymentNotReleased, parentID, orderData.GetNumericId());

					ValidateCRPayment(arPayment);

					AddRefundPaymentDetail(bucket, refundPayment, refund, transactionAmount, arPayment);
				}

				impl.Payment.Add(refundPayment);
			}
		}

		/// <summary>
		/// Creates a localized description for a refund payment.
		/// </summary>
		/// <param name="bindingName">The name of the binding associated with the refund payment.</param>
		/// <param name="orderNumber">The order number associated with the refund payment.</param>
		/// <param name="refundID">The unique identifier of the refund.</param>
		/// <param name="transaction">The transaction details associated with the refund.</param>
		/// <returns>A localized string describing the refund payment.</returns>
		protected virtual string CreateRefundPaymentDescription(string bindingName, string orderNumber, string refundID, OrderTransactionGQL transaction)
		{
			string gateway = string.IsNullOrWhiteSpace(transaction.Gateway)
				? BCConstants.NoneGateway
				: transaction.Gateway.CapitalizeFirstAndLowerRest();

			return PXMessages.LocalizeFormat(
				ShopifyMessages.PaymentRefundDescription,
				bindingName,
				orderNumber,
				refundID,
				transaction.Kind.CapitalizeFirstAndLowerRest(),
				transaction.Status.CapitalizeFirstAndLowerRest(),
				gateway.ToLower());
		}

		#region Methods for processing refund Payment details

		/// <summary>
		/// Populates the NoteID field for an existing refund payment.
		/// </summary>
		/// <param name="existing">The <see cref="MappedRefunds"/> representing existing refund data</param>
		/// <param name="refundPayment">The <see cref="Payment"/> object containing refund payment details.</param>
		/// <param name="docType">The document type of refund payment.</param>
		/// <param name="reference">The external transaction Id data.</param>
		public virtual void PopulateNoteID(MappedRefunds existing, Payment refundPayment, string docType, string reference)
		{
			if (existing?.Details.CheckedAny() == true)
			{
				existing.Details.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.Payment && d.ExternID == refundPayment.TransactionID)
								.With(p => refundPayment.NoteID = p.LocalID.ValueField());
			}

			if (refundPayment.NoteID?.Value == null)
			{
				Helper.GetExistingRefundPayment(refundPayment, docType, reference);
			}
		}

		/// <summary>
		/// Validates the customer refund (CR) payment to ensure it meets required conditions.
		/// </summary>
		/// <param name="payment">The <see cref="ARPayment"/> object representing the customer refund payment to validate.</param>
		/// <exception cref="PXException">Thrown if the payment does not meet validation criteria.</exception>
		public virtual void ValidateCRPayment(ARPayment payment)
		{
			//Try to find 2 kinds of documents without released
			//1.Refund Payment that linked to the Original Payment: adjdRefNbr is the RefNbr of payment, adjdDocType is the DocType of payment, adjgDocType is the DocType of refund payment
			//2.Invoice or other documents that linked to the Original Payment: adjgRefNbr is the RefNbr of payment, adjgDocType is the DocType of payment
			foreach (ARAdjust adjust in SelectFrom<ARAdjust>.
				Where<ARAdjust.released.IsEqual<False>
					.And<Brackets<ARAdjust.adjdRefNbr.IsEqual<Data.BQL.@P.AsString>.And<ARAdjust.adjdDocType.IsEqual<@P.AsString>>.And<ARAdjust.adjgDocType.IsEqual<@P.AsString>>>
					.Or<ARAdjust.adjgRefNbr.IsEqual<@P.AsString>.And<ARAdjust.adjgDocType.IsEqual<@P.AsString>>>>>
				.View.Select(this, payment.RefNbr, payment.DocType, ARPaymentType.Refund, payment.RefNbr, payment.DocType))
			{
				if (adjust.AdjdDocType == payment.DocType && adjust.AdjgDocType == ARPaymentType.Refund)
					throw new PXException(BCMessages.UnreleasedCRPayment, payment.RefNbr, adjust.AdjgRefNbr);
				else if (adjust.AdjgDocType == payment.DocType)
					throw new PXException(BCMessages.PaymentAndInvoiceNotReleased, adjust.AdjdRefNbr, payment.RefNbr);
			}
		}

		/// <summary>
		/// Add the details section to the <paramref name="refundPayment"/>.
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> for the operation.</param>
		/// <param name="refundPayment">The Payment to be updated.</param>
		/// <param name="refund">The external refund object.</param>
		/// <param name="transactionAmount">The transaction amount to be used as reference.</param>
		/// <param name="originalPayment">The original Accounts Receivable payment or a payment-like document.</param>
		public virtual void AddRefundPaymentDetail(SPRefundsBucket bucket, Payment refundPayment, OrderRefundGQL refund, decimal transactionAmount, ARPayment originalPayment)
		{
			//If transaction amount is all from fulfilled item, Payment should create with RC order
			//If transaction amount is all from unfulfilled item, Payment should create separately and create PaymentDetail and link to Prepayment
			//If transaction amount is from both fulfilled and unfulfilled items, we should create Payment separately, and use total unfulfilled items amount to create PaymentDetail,
			//and use total fulfilled items amount to create PaymentOrderDetail
			//If there is any order adjustments in the refund, we should check and calculate them as well.
			decimal totalAmountForCancelItems = refund.RefundLineItemsList?
				.Where(r => r.RestockType == OrderRefundRestockTypeGQL.Cancel)?
				.Sum(x => x.SubtotalSet.MoneyToUse.Amount + x.TotalTaxSet.MoneyToUse.Amount) ?? decimal.Zero;
			(decimal shippingRefundAmount, decimal shippingRefundAmountTax) = GetShippingRefundAmounts(refund.RefundShippingLinesList);
			decimal totalOrderAdjustments = refund.OrderAdjustmentsList?.Sum(x => x.AmountSet.MoneyToUse.Amount) ?? decimal.Zero;
			decimal totalActualAmountForCancelItems = totalAmountForCancelItems - totalOrderAdjustments;
			decimal totalShipping = shippingRefundAmount + shippingRefundAmountTax;
			decimal totalAmountForRCorder = transactionAmount - totalActualAmountForCancelItems;
			//If there is any order adjustment or refund item is NoRestock type, it may need to apply the refund Payment to original Prepayment
			//If it's a POS Exchange order, Shopify will create a refund without RefundLineItems but with Transaction record, and another refund with RefundLineItems but without Transaction,
			//in this case, we can only link the Refund payment to the original Payment
			if (originalPayment.Status != ARDocStatus.Closed &&
				(totalActualAmountForCancelItems != decimal.Zero ||
				totalShipping != decimal.Zero ||
				refund.RefundLineItemsList?.Any(x => x?.RestockType == OrderRefundRestockTypeGQL.NoRestock) == true))
			{
				decimal? paymentDetailAmount = totalActualAmountForCancelItems + totalShipping >= transactionAmount
						? transactionAmount
						: totalActualAmountForCancelItems + totalShipping;

				bool isDisableAutomaticTaxCalculation = SOOrderType.PK.Find(this, bucket.Order.Local.OrderType.Value).DisableAutomaticTaxCalculation.Value;

				if (isDisableAutomaticTaxCalculation && paymentDetailAmount > originalPayment.CuryDocBal.Value)
					paymentDetailAmount = originalPayment.CuryDocBal;

				Core.API.PaymentDetail paymentDetail = new()
				{
					AmountPaid = paymentDetailAmount.ValueField(),
					DocType = ARDocType.GetDisplayName(originalPayment?.DocType ?? ARDocType.Prepayment).ValueField(),
					IsPaymentReleased = originalPayment.Released ?? false,
					ReferenceNbr = originalPayment?.RefNbr.ValueField(),
				};
				refundPayment.DocumentsToApply = [paymentDetail];
			}

			if (totalAmountForRCorder != decimal.Zero
				&& (totalShipping != decimal.Zero || refund.RefundLineItemsList.CheckedAny()
				|| !string.Equals(refundPayment.TransactionID.KeySplit(0), refund.GetNumericId())))
			{
				//Should create the RC order first and then apply RC order info here.
				Core.API.PaymentOrderDetail orderDetail = new PaymentOrderDetail();
				orderDetail.AppliedToOrder = totalAmountForRCorder.ValueField();
				refundPayment.OrdersToApply = new List<PaymentOrderDetail>() { orderDetail };
			}
		}

		#endregion

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPRefundsBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
		{
			MappedRefunds obj = bucket.Refunds;
			// create CR payment and release it
			SalesOrder order = obj.Local;

			try
			{
				obj.ClearDetails();

				await SaveRefundOrders(bucket, order);

				//Add Payment after RC order in case Payment need to apply to both Prepayment and RC order
				await SaveRefundPayments(bucket, order);

				UpdateStatus(obj, operation);

				if (order.EditSO)
				{
					bucket.Order.ExternTimeStamp = DateTime.MaxValue;
					EnsureStatus(bucket.Order, SyncDirection.Import, Conditions.Resync);
				}
				else
					bucket.Order = null;
			}
			catch
			{
				throw;
			}
		}

		#region Methods for saving bucket details

		/// <summary>
		/// Asynchronously saves the specified refund orders to the system.
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund-related data.</param>
		/// <param name="order">The <see cref="SalesOrder"/> representing the refund order to be saved.</param>
		public virtual async Task SaveRefundOrders(SPRefundsBucket bucket, SalesOrder order)
		{
			foreach (var refundOrder in order.RefundOrders ?? [])
			{
				var localID = refundOrder.Id;
				SalesOrder impl = null;

				if (refundOrder.Id == null)
				{
					Dictionary<string, decimal> ratesByTransactionID = CreateReciprocalRatesByTransaction(refundOrder.Payments);
					#region Taxes
					//Logging for taxes
					Helper.LogTaxDetails(bucket.Refunds.SyncID, refundOrder);
					#endregion

					impl = cbapi.Put<SalesOrder>(refundOrder, localID);
					localID = impl.Id;

					#region Taxes
					await Helper.ValidateTaxes(bucket.Refunds.SyncID, impl, refundOrder);
					#endregion

					if (impl != null && localID != null)
					{
						UpdateSalesOrderPaymentsReciprocalRate(impl.Payments, ratesByTransactionID);
						UpdateRCPaymentWithRCOrder(bucket, impl, refundOrder, order.Payment);
					}
				}

				if (!bucket.Refunds.Details.Any(x => x.LocalID == localID))
				{
					bucket.Refunds.AddDetail(BCEntitiesAttribute.CustomerRefundOrder, localID, refundOrder.RefundID);
				}

				UpdateSyncDetailsWtihOrderDetails(bucket, impl, refundOrder);

				await UpdateSyncDetailsWithOrderPaymentsAsync(bucket, impl, refundOrder);
			}
		}

		/// <summary>
		/// Updates the refund payment with the associated RC order details.
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund-related data.</param>
		/// <param name="insertedRCOrder">The newly inserted refund order.</param>
		/// <param name="refundOrder">The refund order linked to the refund payment.</param>
		/// <param name="PaymentsList">The list of refund payments associated with the refund order.</param>
		public virtual void UpdateRCPaymentWithRCOrder(SPRefundsBucket bucket, SalesOrder insertedRCOrder, SalesOrder refundOrder, List<Payment> PaymentsList)
		{
			//Check Payments whether need to apply to this RC order
			Payment associatedPayment = PaymentsList?.FirstOrDefault(x => x.TransactionID.KeySplit(0) == refundOrder.RefundID && x.OrdersToApply != null);
			if (associatedPayment?.OrdersToApply.Any() != true) return;

			//Using the RC order info to update PaymentOrderDetail in the Payment
			PaymentOrderDetail orderToApply = associatedPayment.OrdersToApply.First();
			/* In cases where credit card payment is used and the detail from refund order wasn't added as invoice, then the operation is not allowed by ERP, except if we are handling Exchange orders.
			 * In these cases we remove ordersToApply and later it can be linked once invoiced.*/
			bool hasAnyInvoiceAdded = insertedRCOrder.Details?.Any(detail => detail.InvoiceNbr.Value != null) == true;
			bool usesCreditCardPayment = associatedPayment.CreditCardTransactionInfo?.Any() != true;
			bool isAppliedToOrderAllowed = IsPOSExchangeOrder(bucket.Refunds.Extern)
				|| usesCreditCardPayment!
				|| hasAnyInvoiceAdded;

			if (refundOrder.CanHaveRefundPayment == true && isAppliedToOrderAllowed)
			{
				orderToApply.OrderType = insertedRCOrder.OrderType;
				orderToApply.OrderNbr = insertedRCOrder.OrderNbr;
				orderToApply.AppliedToOrder = associatedPayment.PaymentAmount?.Value > Math.Abs(insertedRCOrder.OrderTotal?.Value ?? decimal.Zero)
					? Math.Abs(insertedRCOrder.OrderTotal?.Value ?? decimal.Zero).ValueField()
					: associatedPayment.PaymentAmount;
			}
			else
			{
				//If the order type in the refund order doesn't allow refund payment, we cannot link the refund payment to the refund order
				associatedPayment.OrdersToApply.Remove(orderToApply);
			}

			//In case there is any order adjustments, adjust the amount that link to prepayment
			var documentToApply = associatedPayment.DocumentsToApply?.FirstOrDefault();

			if (documentToApply != null && documentToApply.AmountPaid?.Value != (associatedPayment.PaymentAmount?.Value - orderToApply.AppliedToOrder.Value))
			{
				documentToApply.AmountPaid = (associatedPayment.PaymentAmount?.Value - orderToApply.AppliedToOrder.Value).ValueField();
			}
			else if (documentToApply != null && associatedPayment.PaymentAmount?.Value == orderToApply.AppliedToOrder.Value)
			{
				//If all amount has applied to RC order, we don't need to apply to original Prepayment
				associatedPayment.DocumentsToApply.Remove(documentToApply);
			}
		}

		/// <summary>
		/// Updates synchronization details with refund order details
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund-related data.</param>
		/// <param name="insertedRCOrder">The newly inserted refund order.</param>
		/// <param name="refundOrder">The refund order before inserted into ERP</param>
		public virtual void UpdateSyncDetailsWtihOrderDetails(SPRefundsBucket bucket, SalesOrder insertedRCOrder, SalesOrder refundOrder)
		{
			List<SalesOrderDetail> details = (refundOrder.Id != null ? refundOrder.Details : insertedRCOrder.Details) ?? [];

			foreach (var lineitem in details)
			{
				if (!bucket.Refunds.Details.Any(x => x.LocalID == lineitem.Id))
				{
					if (lineitem.InventoryID.Value.Trim() == RefundItem.InventoryCD.Trim())
						continue;
					else if (lineitem.InventoryID.Value.Trim() == GiftCertificateItem?.Value?.InventoryCD?.Trim() ||
						bucket.Order.Extern.LineItemsList.Any(x => x.GetNumericId() == lineitem.ExternalRef?.Value))
						bucket.Refunds.AddDetail(BCEntitiesAttribute.OrderLine, lineitem.Id, new object[] { refundOrder.RefundID, lineitem.ExternalRef.Value }.KeyCombine());
					else
					{
						var detail = bucket.Refunds.Extern.Refunds.FirstOrDefault(x => x.GetNumericId() == refundOrder.RefundID)
										.RefundLineItemsList.FirstOrDefault(x => !bucket.Refunds.Details.Any(o => x.GetNumericId() == o.ExternID)
							&& Helper.GetInventoryCDByExternID(new SearchInventoryItemOption()
							{
								ExternProductId = x.LineItem.ProductId,
								ExternVariantId = x.LineItem.VariantId,
								ExternSku = x.LineItem.Sku,
								ExternName = x.LineItem.Name,
								IsGiftCard = x.LineItem.IsGiftCard
							}).InventoryCD == lineitem.InventoryID.Value);
						if (detail != null)
							bucket.Refunds.AddDetail(BCEntitiesAttribute.OrderLine, lineitem.Id, new object[] { refundOrder.RefundID, detail.GetNumericId() }.KeyCombine());
						else
							throw new PXException(BCMessages.CannotMapLines);
					}
				}
			}
		}

		/// <summary>
		/// Updates synchronization details with refund payment details
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund-related data.</param>
		/// <param name="insertedRCOrder">The newly inserted refund order.</param>
		/// <param name="refundOrder">The refund order before inserted into ERP</param>
		public virtual async Task UpdateSyncDetailsWithOrderPaymentsAsync(SPRefundsBucket bucket, SalesOrder insertedRCOrder, SalesOrder refundOrder)
		{
			List<SalesOrderPayment> payments = (refundOrder.Id != null ? refundOrder.Payments : insertedRCOrder.Payments) ?? [];

			foreach (var payment in payments)
			{
				if (string.IsNullOrEmpty(payment.ExternalRef?.Value) && !string.IsNullOrEmpty(payment.ReferenceNbr?.Value))
				{
					var arPayment = ARPayment.PK.Find(this, ARPaymentType.Refund, payment.ReferenceNbr.Value);
					payment.ExternalRef = arPayment?.ExternalRef.ValueField();
					payment.NoteID = arPayment?.NoteID.ValueField();
					bool needRelease = (payment.NeedRelease ||
										refundOrder.Payments?.Any(pay => pay.ExternalRef?.Value == payment?.ExternalRef.Value && pay.NeedRelease) == true);

					await ReleasePayment(bucket.Refunds, payment.NoteID?.Value, arPayment.Status, needRelease);
				}
				if (payment.NoteID?.Value != null && !bucket.Refunds.Details.Any(x => x.LocalID == payment.NoteID?.Value))
				{
					bucket.Refunds.AddDetail(BCEntitiesAttribute.Payment, payment.NoteID?.Value, new object[] { refundOrder.RefundID, payment.ExternalRef?.Value }.KeyCombine());
				}
			}
		}

		/// <summary>
		/// Asynchronously saves refund payments associated with the given sales order.
		/// </summary>
		/// <param name="bucket">The <see cref="SPRefundsBucket"/> containing refund-related data.</param>
		/// <param name="order">The refund order contains the refund payment details</param>
		public virtual async Task SaveRefundPayments(SPRefundsBucket bucket, SalesOrder order)
		{
			List<(string paymentDetailRef, bool isReleased, string paymentReferenceResponse)> addedRefNbr = [];
			foreach (var payment in order.Payment ?? [])
			{
				Guid? localId = payment.NoteID?.Value;
				Payment paymentResp = null;

				using (var transaction = new PXTransactionScope())
				{
					if (payment.VoidCardParameters != null)
					{
						paymentResp = !string.IsNullOrEmpty(payment.ProcessingCenterID?.Value)
							? cbapi.InvokeWithReturn<Payment, VoidCardPayment>(payment, action: payment.VoidCardParameters)
							: cbapi.InvokeWithReturn<Payment, VoidPayment>(payment);
						localId = paymentResp.Id;
					}
					else
					{
						foreach (var detail in payment.DocumentsToApply ?? [])
						{
							(string paymentDetailRef, bool isReleased, string paymentReferenceResponse) = addedRefNbr.FirstOrDefault(addedRefNbr =>
								addedRefNbr.paymentDetailRef == detail.ReferenceNbr.Value);
							if (!isReleased && !string.IsNullOrEmpty(paymentDetailRef))
							{
								throw new SetSyncStatusException(BCMessages.UnreleasedCRPayment, paymentDetailRef, paymentReferenceResponse);
							}
						}

						if (payment.NoteID?.Value == null)
						{
							AdjustRefundPaymentDetails(payment, bucket.Order.Local.OrderType.Value);

							paymentResp = cbapi.Put<Payment>(payment);
							localId = paymentResp?.Id;
							foreach (var detail in payment.DocumentsToApply ?? [])
							{
								addedRefNbr.Add((detail.ReferenceNbr.Value, detail.IsPaymentReleased, paymentResp.ReferenceNbr.Value));
							}
						}
					}

					transaction.Complete();
				}

				await ReleasePayment(bucket.Refunds, localId, paymentResp?.Status?.Value, payment.NeedRelease);

				if (!bucket.Refunds.Details.Any(x => x.LocalID == localId))
				{
					bucket.Refunds.AddDetail(BCEntitiesAttribute.Payment, localId, payment.TransactionID);
				}
			}
		}

		/// <summary>
		/// Asynchronously releases a payment.
		/// </summary>
		/// <param name="obj">The mapped refund object containing refund-related data.</param>
		/// <param name="paymentId">The unique identifier of the payment to be released.</param>
		/// <param name="paymentStatus">The current status of the payment.</param>
		/// <param name="needRelease">Indicates whether the payment needs to be released.</param>
		public virtual async Task ReleasePayment(MappedRefunds obj, Guid? paymentId, string paymentStatus, bool needRelease)
		{
			if (needRelease && paymentId != null && (paymentStatus == PX.Objects.AR.Messages.Balanced || paymentStatus == ARDocStatus.Balanced))
			{
				try
				{
					cbapi.Invoke<Payment, ReleasePayment>(null, paymentId.Value);
				}
				catch (Exception ex)
				{
					Logger.LogCommerceError(BCLogScopeFactory.ForMappedEntity(Operation, obj), ex);
				}
			}
		}

		/// <summary>
		/// Adjusts the details of a refund payment based on the specified sales order type.
		/// </summary>
		/// <param name="refundPayment">The refund payment object to be adjusted.</param>
		/// <param name="localSalesOrderType">The type of the local sales order associated with the refund payment.</param>
		public virtual void AdjustRefundPaymentDetails(Payment refundPayment, string localSalesOrderType)
		{
			//if there is refund items in Refund but all of them are used in the original SO, RC order could not be created, there is any records in OrdersToApply but no OrderType and OrderNbr,
			//we should remove it and adjust the amount in DocumentsToApply record as well.
			if (refundPayment.OrdersToApply?.Any(x => x.OrderType?.Value == null && x.OrderNbr?.Value == null) == true)
			{
				refundPayment.OrdersToApply = null;

				//adjust the amount that link to prepayment
				var documentToApply = refundPayment.DocumentsToApply?.FirstOrDefault();

				if (documentToApply != null && documentToApply.AmountPaid?.Value != refundPayment.PaymentAmount?.Value)
				{
					bool isDisableAutomaticTaxCalculation = SOOrderType.PK.Find(this, localSalesOrderType).DisableAutomaticTaxCalculation.Value;

					if (!isDisableAutomaticTaxCalculation || documentToApply.AmountPaid.Value > refundPayment.PaymentAmount.Value)
						documentToApply.AmountPaid = refundPayment.PaymentAmount;
				}
			}
		}
		#endregion

		#endregion
	}
}
