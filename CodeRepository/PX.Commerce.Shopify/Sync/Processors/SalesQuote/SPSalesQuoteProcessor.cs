#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Commerce.Core.Model;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.API.REST;
using PX.Commerce.Shopify.Sync.Processors.Utility;
using PX.Commerce.Shopify.Utilities;
using PX.Common;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.GL;

namespace PX.Commerce.Shopify;

/// <summary>
/// Shopify sales quotes processor.
/// </summary>
[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.SalesQuote, BCCaptions.Quote, 80,
		IsInternal = false,
		Direction = SyncDirection.Import,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.SO.SOOrderEntry),
		ExternTypes = [typeof(DraftOrderDataGQL)],
		LocalTypes = [typeof(SalesOrder)],
		DetailTypes = [BCEntitiesAttribute.OrderLine, BCCaptions.OrderLine, BCEntitiesAttribute.OrderAddress, BCCaptions.OrderAddress],
		AcumaticaPrimaryType = typeof(PX.Objects.SO.SOOrder),
		AcumaticaPrimarySelect = typeof(Search<PX.Objects.SO.SOOrder.orderNbr>),
		URL = "draft_orders/{0}",
		RequiresOneOf = [BCEntitiesAttribute.Customer + "." + BCEntitiesAttribute.Company],
		Requires = [BCEntitiesAttribute.Order]
	)]
[BCProcessorRealtime(PushSupported = false, HookSupported = true,
		WebHookType = typeof(WebHookMessage),
		WebHooks =
		[
			WebhooksTopics.DraftOrderCreated,
			WebhooksTopics.DraftOrderUpdated,
		])]
[BCProcessorExternCustomField(BCConstants.ShopifyMetaFields, ShopifyCaptions.Metafields, nameof(DraftOrderDataGQL.MetafieldList), typeof(DraftOrderDataGQL), [typeof(SalesOrderDetail)])]
[BCProcessorExternCustomField(BCConstants.OrderItemProperties, ShopifyCaptions.Properties, nameof(DraftOrderLineItemDataGQL.CustomAttributes), typeof(DraftOrderLineItemDataGQL), [typeof(SalesOrderDetail)], readAsCollection: true)]
[BCProcessorExternCustomField(BCConstants.OrderItemPropertiesV2, ShopifyCaptions.customAttributesV2, nameof(DraftOrderLineItemDataGQL.CustomAttributesV2), typeof(DraftOrderLineItemDataGQL), [typeof(SalesOrderDetail)], readAsCollection: true)]
public class SPSalesQuoteProcessor : BCProcessorSingleBase<SPSalesQuoteProcessor, SPSalesQuoteEntityBucket, MappedSalesQuote>
{
	/// <summary>
	/// The restful API data provider for fetching store data
	/// </summary>
	protected IStoreRestDataProvider StoreDataProvider;

	/// <summary>
	/// The list of shipping zones in the store.
	/// </summary>
	protected List<ShippingZoneData> StoreShippingZones;

	/// <summary>
	/// The GraphQL data provider for draft order data.
	/// </summary>
	protected IDraftOrderProvider? DraftOrderProvider { get; set; }

	/// <summary>
	/// The graphQL API data provider for the metafield
	/// </summary>
	protected IMetafieldsGQLDataProvider MetafieldDataGQLProvider;

	/// <summary>
	/// The service for handling the metafield data
	/// </summary>
	protected ISPMetafieldsMappingService MetafieldsMappingService;

	/// <inheritdoc/>
	protected override bool UseAutoMapper => true;

	/// <inheritdoc/>
	protected override void AddAutoMapperMappings(IMapperConfigurationExpression config)
	{
		config.AddProfile<DraftOrderProfile>();
	}

	/// <summary>
	/// Gets or sets the factory for creating GraphQL API clients for Shopify.
	/// </summary>
	[InjectDependency]
	public ISPGraphQLAPIClientFactory? ShopifyGraphQLClientFactory { get; set; }

	/// <summary>
	/// Factory for creating instances of <see cref="IDraftOrderProvider"/>.
	/// </summary>
	[InjectDependency]
	public Func<IGraphQLAPIClient, IMapper, IDraftOrderProvider>? DraftOrderProviderFactory { get; set; }

	/// <summary>
	/// Gets or sets the guest customer service used to retrieve guest customer information.
	/// </summary>
	[InjectDependency]
	public IGuestCustomerService GuestCustomerService { get; set; }

	/// <summary>
	/// Gets or sets the customer location resolver service used to resolve customer and location information.
	/// </summary>
	[InjectDependency]
	public ICustomerLocationResolverService CustomerLocationResolverService { get; set; }

	/// <summary>
	/// Gets or sets a factory responsible for creating instances of <see cref="StoreRestDataProvider"/>.
	/// </summary>
	[InjectDependency]
	protected ISPRestDataProviderFactory<IStoreRestDataProvider> StoreDataProviderFactory { get; set; }

	/// <summary>
	/// Gets or sets a factory responsible for creating instances of <see cref="SPRestClient"/>.
	/// </summary>
	/// <summary>
	/// Gets or sets a factory responsible for creating instances of <see cref="MetaFieldsGQLDataProvider"/>.
	/// </summary>
	[InjectDependency]
	protected ISPGraphQLDataProviderFactory<MetaFieldsGQLDataProvider> MetafieldGrahQLDataProviderFactory { get; set; }

	/// <summary>
	/// Gets or sets a factory responsible for creating instances of <see cref="SPRestClient"/>.
	/// </summary>
	[InjectDependency]
	public IShopifyRestClientFactory ShopifyRestClientFactory { get; set; }

	/// <summary>
	/// Gets or sets a factory responsible for creating instances of <see cref="SPMetafieldsMappingService"/>.
	/// </summary>
	[InjectDependency]
	public ISPMetafieldsMappingServiceFactory SpMetafieldsMappingServiceFactory { get; set; }

	/// <inheritdoc/>
	public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
	{
		await base.Initialise(iconnector, operation, cancellationToken);
		var client = ShopifyRestClientFactory.GetRestClient(GetBindingExt<BCBindingShopify>());

		StoreDataProvider = StoreDataProviderFactory.CreateInstance(client);

		// to force the code to run asynchronously and keep UI responsive.
		//In some case it runs synchronously especially when using IAsyncEnumerable
		await Task.Yield();
		StoreShippingZones = await StoreDataProvider.GetShippingZones(cancellationToken);
		var graphQLClient = ShopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());

