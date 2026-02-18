#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productOptionsDelete' mutation.
/// </summary>
[GraphQLObject(MutationName = "productOptionsDelete")]
public class ProductOptionsDeletePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the product.
	/// </summary>
	/// <value>The product.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Gets or sets the list od IDs of the options deleted.
	/// </summary>
	/// <value>The list od IDs of the options deleted.</value>
	[JsonProperty("deletedOptionsIds")]
	[GraphQLField("deletedOptionsIds", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public IEnumerable<string>? DeletedOptionsIds { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the list of IDs of the options to delete from the product.
		/// </summary>
		[GraphQLArgument("options", $"[{GraphQLConstants.ScalarType.ID}!]", allowNull: false)]
		public abstract class Options { }

		/// <summary>
		/// Represents the ID of the product to update.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }
	}
}
