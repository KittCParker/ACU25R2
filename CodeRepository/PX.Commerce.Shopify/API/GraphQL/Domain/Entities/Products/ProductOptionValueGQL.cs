#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a product option value.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "ProductOptionValue")]
public class ProductOptionValueGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the value that defines whether the product option value has any linked variants.
	/// </summary>
	/// <value>True if the product option value has any linked variants; otherwise - false.</value>
	[JsonProperty("hasVariants")]
	[GraphQLField("hasVariants", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool HasVariants { get; set; }

	/// <summary>
	/// Gets or sets the value of the linked metafield.
	/// </summary>
	/// <value>The value of the linked metafield.</value>
	[JsonProperty("linkedMetafieldValue")]
	[GraphQLField("linkedMetafieldValue", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? LinkedMetafieldValue { get; set; }

	/// <summary>
	/// Gets or sets the name of the product option value.
	/// </summary>
	/// <value>The name of the product option value.</value>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets the swatch associated with the product option value.
	/// </summary>
	/// <value>The swatch associated with the product option value.</value>
	[JsonProperty("swatch")]
	[GraphQLField("swatch", GraphQLConstants.DataType.Object, typeof(ProductOptionValueSwatchGQL))]
	public ProductOptionValueSwatchGQL? Swatch { get; set; }
}
