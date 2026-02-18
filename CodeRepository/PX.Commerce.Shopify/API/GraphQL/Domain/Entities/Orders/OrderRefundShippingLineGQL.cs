#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The application that created the order.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
[GraphQLObject(TypeNameInNodeInterface = "RefundShippingLine")]
public class OrderRefundShippingLineGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// The ShippingLine resource associated to the refunded shipping line item.
	/// </summary>
	[JsonProperty("shippingLine")]
	[GraphQLField("shippingLine", GraphQLConstants.DataType.Object, typeof(OrderShippingLineGQL))]
	public OrderShippingLineGQL? ShippingLine { get; set; }

	/// <summary>
	/// The subtotal amount of the refund shipping line in shop and presentment currencies.
	/// </summary>
	[JsonProperty("subtotalAmountSet")]
	[GraphQLField("subtotalAmountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag SubtotalAmountSet { get; set; } = new();

	/// <summary>
	/// The tax amount of the refund shipping line in shop and presentment currencies.
	/// </summary>
	[JsonProperty("taxAmountSet")]
	[GraphQLField("taxAmountSet", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag TaxAmountSet { get; set; } = new();
}
