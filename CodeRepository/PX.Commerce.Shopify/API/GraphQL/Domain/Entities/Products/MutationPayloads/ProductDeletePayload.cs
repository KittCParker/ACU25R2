#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productDelete' mutation.
/// </summary>
[GraphQLObject(MutationName = "productDelete")]
public class ProductDeletePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the ID of the deleted product.
	/// </summary>
	/// <value>The ID of the deleted product.</value>
	[JsonProperty("deletedProductId")]
	[GraphQLField("deletedProductId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? DeletedProductId { get; set; }

	/// <summary>
	/// Gets or sets the product delete operation, returned when run in asynchronous mode.
	/// </summary>
	/// <value>The product delete operation, returned when run in asynchronous mode.</value>
	[JsonProperty("productDeleteOperation")]
	[GraphQLField("productDeleteOperation", GraphQLConstants.DataType.Object, typeof(ProductDeleteOperationPayload))]
	public ProductDeleteOperationPayload? ProductDeleteOperation { get; set; }

	/// <summary>
	/// Gets or sets the shop associated with the product.
	/// </summary>
	/// <value>The shop associated with the product.</value>
	[JsonProperty("shop")]
	[GraphQLField("shop", GraphQLConstants.DataType.Object, typeof(ShopGQL))]
	public ShopGQL? Shop { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the properties of the product to delete.
		/// </summary>
		[GraphQLArgument("input", nameof(ProductDeleteInput), allowNull: false)]
		public abstract class Input { }

		/// <summary>
		/// Represents the value that specifies whether or not to run the mutation synchronously.
		/// </summary>
		[GraphQLArgument("synchronous", GraphQLConstants.ScalarType.Boolean)]
		public abstract class Synchronous { }
	}
}
