#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'productOptionUpdate' mutation.
/// </summary>
[GraphQLObject(MutationName = "productOptionUpdate")]
public class ProductOptionUpdatePayload : MutationPayload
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
		/// Represents the option to update.
		/// </summary>
		[GraphQLArgument("option", nameof(OptionUpdateInput), allowNull: false)]
		public abstract class Option { }

		/// <summary>
		/// Represents the new option values to create.
		/// </summary>
		[GraphQLArgument("optionValuesToAdd", $"[{nameof(OptionValueCreateInput)}!]")]
		public abstract class OptionValuesToAdd { }

		/// <summary>
		/// Represents the IDs of the existing option values to delete.
		/// </summary>
		[GraphQLArgument("optionValuesToDelete", $"[{GraphQLConstants.ScalarType.ID}!]")]
		public abstract class OptionValuesToDelete { }

		/// <summary>
		/// Represents the existing option values to update.
		/// </summary>
		[GraphQLArgument("optionValuesToUpdate", $"[{nameof(OptionValueUpdateInput)}!]")]
		public abstract class OptionValuesToUpdate { }

		/// <summary>
		/// Represents the ID of the Product the Option belongs to.
		/// </summary>
		[GraphQLArgument("productId", GraphQLConstants.ScalarType.ID, allowNull: false)]
		public abstract class ProductId { }

		/// <summary>
		/// Represents the variant strategy defines which behavior the mutation should observe.
		/// </summary>
		/// <remarks>The strategy defines which behavior the mutation should observe regarding variants, such as creating variants or deleting them in response to option values to add or to delete.
		/// If not provided or set to null, the strategy LEAVE_AS_IS will be used.</remarks>
		[GraphQLArgument("variantStrategy", GraphQLConstants.ScalarType.String)]
		public abstract class VariantStrategy { }
	}
}
