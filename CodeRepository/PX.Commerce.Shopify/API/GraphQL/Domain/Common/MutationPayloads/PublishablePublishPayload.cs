#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the 'publishablePublish' mutation.
/// </summary>
[GraphQLObject(MutationName = "publishablePublish")]
public class PublishablePublishPayload : MutationPayload
{
	/// <summary>
	/// Gets or sets the resource that has been published.
	/// </summary>
	/// <value>The resource that has been published.</value>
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
		/// Represents the id of the resource to create or update publications for.
		/// </summary>
		[GraphQLArgument("id", "ID", allowNull: false)]
		public abstract class Id { }

		/// <summary>
		/// Represents the input fields required to publish a resource.
		/// </summary>
		[GraphQLArgument("input", $"[{nameof(PublicationInput)}!]", allowNull: false)]
		public abstract class Input { }
	}
}
