#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The customer to associate to the order.
/// </summary>
public class OrderCreateCustomerInput
{
	/// <summary>
	/// An existing customer to associate with the order, specified by ID.
	/// </summary>
	[JsonProperty("toAssociate")]
	public OrderCreateAssociateCustomerAttributesInput? ToAssociate { get; set; }
}

