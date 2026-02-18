using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the publicationCreate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "publicationCreate")]
	public class PublicationCreatePayload : MutationPayload
	{
		/// <summary>
		/// The publication that's been created.
		/// </summary>
		[JsonProperty("publication")]
		[GraphQLField("publication", GraphQLConstants.DataType.Object, typeof(PublicationGQL))]
		public PublicationGQL Publication { get; set; }

		public class Arguments
		{
			[GraphQLArgument("input", "PublicationCreateInput", false)]
			public abstract class Input { }
		}
	}
}
