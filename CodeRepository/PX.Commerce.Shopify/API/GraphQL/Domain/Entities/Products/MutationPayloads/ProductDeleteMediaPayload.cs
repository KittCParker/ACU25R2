#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productDeleteMedia' mutation.
/// </summary>
[GraphQLObject(MutationName = "productDeleteMedia")]
public class ProductDeleteMediaPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the list of media IDs which were deleted.
	/// </summary>
	/// <value>The list of media IDs which were deleted.</value>
	[JsonProperty("deletedMediaIds")]
	[GraphQLField("deletedMediaIds", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public IEnumerable<string>? DeletedMediaIds { get; set; }

	/// <summary>
	/// Gets or sets the list of product image IDs which were deleted.
	/// </summary>
	/// <value>The list of product image IDs which were deleted.</value>
	[JsonProperty("deletedProductImageIds")]
	[GraphQLField("deletedProductImageIds", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public IEnumerable<string>? DeletedProductImageIds { get; set; }

	/// <summary>
	/// The list of errors that occurred from executing the mutation.
	/// </summary>
	[JsonProperty("mediaUserErrors")]
	[GraphQLField("mediaUserErrors", GraphQLConstants.DataType.Object, typeof(MutationUserError))]
	public IEnumerable<MutationUserError>? MediaUserErrors { get; set; }

	/// <summary>
	/// Gets or sets the product.
	/// </summary>
	/// <value>The product.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the product on which media will be deleted.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }

		/// <summary>
		/// Represents the list of media ids to delete.
		/// </summary>
		[GraphQLArgument("mediaIds", $"[{GraphQLConstants.ScalarType.ID}!]", allowNull: false)]
		public abstract class MediaIds { }
	}
}
