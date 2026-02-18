using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the customerCreate mutation.
/// </summary>
[GraphQLObject(MutationName = "customerCreate")]
public class CustomerCreatePayload : MutationPayload
{
	/// <summary>
	/// The created company.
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
