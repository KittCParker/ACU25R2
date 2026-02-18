#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'publishableUnpublish' mutation.
/// </summary>
[GraphQLObject(MutationName = "publishableUnpublish")]
public class PublishableUnpublishPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the resource that has been unpublished.
	/// </summary>
	/// <value>The resource that has been unpublished.</value>
	[JsonProperty("publishable")]
	[GraphQLField("publishable", GraphQLConstants.DataType.Object, typeof(PublishableGQL))]
	public PublishableGQL? Publishable { get; set; }

	/// <summary>
	/// Gets or sets the user's shop.
	/// </summary>
	/// <value>The user's shop.</value>
	[JsonProperty("shop")]
	[GraphQLField("shop", GraphQLConstants.DataType.Object, typeof(ShopGQL))]
	public ShopGQL? Shop { get; set; }

	/// <summary>
	/// Represents arguments for the mutation.
	/// </summary>
	public class Arguments
	{
		/// <summary>
		/// Represents the id of the resource to delete or update publications for.
		/// </summary>
		[GraphQLArgument("id", "ID", allowNull: false)]
		public abstract class Id { }

		/// <summary>
		/// Represents the input fields required to unpublish a resource.
		/// </summary>
		[GraphQLArgument("input", $"[{nameof(PublicationInput)}!]", allowNull: false)]
		public abstract class Input { }
	}
}
