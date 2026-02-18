using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the companyDelete mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyDelete")]
	public class CompanyDeletePayload : MutationPayload
	{
		/// <summary>
		/// Deletes a company.
		/// </summary>
		[JsonProperty("deletedCompanyId")]
		[GraphQLField("deletedCompanyId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string DeletedCompanyId { get; set; }

		public class Arguments
		{
			[GraphQLArgument("id", "ID", false)]
			public abstract class Id { }
		}
	}
}
