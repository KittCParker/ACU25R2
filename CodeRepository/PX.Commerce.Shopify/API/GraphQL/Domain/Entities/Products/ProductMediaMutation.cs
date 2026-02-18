#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents product media mutations for Shopify.
/// </summary>
public class ProductMediaMutation
{
	/// <summary>
	/// Gets or sets the payload for the "productCreateMedia" mutation.
	/// </summary>
	[JsonProperty("productCreateMedia")]
	public ProductCreateMediaPayload? ProductCreateMediaPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productUpdateMedia" mutation.
	/// </summary>
	[JsonProperty("productUpdateMedia")]
	public ProductUpdateMediaPayload? ProductUpdateMediaPayload { get; set; }

	/// <summary>
	/// Gets or sets the payload for the "productDeleteMedia" mutation.
	/// </summary>
	[JsonProperty("productDeleteMedia")]
	public ProductDeleteMediaPayload? ProductDeleteMediaPayload { get; set; }
}
