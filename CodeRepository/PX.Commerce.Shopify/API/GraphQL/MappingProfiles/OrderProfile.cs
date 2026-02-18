#nullable enable
using AutoMapper;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines the AutoMapper profile for the <see cref="OrderDataGQL"/>.
/// </summary>
public class OrderProfile : Profile
{
	/// <summary>
	/// Initializes a new instance of the <see cref="OrderProfile"/>.
	/// </summary>
	public OrderProfile()
	{
		AllowNullCollections = true;

		CreateMap<MetafieldGQL, MetafieldInput>()
			.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
			.ForMember(d => d.Namespace, o => o.MapFrom(s => s.Namespace))
			.ForMember(d => d.Value, o => o.MapFrom(s => s.Value))
			.ForMember(d => d.Key, o => o.MapFrom(s => s.Key))
			.ForMember(d => d.Type, o => o.MapFrom(s => s.Type))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<Money, MoneyInput>()
			.ForMember(d => d.Amount, o => o.MapFrom(s => s.Amount))
			.ForMember(d => d.CurrencyCode, o => o.MapFrom(s => s.CurrencyCode))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<MoneyBag, MoneyBagInput>()
			.ForMember(d => d.PresentmentMoney, o => {
				o.PreCondition(src => src.PresentmentMoney.CurrencyCode is not null);
				o.MapFrom(s => s.PresentmentMoney);})
			//.ForMember(d => d.PresentmentMoney, o => o.MapFrom(s => s.PresentmentMoney.CurrencyCode != null ? s.PresentmentMoney : null))
			.ForMember(d => d.ShopMoney, o => o.MapFrom(s => s.ShopMoney))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<MailingAddress, MailingAddressInput>()
			.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
			.ForMember(d => d.Address1, o => o.MapFrom(s => s.Address1))
			.ForMember(d => d.Address2, o => o.MapFrom(s => s.Address2))
			.ForMember(d => d.City, o => o.MapFrom(s => s.City))
			.ForMember(d => d.Company, o => o.MapFrom(s => s.Company))
			.ForMember(d => d.CountryCode, o => o.MapFrom(s => s.CountryCode))
			.ForMember(d => d.FirstName, o => o.MapFrom(s => s.FirstName))
			.ForMember(d => d.LastName, o => o.MapFrom(s => s.LastName))
			.ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone))
			.ForMember(d => d.ProvinceCode, o => o.MapFrom(s => s.ProvinceCode))
			.ForMember(d => d.Zip, o => o.MapFrom(s => s.Zip))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<Attribute, AttributeInput>()
			.ForMember(d => d.Key, o => o.MapFrom(s => s.Name))
			.ForMember(d => d.Value, o => o.MapFrom(s => s.Value))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<Attribute, PropertyInput>()
			.ForMember(d => d.Name, o => o.MapFrom(s => s.Name))
			.ForMember(d => d.Value, o => o.MapFrom(s => s.Value))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderTaxLineGQL, OrderCreateTaxLineInput>()
			.ForMember(d => d.ChannelLiable, o => o.MapFrom(s => s.ChannelLiable))
			.ForMember(d => d.Title, o => o.MapFrom(s => s.Title))
			.ForMember(d => d.PriceSet, o => o.MapFrom(s => s.PriceSet))
			.ForMember(d => d.Rate, o => o.MapFrom(s => s.Rate))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderShippingLineGQL, OrderCreateShippingLineInput>()
			.ForMember(d => d.Code, o => o.MapFrom(s => s.Code))
			.ForMember(d => d.Title, o => o.MapFrom(s => s.Title))
			.ForMember(d => d.PriceSet, o => o.MapFrom(s => s.OriginalPriceSet))
			.ForMember(d => d.Source, o => o.MapFrom(s => s.SourceName))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderDiscountCode, OrderCreateDiscountCodeInput>()
			.ConvertUsing((source, destination, context) => GetDiscountCodeMapping(source));

		CreateMap<CustomerDataGQL, OrderCreateCustomerInput>()
			.ConvertUsing((source, destination, context) =>
				new OrderCreateCustomerInput()
				{
					ToAssociate = new OrderCreateAssociateCustomerAttributesInput()
					{
						Id = source.Id
					}
				});

		CreateMap<OrderLineItemGQL, OrderCreateLineItemInput>()
			.ForMember(d => d.FulfillmentService, o => o.Ignore())
			.ForMember(d => d.GiftCard, o => o.MapFrom(s => s.IsGiftCard))
			.ForMember(d => d.PriceSet, o => o.MapFrom(s => s.OriginalUnitPriceSet))
			.ForMember(d => d.ProductId, o => o.MapFrom(s => s.Product.Id))
			.ForMember(d => d.Properties, o => o.MapFrom(s => s.CustomAttributes))
			.ForMember(d => d.Quantity, o => o.MapFrom(s => s.Quantity))
			.ForMember(d => d.RequiresShipping, o => o.MapFrom(s => s.RequiresShipping))
			.ForMember(d => d.Sku, o => o.MapFrom(s => s.Sku))
			.ForMember(d => d.Taxable, o => o.MapFrom(s => s.Taxable))
			.ForMember(d => d.TaxLines, o => o.MapFrom(s => s.TaxLines))
			.ForMember(d => d.Title, o => o.MapFrom(s => s.Title))
			.ForMember(d => d.VariantId, o => o.MapFrom(s => s.Variant.Id))
			.ForMember(d => d.VariantTitle, o => o.MapFrom(s => s.VariantTitle))
			.ForMember(d => d.Vendor, o => o.MapFrom(s => s.Vendor))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderTransactionGQL, OrderCreateOrderTransactionInput>()
			.ForMember(d => d.AmountSet, o => o.MapFrom(s => s.AmountSet))
			.ForMember(d => d.AuthorizationCode, o => o.MapFrom(s => s.AuthorizationCode))
			.ForMember(d => d.DeviceId, o => o.Ignore())
			.ForMember(d => d.Gateway, o => o.MapFrom(s => s.Gateway))
			.ForMember(d => d.GiftCardId, o => o.Ignore())
			.ForMember(d => d.Kind, o => o.MapFrom(s => s.Kind))
			.ForMember(d => d.LocationId, o => o.MapFrom(s => s.LocationId))
			.ForMember(d => d.ProcessedAt, o => o.MapFrom(s => s.ProcessedAt))
			.ForMember(d => d.ReceiptJson, o => o.Ignore())
			.ForMember(d => d.Status, o => o.MapFrom(s => s.Status))
			.ForMember(d => d.Test, o => o.MapFrom(s => s.Test))
			.ForMember(d => d.UserId, o => o.MapFrom(s => s.UserId))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderDataGQL, OrderCreateOrderInput>()
			.ForMember(d => d.BillingAddress, o => o.MapFrom(s => s.BillingAddress))
			.ForMember(d => d.BuyerAcceptsMarketing, o => o.Ignore())
			.ForMember(d => d.ClosedAt, o => o.Ignore())
			.ForMember(d => d.CompanyLocationId, o => o.MapFrom(s => s.PurchasingEntity.CompanyLocation.Id))
			.ForMember(d => d.Currency, o => o.MapFrom(s => s.Currency))
			.ForMember(d => d.CustomAttributes, o => o.MapFrom(s => s.CustomAttributes))
			.ForMember(d => d.Customer, o => o.MapFrom(s => s.Customer))
			.ForMember(d => d.DiscountCode, o => o.MapFrom(s => s.OrderDiscountCode))
			.ForMember(d => d.Email, o => o.MapFrom(s => s.Email))
			.ForMember(d => d.FinancialStatus, o => o.MapFrom(s => s.FinancialStatus))
			.ForMember(d => d.Fulfillment, o => o.Ignore())
			.ForMember(d => d.FulfillmentStatus, o => o.MapFrom(s => s.FulfillmentStatus))
			.ForMember(d => d.LineItems, o => o.MapFrom(s => s.LineItemsList))
			.ForMember(d => d.Metafields, o => o.MapFrom(s => s.MetafieldList))
			.ForMember(d => d.Name, o => o.MapFrom(s => s.Name))
			.ForMember(d => d.Note, o => o.MapFrom(s => s.Note))
			.ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone))
			.ForMember(d => d.PoNumber, o => o.MapFrom(s => s.PONumber))
			.ForMember(d => d.PresentmentCurrency, o => o.MapFrom(s => s.PresentmentCurrencyCode))
			.ForMember(d => d.ProcessedAt, o => o.MapFrom(s => s.ProcessedAt))
			.ForMember(d => d.ReferringSite, o => o.Ignore())
			.ForMember(d => d.ShippingAddress, o => o.MapFrom(s => s.ShippingAddress))
			.ForMember(d => d.ShippingLines, o => o.MapFrom(s => s.ShippingLinesList))
			.ForMember(d => d.SourceIdentifier, o => o.MapFrom(s => s.SourceIdentifier))
			.ForMember(d => d.SourceName, o => o.MapFrom(s => s.SourceName))
			.ForMember(d => d.SourceUrl, o => o.Ignore())
			.ForMember(d => d.Tags, o => o.MapFrom(s => s.TagsList))
			.ForMember(d => d.TaxLines, o => o.MapFrom(s => s.TaxLines))
			.ForMember(d => d.TaxesIncluded, o => o.MapFrom(s => s.TaxesIncluded))
			.ForMember(d => d.Transactions, o => o.MapFrom(s => s.Transactions))
			.ForMember(d => d.UserId, o => o.Ignore())
			.ForMember(d => d.Test, o => o.MapFrom(s => s.IsTestOrder))
			.ForMember(d => d.LocalID, o => o.Ignore())
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderDataGQL, OrderInput>()
			.ForMember(d => d.CustomAttributes, o => o.MapFrom(s => s.CustomAttributes))
			.ForMember(d => d.Email, o => o.MapFrom(s => s.Email))
			.ForMember(d => d.ID, o => o.MapFrom(s => s.Id))
			.ForMember(d => d.Metafields, o => o.MapFrom(s => s.MetafieldList))
			.ForMember(d => d.Note, o => o.MapFrom(s => s.Note))
			.ForMember(d => d.PoNumber, o => o.MapFrom(s => s.PONumber))
			.ForMember(d => d.ShippingAddress, o => o.MapFrom(s => s.ShippingAddress))
			.ForMember(d => d.Tags, o => o.MapFrom(s => s.TagsList))
			.ForMember(d => d.LocalID, o => o.Ignore())
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderDataGQL, OrderCloseInput>()
			.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderDataGQL, OrderOpenInput>()
			.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<OrderDataGQL, OrderCreateOptionsInput>()
			.ForMember(d => d.InventoryBehaviour, o => o.MapFrom(s => s.InventoryBehaviour))
			.ForMember(d => d.SendFulfillmentReceipt, o => o.MapFrom(s => s.SendFulfillmentReceipt))
			.ForMember(d => d.SendReceipt, o => o.MapFrom(s => s.SendReceipt))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
	}

	/// <summary>
	/// Maps the discount code from <see cref="OrderDiscountCode"/> to <see cref="OrderCreateDiscountCodeInput"/>.
	/// </summary>
	/// <param name="source">The source discount code.</param>
	/// <returns>The mapped discount code input.</returns>
	private static OrderCreateDiscountCodeInput GetDiscountCodeMapping(OrderDiscountCode source)
	{
		if (string.IsNullOrWhiteSpace(source?.Code) || source?.Type is null)
			return null!;

		return source.Type switch
		{
			DiscountTypeGQL.Percentage => new OrderCreateDiscountCodeInput
			{
				ItemPercentageDiscountCode = new()
				{
					Code = source.Code,
					Percentage = source.Amount,
				}
			},
			DiscountTypeGQL.Shipping => new OrderCreateDiscountCodeInput
			{
				FreeShippingDiscountCode = new()
				{
					Code = source.Code,
				},
			},
			DiscountTypeGQL.FixedAmount => new OrderCreateDiscountCodeInput
			{
				ItemFixedDiscountCode = new()
				{
					Code = source.Code,
					AmountSet = new()
					{
						ShopMoney = new()
						{
							Amount = source.Amount,
							CurrencyCode = source.CurrencyCode,
						},
					},
				},
			},
			_ => null!
		};
	}
}
