using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the CompanyCreate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyCreate")]
	public class CompanyCreatePayload : MutationPayload
	{
		/// <summary>
		/// The created company.
		/// </summary>
		[JsonProperty("company")]
		[GraphQLField("company", GraphQLConstants.DataType.Object, typeof(CompanyDataGQL))]
		public CompanyDataGQL Company { get; set; }

		public class Arguments
		{
			[GraphQLArgument("input", "CompanyCreateInput", false)]
			public abstract class Input { }
		}
	}
}
