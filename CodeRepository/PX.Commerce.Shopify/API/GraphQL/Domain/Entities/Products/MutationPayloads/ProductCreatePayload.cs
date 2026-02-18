#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productCreate' mutation.
/// </summary>
[GraphQLObject(MutationName = "productCreate")]
public class ProductCreatePayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the product.
	/// </summary>
	/// <value>The product.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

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
		/// Represents the properties of the new product.
		/// </summary>
		[GraphQLArgument("product", nameof(ProductCreateInput), allowNull: false)]
		public abstract class Product { }

		/// <summary>
		/// Represents the list of new media to be added to the product.
		/// </summary>
		[GraphQLArgument("media", $"[{nameof(CreateMediaInput)}!]")]
		public abstract class Media { }
	}
}
