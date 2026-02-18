#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the location response from Shopify.
/// </summary>
public class LocationResponse : IEntityResponse<LocationGQL>
{
	/// <inheritdoc />
	[JsonProperty("location")]
	public LocationGQL? TEntityData { get; set; }
}
