using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the customerDelete mutation.
/// </summary>
[GraphQLObject(MutationName = "customerDelete")]
public class CustomerDeletePayload : MutationPayload
{
	/// <summary>
	/// The updated customer ID.
	/// </summary>
	[JsonProperty("deletedCustomerId")]
	[GraphQLField("deletedCustomerId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string DeletedCustomerId { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", "CustomerDeleteInput", false)]
		public abstract class Input { }
	}
}
