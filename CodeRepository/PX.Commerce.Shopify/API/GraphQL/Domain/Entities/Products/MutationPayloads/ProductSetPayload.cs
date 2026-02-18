#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productSet' mutation.
/// </summary>
/// <remarks> When run in synchronous mode, the productSet mutation has an input limit of 100 variants.
/// If you anticipate any of your use cases requiring support for more than 100 variants, please use the mutation in asynchronous mode (default).</remarks>
[GraphQLObject(MutationName = "productSet")]
public class ProductSetPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the product set operation, returned when run in asynchronous mode.
	/// </summary>
	/// <value>The product product set operation, returned when run in asynchronous mode.</value>
	[JsonProperty("productSetOperation")]
	[GraphQLField("productSetOperation", GraphQLConstants.DataType.Object, typeof(ProductSetOperationGQL))]
	public ProductSetOperationGQL? ProductSetOperation { get; set; }

	/// <summary>
	/// Gets or sets the created/updated product.
	/// </summary>
	/// <value>The created/updated product.</value>
	[JsonProperty("product")]
	[GraphQLField("product", GraphQLConstants.DataType.Object, typeof(ProductDataGQL))]
	public ProductDataGQL? Product { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the properties of the product to create/update.
		/// </summary>
		[GraphQLArgument("input", nameof(ProductSetInput), allowNull: false)]
		public abstract class Input { }

		/// <summary>
		/// Represents the value that specifies whether or not to run the mutation synchronously.
		/// </summary>
		/// <remarks></remarks>
		[GraphQLArgument("synchronous", GraphQLConstants.ScalarType.Boolean)]
		public abstract class Synchronous { }
	}
}
