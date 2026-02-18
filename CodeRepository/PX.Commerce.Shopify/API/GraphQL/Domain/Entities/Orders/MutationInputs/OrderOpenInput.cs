using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Specifies a close order to open.
/// </summary>
public class OrderOpenInput
{
	/// <summary>
	/// The ID of the order to open.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }
}
