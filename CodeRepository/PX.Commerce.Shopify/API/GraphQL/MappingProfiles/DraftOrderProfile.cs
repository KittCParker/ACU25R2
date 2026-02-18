#nullable enable
using AutoMapper;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines the AutoMapper profile for the <see cref="DraftOrderProfile"/>.
/// </summary>
public class DraftOrderProfile : Profile
{
	/// <summary>
	/// Initializes a new instance of the <see cref="OrderProfile"/>.
	/// </summary>
	public DraftOrderProfile()
	{
		AllowNullCollections = true;

		CreateMap<MetafieldGQL, MetafieldInput>()
			.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
			.ForMember(d => d.Namespace, o => o.MapFrom(s => s.Namespace))
			.ForMember(d => d.Value, o => o.MapFrom(s => s.Value))
			.ForMember(d => d.Key, o => o.MapFrom(s => s.Key))
			.ForMember(d => d.Type, o => o.MapFrom(s => s.Type))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<MoneyBag, MoneyBagInput>()
			.ForMember(d => d.PresentmentMoney, o =>
			{
				o.PreCondition(src => src.PresentmentMoney.CurrencyCode is not null);
				o.MapFrom(s => s.PresentmentMoney);
			})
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

		CreateMap<DraftOrderLineItemDataGQL, OrderLineItemInput>()
			.ForMember(d => d.Quantity, o => o.MapFrom(s => s.Quantity))
			.ForMember(d => d.Sku, o => o.MapFrom(s => s.Sku))
			.ForMember(d => d.Title, o => o.MapFrom(s => s.Title))
			.ForMember(d => d.VariantId, o => o.MapFrom(s => s.Variant.Id))
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));

		CreateMap<DraftOrderDataGQL, DraftOrderInput>()
			.ForMember(d => d.BillingAddress, o => o.MapFrom(s => s.BillingAddress))
			.ForMember(d => d.CustomAttributes, o => o.MapFrom(s => s.CustomAttributes))
			.ForMember(d => d.Email, o => o.MapFrom(s => s.Email))
			.ForMember(d => d.LineItems, o => o.MapFrom(s => s.LineItemsList))
			.ForMember(d => d.Metafields, o => o.MapFrom(s => s.MetafieldList))
			.ForMember(d => d.Note, o => o.MapFrom(s => s.Note))
			.ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone))
			.ForMember(d => d.PoNumber, o => o.MapFrom(s => s.PONumber))
			.ForMember(d => d.ShippingAddress, o => o.MapFrom(s => s.ShippingAddress))
			.ForMember(d => d.ShippingLine, o => o.MapFrom(s => s.ShippingLine))
			.ForMember(d => d.Tags, o => o.MapFrom(s => s.Tags))
			.ForMember(d => d.LocalID, o => o.Ignore())
			.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
	}
}
