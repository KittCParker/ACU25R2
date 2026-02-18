#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a country that is used to define a shipping zone.
/// </summary>
[GraphQLObject(NodeName = "deliveryCountry")]
public class DeliveryCountryGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets a two-letter country code in ISO 3166-1 alpha-2 standard.
	/// </summary>
	[JsonProperty("code")]
	[GraphQLField("code", GraphQLConstants.DataType.Object, typeof(DeliveryCountryCodeOrRestOfWorldGQL))]
	public DeliveryCountryCodeOrRestOfWorldGQL? Code { get; set; }

	/// <summary>
	/// Gets or sets the full name of the country.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the list of regions associated with this country.
	/// </summary>
	[JsonProperty("provinces")]
	[GraphQLField("provinces", GraphQLConstants.DataType.Object, typeof(DeliveryProvinceGQL))]
	public IEnumerable<DeliveryProvinceGQL>? Provinces { get; set; }
}
