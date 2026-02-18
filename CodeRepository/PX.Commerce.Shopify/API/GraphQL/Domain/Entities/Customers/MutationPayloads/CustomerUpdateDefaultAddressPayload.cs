using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The return type of the customerUpdateDefaultAddress mutation.
/// </summary>
[GraphQLObject(MutationName = "customerUpdateDefaultAddress")]
public class CustomerUpdateDefaultAddressPayload : MutationPayload
{
	/// <summary>
	/// The updated customer.
	/// </summary>
	[JsonProperty("customer")]
	[GraphQLField("customer ", GraphQLConstants.DataType.Object, typeof(CustomerDataGQL))]
	public CustomerDataGQL Customer { get; set; }

	public class Arguments
	{
		[GraphQLArgument("addressId", GraphQLConstants.ScalarType.ID, false)]
		public abstract class AddressId { }

		[GraphQLArgument("customerId", GraphQLConstants.ScalarType.ID, false)]
		public abstract class CustomerId { }
	}
}
