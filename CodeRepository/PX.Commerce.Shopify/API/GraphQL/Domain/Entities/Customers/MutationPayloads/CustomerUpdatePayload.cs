using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the customerUpdate mutation.
/// </summary>
[GraphQLObject(MutationName = "customerUpdate")]
public class CustomerUpdatePayload : MutationPayload
{
	/// <summary>
	/// The updated company.
	/// </summary>
	[JsonProperty("customer")]
	[GraphQLField("customer ", GraphQLConstants.DataType.Object, typeof(CustomerDataGQL))]
	public CustomerDataGQL Customer { get; set; }

	public class Arguments
	{
		[GraphQLArgument("input", "CustomerInput", false)]
		public abstract class Input { }
	}
}
