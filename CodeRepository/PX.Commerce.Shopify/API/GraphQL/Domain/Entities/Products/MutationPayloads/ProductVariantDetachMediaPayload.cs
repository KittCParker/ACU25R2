#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productVariantDetachMedia' mutation.
/// </summary>
[GraphQLObject(MutationName = "productVariantDetachMedia")]
public class ProductVariantDetachMediaPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the product associated with the variants and media.
	/// </summary>
	/// <value>The product associated with the variants and media.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Gets or sets the product variants that were updated.
	/// </summary>
	/// <value>The product variants that were updated.</value>
	[JsonProperty("productVariants")]
	[GraphQLField("productVariants", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
	public IEnumerable<ProductVariantGQL>? ProductVariants { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the product to which the variants and media are associated.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }

		/// <summary>
		/// Represents the list of pairs of variants and media to be deleted from the variants.
		/// </summary>
		[GraphQLArgument("variantMedia", $"[{nameof(ProductVariantDetachMediaInput)}]!")]
		public abstract class VariantMedia { }
	}
}
