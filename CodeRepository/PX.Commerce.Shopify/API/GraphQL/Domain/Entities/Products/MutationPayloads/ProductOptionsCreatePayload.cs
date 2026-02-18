#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productOptionsCreate' mutation.
/// </summary>
[GraphQLObject(MutationName = "productOptionsCreate")]
public class ProductOptionsCreatePayload : MutationPayload
{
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
		/// Represents the list of options to add to the product.
		/// </summary>
		[GraphQLArgument("options", $"[{nameof(OptionCreateInput)}!]", allowNull: false)]
		public abstract class Options { }

		/// <summary>
		/// Represents the ID of the product to update.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }
	}
}
