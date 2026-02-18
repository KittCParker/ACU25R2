using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the DraftOrderUpdate mutation.
/// </summary>
[GraphQLObject(MutationName = "draftOrderUpdate")]
public class DraftOrderUpdatePayload : MutationPayload
{
	/// <summary>
	/// The updated draft order.
	/// </summary>
	[JsonProperty("draftOrder")]
	[GraphQLField("draftOrder", GraphQLConstants.DataType.Object, typeof(DraftOrderDataGQL))]
	public DraftOrderDataGQL DraftOrder { get; set; }

	public class Arguments
	{
		[GraphQLArgument("id", "ID", false)]
		public abstract class Id { }

		[GraphQLArgument("input", "DraftOrderInput", false)]
		public abstract class Input { }
	}
}
