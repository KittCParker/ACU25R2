#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productVariantsBulkCreate' mutation.
/// </summary>
[GraphQLObject(MutationName = "productVariantsBulkCreate")]
public class ProductVariantsBulkCreatePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the product.
	/// </summary>
	/// <value>The product.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Gets or sets the list of product variants.
	/// </summary>
	/// <value>The list of product variants.</value>
	[JsonProperty("productVariants")]
	[GraphQLField("productVariants", GraphQLConstants.DataType.Object, typeof(ProductVariantGQL))]
	public IEnumerable<ProductVariantGQL>? ProductVariants { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the list of new media to be added to the product.
		/// </summary>
		[GraphQLArgument("media", $"[{nameof(CreateMediaInput)}!]")]
		public abstract class Media { }

		/// <summary>
		/// Represents the ID of the product on which to create the variants.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }

		/// <summary>
		/// Represents the strategy defines which behavior the mutation should observe.
		/// </summary>
		/// <remarks>Such as whether to keep or delete the standalone variant (when product has only a single or default variant) when creating new variants in bulk.</remarks>
		[GraphQLArgument("strategy", GraphQLConstants.ScalarType.String)]
		public abstract class Strategy { }

		/// <summary>
		/// Represents the array of product variants to be created.
		/// </summary>
		[GraphQLArgument("variants", $"[{nameof(ProductVariantsBulkInput)}!]", allowNull: false)]
		public abstract class Variants { }
	}
}
