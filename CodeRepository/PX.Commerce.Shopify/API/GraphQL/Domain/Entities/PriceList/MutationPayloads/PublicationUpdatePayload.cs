#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the publicationUpdate mutation.
/// </summary>
[GraphQLObject(MutationName = "publicationUpdate")]
public class PublicationUpdatePayload : MutationPayload
{
	/// <summary>
	/// The publication that's been updated.
	/// </summary>
	[JsonProperty("publication")]
	[GraphQLField("publication", GraphQLConstants.DataType.Object, typeof(PublicationGQL))]
	public PublicationGQL Publication { get; set; }

	public class Arguments
	{
		[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
		public abstract class Id { }

		[GraphQLArgument("input", "PublicationUpdateInput", false)]
		public abstract class Input { }
	}
}
