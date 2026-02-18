#nullable enable
using AutoMapper;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines the AutoMapper profile for the <see cref="CustomerDataGQL"/>.
/// </summary>
public class CustomerProfile : Profile
{
	/// <summary>
	/// Initializes a new instance of the <see cref="CustomerProfile"/>.
	/// </summary>
	public CustomerProfile()
	{
		AllowNullCollections = true;

		CreateMap<CustomerDataGQL, CustomerInput>()
		.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
		.ForMember(d => d.Email, o => o.MapFrom(s => s.Email))
		.ForMember(d => d.Locale, o => o.MapFrom(s => s.Locale))
		.ForMember(d => d.Note, o => o.MapFrom(s => s.Note))
		.ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone))
		.ForMember(d => d.TaxExempt, o => o.MapFrom(s => s.TaxExempt))
		.ForMember(d => d.FirstName, o => o.MapFrom(s => s.FirstName))
		.ForMember(d => d.LastName, o => o.MapFrom(s => s.LastName))
		.ForMember(d => d.Metafields, o => o.MapFrom(s => s.MetafieldNodes.Nodes))
		.ForMember(d => d.Tags, o => o.MapFrom(s => s.TagsList))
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

		CreateMap<MetafieldGQL, MetafieldInput>()
		.ForMember(d => d.Id, o => o.MapFrom(s => s.Id))
		.ForMember(d => d.Key, o => o.MapFrom(s => s.Key))
		.ForMember(d => d.Namespace, o => o.MapFrom(s => s.Namespace))
		.ForMember(d => d.Value, o => o.MapFrom(s => s.Value))
		.ForMember(d => d.Type, o => o.MapFrom(s => s.Type))
		.ForAllMembers(opts => opts.Condition((source, destination, context) => source != null));
	}
}
