#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productUpdateMedia' mutation.
/// </summary>
[GraphQLObject(MutationName = "productUpdateMedia")]
public class ProductUpdateMediaPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the media.
	/// </summary>
	/// <value>The media.</value>
	[JsonProperty("media")]
	[GraphQLField("media", GraphQLConstants.DataType.Interface, typeof(MediaGQL))]
	public IEnumerable<MediaGQL>? Media { get; set; }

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
		/// Represents the product on which media will be updated.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }

		/// <summary>
		/// Represents the list of media updates.
		/// </summary>
		[GraphQLArgument("media", $"[{nameof(UpdateMediaInput)}!]", allowNull: false)]
		public abstract class Media { }
	}
}
