#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents product option mutations for Shopify.
/// </summary>
public class ProductOptionMutation
{
	/// <summary>
	/// Gets or sets the payload for the "productOptionsCreate" mutation.
	/// </summary>
	[JsonProperty("productOptionsCreate")]
	public ProductOptionsCreatePayload? ProductOptionsCreatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productOptionUpdate" mutation.
	/// </summary>
	[JsonProperty("productOptionUpdate")]
	public ProductOptionUpdatePayload? ProductUpdatePayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productOptionsDelete" mutation.
	/// </summary>
	[JsonProperty("productOptionsDelete")]
	public ProductOptionsDeletePayload? ProductOptionsDeletePayload { get; set; }
}
