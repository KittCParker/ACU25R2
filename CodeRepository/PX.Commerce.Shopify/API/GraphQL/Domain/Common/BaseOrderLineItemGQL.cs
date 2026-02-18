#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Shopify.API.GraphQL;

namespace PX.Commerce.Shopify.API;

/// <summary>
/// Represents base class for individual products and quantities purchased in the associated order.
/// </summary>
[GraphQLObject(NodeName = "lineItem")]
public class BaseOrderLineItemGQL : BCAPIEntity, INode
{
	/// <inheritdoc/>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Id, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Id { get; set; }

	/// <summary>
	/// The name of the product.
	/// </summary>
	[JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Name, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Name { get; set; }

	/// <summary>
	/// The number of products that were purchased.
	/// </summary>
	[JsonProperty("quantity")]
	[GraphQLField("quantity", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	[CommerceDescription(ShopifyCaptions.Quantity, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public int Quantity { get; set; }
}
