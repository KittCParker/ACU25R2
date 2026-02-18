using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Specifies the customer to delete by its ID.
/// </summary>
public class CustomerDeleteInput
{
	/// <summary>
	/// The ID of the customer to delete.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }
}
