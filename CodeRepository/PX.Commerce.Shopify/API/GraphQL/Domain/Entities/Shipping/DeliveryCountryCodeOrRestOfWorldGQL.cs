#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the country code and whether the country is a part of the 'Rest Of World' shipping zone.
/// </summary>
public class DeliveryCountryCodeOrRestOfWorldGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the country code in the ISO 3166-1 alpha-2 format.
	/// </summary>
	[JsonProperty("countryCode")]
	[GraphQLField("countryCode", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? CountryCode { get; set; }

	/// <summary>
	/// Gets or sets whether the country is a part of the 'Rest of World' shipping zone.
	/// </summary>
	[JsonProperty("restOfWorld")]
	[GraphQLField("restOfWorld", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool IsRestOfWorld { get; set; }
}
