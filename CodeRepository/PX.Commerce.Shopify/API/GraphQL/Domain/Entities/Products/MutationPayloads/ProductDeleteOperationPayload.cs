#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents details of an asynchronous ProductDelete mutation.
/// </summary>
public class ProductDeleteOperationPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the ID of the deleted product.
	/// </summary>
	/// <value>The ID of the deleted product.</value>
	[JsonProperty("deletedProductId")]
	[GraphQLField("deletedProductId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? DeletedProductId { get; set; }

	/// <summary>
	/// Gets or sets the product globally-unique identifier.
	/// </summary>
	/// <value>The product globally-unique identifier.</value>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Gets or sets the product on which the operation is being performed.
	/// </summary>
	/// <value>The product on which the operation is being performed.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Gets or sets the status of this operation.
	/// </summary>
	/// <value>The status of this operation.</value>
	/// <remarks>The list of constants is here <see cref="ProductOperationStatus"/>.</remarks>
	[JsonProperty("status")]
	[GraphQLField("status", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Status { get; set; }
}
