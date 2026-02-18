#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single price list response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PriceListResponse : IEntityResponse<PriceListGQL>
{
	/// <inheritdoc/>
	[JsonProperty("priceList")]
	public PriceListGQL? TEntityData { get; set; }
}
