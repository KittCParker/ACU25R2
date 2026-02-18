#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// An existing customer to associate with the order, specified by ID.
/// </summary>
public class OrderCreateAssociateCustomerAttributesInput
{
	/// <summary>
	/// The email of the customer to associate to the order.
	/// </summary>
	[JsonProperty("email")]
	public string? Email { get; set; }

	/// <summary>
	/// The customer to associate to the order.
	/// </summary>
	[JsonProperty("id")]
	public string? Id { get; set; }
}

