#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of delivery profiles response from Shopify.
/// </summary>
public class DeliveryProfileGQLResponse : IEntitiesResponses<DeliveryProfileGQL, DeliveryProfilesGQLResponseData>
{
	/// <inheritdoc />
	[JsonProperty("deliveryProfiles")]
	public DeliveryProfilesGQLResponseData? TEntitiesData { get; set; }
}
