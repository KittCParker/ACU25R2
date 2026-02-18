using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the CompanyUpdate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyUpdate")]
	public class CompanyUpdatePayload : MutationPayload
	{
		/// <summary>
		/// The updated company.
		/// </summary>
		[JsonProperty("company")]
		[GraphQLField("company", GraphQLConstants.DataType.Object, typeof(CompanyDataGQL))]
		public CompanyDataGQL Company { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyId", "ID", false)]
			public abstract class CompanyId { }

			[GraphQLArgument("input", "CompanyInput", false)]
			public abstract class Input { }
		}
	}
}
