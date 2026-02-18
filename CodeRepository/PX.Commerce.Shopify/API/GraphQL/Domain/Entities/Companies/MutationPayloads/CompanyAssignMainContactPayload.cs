using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// Return type for companyAssignMainContact mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyAssignMainContact")]
	public class CompanyAssignMainContactPayload : MutationPayload
	{
		/// <summary>
		/// The company for which the main contact is assigned.
		/// </summary>
		[JsonProperty("company")]
		[GraphQLField("company", GraphQLConstants.DataType.Object, typeof(CompanyDataGQL))]
		public CompanyDataGQL Company { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyContactId", "ID", false)]
			public abstract class CompanyContactId { }

			[GraphQLArgument("companyId", "ID", false)]
			public abstract class CompanyId { }
		}
	}
}
