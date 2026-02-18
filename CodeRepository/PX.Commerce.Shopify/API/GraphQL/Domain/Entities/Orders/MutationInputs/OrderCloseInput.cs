using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Specifies an open order to close.
/// </summary>
public class OrderCloseInput
{
	/// <summary>
	/// The ID of the order to close.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }
}
