#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The additional fees that have been applied to the order.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
[GraphQLObject(TypeNameInNodeInterface = "AdditionalFee")]
public class AdditionalFeeGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// The price of the additional fee.
	/// </summary>
	[JsonProperty("price")]
	[GraphQLField("price", GraphQLConstants.DataType.Object, typeof(MoneyBag))]
	public MoneyBag Price { get; set; } = new();

	/// <summary>
	/// The name of the additional fee.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// The tax amount of the order adjustment in shop and presentment currencies.
	/// </summary>
	[JsonProperty("taxLines")]
	[GraphQLField("taxLines", GraphQLConstants.DataType.Object, typeof(OrderTaxLineGQL))]
	public List<OrderTaxLineGQL> TaxLines { get; set; } = new();
}
