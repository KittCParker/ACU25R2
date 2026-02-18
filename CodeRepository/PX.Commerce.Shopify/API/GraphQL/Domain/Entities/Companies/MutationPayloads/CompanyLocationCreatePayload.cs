using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the CompanyLocationCreate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyLocationCreate")]
	public class CompanyLocationCreatePayload : MutationPayload
	{
		/// <summary>
		/// The created company.
		/// </summary>
		[JsonProperty("companyLocation")]
		[GraphQLField("companyLocation", GraphQLConstants.DataType.Object, typeof(CompanyLocationDataGQL))]
		public CompanyLocationDataGQL CompanyLocation { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyId", "ID", false)]
			public abstract class CompanyId { }

			[GraphQLArgument("input", "CompanyLocationInput", false)]
			public abstract class Input { }
		}
	}
}
