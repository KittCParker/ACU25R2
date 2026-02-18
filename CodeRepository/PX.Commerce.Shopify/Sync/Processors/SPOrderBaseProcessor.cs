using AutoMapper;
using PX.Api.ContractBased.Models;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// Base class for sales order processor in the Shopify connector.
	/// </summary>
	/// <typeparam name="TGraph">The graph type used for processing.</typeparam>
	/// <typeparam name="TEntityBucket">The entity bucket type containing order synchronization data.</typeparam>
	/// <typeparam name="TPrimaryMapped">The primary mapped entity type representing the order.</typeparam>
	public abstract class SPOrderBaseProcessor<TGraph, TEntityBucket, TPrimaryMapped> : OrderProcessorBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{
		/// <summary>
		/// Gets the helper instance for the Shopify processor.
		/// </summary>
		public SPHelper Helper => GetHelper<SPHelper>();

		/// <summary>
		/// Gets or sets the inventory item used for refunds.
		/// </summary>
		protected InventoryItem RefundItem;

		/// <summary>
		/// Gets or sets the lazy-loaded inventory item used for gift certificates.
		/// </summary>
		protected Lazy<InventoryItem> GiftCertificateItem;

		/// <summary>
		/// Processor's order provider.
		/// </summary>
		protected IOrderGQLDataProvider OrderDataGQLProvider;

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IOrderGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IOrderGQLDataProvider> OrderDataGQLProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="SPGraphQLAPIClient"/>.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		/// <inheritdoc/>
		protected override bool UseAutoMapper => true;

		/// <inheritdoc/>
		protected override void AddAutoMapperMappings(IMapperConfigurationExpression config)
		{
			config.AddProfile<OrderProfile>();
		}

		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation);

			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			RefundItem = Helper.GetInventoryItem(bindingExt.RefundAmountItemID, ShopifyMessages.NoRefundItem);
			GiftCertificateItem = new Lazy<InventoryItem>(delegate { return InventoryItem.PK.Find(this, bindingExt.GiftCertificateItemID); }, System.Threading.LazyThreadSafetyMode.ExecutionAndPublication);

			var graphQLClient = ShopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());
			OrderDataGQLProvider = OrderDataGQLProviderFactory(graphQLClient, this.Mapper);
		}

		#region Refunds

		/// <summary>
		/// Create a Sales order detail based on the provided information
		/// </summary>
		/// <param name="amount">The unit price of the item</param>
		/// <param name="branch">The branch</param>
		/// <returns>A new instance of <see cref="SalesOrderDetail"/></returns>
		public virtual SalesOrderDetail InsertRefundAmountItem(decimal amount, StringValue branch)
		{
			decimal quantity = amount < 0m ? -1 : 1;
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			SalesOrderDetail detail = new()
			{
				InventoryID = RefundItem.InventoryCD?.TrimEnd().ValueField(),
				OrderQty = quantity.ValueField(),
				UOM = RefundItem.BaseUnit.ValueField(),
				Branch = branch,
				//Unit price is not allowed to be negative. We take the absolute value and use -1 for quantity instead.
				UnitPrice = Math.Abs(amount).ValueField(),
				ManualPrice = true.ValueField(),
				ReasonCode = bindingExt?.ReasonCode?.ValueField()
			};
			return detail;
		}

		/// <summary>
		/// Calculates the discount for the given refunded item.
		/// </summary>
		/// <param name="item">The refunded Item</param>
		public virtual decimal CalculateRefundItemDiscount(OrderRefundLineItemGQL item)
		{
			decimal subtotal = item.SubtotalSet.MoneyToUse.Amount ?? decimal.Zero;
			decimal itemPrice = item.LineItem.OriginalUnitPriceSet.MoneyToUse.Amount ?? decimal.Zero;

			return (itemPrice * item.Quantity) - subtotal;
		}
		#endregion

		#region POS Order

		/// <summary>
		/// Check the external order whether is a POS order
		/// </summary>
		/// <param name="data">External order data</param>
		/// <param name="checkPOSFeatureEnabled">Check the POS feature is enabled or not</param>
		/// <returns>True if it's a POS order, false if it's not.</returns>
		/// <exception cref="PXException">If it's a POS order and checkPOSFeatureEnabled is true, but POS feature is disabled, it will throw the exception message </exception>
		protected virtual bool IsPOSOrder(OrderDataGQL data, bool checkPOSFeatureEnabled = false)
		{
			if (string.Equals(data?.SourceName, ShopifyConstants.POSSource, StringComparison.OrdinalIgnoreCase))
			{
				if (checkPOSFeatureEnabled && (PXAccess.FeatureInstalled<FeaturesSet.shopifyPOS>() != true || GetBindingExt<BCBindingShopify>().ShopifyPOS != true))
					throw new PXException(ShopifyMessages.POSOrderNotSupported, $"{data?.Name}({data?.GetNumericId()})");
				return true;
			}
			return false;
		}

		/// <summary>
		/// Check the Transaction whether is the new payment for POS exchange item
		/// </summary>
		/// <param name="data">External Order data</param>
		/// <param name="transactionId">Numeric transaction ID</param>
		/// <returns>True if the transaction is a new payment for POS exchange item, false otherwise.</returns>
		public virtual bool IsPOSExchangePayment(OrderDataGQL data, string transactionId)
		{
			return IsPOSOrder(data) &&
				(data?.ExchangeV2sList?.SelectMany(x => x?.Transactions)?.Any(t => string.Equals(t?.GetNumericId(), transactionId)) ?? false);
		}

		/// <summary>
		/// Check if the external order is a POS exchange order.
		/// </summary>
		/// <param name="data">External order data.</param>
		/// <returns>True if it's a POS exchange order, false otherwise.</returns>
		public virtual bool IsPOSExchangeOrder(OrderDataGQL data)
		{
			return IsPOSOrder(data) && (data?.ExchangeV2sList.CheckedAny() == true);
		}

		/// <summary>
		/// Check if the line item is a new item in a POS exchange order.
		/// </summary>
		/// <param name="data">External order data.</param>
		/// <param name="lineItemId">Line item ID.</param>
		/// <returns>True if the line item is a new item in a POS exchange order, false otherwise.</returns>
		public virtual bool IsPOSExchangeNewItem(OrderDataGQL data, string lineItemId)
		{
			return IsPOSOrder(data) &&
				(data?.ExchangeV2sList?.SelectMany(x => x?.Additions?.LineItems)?.Any(t => string.Equals(t?.LineItem?.GetNumericId(), lineItemId)) ?? false);
		}

		/// <summary>
		/// Check if the refund includes a new item in a POS exchange order.
		/// </summary>
		/// <param name="data">External order data.</param>
		/// <param name="refundId">Refund ID.</param>
		/// <param name="lineItemId">Line item ID.</param>
		/// <returns>True if the refund includes a new item in a POS exchange order, false otherwise.</returns>
		public virtual bool IsRefundWithPOSExchangeNewItem(OrderDataGQL data, string refundId, string lineItemId)
		{
			return IsPOSOrder(data) &&
				(data?.ExchangeV2sList?.Any(x => x.Refunds?.Any(refund => string.Equals(refund?.GetNumericId(), refundId)) == true
					&& x.Additions?.LineItems.Any(item => string.Equals(item?.LineItem?.GetNumericId(), lineItemId)) == true)) == true;
		}

		/// <summary>
		/// Based on the order source, refunds info to determine whether fetch POS Exchange data
		/// </summary>
		/// <param name="data">External Order data</param>
		/// <returns></returns>
		public virtual bool ShouldGetPOSExchangeData(OrderDataGQL data)
		{
			if (data == null) return false;

			return IsPOSOrder(data) && data.Refunds.CheckedAny()
					&& data.Refunds.Any(x => x.RefundLineItemsList.CheckedAny() && x.RefundLineItemsList.Any(r => r.RestockType != OrderRefundRestockTypeGQL.Cancel));
		}

		/// <summary>
		/// Defines if the POS order is directly sold or shipped.
		/// </summary>
		/// <param name="data">The external order.</param>
		/// <returns>True if the POS order is directly sold; otherwise - shipped.</returns>
		protected bool IsDirectPosOrder(OrderDataGQL data) => data?.FulfillmentStatus == OrderDisplayFulfillmentStatusGQL.Fulfilled;

		#endregion

		#region Payments
		/// <summary>
		/// Creates a dictionary mapping payment external references to their reciprocal rates for the given refund order.
		/// </summary>
		/// <param name="salesOrderPayments">The collection of payments to be checked.</param>
		/// <returns>
		/// A dictionary where the key is the payment's external reference and the value is the reciprocal rate.
		/// Only payments with a non-default reciprocal rate and a valid external reference are included.
		/// </returns>
		protected virtual Dictionary<string, decimal> CreateReciprocalRatesByTransaction(IEnumerable<SalesOrderPayment> salesOrderPayments)
		{
			Dictionary<string, decimal> ratesByTransactionID = [];
			foreach (SalesOrderPayment salesOrderPayment in salesOrderPayments ?? [])
			{
				if (salesOrderPayment.ReciprocalRate is decimal rate && rate != decimal.One)
				{
					ratesByTransactionID.Add(salesOrderPayment.ExternalRef.Value, rate);
				}
			}

			return ratesByTransactionID;
		}

		/// <summary>
		/// Updates the reciprocal exchange rate for a collection of sales order payments.
		/// </summary>
		/// <param name="paymentsToUpdate">The collection of <see cref="SalesOrderPayment"/> objects to update.</param>
		/// <param name="ratesByTransactionID">
		/// A dictionary mapping payment reference numbers to their corresponding reciprocal rates.
		/// The key is the payment external ID, and the value is the reciprocal rate to apply.
		/// </param>
		/// <remarks>
		/// For each payment in <paramref name="paymentsToUpdate"/>, if a reciprocal rate is found in <paramref name="ratesByTransactionID"/>
		/// for the payment's reference, the method updates the payment's reciprocal rate in the ERP.
		/// </remarks>
		protected virtual void UpdateSalesOrderPaymentsReciprocalRate(IEnumerable<SalesOrderPayment> paymentsToUpdate, Dictionary<string, decimal> ratesByTransactionID)
		{
			foreach (SalesOrderPayment salesOrderPayment in paymentsToUpdate ?? [])
			{
				if (!ratesByTransactionID.TryGetValue(salesOrderPayment.PaymentRef.Value, out decimal rate))
					continue;

				Payment paymentToUpdate = new()
				{
					ReciprocalRate = rate.ValueField(),
					Type = salesOrderPayment.DocType,
					ReferenceNbr = salesOrderPayment.ReferenceNbr,
				};
				Payment response = cbapi.Put<Payment>(paymentToUpdate);
			}
		}
		#endregion

		/// <summary>
		/// Based on the order source, get the order/ refund order type from store setting
		/// </summary>
		/// <param name="data">External Order data</param>
		/// <param name="isRefundOrder">If true returns the Refund order type, otherwise returns the order type</param>
		/// <returns>The order type as a string.</returns>
		protected virtual string GetOrderType(OrderDataGQL data, bool isRefundOrder = false)
		{
			var bindingExt = GetBindingExt<BCBindingExt>();
			var bindingShopify = GetBindingExt<BCBindingShopify>();
			string orderType = null;
			//POS order
			if (IsPOSOrder(data, true))
			{
				if (this.IsDirectPosOrder(data))
				{
					orderType = isRefundOrder ? bindingExt.ReturnOrderType : bindingShopify.POSDirectOrderType;
					if (isRefundOrder && data.ExchangeV2sList.CheckedAny())
						orderType = bindingShopify.POSDirectExchangeOrderType;
				}
				else
				{
					orderType = isRefundOrder ? bindingExt.ReturnOrderType : bindingShopify.POSShippingOrderType;
					if (isRefundOrder && data.ExchangeV2sList.CheckedAny())
						orderType = bindingShopify.POSShippingExchangeOrderType;
				}
			}
			else
				orderType = isRefundOrder ? bindingExt.ReturnOrderType : bindingExt.OrderType;

			return orderType;
		}

		/// <summary>
		/// Retrieves the specified Warehouse and Location from the "Warehouse mapping for order import" mapping list.
		/// </summary>
		/// <param name="extOrderItemLocationId">The external LocationId at the order item level. If a mapping matches this LocationId, it will be prioritized.</param>
		/// <returns>A tuple containing the WarehouseCD (<see cref="string"/> WarehouseCD) and LocationCD (<see cref="string"/> LocationCD) based on the mapping, or an empty tuple if no mapping is found.</returns>
		protected virtual (string WarehouseCD, string LocationCD) GetWarehouseLocationMappingForImport(string extOrderItemLocationId)
		{
			(string WarehouseCD, string LocationCD) mappingResult = new();

			IEnumerable<BCLocations> importLocationMappings = BCLocationSlot.GetBCLocations(Operation.Binding)?.Where(x => string.Equals(x.MappingDirection, BCMappingDirectionAttribute.Import));
			if (importLocationMappings.IsNullOrEmpty())
				return mappingResult;

			BCLocations matchedMapping = null;
			if (!string.IsNullOrEmpty(extOrderItemLocationId))
			{
				matchedMapping = importLocationMappings?.FirstOrDefault(x => string.Equals(x.ExternalLocationID, extOrderItemLocationId));
			}

			if (matchedMapping != null)
			{
				if (matchedMapping.SiteID.HasValue && BCLocationSlot.GetWarehouses(Operation.Binding).TryGetValue(matchedMapping.SiteID.Value, out INSite warehouse))
					mappingResult.WarehouseCD = warehouse?.SiteCD;
				if (matchedMapping.LocationID.HasValue && BCLocationSlot.GetLocations(Operation.Binding).TryGetValue(matchedMapping.LocationID.Value, out INLocation loc))
					mappingResult.LocationCD = loc?.LocationCD;
			}

			return mappingResult;
		}

		/// <summary>
		/// Creates an optimized set of query options for retrieving order data from the external system.
		/// </summary>
		/// <remarks>
		/// This method configures the query to include only the essential fields required for processing orders.
		/// The selected fields are:
		/// <list type="bullet">
		/// <item><description><see cref="OrderDataGQL.CancelledAt"/> - The cancellation date of the order, if applicable.</description></item>
		/// <item><description><see cref="OrderDataGQL.CancelReason"/> - The reason for order cancellation, if applicable.</description></item>
		/// <item><description><see cref="OrderDataGQL.ClosedAt"/> - The closing date of the order, if applicable.</description></item>
		/// <item><description><see cref="OrderDataGQL.Currency"/> - The currency used in the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.DateCreatedAt"/> - The creation date of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.DateModifiedAt"/> - The last modified date of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.Email"/> - The email address associated with the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.FinancialStatus"/> - The financial status of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.FulfillmentStatus"/> - The fulfillment status of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.Id"/> - The unique identifier of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.IsTestOrder"/> - Indicates whether the order is a test order.</description></item>
		/// <item><description><see cref="OrderDataGQL.LegacyResourceId"/> - The legacy resource ID of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.Name"/> - The name of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.Phone"/> - The phone number associated with the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.PONumber"/> - The purchase order number, if applicable.</description></item>
		/// <item><description><see cref="OrderDataGQL.PresentmentCurrencyCode"/> - The presentment currency code of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.SourceName"/> - The source of the order (e.g., POS, online store).</description></item>
		/// <item><description><see cref="OrderDataGQL.SubtotalPriceSet"/> - The subtotal price set of the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.TaxesIncluded"/> - Indicates whether taxes are included in the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.TotalDiscountsSet"/> - The total discounts applied to the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.TotalTaxSet"/> - The total tax applied to the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.TotalTipReceivedSet"/> - The total tips received for the order.</description></item>
		/// <item><description><see cref="OrderDataGQL.TotalWeightInGrams"/> - The total weight of the order in grams.</description></item>
		/// </list>
		/// </remarks>
		/// <returns>
		/// An instance of <see cref="OrderQueryOptions"/> configured with the specified fields.
		/// </returns>
		protected virtual OrderQueryOptions CreateOptimizedOrderQueryOptions()
		{
			var options = OrderQueryOptions.CreateOptions()
				.WithFields<OrderDataGQL>(
					order => order.CancelledAt,
					order => order.CancelReason,
					order => order.ClosedAt,
					order => order.Currency,
					order => order.DateCreatedAt,
					order => order.DateModifiedAt,
					order => order.Email,
					order => order.FinancialStatus,
					order => order.FulfillmentStatus,
					order => order.Id,
					order => order.IsTestOrder,
					order => order.LegacyResourceId,
					order => order.Name,
					order => order.Phone,
					order => order.PONumber,
					order => order.PresentmentCurrencyCode,
					order => order.SourceName,
					order => order.SubtotalPriceSet,
					order => order.TaxesIncluded,
					order => order.TotalDiscountsSet,
					order => order.TotalTaxSet,
					order => order.TotalTipReceivedSet,
					order => order.TotalWeightInGrams);

			return options;
		}

		/// <inheritdoc cref="OrderQueryOptions.GetOrderQueryOptionsForOrderDetails(bool, bool, bool, bool)"/>>
		protected virtual OrderQueryOptions GetOrderQueryOptionsForOrderDetails(bool shouldWithShippingLines = false, bool shouldWithLocations = false, bool shouldWithMetafields = false)
		{
			bool shouldAddStaffFields = CommerceFeaturesHelper.ShopifyPOSEnabled
				&& ImportMappings.Select().RowCast<BCEntityImportMapping>()
					.Any(x => x.SourceField?.Contains(nameof(OrderDataGQL.UserId)) == true);
			bool shouldAddCompanyFields = GetHelper<SPHelper>().ShouldGetCustomerWithCompanyFields(GetEntity(BCEntitiesAttribute.Company));
			return OrderQueryOptions.GetOrderQueryOptionsForOrderDetails(
				shouldWithShippingLines,
				shouldWithLocations,
				shouldWithMetafields,
				shouldAddStaffFields: shouldAddStaffFields,
				shouldAddCompanyFields: shouldAddCompanyFields
				);
		}

		/// <summary>
		/// Creates a localized description for a given order.
		/// </summary>
		/// <param name="orderNumber">The order number. Cannot be null or empty.</param>
		/// <param name="orderFinancialStatus">The financial status of the order. Cannot be null or empty.</param>
		/// <returns>A localized string describing the order.</returns>
		/// <exception cref="ArgumentNullException">Thrown when <paramref name="orderNumber"/> or <paramref name="orderFinancialStatus"/> is null or empty.</exception>
		public virtual string CreateLocalOrderDescription(string orderNumber, string orderFinancialStatus)
		{
			if (string.IsNullOrWhiteSpace(orderNumber))
				throw new ArgumentNullException(nameof(orderNumber));

			if (string.IsNullOrWhiteSpace(orderFinancialStatus))
				throw new ArgumentNullException(nameof(orderFinancialStatus));

			return PXMessages
				.LocalizeFormat(ShopifyMessages.OrderDescription, GetBinding().BindingName, orderNumber, orderFinancialStatus);
		}

		/// <summary>
		/// Gets already inserted tax details based on parameters
		/// </summary>
		/// <param name="disableAutomaticTaxCalculation">disableAutomaticTaxCalculation for order type</param>
		/// <param name="taxDetails">already inserted taxes</param>
		/// <param name="taxRate">taxname to match</param>
		/// <param name="taxName">taxrate to match</param>
		/// <param name="isTaxNameSubstituted">if tax name was substituted or was used as is</param>
		/// <returns>inserted tax detail</returns>
		protected virtual TaxDetail GetInsertedTaxDetail(bool? disableAutomaticTaxCalculation, List<TaxDetail> taxDetails, decimal? taxRate, string taxName, bool isTaxNameSubstituted)
		{
			if (disableAutomaticTaxCalculation == true && isTaxNameSubstituted)
				return taxDetails.FirstOrDefault(i => i.TaxID.Value?.Equals(taxName, StringComparison.OrdinalIgnoreCase) == true);
			else
				return taxDetails.FirstOrDefault(i => i.TaxID.Value?.Equals(taxName, StringComparison.OrdinalIgnoreCase) == true
																									&& i.TaxRate.Value == (taxRate * 100));
		}
	}
}
