#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productVariantsBulkUpdate' mutation.
/// </summary>
[GraphQLObject(MutationName = "productVariantsBulkUpdate")]
public class ProductVariantsBulkUpdatePayload : MutationPayload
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
		/// Represents the value that defines if the partial updates are allowed.
		/// </summary>
		/// <remarks>When partial updates are allowed, valid variant changes may be persisted even if some of the variants updated have invalid data and cannot be persisted.
		/// When partial updates are not allowed, any error will prevent all variants from updating.</remarks>
		[GraphQLArgument("allowPartialUpdates", GraphQLConstants.ScalarType.Boolean)]
		public abstract class AllowPartialUpdates { }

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
		/// Represents the array of product variants to be created.
		/// </summary>
		[GraphQLArgument("variants", $"[{nameof(ProductVariantsBulkInput)}!]", allowNull: false)]
		public abstract class Variants { }
	}
}
