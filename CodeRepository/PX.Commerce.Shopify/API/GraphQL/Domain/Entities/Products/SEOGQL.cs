#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents a query class for a SEO information of the product.
/// </summary>
public class SEOGQL : BCAPIEntity
{
	/// <summary>
	/// Gets or sets the SEO Description.
	/// </summary>
	/// <value>The SEO Description.</value>
	[JsonProperty("description")]
	[GraphQLField("description", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Description { get; set; }

	/// <summary>
	/// Gets or sets the SEO Title.
	/// </summary>
	/// <value>The SEO Title.</value>
	[JsonProperty("title")]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Title { get; set; }
}
