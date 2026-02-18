using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the companyAssignCustomerAsContact mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyAssignCustomerAsContact")]
	public class CompanyAssignCustomerAsContactPayload : MutationPayload
	{
		/// <summary>
		/// The created contact.
		/// </summary>
		[JsonProperty("companyContact")]
		[GraphQLField("companyContact", GraphQLConstants.DataType.Object, typeof(CompanyContactDataGQL))]
		public CompanyContactDataGQL CompanyContact { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyId", "ID", false)]
			public abstract class CompanyId { }

			[GraphQLArgument("customerId", "ID", false)]
			public abstract class CustomerId { }
		}
	}
}
