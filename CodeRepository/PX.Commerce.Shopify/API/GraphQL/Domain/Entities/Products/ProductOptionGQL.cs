#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a product option.
/// </summary>
[JsonObject(Description = "Product -> Product Option")]
[CommerceDescription(ShopifyCaptions.ProductOptions, FieldFilterStatus.Filterable, FieldMappingStatus.ImportAndExport)]
[GraphQLObject(TypeNameInNodeInterface = "ProductOption")]
public class ProductOptionGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets the default option for a product.
	/// </summary>
	/// <value>The default option for a product.</value>
	public static ProductOptionGQL? Default { get; } = new ProductOptionGQL { Name = ShopifyGraphQLConstants.DefaultVariantOptionName, OptionValues = [new ProductOptionValueGQL { Name = ShopifyGraphQLConstants.DefaultVariantOptionValue }] };

	/// <summary>
	/// Gets or sets the product option’s name.
	/// </summary>
	/// <value>The product option’s name.</value>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets all the corresponding option value objects to the product option, including values not assigned to any variants.
	/// </summary>
	/// <value>The option value objects.</value>
	[JsonProperty("optionValues")]
	[GraphQLField("optionValues", GraphQLConstants.DataType.Object, typeof(ProductOptionValueGQL))]
	public IEnumerable<ProductOptionValueGQL>? OptionValues { get; set; }

	/// <summary>
	/// Gets or sets the product option's position.
	/// </summary>
	/// <value>The product option's position.</value>
	[JsonProperty("position")]
	[GraphQLField("position", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int? Position { get; set; }

	/// <summary>
	/// Gets or sets the corresponding value to the product option name.
	/// </summary>
	/// <value>The corresponding value to the product option name.</value>
	[JsonProperty("values")]
	[GraphQLField("values", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public IEnumerable<string>? Values { get; set; }
}
