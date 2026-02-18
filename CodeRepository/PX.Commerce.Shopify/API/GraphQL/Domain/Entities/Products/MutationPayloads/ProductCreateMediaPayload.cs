#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productCreateMedia' mutation.
/// </summary>
[GraphQLObject(MutationName = "productCreateMedia")]
public class ProductCreateMediaPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the newly created media.
	/// </summary>
	/// <value>The newly created media.</value>
	[JsonProperty("media")]
	[GraphQLField("media", GraphQLConstants.DataType.Interface, typeof(MediaGQL))]
	public IEnumerable<MediaGQL>? Media { get; set; }

	/// <summary>
	/// Gets or sets the product associated with the media.
	/// </summary>
	/// <value>The product associated with the media.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the product on which media will be created.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }

		/// <summary>
		/// Represents the list of media to create.
		/// </summary>
		[GraphQLArgument("media", $"[{nameof(CreateMediaInput)}!]", allowNull: false)]
		public abstract class Media { }
	}
}
