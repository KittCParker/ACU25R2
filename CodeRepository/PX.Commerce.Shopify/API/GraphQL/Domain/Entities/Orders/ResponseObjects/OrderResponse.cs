#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single order response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderResponse : IEntityResponse<OrderDataGQL>
{
	/// <inheritdoc/>
	[JsonProperty("order")]
	public OrderDataGQL? TEntityData { get; set; }
}
