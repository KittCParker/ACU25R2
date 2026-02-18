using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the CompanyCreate mutation.
/// </summary>
[GraphQLObject(MutationName = "draftOrderCreate")]
public class DraftOrderCreatePayload : MutationPayload
{
	/// <summary>
	/// The created company.
	/// </summary>
	[JsonProperty("draftOrder")]
	[GraphQLField("draftOrder", GraphQLConstants.DataType.Object, typeof(DraftOrderDataGQL))]
	public DraftOrderDataGQL DraftOrder { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", "DraftOrderInput", false)]
		public abstract class Input { }
	}
}
