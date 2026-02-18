#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single order exchange response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderExchangeResponse : IEntityResponse<OrderExchangeGQL>
{
	/// <inheritdoc/>
	[JsonProperty("exchangeV2s")]
	public OrderExchangeGQL? TEntityData { get; set; }
}
