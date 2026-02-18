using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Specifies the draft order to delete by its ID.
/// </summary>
public class DraftOrderDeleteInput
{
	/// <summary>
	/// The ID of the draft order to delete.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }
}
