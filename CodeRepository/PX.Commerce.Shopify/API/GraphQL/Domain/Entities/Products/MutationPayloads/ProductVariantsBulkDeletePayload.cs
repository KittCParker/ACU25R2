#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productVariantsBulkDelete' mutation.
/// </summary>
[GraphQLObject(MutationName = "productVariantsBulkDelete")]
public class ProductVariantsBulkDeletePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the updated product object.
	/// </summary>
	/// <value>The updated product object.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the ID of the product with the variants to delete.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }

		/// <summary>
		/// Represents the list of product variants IDs to delete.
		/// </summary>
		[GraphQLArgument("variantsIds", $"[{GraphQLConstants.ScalarType.ID}!]", allowNull: false)]
		public abstract class VariantsIds { }
	}
}
