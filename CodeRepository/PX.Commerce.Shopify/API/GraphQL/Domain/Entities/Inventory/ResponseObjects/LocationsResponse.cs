#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of locations response from Shopify.
/// </summary>
public class LocationsResponse : IEntitiesResponses<LocationGQL, LocationsResponseData>
{
	/// <inheritdoc />
	[JsonProperty("locations")]
	public LocationsResponseData? TEntitiesData { get; set; }
}
