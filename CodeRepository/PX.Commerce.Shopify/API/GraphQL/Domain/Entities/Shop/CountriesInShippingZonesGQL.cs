#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the list of all the countries from the combined shipping zones for the shop.
/// </summary>
public class CountriesInShippingZonesGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the list of all the countries from all the combined shipping zones.
	/// </summary>
	[JsonProperty("countryCodes")]
	[GraphQLField("countryCodes", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public IEnumerable<string>? CountryCodes { get; set; }

	/// <summary>
	/// Gets or sets whether 'Rest of World' has been defined in any of the shipping zones.
	/// </summary>
	[JsonProperty("includeRestOfWorld")]
	[GraphQLField("includeRestOfWorld", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool IncludeRestOfWorld { get; set; }
}
