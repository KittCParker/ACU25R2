#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a product option value swatch.
/// </summary>
public class ProductOptionValueSwatchGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the color representation of the swatch.
	/// </summary>
	/// <value>The color representation of the swatch.</value>
	[JsonProperty("color")]
	[GraphQLField("color", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Color { get; set; }

	/// <summary>
	/// Gets or sets the image representation of the swatch.
	/// </summary>
	/// <value>The image representation of the swatch.</value>
	[JsonProperty("image")]
	[GraphQLField("image", GraphQLConstants.DataType.Object, typeof(MediaImageGQL))]
	public MediaImageGQL? Image { get; set; }
}
