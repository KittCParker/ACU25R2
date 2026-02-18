using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the draftOrderDelete mutation.
/// </summary>
[GraphQLObject(MutationName = "draftOrderDelete")]
public class DraftOrderDeletePayload : MutationPayload
{
	/// <summary>
	/// Deletes a draft order.
	/// </summary>
	[JsonProperty("deletedId")]
	[GraphQLField("deletedId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string DeletedId { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", "DraftOrderDeleteInput", false)]
		public abstract class Input { }
	}
}