		DraftOrderProvider = DraftOrderProviderFactory(graphQLClient, Mapper);
		MetafieldDataGQLProvider = MetafieldGrahQLDataProviderFactory.GetProvider(graphQLClient, this.Mapper);
		MetafieldsMappingService = SpMetafieldsMappingServiceFactory.GetInstance(MetafieldDataGQLProvider);
	}

	#region Import
	/// <inheritdoc/>
	public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
	{
		BCBindingShopify currentShopifyBinding = GetBindingExt<BCBindingShopify>();

		int delaySecs = -currentShopifyBinding.ApiDelaySeconds ?? 0;
		DateQueryFilter queryFilter = GetHelper<SPHelper>().PrepareDateFilter(minDateTime, maxDateTime, currentShopifyBinding.EarliestQuoteOrderDate, delaySecs);
		OrderQueryOptions options = CreateOptimizedOrderQueryOptions();

		int countNum = 0;
		List<IMappedEntity> mappedList = [];
		try
		{
			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			await foreach (DraftOrderDataGQL data in DraftOrderProvider.GetDraftOrdersAsync(queryFilter, options, cancellationToken: cancellationToken))
			{

				IMappedEntity obj = new MappedSalesQuote(data, data.GetNumericId(), data.Name, data.UpdatedAt.ToDate(false));

				mappedList.Add(obj);
				countNum++;
				if (countNum % BatchFetchCount == 0)
				{
					ProcessMappedListForImport(mappedList, true);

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

	/// <summary>
	/// Creates an optimized set of query options for retrieving order data from the external system.
	/// This method configures the query to include only the essential fields required for preparing and filtering Draft orders.
	/// </summary>
	/// <returns>
	/// An instance of <see cref="OrderQueryOptions"/> configured with the specified fields.
	/// </returns>
	protected virtual OrderQueryOptions CreateOptimizedOrderQueryOptions()
	{
		var options = OrderQueryOptions.CreateOptions()
			.WithFields<DraftOrderDataGQL>(
				order => order.AcceptAutomaticDiscounts,
				order => order.AllowDiscountCodesInCheckout,
				order => order.AllVariantPricesOverridden,
				order => order.AnyVariantPricesOverridden,
				order => order.CompletedAt,
				order => order.UpdatedAt,
				order => order.CurrencyCode,
				order => order.Email,
				order => order.Id,
				order => order.InvoiceSentAt,
				order => order.Name,
				order => order.Note,
				order => order.Phone,
				order => order.PONumber,
				order => order.PresentmentCurrencyCode,
				order => order.Status,
				order => order.Tags,
				order => order.TaxExempt,
				order => order.TaxesIncluded,
				order => order.CreatedAt,
				order => order.VisibleToCustomer,
				order => order.ReserveInventoryUntil);

		return options;
	}

	/// <inheritdoc/>
	public override async Task<EntityStatus> GetBucketForImport(SPSalesQuoteEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
	{
		bool shouldSkipCustomerImport =
			GetEntity(BCEntitiesAttribute.Customer)?.IsActive != true
			&& GetEntity(BCEntitiesAttribute.Company)?.IsActive != true;

		DraftOrderDataGQL data = await DraftOrderProvider.GetDraftOrderWithDetailsAsync(syncstatus.ExternID, cancellationToken);

		if (data is null)
		{
			if (syncstatus.ExternID != null && syncstatus.LocalID != null)
			{
				bucket.SalesQuote = bucket.SalesQuote.Set(new DraftOrderDataGQL() { Id = syncstatus.ExternID, ExternalyDeleted = true }, syncstatus.ExternID, syncstatus.ExternDescription, syncstatus.ExternTS.ToDate(false));
				return EnsureStatus(bucket.SalesQuote, SyncDirection.Import);
			}
			else
				return EntityStatus.None;
		}

		MappedSalesQuote obj = bucket.SalesQuote = bucket.SalesQuote.Set(data, data.GetNumericId(), data.Name, data.UpdatedAt.ToDate(false));
		EntityStatus status = EnsureStatus(obj, SyncDirection.Import);

		if (status != EntityStatus.Pending && status != EntityStatus.Synchronized && Operation.SyncMethod != SyncMode.Force)
			return status;

		if (shouldSkipCustomerImport)
		{
			bucket.Customer = null;
			await FillAddressesAsync(bucket, syncstatus, syncstatus.SyncID, cancellationToken);
		}
		else if (data.PurchasingEntity is not null)
		{
			if (data.PurchasingEntity.Id is not null && (!string.IsNullOrEmpty(data.PurchasingEntity.Email) || !string.IsNullOrEmpty(data.PurchasingEntity.Phone)))
			{
				if (string.IsNullOrEmpty(data.PurchasingEntity.FirstName) && string.IsNullOrEmpty(data.PurchasingEntity.LastName))
				{
					Logger.LogCommerceWarning(BCLogScopeFactory.ForMappedEntity(Operation, obj), BCMessages.CustomerNameIsEmpty, data.PurchasingEntity.Id.ConvertGidToId());
				}
				else
				{
					bucket.Customer = bucket.Customer.Set(data.Customer, data.Customer.GetNumericId(), data.Customer.Email ?? data.Customer.Phone, data.Customer.DateModifiedAt.ToDate(false));
					EntityStatus customerStatus = EnsureStatus(bucket.Customer);

					await FillAddressesAsync(bucket, syncstatus, bucket.Customer.SyncID, cancellationToken);
					BCExtensions.SetSharedSlot(GetType(), data.Customer.GetNumericId(), data.Customer);
				}
			}
			else if (data.PurchasingEntity.Company is { Id: not null })
			{
				bucket.Company = bucket.Company.Set(data.PurchasingEntity.Company, data.PurchasingEntity.Company.GetNumericId(), null, data.UpdatedAt.ToDate(false));
				EntityStatus companyStatus = EnsureStatus(bucket.Company, SyncDirection.Import);
			}
		}

		BCExtensions.SetSharedSlot(GetType(), data.GetNumericId(), data);
		return status;
	}

	/// <summary>
	/// Fill address info to bucket using provided data
	/// </summary>
	/// <param name="bucket">The entity bucket containing order and location information.</param>
	/// <param name="syncstatus">Sync status object for the current operation.</param>
	/// <param name="syncId">The sync ID to set as the parent for the location.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	public virtual async Task FillAddressesAsync(SPSalesQuoteEntityBucket bucket, BCSyncStatus syncstatus, int? syncId, CancellationToken cancellationToken)
	{
		DraftOrderDataGQL data = bucket.SalesQuote.Extern as DraftOrderDataGQL;
		MappedLocation location = bucket.Location;
		if (data.ShippingAddress != null &&
		GetEntity(BCEntitiesAttribute.Address)?.Direction != BCSyncDirectionAttribute.Export)
		{
			MailingAddress address = GetMatchingLocation(data);

			if (address == null)
			{
				GraphQLQueryOptions queryOptions = GraphQLQueryOptions.CreateOptions()
								.WithQueryBuilderConfigSetting(GraphQLQueryBuilderConfig.WithSubFields)
								.WithFields<CustomerDataGQL>(cust => cust.Addresses)
								.WithoutFields<CustomerDataGQL>(customer => customer.CompanyContacts);

				var customer = await DraftOrderProvider.GetSingleNodeByIdAsync<CustomerDataGQL>(data.Customer.Id, queryOptions, cancellationToken);
				data.Customer.Addresses = customer.Addresses;

				address = GetMatchingLocation(data);
			}

			if (address != null)
				location = location.Set(
									address,
									new object[] { data.Customer.GetNumericId(), address.GetNumericId() }.KeyCombine(),
									data.Customer.Email ?? address.Name,
									address.CalculateHash())
								?.Apply(_ => _.ParentID = syncId);
			else
				Logger.LogCommerceWarning(BCLogScopeFactory.ForSyncRecord(syncstatus), LogMessages.LogOrderLocationUnidentified, $"{data.Name}|{data.GetNumericId()}");
		}
	}

	/// <inheritdoc/>
	public override async Task MapBucketImport(SPSalesQuoteEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
	{
		BCBinding binding = GetBinding();
		BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
		BCBindingShopify bindingShopify = GetBindingExt<BCBindingShopify>();
		SPHelper helper = GetHelper<SPHelper>();

		MappedSalesQuote mappedSalesQuote = bucket.SalesQuote;
		DraftOrderDataGQL externalData = mappedSalesQuote.Extern;
		SalesOrder existingSalesQuote = existing?.Local as SalesOrder;

		// we can update only the order status with open/On hold/Back order
		if (helper.IsOrderUpdateDisabledByStatus(existingSalesQuote?.Status?.Value))
		{
			throw new PXException(BCMessages.OrderStatusDoesNotAllowModification, existingSalesQuote.OrderNbr?.Value);
		}

		SalesOrder salesOrder = mappedSalesQuote.Local = new();
		if (externalData.ExternalyDeleted)
		{
			return;
		}

		var branch = Branch.PK.Find(this, binding.BranchID);
		string operationCurrency = helper.GetCurrencyCodeToBeUsed(externalData.CurrencyCode, externalData.PresentmentCurrencyCode,
	existingSalesQuote, bindingExt.UseExternalCurrencyForOrderImport ?? false);
		SetReciprocalRate(externalData, salesOrder, branch?.BaseCuryID, operationCurrency);
		salesOrder.CurrencyID = operationCurrency.ValueField();
		salesOrder.OrderType = bindingShopify.QuoteOrderType.ValueField();
		salesOrder.Note = externalData.Note;
		salesOrder.Custom = GetCustomFieldsForImport();
		salesOrder.Description = PXMessages.LocalizeFormat(ShopifyMessages.SalesQuoteDescription,
	GetBinding().BindingName, externalData.Name, externalData.Status).ValueField();

		MapDates(bindingExt, externalData.UpdatedAt, salesOrder);
		MapCustomerOrderForImport(externalData, salesOrder);
		MapExternalReferences(binding, externalData.GetNumericId(), salesOrder, externalData);
		MapFinancialSettings(branch, salesOrder, existingSalesQuote);

		Result result = null;
		if (bucket.Customer != null || (bucket.Customer == null && bucket.Company == null))
		{
			result = MapCustomerAndLocationByCustomer(bucket, cbapi, bindingExt, existingSalesQuote, branch);
		}
		else if (bucket.Company != null)
		{
			result = MapCustomerAndLocationByCompany(bucket, branch);
		}

		MapFreight(externalData, salesOrder, operationCurrency);
		await MapShippingsetting(helper, externalData, salesOrder, cancellationToken);
		MapShippingAddressAndContact(externalData, salesOrder, result);
		MapBillingAddressAndContact(externalData, salesOrder, result);

		decimal totalLineDiscount = MapProduct(existing, binding, helper, mappedSalesQuote);
		MapTaxes(bucket, bindingExt, helper, existingSalesQuote, operationCurrency);
		MapDiscount(externalData, salesOrder, operationCurrency, totalLineDiscount);

		MapExisting(mappedSalesQuote, existingSalesQuote);
	}

	/// <summary>
	/// Calculates and sets the reciprocal rate for the sales order based on the external draft order data.
	/// <para>
	/// This method determines if a reciprocal rate should be set on the <paramref name="salesOrder"/> by comparing the presentment and shop money amounts
	/// from the <paramref name="externalData"/>. The reciprocal rate is only set if the external store currency matches the branch currency,
	/// the shop money amount is different from the current total price, and the presentment currency code is different from the store currency.
	/// If these conditions are met and both presentment and shop money amounts are valid and non-zero, the reciprocal rate is calculated as
	/// <c>shopMoney / presentmentMoney</c> and rounded to 6 decimal places. If the calculated rate is 1, the reciprocal rate is not set.
	/// </para>
	/// </summary>
	/// <param name="externalData">The external draft order data containing total price sets and currency information.</param>
	/// <param name="salesOrder">The sales order entity to update with the reciprocal rate.</param>
	/// <param name="branchCurrency">The branch's base currency code.</param>
	/// <param name="operationalCurrency">The operational currency code used for the order.</param>
	protected virtual void SetReciprocalRate(DraftOrderDataGQL externalData, SalesOrder salesOrder, string branchCurrency, string operationalCurrency)
	{
		decimal presentmentMoney = externalData?.TotalPriceSet?.PresentmentMoney?.Amount ?? decimal.Zero;
		decimal shopMoney = externalData?.TotalPriceSet?.ShopMoney?.Amount ?? decimal.Zero;
		string externalStoreCurrency = externalData.CurrencyCode;
		decimal? currentTotalPrice = MoneyToUse(externalData.TotalPriceSet, operationalCurrency);

		bool canCalculateRate = externalStoreCurrency == branchCurrency;
		bool shouldCalculateRate = canCalculateRate
		&& shopMoney != currentTotalPrice.Value
			&& externalData.PresentmentCurrencyCode != externalStoreCurrency;

		if (!shouldCalculateRate)
			return;

		if (presentmentMoney != 0m || shopMoney != 0m)
		{
			decimal rate = shopMoney / presentmentMoney;
			if (rate == decimal.One)
				return;

			salesOrder.ReciprocalRate = decimal.Round(rate, ShopifyConstants.ShopifyCurrencyRateDecimals).ValueField();
		}
	}

	/// <summary>
	/// Updates the local mapped sales quote with details and discount details that exist in the existing sales quote
	/// but are not present in the current local details, marking them for deletion.
	/// </summary>
	/// <param name="mappedSalesQuote">
	/// The mapped sales quote entity whose local details will be updated.
	/// </param>
	/// <param name="existingSalesQuote">
	/// The existing sales order entity to compare against. If <c>null</c>, no action is taken.
	/// </param>
	protected virtual void MapExisting(MappedSalesQuote mappedSalesQuote, SalesOrder existingSalesQuote)
	{
		if (existingSalesQuote != null)
		{
			// Add details from the existing sales quote that are not present in the current local details, marking them for deletion.
			mappedSalesQuote.Local.Details?.AddRange(
				existingSalesQuote.Details == null
					? Enumerable.Empty<SalesOrderDetail>()
					: existingSalesQuote.Details
						.Where(e => mappedSalesQuote.Local.Details == null ||
							(!string.IsNullOrEmpty(e.ExternalRef.Value) && !mappedSalesQuote.Local.Details.Any(n => e.Id == n.Id)))
						.Select(n => new SalesOrderDetail() { Id = n.Id, Delete = true })
			);

			// Add discount details from the existing sales quote that are not present in the current local discount details, marking them for deletion.
			mappedSalesQuote.Local.DiscountDetails?.AddRange(
				existingSalesQuote.DiscountDetails == null
					? Enumerable.Empty<SalesOrdersDiscountDetails>()
					: existingSalesQuote.DiscountDetails
						.Where(e => mappedSalesQuote.Local.DiscountDetails == null ||
							!mappedSalesQuote.Local.DiscountDetails.Any(n => e.Id == n.Id))
						.Select(n => new SalesOrdersDiscountDetails() { Id = n.Id, Delete = true })
			);
		}
	}

	/// <summary>
	/// Maps the freight (shipping) amount from the external draft order data to the sales order.
	/// <para>
	/// This method initializes the <see cref="SalesOrder.Totals"/> property, sets the <see cref="SalesOrderTotals.OverrideFreightAmount"/>
	/// flag to <c>true</c>, and assigns the freight amount using the value from the external draft order's <see cref="DraftOrderDataGQL.TotalShippingPriceSet"/>,
	/// converted to the specified operational currency.
	/// </para>
	/// </summary>
	/// <param name="externalData">
	/// The external draft order data from Shopify, containing the total shipping price to be mapped.
	/// </param>
	/// <param name="salesOrder">
	/// The sales order entity to update with freight information.
	/// </param>
	/// <param name="operationCurrency">
	/// The currency code to use for monetary calculations.
	/// </param>
	protected virtual void MapFreight(DraftOrderDataGQL externalData, SalesOrder salesOrder, string operationCurrency)
	{
		salesOrder.Totals = new();
		salesOrder.Totals.OverrideFreightAmount = true.ValueField();
		salesOrder.Totals.Freight = MoneyToUse(externalData.TotalShippingPriceSet, operationCurrency).ValueField();
	}

	/// <summary>
	/// Maps the financial settings from the branch and existing sales quote to the provided sales order.
	/// <para>
	/// This method sets the <see cref="SalesOrder.FinancialSettings"/> property, including the branch code.
	/// If automatic tax synchronization is enabled and a default tax zone is specified, it also sets the
	/// <see cref="FinancialSettings.OverrideTaxZone"/> and <see cref="FinancialSettings.CustomerTaxZone"/> properties.
	/// </para>
	/// </summary>
	/// <param name="branch">
	/// The <see cref="Branch"/> object representing the branch to use for the sales order.
	/// </param>
	/// <param name="salesOrder">
	/// The <see cref="SalesOrder"/> entity to update with financial settings.
	/// </param>
	/// <param name="existingSalesQuote">
	/// The existing <see cref="SalesOrder"/> entity, if any, used to preserve override and tax zone settings.
	/// </param>
	protected virtual void MapFinancialSettings(Branch? branch, SalesOrder salesOrder, SalesOrder existingSalesQuote)
	{
		BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
		salesOrder.FinancialSettings = new FinancialSettings();
		salesOrder.FinancialSettings.Branch = branch?.BranchCD?.Trim().ValueField();
		bool isAutomaticTax = bindingExt.TaxSynchronization == true && bindingExt.DefaultTaxZoneID != null && bindingExt.UseAsPrimaryTaxZone == true;
		if (isAutomaticTax)
		{
			salesOrder.FinancialSettings.OverrideTaxZone = (existingSalesQuote?.FinancialSettings?.OverrideTaxZone?.Value ?? true).ValueField();
			salesOrder.FinancialSettings.CustomerTaxZone = (existingSalesQuote?.FinancialSettings?.CustomerTaxZone?.Value ?? bindingExt?.DefaultTaxZoneID).ValueField();
		}
	}

	/// <summary>
	/// Maps the discount details from the external draft order data to the sales order.
	/// <para>
	/// This method disables automatic discount updates on the sales order, clears any existing discount details,
	/// and then checks if the external draft order contains a non-zero discount amount. If so, it creates a new
	/// <see cref="SalesOrdersDiscountDetails"/> record with the external discount code and the calculated discount amount,
	/// and adds it to the sales order's discount details collection.
	/// </para>
	/// </summary>
	/// <param name="externalData">
	/// The external draft order data from Shopify, containing the total discounts to be mapped.
	/// </param>
	/// <param name="salesOrder">
	/// The sales order entity to update with discount details.
	/// </param>
	/// <param name="operationCurrency">
	/// The currency code to use for monetary calculations.
	/// </param>
	protected virtual void MapDiscount(DraftOrderDataGQL externalData, SalesOrder salesOrder, string operationCurrency, decimal totalLineDiscount)
	{
		salesOrder.DisableAutomaticDiscountUpdate = true.ValueField();
		salesOrder.DiscountDetails = [];
		decimal discount = (MoneyToUse(externalData.TotalDiscountsSet, operationCurrency) - totalLineDiscount);
		if (externalData.TotalDiscountsSet is not null && discount > 0)
		{
			SalesOrdersDiscountDetails detail = new()
			{
				Description = PX.Objects.AR.Messages.ExternalDocument.ValueField(),
				DiscountAmount = discount.ValueField(),
			};
			salesOrder.DiscountDetails.Add(detail);
		}
	}

	/// <summary>
	/// Maps the tax details from the external data to the sales order.
	/// This method processes each tax line from the external draft order data, resolves the corresponding tax name using substitution filters,
	/// calculates taxable amounts for each tax, and creates or updates <see cref="TaxDetail"/> records in the local sales order.
	/// It also validates tax ID lengths and applies default tax zone settings if required.
	/// </summary>
	/// <param name="bucket">The entity bucket containing order and tax information.</param>
	/// <param name="bindingExt">The binding extension containing tax synchronization and substitution settings.</param>
	/// <param name="helper">The Shopify helper instance for utility operations such as tax name substitution.</param>
	/// <param name="existingSalesQuote">The existing sales order, if any, used for default tax zone settings.</param>
	/// <param name="operationCurrency">The currency code to use for monetary calculations.</param>
	/// <exception cref="PXException">
	/// Thrown if a tax name cannot be resolved or if a tax ID exceeds the allowed length.
	/// </exception>
	protected virtual void MapTaxes(
					SPSalesQuoteEntityBucket bucket,
					BCBindingExt bindingExt,
					SPHelper helper,
					SalesOrder existingSalesQuote,
					string operationCurrency)
	{
		MappedSalesQuote mappedSalesQuote = bucket.SalesQuote;
		DraftOrderDataGQL externalData = mappedSalesQuote.Extern;
		SalesOrder salesOrder = mappedSalesQuote.Local;
		salesOrder.TaxDetails = [];

		if (externalData.TaxLines.CheckedAny())
		{
			if (bindingExt?.TaxSynchronization == true)
			{
				salesOrder.IsTaxValid = true.ValueField();
				var updatedOrderDetailIds = salesOrder.Details.ToDictionary(orderDetail => orderDetail.ExternalRef.Value);
				Dictionary<string, List<string>> taxableAmountProcessedIds = new();
				foreach (OrderTaxLineGQL tax in externalData.TaxLines)
				{
					var order = bucket.SalesQuote.Extern;
					string countryCode = order.ShippingAddress?.CountryCode ?? order.BillingAddress?.CountryCode;
					string provinceCode = order.ShippingAddress?.ProvinceCode ?? order.BillingAddress?.ProvinceCode;

					TaxNameSubstitutionFilter filter = new()
					{
						CountryCode = countryCode,
						ProvinceCode = provinceCode,
						TaxID = tax.Title,
						TaxRate = tax.Rate ?? decimal.Zero,
						TaxSubstitutionListID = bindingExt.TaxSubstitutionListID
					};
					bool isTaxNameSubstitutionValueFound = helper.TryGetSubstituteTaxName(filter, out string taxName);

					if (string.IsNullOrWhiteSpace(taxName))
						throw new PXException(BCObjectsMessages.TaxNameDoesntExist);

					IEnumerable<DraftOrderLineItemDataGQL> lineItemsWithTax = [];
					if (updatedOrderDetailIds.Any())
						lineItemsWithTax = externalData.LineItemsList.Where(x => updatedOrderDetailIds.ContainsKey(x.GetNumericId()));
					LineItemsWithCurrentTaxGQL lineItemsWithCurrentTax = new(lineItemsWithTax, tax);
					decimal? taxable = decimal.Zero;

					foreach (DraftOrderLineItemDataGQL lineItemWithTax in lineItemsWithCurrentTax.DraftOrderLineItemWithTaxes)
					{
						taxable += MoneyToUse(lineItemWithTax.DiscountedTotalSet, operationCurrency);
					}

					// Collect item IDs that are already added in taxable amount for specific tax name
					List<string> itemIds = lineItemsWithTax.Select(x => x.Id).ToList();
					if (externalData.ShippingLine?.TaxLines?.Any(t => t.Title == tax.Title && t.Rate == tax.Rate) == true)
					{
						taxable += MoneyToUse(externalData.ShippingLine.DiscountedPriceSet, operationCurrency);
						itemIds.Add(externalData.ShippingLine.Id.ConvertGidToId());
					}

					decimal? taxAmount = MoneyToUse(tax.PriceSet, operationCurrency);
					TaxDetail inserted = GetInsertedTaxDetail(
						helper.GetSOOrderType(salesOrder.OrderType.Value)?.DisableAutomaticTaxCalculation,
						salesOrder.TaxDetails,
						tax.Rate,
						taxName,
						isTaxNameSubstitutionValueFound);

					if (inserted == null)
					{
						salesOrder.TaxDetails.Add(new TaxDetail()
						{
							TaxID = taxName.ValueField(),
							TaxAmount = taxAmount.ValueField(),
							TaxRate = (tax.RatePercentage).ValueField(),
							TaxableAmount = taxable.ValueField()
						});

						taxableAmountProcessedIds[taxName] = itemIds;
					}
					else if (inserted.TaxAmount != null)
					{
						inserted.TaxAmount.Value += taxAmount;
						if (!itemIds.All(x => taxableAmountProcessedIds[taxName].Contains(x))) // if item amount not added to taxable then add
						{
							inserted.TaxableAmount.Value += taxable;
							taxableAmountProcessedIds[taxName].AddRange(itemIds);
						}
					}
				}
			}
		}

		// Check for tax IDs with more than 30 characters
		string[] tooLongTaxIDs = ((salesOrder.TaxDetails ?? new List<TaxDetail>()).Select(x => x.TaxID?.Value).Where(x => (x?.Length ?? 0) > PX.Objects.TX.Tax.taxID.Length).ToArray());
		if (tooLongTaxIDs != null && tooLongTaxIDs.Length > 0)
		{
			throw new PXException(BCObjectsMessages.CannotFindSaveTaxIDs, string.Join(",", tooLongTaxIDs), PX.Objects.TX.Tax.taxID.Length, bindingExt.TaxSubstitutionListID);
		}

		// Calculate tax mode
		salesOrder.TaxCalcMode = externalData.TaxesIncluded == true ? PX.Objects.TX.TaxCalculationMode.Gross.ValueField() : PX.Objects.TX.TaxCalculationMode.Net.ValueField();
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

	/// <summary>
	/// Maps external draft order line items to internal sales order details.
	/// This method processes each line item from the external draft order data, resolves the corresponding inventory item,
	/// calculates pricing and discounts, and creates or updates <see cref="SalesOrderDetail"/> records in the local sales order.
	/// It also handles matching with existing sales order lines, validates item status, and throws exceptions for invalid or unmapped items.
	/// </summary>
	/// <param name="existing">
	/// The existing mapped entity, if any, representing a previously synchronized sales order.
	/// Used to match and update existing sales order lines.
	/// </param>
	/// <param name="binding">
	/// The binding configuration for the current store connection.
	/// Used for error messages and inventory resolution.
	/// </param>
	/// <param name="helper">
	/// The Shopify helper instance for utility operations such as inventory lookup and item status validation.
	/// </param>
	/// <param name="salesQuote">
	/// The mapped sales quote entity containing both external (Shopify) and local (Acumatica) data.
	/// The method updates the <see cref="SalesOrder.Details"/> collection on the local entity.
	/// </param>
	/// <exception cref="PXException">
	/// Thrown if a template item is found in the order, or if an item is inactive, not for sale, or marked for deletion,
	/// or if a line cannot be mapped to a valid inventory item.
	/// </exception>
	/// <returns>Total line discount</returns>
	protected virtual decimal MapProduct(IMappedEntity existing, BCBinding binding, SPHelper helper, MappedSalesQuote salesQuote)
	{
		DraftOrderDataGQL externalData = salesQuote.Extern;
		SalesOrder existingSalesQuote = existing?.Local as SalesOrder;
		SalesOrder salesOrder = salesQuote.Local;
		decimal totalLineDiscount = 0;
		salesOrder.Details = [];
		string operationCurrency = salesOrder.CurrencyID?.Value;
		foreach (var orderItem in externalData.LineItemsList)
		{
			decimal? quantity = orderItem.Quantity;
			decimal? unitPrice = MoneyToUse(orderItem.OriginalUnitPriceSet, operationCurrency);
			decimal? subTotal = unitPrice * quantity;
			decimal? itemDiscount = MoneyToUse(orderItem.TotalDiscountSet, operationCurrency);
			totalLineDiscount += itemDiscount ?? 0;

			if (string.IsNullOrEmpty(orderItem.Sku) && orderItem.VariantId is not null && !orderItem.IsGiftCard)
			{
				orderItem.Sku = orderItem.Variant.Sku;
			}

			SearchInventoryItemOption searchInventoryItemOption = new()
			{
				ExternProductId = orderItem.ProductId,
				ExternVariantId = orderItem.VariantId,
				ExternSku = orderItem.Sku,
				ExternName = orderItem.Name,
			};
			SearchInventoryItemResult inventoryItemResult = helper.GetInventoryCDByExternID(searchInventoryItemOption);

			if (inventoryItemResult.IsTemplateItem == true)
				throw new PXException(BCMessages.CannotApplyTemplateItemToOrder, orderItem.Sku, binding.BindingName, orderItem.Sku);

			SalesOrderDetail detail = new()
			{
				DiscountAmount = itemDiscount?.ValueField(),
				Branch = salesOrder.FinancialSettings.Branch,
				InventoryID = inventoryItemResult.InventoryCD.ValueField(),
				OrderQty = quantity.ValueField(),
				UOM = inventoryItemResult.UOM.ValueField(),
				UnitPrice = unitPrice.ValueField(),
				LineDescription = orderItem.Name.ValueField(),
				ExtendedPrice = subTotal.ValueField(),
				ManualPrice = true.ValueField(),
				ExternalRef = orderItem.GetNumericId().ValueField(),
				AlternateID = inventoryItemResult.AlternateID?.ValueField(),
			};

			//Check for existing
			DetailInfo matchedDetail = existing?.Details?.FirstOrDefault(d => d.EntityType == BCEntitiesAttribute.OrderLine && orderItem.GetNumericId() == d.ExternID);
			if (matchedDetail != null) detail.Id = matchedDetail.LocalID; //Search by Details

			if (existingSalesQuote?.Details != null && existingSalesQuote.Details.Any()) //Serach by Existing line
			{
				SalesOrderDetail matchedLine = existingSalesQuote?.Details?.FirstOrDefault(x =>
					(x.ExternalRef?.Value != null && x.ExternalRef?.Value == orderItem.GetNumericId()));
				if (matchedLine == null)
				{
					//if there is no ExternalRef data, try to find the item by InventoryID, but if there are more than 1 item with the same InventoryID, we cannot match the correct one, in this case we should skip matching.
					var matchedItemsList = existingSalesQuote?.Details?.Where(x => x.InventoryID?.Value?.Trim() == detail?.InventoryID?.Value?.Trim() && (detail?.UOM == null || detail?.UOM.Value == x.UOM?.Value)).ToList();
					if (matchedItemsList.Count == 1)
						matchedLine = matchedItemsList.First();
				}

				if (matchedLine != null && !salesOrder.Details.Any(i => i.Id == matchedLine.Id))
				{
					detail.Id = matchedLine.Id;
				}
			}

			if (detail.Id == null && inventoryItemResult.ItemStatus.IsIn(BCINItemStatus.Inactive, BCINItemStatus.NoSales, BCINItemStatus.ToDelete))
				throw new PXException(BCMessages.InvalidItemStatus, inventoryItemResult.InventoryCD, BCINItemStatus.Convert(inventoryItemResult.ItemStatus));

			salesOrder.Details.Add(detail);
		}

		return totalLineDiscount;
	}

	/// <summary>
	/// Returns the monetary amount from the <see cref="MoneyBag"/> in the specified operational currency.
	/// If the <paramref name="operationalCurrency"/> matches the <see cref="MoneyBag.ShopMoney"/> currency code,
	/// the shop money amount is returned; otherwise, the presentment money amount is returned.
	/// If neither is available, returns <c>decimal.Zero</c>.
	/// </summary>
	/// <param name="bag">The <see cref="MoneyBag"/> containing shop and presentment money values.</param>
	/// <param name="operationalCurrency">The currency code to use for selecting the amount.</param>
	/// <returns>The monetary amount in the specified operational currency, or <c>decimal.Zero</c> if not available.</returns>
	protected decimal MoneyToUse(MoneyBag bag, string operationalCurrency)
	{
		return (string.Equals(bag.ShopMoney?.CurrencyCode, operationalCurrency) && !string.IsNullOrWhiteSpace(operationalCurrency)
				? bag.ShopMoney
				: bag.PresentmentMoney)?.Amount ?? decimal.Zero;
	}

	/// <summary>
	/// Maps the shipping settings from the external draft order data to the sales order.
	/// This method attempts to resolve the shipping method and zone from the external data,
	/// applies the appropriate mappings, and sets the shipping-related fields on the sales order.
	/// If a mapping is missing or incomplete, an exception is thrown to indicate the error.
	/// </summary>
	/// <param name="helper">The Shopify helper instance for utility operations.</param>
	/// <param name="externalData">The external draft order data from Shopify.</param>
	/// <param name="salesOrder">The sales order entity to update with shipping settings.</param>
	/// <param name="cancellationToken">A cancellation token for the asynchronous operation.</param>
	/// <exception cref="PXException">
	/// Thrown if a required shipping mapping is missing or incomplete.
	/// </exception>
	protected virtual async Task MapShippingsetting(SPHelper helper, DraftOrderDataGQL externalData, SalesOrder salesOrder, CancellationToken cancellationToken)
	{
		salesOrder.ShippingSettings = new ShippingSettings();
		PXCache cache = base.Caches[typeof(BCShippingMappings)];

		var shippingLine = externalData.ShippingLine;
		bool hasMappingError = false;
		string zoneName = string.Empty;
		string shippingMethod = shippingLine?.Title?.Trim() ?? string.Empty;
		if (shippingLine != null)
		{
			//To do AC-339320: Should change from rest API to GraphQL when Shopify has a solution for getting the Shipping zones and methods
			StoreShippingZones = StoreShippingZones ?? await StoreDataProvider.GetShippingZones(cancellationToken);
			BCShippingMappings mappingValue = null;

			// for Delivery method Pickp Shipping address is not present in that case keep shippingzone as empty.
			if (externalData.ShippingAddress != null)
			{
				//Compare ShippingZones data to find ShippingMapping record first, and then search wtih ShippingLine data again if no record is found.
				ShippingZoneData shippingZone = StoreShippingZones.FirstOrDefault(storeShippingZone =>
					storeShippingZone.Countries?.Any(country => string.Equals(country.Code, externalData.ShippingAddress.CountryCode, StringComparison.OrdinalIgnoreCase)
						&& country.Provinces.Any(province => string.Equals(province.Code, externalData.ShippingAddress.ProvinceCode, StringComparison.OrdinalIgnoreCase))) == true)
				?? StoreShippingZones.FirstOrDefault(shippingZoneData => shippingZoneData.Countries?.Any(c => c.Code == "*") == true);
				zoneName = shippingZone != null ? shippingZone.Name?.Trim() : shippingLine.Code ?? string.Empty;
			}
			mappingValue = helper.ShippingMethods().FirstOrDefault(m =>
					string.Equals(m.ShippingZone, zoneName, StringComparison.OrdinalIgnoreCase)
					&& string.Equals(m.ShippingMethod, shippingMethod, StringComparison.OrdinalIgnoreCase));
			if (mappingValue != null)
			{
				if (mappingValue.Active == true && mappingValue.CarrierID == null)
				{
					hasMappingError = true;
				}
				else if (mappingValue.Active == true && mappingValue.CarrierID != null)
				{
					salesOrder.ShipVia = salesOrder.ShippingSettings.ShipVia = mappingValue.CarrierID.ValueField();
					salesOrder.ShippingSettings.ShippingZone = mappingValue.ZoneID.ValueField();
					salesOrder.ShippingSettings.ShippingTerms = mappingValue.ShipTermsID.ValueField();
				}
			}
			else
			{
				hasMappingError = true;
				BCShippingMappings inserted = new BCShippingMappings() { BindingID = Operation.Binding, ShippingZone = zoneName, ShippingMethod = shippingMethod, Active = true };
				cache.Insert(inserted);
			}
		}

		if (cache.Inserted.Count() > 0)
			cache.Persist(PXDBOperation.Insert);
		if (hasMappingError)
		{
			throw new PXException(ShopifyMessages.DraftOrderShippingMappingIsMissing, zoneName, shippingMethod);
		}
	}

	/// <summary>
	/// Maps the billing address and contact information from the external draft order data to the sales order.
	/// This method sets the <see cref="SalesOrder.BillToAddress"/> and <see cref="SalesOrder.BillToContact"/> fields
	/// based on the available billing and shipping address data from the external order, as well as the resolved customer information.
	/// If the billing address is not provided, it attempts to use the shipping address or the customer's default address.
	/// The method also determines whether the billing address and contact should be overridden in the sales order
	/// by comparing them to the existing customer address and contact records.
	/// </summary>
	/// <param name="externalData">The external draft order data containing billing and shipping address information.</param>
	/// <param name="salesOrder">The sales order entity to update with billing address and contact information.</param>
	/// <param name="result">
	/// The <see cref="Result"/> object containing resolved billing information, including the customer, address, and contact.
	/// </param>
	protected virtual void MapBillingAddressAndContact(DraftOrderDataGQL externalData, SalesOrder salesOrder, Result result)
	{
		salesOrder.BillToAddress = new Core.API.Address();
		salesOrder.BillToContact = new DocContact();

		if (externalData.BillingAddress == null && externalData.ShippingAddress != null)
		{
			salesOrder.BillToAddress.AddressLine1 = salesOrder.ShipToAddress.AddressLine1;
			salesOrder.BillToAddress.AddressLine2 = salesOrder.ShipToAddress.AddressLine2;
			salesOrder.BillToAddress.City = salesOrder.ShipToAddress.City;
			salesOrder.BillToAddress.Country = salesOrder.ShipToAddress.Country;
			salesOrder.BillToAddress.State = salesOrder.ShipToAddress.State;
			salesOrder.BillToAddress.PostalCode = salesOrder.ShipToAddress.PostalCode;

			salesOrder.BillToContact.Phone1 = salesOrder.ShipToContact.Phone1;
			salesOrder.BillToContact.Email = salesOrder.ShipToContact.Email;
			salesOrder.BillToContact.BusinessName = salesOrder.ShipToContact.BusinessName;
			salesOrder.BillToContact.Attention = salesOrder.ShipToContact.Attention;
		}
		else if (externalData.BillingAddress != null)
		{
			if (!string.IsNullOrEmpty(externalData.BillingAddress.ProvinceCode) && externalData.BillingAddress.ProvinceCode.Equals(externalData.ShippingAddress?.ProvinceCode))
			{
				salesOrder.BillToAddress.State = salesOrder.ShipToAddress.State;
			}
			MapAddress(externalData.BillingAddress, salesOrder.BillToAddress, salesOrder.BillToContact, externalData.Email);
		}
		else if (externalData.BillingAddress == null && externalData.Customer?.DefaultAddress != null)
		{
			if (!string.IsNullOrEmpty(externalData.Customer.DefaultAddress.ProvinceCode) &&
	externalData.Customer.DefaultAddress.ProvinceCode.Equals(externalData.ShippingAddress?.ProvinceCode))
			{
				salesOrder.BillToAddress.State = salesOrder.ShipToAddress.State;
			}

			MapAddress(externalData.Customer.DefaultAddress, salesOrder.BillToAddress, salesOrder.BillToContact, externalData.Email);
		}

		salesOrder.BillToContactOverride = true.ValueField();
		salesOrder.BillToAddressOverride = true.ValueField();
		PX.Objects.AR.Customer customer = result?.BillingResult?.GetItem<PX.Objects.AR.Customer>();

		if (customer?.BAccountID != GetBindingExt<BCBindingExt>()?.GuestCustomerID)
		{
			var address = result?.BillingResult?.GetItem<PX.Objects.CR.Address>();
			if (address != null && CompareAddress(salesOrder.BillToAddress, address))
				salesOrder.BillToAddressOverride = false.ValueField();

			var contact = result?.BillingResult?.GetItem<PX.Objects.CR.Contact>();
			if (contact != null && CompareContact(salesOrder.BillToContact, contact))
				salesOrder.BillToContactOverride = false.ValueField();
		}
	}

	/// <summary>
	/// Compares the properties of a mapped address with an existing address to determine if they are equivalent.
	/// </summary>
	/// <param name="mappedAddress">The mapped address to be compared.</param>
	/// <param name="address">The address to compare against.</param>
	/// <returns>True if all properties of the addresses match; otherwise, false.</returns>
	protected bool CompareAddress(Core.API.Address mappedAddress, PX.Objects.CR.Address address)
	{
		return Compare(mappedAddress.City?.Value, address.City)
			&& Compare(mappedAddress.Country?.Value, address.CountryID)
			&& Compare(mappedAddress.State?.Value, address.State)
			&& Compare(mappedAddress.AddressLine1?.Value, address.AddressLine1)
			&& Compare(mappedAddress.AddressLine2?.Value, address.AddressLine2)
			&& Compare(mappedAddress.PostalCode?.Value, address.PostalCode);
	}

	/// <summary>
	/// Compares the properties of a mapped contact with an existing contact or location to determine if they are equivalent.
	/// </summary>
	/// <param name="mappedContact">The mapped contact to be compared.</param>
	/// <param name="contact">The contact to compare against.</param>
	/// <param name="location">An optional location object to compare against in case the contact's business name matches the location's description.</param>
	/// <returns>True if all properties of the contact match; otherwise, false.</returns>
	protected bool CompareContact(DocContact mappedContact, PX.Objects.CR.Contact contact, PX.Objects.CR.Location location = null)
	{
		return (Compare(mappedContact.BusinessName?.Value, contact.FullName) || Compare(mappedContact.BusinessName?.Value, location?.Descr))
			&& Compare(mappedContact.Attention?.Value, contact.Attention)
			&& Compare(mappedContact.Email?.Value, contact.EMail)
			&& Compare(mappedContact.Phone1?.Value, contact.Phone1);
	}

	/// <summary>
	/// Compares two strings for equality, ignoring case and trimming any leading or trailing whitespace.
	/// </summary>
	/// <param name="value1">The first string to compare.</param>
	/// <param name="value2">The second string to compare.</param>
	/// <returns>True if the strings are equal (case-insensitive and after trimming); otherwise, false.</returns>
	protected bool Compare(string value1, string value2)
	{
		return string.Equals(value1?.Trim() ?? string.Empty, value2?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
	}

	/// <summary>
	/// Maps the shipping address and contact information from the external draft order data to the sales order.
	/// This method sets the <see cref="SalesOrder.ShipToAddress"/> and <see cref="SalesOrder.ShipToContact"/> fields
	/// based on the available shipping address data from the external order, as well as the resolved customer information.
	/// If the shipping address is not provided, it attempts to use the customer's default address or the billing address.
	/// The method also determines whether the shipping address and contact should be overridden in the sales order
	/// by comparing them to the existing customer address and contact records.
	/// </summary>
	/// <param name="externalData">The external draft order data containing shipping address information.</param>
	/// <param name="salesOrder">The sales order entity to update with shipping address and contact information.</param>
	/// <param name="result">
	/// The <see cref="Result"/> object containing resolved shipping information, including the customer, address, and contact.
	/// </param>
	protected virtual void MapShippingAddressAndContact(DraftOrderDataGQL externalData, SalesOrder salesOrder, Result result)
	{
		PX.Objects.AR.Customer customer = result?.BillingResult.GetItem<PX.Objects.AR.Customer>();

		salesOrder.ShipToAddressOverride = true.ValueField();
		salesOrder.ShipToContactOverride = true.ValueField();
		if (externalData.ShippingAddress != null)
		{
			salesOrder.ShipToAddress = new();
			salesOrder.ShipToContact = new();
			MapAddress(externalData.ShippingAddress, salesOrder.ShipToAddress, salesOrder.ShipToContact, externalData.Email);
			if (customer.BAccountID != GetBindingExt<BCBindingExt>()?.GuestCustomerID)
			{
				var address = result?.ShippingResult?.GetItem<PX.Objects.CR.Address>();
				if (address != null && CompareAddress(salesOrder.ShipToAddress, address))
					salesOrder.ShipToAddressOverride = false.ValueField();

				PX.Objects.CR.Contact contact = result?.ShippingResult?.GetItem<PX.Objects.CR.Contact>();
				PX.Objects.CR.Location location = result?.ShippingResult?.GetItem<PX.Objects.CR.Location>();
				if (contact != null && CompareContact(salesOrder.ShipToContact, contact, location))
					salesOrder.ShipToContactOverride = false.ValueField();
			}
		}
		else
		{
			salesOrder.ShipToAddress = new()
			{
				AddressLine1 = string.Empty.ValueField(),
				AddressLine2 = string.Empty.ValueField(),
				City = string.Empty.ValueField(),
				State = string.Empty.ValueField(),
				PostalCode = string.Empty.ValueField(),
				Country = (externalData.Customer?.DefaultAddress?.CountryCode ??
					externalData.Customer?.Addresses?.FirstOrDefault()?.CountryCode
					?? result?.BillingResult?.GetItem<PX.Objects.CR.Address>()?.CountryID)?.ValueField()
			};

			salesOrder.ShipToContact = new()
			{
				Phone1 = string.Empty.ValueField(),
				Email = string.Empty.ValueField(),
				Attention = string.Empty.ValueField(),
				BusinessName = string.Empty.ValueField()
			};
		}
	}

	/// <summary>
	/// Maps the external mailing address and contact information to the internal address and contact objects.
	/// </summary>
	/// <param name="externalAddress">The external mailing address to map from (Shopify format).</param>
	/// <param name="addressToMap">The internal address object to populate (Acumatica format).</param>
	/// <param name="contactToMap">The internal contact object to populate (Acumatica format).</param>
	/// <param name="email">The email address to assign to the contact.</param>
	protected virtual void MapAddress(MailingAddress externalAddress, Core.API.Address addressToMap, DocContact contactToMap, string email)
	{
		addressToMap.AddressLine1 = (externalAddress.Address1 ?? string.Empty).ValueField();
		addressToMap.AddressLine2 = (externalAddress.Address2 ?? string.Empty).ValueField();
		addressToMap.City = externalAddress.City.ValueField();
		addressToMap.Country = externalAddress.CountryCode.ValueField();
		addressToMap.State = addressToMap.State ?? (!string.IsNullOrEmpty(externalAddress.CountryCode) && !string.IsNullOrEmpty(externalAddress.ProvinceCode)
								? GetHelper<SPHelper>().SearchStateID(externalAddress.CountryCode, externalAddress.Province, externalAddress.ProvinceCode)?.ValueField()
								: string.Empty.ValueField());
		addressToMap.PostalCode = externalAddress.Zip?.ToUpperInvariant()?.ValueField();

		contactToMap.Phone1 = externalAddress.Phone.ValueField();
		contactToMap.Email = email.ValueField();
		contactToMap.Attention = externalAddress.Name.ValueField();
		contactToMap.BusinessName = externalAddress.Company.ValueField();
	}

	/// <summary>
	/// Get the matching Location from the Customer addresses list
	/// </summary>
	/// <param name="data">The GraphQL order data</param>
	/// <returns>The matching location data from the customer's addresses list, or null if no match is found.</returns>
	protected virtual MailingAddress GetMatchingLocation(DraftOrderDataGQL data)
	{
		//Find proper location by all fields.
		return data.Customer.Addresses?.FirstOrDefault(x => x.IsEquivalentTo(data.ShippingAddress));
	}

	/// <summary>
	/// Maps the customer order field for import.
	/// Sets the <see cref="SalesOrder.CustomerOrder"/> to the PO number for B2B orders, or to the order name for non-B2B orders.
	/// </summary>
	/// <param name="orderData">The external order entity.</param>
	/// <param name="salesOrder">The ERP sales order entity to update.</param>
	public virtual void MapCustomerOrderForImport(DraftOrderDataGQL orderData, SalesOrder salesOrder)
	{
		if (orderData.PurchasingEntity?.Company is null)
			salesOrder.CustomerOrder = orderData.Name.ValueField();
		else
			salesOrder.CustomerOrder = orderData.PONumber.ValueField(createValueObjIfNull: true);
	}

	/// <summary>
	/// Maps external references from the Shopify draft order to the Acumatica sales order.
	/// <para>
	/// This method sets the external reference, original order flag, origin, external quote number, and external quote status
	/// on the <paramref name="salesOrder"/> entity using the provided binding and external draft order data.
	/// </para>
	/// </summary>
	/// <param name="binding">
	/// The <see cref="BCBinding"/> configuration representing the current store connection.
	/// Used to determine the binding name for external references.
	/// </param>
	/// <param name="id">
	/// The external order ID from Shopify.
	/// </param>
	/// <param name="salesOrder">
	/// The <see cref="SalesOrder"/> entity to update with external reference information.
	/// </param>
	/// <param name="externalData">
	/// The <see cref="DraftOrderDataGQL"/> object containing the external draft order data from Shopify.
	/// Used to extract the quote number and status.
	/// </param>
	public virtual void MapExternalReferences(BCBinding binding, string id, SalesOrder salesOrder, DraftOrderDataGQL externalData)
	{
		salesOrder.ExternalRef = APIHelper.ReferenceMake(id, binding.BindingName).ValueField();
		salesOrder.ExternalOrderOriginal = true.ValueField();
		salesOrder.ExternalOrderOrigin = binding.BindingName.ValueField();
		salesOrder.ExternalQuoteNbr = externalData.Name.ValueField();
		salesOrder.ExternalQuoteStatus = externalData.Status.ToEnumMemberAttrValue().ValueField();
	}

	/// <summary>
	/// Maps the order creation date and requested date to the sales order.
	/// </summary>
	/// <param name="bindingExt">The binding extension containing time zone information.</param>
	/// <param name="dateCreatedAt">The order creation date in UTC.</param>
	/// <param name="salesOrder">The ERP sales order entity to update.</param>
	public virtual void MapDates(BCBindingExt bindingExt, DateTime? dateCreatedAt, SalesOrder salesOrder)
	{
		var date = dateCreatedAt.ToDate(false, PXTimeZoneInfo.FindSystemTimeZoneById(bindingExt?.OrderTimeZone));
		if (date.HasValue)
			salesOrder.Date = new DateTime(date.Value.Date.Ticks).ValueField();
		salesOrder.RequestedOn = salesOrder.Date;
	}

	/// <summary>
	/// Maps the customer and location for the sales order using customer information.
	/// Resolves the customer and location, validates the customer, and sets the corresponding fields on the sales order.
	/// </summary>
	/// <param name="bucket">The entity bucket containing order and customer information.</param>
	/// <param name="cbapi">The contract-based API service.</param>
	/// <param name="bindingExt">The binding extension.</param>
	/// <param name="existingSalesOrder">The existing sales order, if any.</param>
	/// <param name="branch">The branch information.</param>
	/// <returns>A <see cref="Result"/> object containing the mapping results.</returns>
	public virtual Result MapCustomerAndLocationByCustomer(SPSalesQuoteEntityBucket bucket, ICBAPIService cbapi, BCBindingExt bindingExt,
		SalesOrder existingSalesOrder, Branch branch)
	{
		Result result = new();
		SalesOrder salesOrder = bucket.SalesQuote.Local;
		DraftOrderDataGQL externalData = bucket.SalesQuote.Extern;

		OrderCustomerData orderCustomerData = new()
		{
			Email = externalData.Email,
			Phone = externalData.Phone,
			ExternalCustomerId = externalData.Customer?.GetNumericId(),
			CustomerFirstName = externalData.Customer?.FirstName,
			CustomerLastName = externalData.Customer?.LastName,
			CustomerPhone = externalData.Customer?.Phone,
			ERPCustomerID = existingSalesOrder?.CustomerID?.Value,
		};

		result.BillingResult = CustomerLocationResolverService.ResolveCustomerForOrder(bucket.Customer, orderCustomerData, this);
		PX.Objects.AR.Customer? customer = result?.BillingResult?.GetItem<PX.Objects.AR.Customer>();
		if (customer == null)
		{
			customer = GuestCustomerService?.GetGuestCustomer(this, cbapi, bindingExt);
			if (customer == null) throw new PXException(ShopifyMessages.NoGuestCustomer);

			result = new()
			{
				BillingResult = new(customer, null, null)
			};
		}

		ValidateCustomer(externalData.Customer?.GetNumericId(), branch?.BaseCuryID, salesOrder, customer);

		salesOrder.CustomerID = customer.AcctCD?.Trim().ValueField();
		if (customer != null && bucket.Location != null)
		{
			result.ShippingResult = CustomerLocationResolverService.ResolveLocationForCustomer(bucket.Location, customer, this);
			Location? location = result?.ShippingResult?.GetItem<Location>();
			if (location != null)
				salesOrder.LocationID = location.LocationCD?.Trim().ValueField();
		}

		return result;
	}

	/// <summary>
	/// Validates the customer for the sales order.
	/// Checks customer status and currency compatibility.
	/// </summary>
	/// <param name="externID">The external customer ID.</param>
	/// <param name="branchCuryID">The branch base currency ID.</param>
	/// <param name="salesOrder">The sales order being validated.</param>
	/// <param name="customer">The customer to validate.</param>
	/// <exception cref="PXException">Thrown if the customer is not active or currency does not match.</exception>
	public virtual void ValidateCustomer(string externID, string branchCuryID, SalesOrder salesOrder, PX.Objects.AR.Customer customer)
	{
		if (customer.Status != PX.Objects.AR.CustomerStatus.Active)
			throw new PXException(BCMessages.CustomerNotActive, externID);

		if (customer.CuryID == null)
		{
			if (branchCuryID != salesOrder.CurrencyID.Value)
				throw new PXException(BCMessages.OrderCurrencyNotMatchBaseCurrency, salesOrder.CurrencyID.Value, branchCuryID, customer.AcctCD);
		}
		else if (customer.CuryID != salesOrder.CurrencyID.Value && !customer.AllowOverrideCury.Value)
			throw new PXException(BCMessages.OrderCurrencyNotMathced, salesOrder.CurrencyID.Value, customer.CuryID);
	}

	/// <summary>
	/// Maps the customer and location for the sales order using company information.
	/// Resolves the company, contact, and location, validates the customer, and sets the corresponding fields on the sales order.
	/// </summary>
	/// <param name="bucket">The entity bucket containing order and company information.</param>
	/// <param name="branch">The branch information.</param>
	/// <returns>A <see cref="Result"/> object containing the mapping results.</returns>
	/// <exception cref="PXException">Thrown if the company, contact, or location is not synchronized.</exception>
	public virtual Result MapCustomerAndLocationByCompany(SPSalesQuoteEntityBucket bucket, Branch branch)
	{
		Result result = new();
		SalesOrder salesOrder = bucket.SalesQuote.Local;
		DraftOrderDataGQL externalData = bucket.SalesQuote.Extern;
		Guid? companyLocalID = bucket.Company.LocalID;
		Guid? contactLocalID = bucket.Company.Details?.FirstOrDefault(x => x.EntityType == BCEntitiesAttribute.CompanyContact
	&& string.Equals(x.ExternID.KeySplit(0), externalData.Customer?.GetNumericId()))?.LocalID;
		Guid? locationLocalID = bucket.Company.Details?.FirstOrDefault(x => x.EntityType == BCEntitiesAttribute.CompanyLocation
	&& string.Equals(x.ExternID, externalData.PurchasingEntity.CompanyLocation.GetNumericId()))?.LocalID;

		//If any companyLocalID,contactLocalID,locationLocalID is null, that means the company doesn't import correctly, should throw error to user.
		if (companyLocalID == null || locationLocalID == null)
		{
			throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyNotSyncronized, bucket.Company.ExternID));
		}

		if (contactLocalID == null)
		{
			string contactNameWithID = $"{externalData.Customer.FirstName} {externalData.Customer.LastName} ({externalData.Customer?.GetNumericId()})";
			throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyContactNotSyncronized, contactNameWithID, externalData.PurchasingEntity.CompanyLocation.GetNumericId()));
		}

		result.BillingResult = CustomerLocationResolverService.ResolveCompanyByCompanyAndContactId(bucket.Company.ExternID, companyLocalID, contactLocalID, this);
		PX.Objects.AR.Customer customer = result.BillingResult?.GetItem<PX.Objects.AR.Customer>();

		ValidateCustomer(bucket.Company?.ExternID, branch?.BaseCuryID, salesOrder, customer);

		salesOrder.CustomerID = customer.AcctCD?.Trim().ValueField();
		salesOrder.ContactID = result.BillingResult?.GetItem<PX.Objects.CR.Contact>()?.ContactID?.ToString().ValueField();
		result.ShippingResult = CustomerLocationResolverService.GetLocationByID(locationLocalID, this);
		Location? location = result.ShippingResult?.GetItem<Location>();

		if (location != null)
			salesOrder.LocationID = location.LocationCD?.Trim().ValueField();

		return result;
	}

	#endregion

	/// <inheritdoc/>
	public async override Task SaveBucketImport(SPSalesQuoteEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
	{
		MappedSalesQuote obj = bucket.SalesQuote;
		BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
		SPHelper helper = GetHelper<SPHelper>();

		SalesOrder? existingOrder = existing?.Local != null ? ((MappedSalesQuote)existing).Local : null;
		// If custom mapped orderType, this will prevent attempt to modify existing SO type and following error
		if (existingOrder is not null)
		{
			if (obj.Extern.ExternalyDeleted)
			{
				CancelOrder(existing.SyncID, existingOrder);
				return;
			}

			obj.Local.OrderType = existingOrder?.OrderType;
		}

		SalesOrder impl;

		DetailInfo[] oldDetails = obj.Details.ToArray();
		obj.ClearDetails();

		//If we need to cancel the order in Acumatica
		//sort solines by deleted =true first because of api bug  in case if lines are deleted
		obj.Local.Details = [.. obj.Local.Details.OrderByDescending(o => o.Delete)];
		obj.Local.DiscountDetails = [.. obj.Local.DiscountDetails.OrderByDescending(o => o.Delete)];

		if (bindingExt.TaxSynchronization == true)
		{
			obj.AddDetail(BCEntitiesAttribute.TaxSynchronization, null, BCObjectsConstants.BCSyncDetailTaxSynced, true);
		}

		using (var transaction = new PXTransactionScope())
		{
			#region Taxes
			helper.LogTaxDetails(obj.SyncID, obj.Local);
			#endregion

			impl = cbapi.Put(obj.Local, obj.LocalID);

			bool shouldResyncOrder = obj?.Local?.Details.Sum(item => item?.DiscountAmount?.Value ?? decimal.Zero) != impl?.Details?.Sum(item => item?.DiscountAmount?.Value ?? decimal.Zero)
									&& GetHelper<SPHelper>().GetSOOrderType(impl.OrderType.Value)?.DisableAutomaticDiscountCalculation == false;
			if (shouldResyncOrder)
				impl = cbapi.Put<SalesOrder>(new() { Details = [.. obj!.Local.Details] }, obj.LocalID);

			#region Taxes
			await helper.ValidateTaxes(obj.SyncID, impl, obj.Local);
			#endregion

			transaction.Complete();
		}

		obj.ExternHash = obj.Extern.CalculateHash();
		obj.AddLocal(impl, impl.SyncID, impl.SyncTime);

		// Save Details
		if (bucket.Location?.Extern != null && bucket.Location?.ExternID != null)
		{
			obj.AddDetail(BCEntitiesAttribute.OrderAddress, impl.SyncID, bucket.Location.ExternID); //Shipment ID detail
		}

		#region Verify and Update Sync Details with Order Details Info

		UpdateSyncDetailsWithOrderDetails(bucket, impl, existing, oldDetails);

		#endregion

		await UpdateExternalOrderWithOrderData(bucket, impl, existing, cancellationToken);

		UpdateStatus(obj, operation);
	}

	/// <summary>
	/// Cancel order and mark status deleted
	/// </summary>
	/// <param name="syncId">Syncid of sync status</param>
	/// <param name="existingOrder">Existing Order></param>
	protected virtual void CancelOrder(int? syncId, SalesOrder? existingOrder)
	{
		cbapi.InvokeWithReturn<SalesOrder, CancelSalesOrder>(new SalesOrder() { Id = existingOrder?.Id, ExternalQuoteStatus = ShopifyCaptions.Deleted.ValueField() }, existingOrder.SyncID);
		UpdateSyncStatusRemoved(BCSyncStatus.PK.Find(this, syncId), BCSyncOperationAttribute.ExternDelete);
		return;
	}

	/// <summary>
	/// Updates the synchronization details
	/// </summary>
	/// <param name="bucket">The sales Quote bucket</param>
	/// <param name="order">The sales order in the ERP</param>
	/// <param name="existing">The existing mapped entity representing the external order data to be updated.</param>
	/// <param name="existingDetails">The current synchronization details</param>
	public virtual void UpdateSyncDetailsWithOrderDetails(SPSalesQuoteEntityBucket bucket, SalesOrder order, IMappedEntity existing, DetailInfo[] existingDetails)
	{
		foreach (var orderItem in bucket.SalesQuote.Extern.LineItemsList) //Line ID detail
		{
			SalesOrderDetail detail = null;
			detail = order.Details?.FirstOrDefault(x => x.NoteID.Value == existingDetails.FirstOrDefault(o => o.ExternID == orderItem.GetNumericId())?.LocalID);
			detail ??= order.Details?.FirstOrDefault(x => x.ExternalRef?.Value != null && x.ExternalRef?.Value == orderItem.GetNumericId());

			if (detail == null)
			{
				SearchInventoryItemOption searchInventoryItemOption = new()
				{
					ExternProductId = orderItem.ProductId,
					ExternVariantId = orderItem.VariantId,
					ExternSku = orderItem.Sku,
					ExternName = orderItem.Name,
					IsGiftCard = orderItem.IsGiftCard
				};
				string inventoryCD = GetHelper<SPHelper>().GetInventoryCDByExternID(searchInventoryItemOption).InventoryCD;
				detail = order.Details?.FirstOrDefault(x => !bucket.SalesQuote.Details.Any(o => x.NoteID.Value == o.LocalID) && x.InventoryID.Value == inventoryCD);
			}
			if (detail != null)
			{
				bucket.SalesQuote.AddDetail(BCEntitiesAttribute.OrderLine, detail.NoteID.Value, orderItem.GetNumericId());
				continue;
			}

			throw new PXException(BCMessages.CannotMapLines);
		}
	}

	/// <summary>
	/// Asynchronously updates an external order with the provided sales quote data, 
	/// using the specified mapped entity to ensure consistency between systems.
	/// </summary>
	/// <param name="bucket">The sales Quote bucket</param>
	/// <param name="order">The sales order in ERP.</param>
	/// <param name="existing">The existing mapped entity representing the external order data to be updated.</param>
	/// <param name="cancellationToken">An optional token used to cancel the operation if needed (default is no cancellation).</param>
	public virtual async Task UpdateExternalOrderWithOrderData(SPSalesQuoteEntityBucket bucket, SalesOrder order, IMappedEntity existing, CancellationToken cancellationToken = default)
	{
		DraftOrderDataGQL exportOrderData = new();
		DraftOrderDataGQL externalData = bucket.SalesQuote.Extern;
		exportOrderData.SetNumericIdToGid(bucket.SalesQuote.ExternID);
		string orderStatus = $"{ShopifyConstants.ERPOrderStatus} - {order.Status.Value}";

		if (externalData.Tags != null && externalData.Tags.Contains(orderStatus)
&& externalData.Tags.Contains(order.OrderNbr.Value))
			return;

		exportOrderData.Tags = bucket.SalesQuote.Extern.Tags ??= new();
		int index = exportOrderData.Tags.FindIndex(item => !string.IsNullOrEmpty(item)
					&& item.Contains(ShopifyConstants.ERPOrderStatus));

		if (index != -1)
			exportOrderData.Tags[index] = orderStatus;
		else
			exportOrderData.Tags.Add(orderStatus);

		// Add order number tag (avoid duplicates if needed)
		if (!exportOrderData.Tags.Contains(order.OrderNbr.Value))
			exportOrderData.Tags.Add(order.OrderNbr.Value);

		try
		{
			var returnOrderData = await DraftOrderProvider.UpdateDraftOrderAsync(exportOrderData, cancellationToken);
			if (returnOrderData.TotalPriceSet.ShopMoney.Amount == externalData.TotalPriceSet.ShopMoney.Amount)
				bucket.SalesQuote.ExternTimeStamp = returnOrderData?.UpdatedAt.ToDate(false);
		}
		catch (Exception ex)
		{
			Logger.LogCommerceWarning(
				BCLogScopeFactory.ForMappedEntity(Operation, bucket.SalesQuote),
				ex.Message);
		}
	}

	/// <inheritdoc/>
	public override List<(string fieldName, string fieldValue)> GetExternCustomFieldList(BCEntity entity, ExternCustomFieldInfo customFieldInfo)
	{
		if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
		{
			return [(BCConstants.MetafieldFormat, BCConstants.MetafieldFormat)];
		}
		if (customFieldInfo.Identifier.IsIn(BCConstants.OrderItemProperties, BCConstants.OrderItemPropertiesV2))
		{
			return [(nameof(API.GraphQL.Attribute.Name), nameof(API.GraphQL.Attribute.Name)), (nameof(API.GraphQL.Attribute.Value), nameof(API.GraphQL.Attribute.Value))];
		}
		return [];
	}

	/// <inheritdoc/>
	public override object GetSourceObjectImport(object currentTargetObject, IExternEntity data, BCEntityImportMapping mapping)
	{
		OrderDataGQL salesOrder = data as OrderDataGQL;
		if (mapping.SourceObject.Contains(BCConstants.LineItems) && mapping.TargetObject.Contains(BCConstants.Details))
		{
			var soline = (SalesOrderDetail)currentTargetObject;
			if (soline?.ExternalRef != null)
				return salesOrder?.LineItemsList?.FirstOrDefault(x => x.GetNumericId() == soline.ExternalRef.Value);
		}
		return base.GetSourceObjectImport(currentTargetObject, data, mapping);
	}

	/// <inheritdoc/>
	public override void ValidateExternCustomField(BCEntity entity, ExternCustomFieldInfo customFieldInfo, string sourceObject, string sourceField, string targetObject, string targetField, EntityOperationType direction)
	{
		//For item properties, skip validation
		if (customFieldInfo.Identifier.IsIn(BCConstants.OrderItemProperties, BCConstants.OrderItemPropertiesV2))
			return;
		//Skip formula expression
		if (direction == EntityOperationType.ImportMapping && sourceField.StartsWith("="))
			return;
		//Validate the field format
		var fieldStrGroup = direction == EntityOperationType.ImportMapping ? sourceField?.Split('.') : targetField?.Split('.');
		if (fieldStrGroup.Length == 2)
		{
			var keyFieldName = fieldStrGroup[0].Replace("[", "").Replace("]", "").Replace(" ", "");
			if (!string.IsNullOrWhiteSpace(keyFieldName) && string.Equals(keyFieldName, BCConstants.MetafieldFormat, StringComparison.OrdinalIgnoreCase) == false)
				return;
		}
		throw new PXException(BCMessages.InvalidFilter, direction == EntityOperationType.ImportMapping ? "Source" : "Target", BCConstants.MetafieldFormat);
	}

	/// <inheritdoc/>
	public override object GetExternCustomFieldValue(SPSalesQuoteEntityBucket entity, ExternCustomFieldInfo customFieldInfo, object sourceData, string sourceObject, string sourceField, out string displayName)
	{
		displayName = null;
		var formattedSourceObject = sourceObject.Replace(" -> ", ".");
		if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
		{
			var sourceinfo = sourceField.Split('.');
			var metafields = GetPropertyValue(sourceData, formattedSourceObject, out displayName);
			if (metafields != null && (metafields.GetType().IsGenericType && (metafields.GetType().GetGenericTypeDefinition() == typeof(List<>) || metafields.GetType().GetGenericTypeDefinition() == typeof(IList<>))))
			{
				var metafieldsList = (System.Collections.IList)metafields;
				if (sourceinfo.Length == 2)
				{
					var nameSpaceField = sourceinfo[0].Replace("[", "").Replace("]", "")?.Trim();
					var keyField = sourceinfo[1].Replace("[", "").Replace("]", "")?.Trim();
					foreach (object metaItem in metafieldsList)
					{
						if (metaItem is MetafieldGQL metaField)
						{
							if (metaField != null && string.Equals(metaField.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(metaField.Key, keyField, StringComparison.OrdinalIgnoreCase))
							{
								return metaField.Value;
							}
						}
					}

				}
			}
		}
		if (customFieldInfo.Identifier.IsIn(BCConstants.OrderItemProperties, BCConstants.OrderItemPropertiesV2))
		{
			return GetAttribute(customFieldInfo, sourceData, sourceField, ref displayName, formattedSourceObject);
		}
		return null;
	}

	private object GetAttribute(ExternCustomFieldInfo customFieldInfo, object sourceData, string sourceField, ref string displayName, string formattedSourceObject)
	{
		if (string.IsNullOrWhiteSpace(sourceField))
		{
			return GetPropertyValue(sourceData, formattedSourceObject[..formattedSourceObject.LastIndexOf($".{customFieldInfo.ObjectName}")], out displayName);
		}

		if (sourceData is DraftOrderLineItemDataGQL lineItem)
		{
			var propertyName = customFieldInfo.ObjectName;
			var propertyInfo = lineItem.GetType().GetProperty(propertyName);
			if (propertyInfo != null)
			{
				var propertiesList = propertyInfo.GetValue(lineItem) as IEnumerable<API.GraphQL.Attribute>;
				if (propertiesList.CheckedAny())
				{
					if (string.Equals(sourceField, nameof(API.GraphQL.Attribute.Name), StringComparison.OrdinalIgnoreCase))
						return propertiesList.FirstOrDefault()?.Name;
					else if (string.Equals(sourceField, nameof(API.GraphQL.Attribute.Value), StringComparison.OrdinalIgnoreCase))
						return propertiesList.FirstOrDefault()?.Value;
					else
						return propertiesList.FirstOrDefault(x => string.Equals(x.Name, sourceField, StringComparison.OrdinalIgnoreCase))?.Value;
				}
			}
		}

		return null;
	}

	/// <inheritdoc/>
	public override void SetExternCustomFieldValue(SPSalesQuoteEntityBucket entity, ExternCustomFieldInfo customFieldInfo, object targetData, string targetObject, string targetField, string sourceObject, object value, IMappedEntity existing = null)
	{
		if (value != PXCache.NotSetValue && value != null)
		{
			if (customFieldInfo.Identifier == BCConstants.ShopifyMetaFields)
			{
				var targetinfo = targetField?.Split('.');
				if (targetinfo.Length == 2)
				{
					var nameSpaceField = targetinfo[0].Replace("[", "").Replace("]", "")?.Trim();
					var keyField = targetinfo[1].Replace("[", "").Replace("]", "")?.Trim();
					OrderDataGQL data = (OrderDataGQL)entity.Primary.Extern;
					OrderDataGQL existingOrder = existing?.Extern as OrderDataGQL;

					var entityType = ShopifyGraphQLConstants.OWNERTYPE_ORDER;
					var metafieldValue = MetafieldsMappingService.GetFormattedMetafieldValue(entityType, nameSpaceField, keyField, Convert.ToString(value));

					var newMetaField = new MetafieldGQL()
					{
						Namespace = nameSpaceField,
						Key = keyField,
						Value = metafieldValue.Value,
						Type = metafieldValue.GetShopifyType()
					};
					if (customFieldInfo.ExternEntityType == typeof(OrderDataGQL))
					{
						var metaFieldList = data.MetafieldList ??= [];
						if (existingOrder != null && existingOrder.MetafieldList?.Count > 0)
						{
							var existedMetaField = existingOrder.MetafieldList.FirstOrDefault(
								x => string.Equals(x.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase)
									&& string.Equals(x.Key, keyField, StringComparison.OrdinalIgnoreCase));
							newMetaField.Id = existedMetaField?.Id;
						}
						var matchedData = metaFieldList.FirstOrDefault(x => string.Equals(x.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Key, keyField, StringComparison.OrdinalIgnoreCase));
						if (matchedData != null)
						{
							matchedData = newMetaField;
						}
						else
							metaFieldList.Add(newMetaField);

						data.MetafieldList = metaFieldList;
					}
				}
			}
		}
	}

	#region Export
	/// <inheritdoc/>
	public override Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}

	/// <inheritdoc/>
	public async override Task<EntityStatus> GetBucketForExport(SPSalesQuoteEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
	{
		SalesOrder impl = cbapi.GetByID<SalesOrder>(syncstatus.LocalID, GetCustomFieldsForExport());
		if (impl == null) return EntityStatus.None;

		MappedSalesQuote obj = bucket.SalesQuote = bucket.SalesQuote.Set(impl, impl.SyncID, impl.SyncTime);
		EntityStatus status = EnsureStatus(bucket.SalesQuote, SyncDirection.Export);

		if (status.IsNotIn(EntityStatus.Pending, EntityStatus.Synchronized))
			return status;

		Customer implCust = cbapi.Get<Customer>(new()
		{
			CustomerID = new()
			{ Value = impl.CustomerID.Value }
		});

		if (impl.CustomerID?.Value == null)
			throw new PXException(BCMessages.NoCustomerForOrder, obj.Local.OrderNbr.Value);

		var isIndividual = BCCustomerCategoryAttribute.IsIndividual(implCust?.CustomerCategory?.Value);
		var targetEntity = isIndividual ? BCEntitiesAttribute.Customer : BCEntitiesAttribute.Company;

		if (GetEntity(targetEntity)?.IsActive != true
			&& GetEntity(BCEntitiesAttribute.Order)?.Direction == BCSyncDirectionAttribute.Import)
			return status;

		//For individual customer order
		if (isIndividual)
		{
			PrepareCustomerEntity(bucket, implCust);
		}

		//For Company customer order
		else if (BCCustomerCategoryAttribute.IsOrganization(implCust?.CustomerCategory?.Value))
		{
			PrepareCompanyEntity(bucket, implCust);
		}
		return status;
	}

	/// <summary>
	/// Prepares the company entity for Export by
	/// ensuring that the company has a contact  synced to Shopify.
	/// </summary>
	/// <param name="bucket"></param>
	/// <param name="implCust"></param>
	/// <exception cref="PXException"></exception>
	protected virtual void PrepareCompanyEntity(SPSalesQuoteEntityBucket bucket, Customer implCust)
	{
		//if there is no Contact added in the order.
		if (bucket.SalesQuote.Local.ContactID?.Value == null)
			throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyOrderNoContact, bucket.SalesQuote.Local.OrderNbr.Value));

		//We cannot ensure all contacs/locations/roleAssignments belong to the Company have synced to Shopify in this moment, so we have to run Company sync first.
		MappedCompany mappedCompany = new MappedCompany(implCust, implCust.SyncID, implCust.SyncTime);
		EntityStatus companyStatus = EnsureStatus(mappedCompany, SyncDirection.Export);
		// needed in case company is changed
		if (companyStatus == EntityStatus.Pending)
			bucket.Company = mappedCompany;
	}

	/// <summary>
	/// Prepares the customer entity for Export by checking if it exists in the system.
	/// </summary>
	/// <param name="bucket"></param>
	/// <param name="implCust"></param>
	protected virtual void PrepareCustomerEntity(SPSalesQuoteEntityBucket bucket, Customer implCust)
	{
		BCSyncStatus customerStatus = PXSelectJoin<BCSyncStatus,
								InnerJoin<PX.Objects.AR.Customer, On<PX.Objects.AR.Customer.noteID, Equal<BCSyncStatus.localID>>>,
								Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
									And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
									And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
									And<PX.Objects.AR.Customer.acctCD, Equal<Required<PX.Objects.AR.Customer.acctCD>>>>>>>
									.Select(this, BCEntitiesAttribute.Customer, bucket.SalesQuote.Local.CustomerID?.Value);
		if (customerStatus == null || string.IsNullOrEmpty(customerStatus.ExternID) || customerStatus.LocalID == null)
		{
			MappedCustomer objCust = new(implCust, implCust.SyncID, implCust.SyncTime);
			EntityStatus custStatus = EnsureStatus(objCust, SyncDirection.Export);

			if (custStatus == EntityStatus.Pending)
				bucket.Customer = objCust;
		}
	}

	/// <inheritdoc/>
	public override Task SaveBucketExport(SPSalesQuoteEntityBucket bucket, IMappedEntity existing, string operation, CancellationToken cancellationToken = default)
	{
		throw new NotImplementedException();
	}
	#endregion

	#region Common
	/// <inheritdoc/>
	public async override Task<MappedSalesQuote> PullEntity(string externID, string externalInfo, CancellationToken cancellationToken = default)
	{
		DraftOrderDataGQL data = await DraftOrderProvider.GetDraftOrderByIDAsync(externID, cancellationToken);
		if (data == null)
			return null;

		return new(data, data.GetNumericId(), data.Name, data.UpdatedAt.ToDate(false));
	}

	/// <inheritdoc/>
	public override async Task<PullSimilarResult<MappedSalesQuote>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
	{
		string uniqueFieldValue = ((DraftOrderDataGQL)entity)?.GetNumericId();
		if (string.IsNullOrEmpty(uniqueFieldValue))
			return null;

		uniqueFieldValue = APIHelper.ReferenceMake(uniqueFieldValue, GetBinding().BindingName);
		List<MappedSalesQuote> result = [];
		List<string> orderTypes = [GetBindingExt<BCBindingShopify>()?.QuoteOrderType];

		SPHelper helper = GetHelper<SPHelper>();
		helper.TryGetCustomOrderTypeMappings(ref orderTypes);

		foreach (PX.Objects.SO.SOOrder item in helper.OrderByTypesAndCustomerRefNbr.Select(orderTypes.ToArray(), uniqueFieldValue))
		{
			SalesOrder data = new() { SyncID = item.NoteID, SyncTime = item.LastModifiedDateTime, ExternalRef = item.CustomerRefNbr?.ValueField() };
			result.Add(new MappedSalesQuote(data, data.SyncID, data.SyncTime));
		}
		return new PullSimilarResult<MappedSalesQuote>() { UniqueField = uniqueFieldValue, Entities = result };
	}

	/// <inheritdoc/>
	public async override Task<MappedSalesQuote> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
	{
		SalesOrder impl = cbapi.GetByID<SalesOrder>(localID);
		if (impl == null) return null;

		MappedSalesQuote obj = new(impl, impl.SyncID, impl.SyncTime);

		return obj;
	}
	#endregion
}
