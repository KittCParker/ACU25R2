#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Marks an order as paid. You can only mark an order as paid if it isn't already fully paid.
/// </summary>
public class OrderMarkAsPaidInput
{
	/// <summary>
	/// The ID of the order to mark as paid.
	/// </summary>
	[JsonProperty("id")]
	public string Id { get; set; }
}
