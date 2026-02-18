using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the CompanyLocationUpdate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyLocationUpdate")]
	public class CompanyLocationUpdatePayload : MutationPayload
	{
		/// <summary>
		/// The created company.
		/// </summary>
		[JsonProperty("companyLocation")]
		[GraphQLField("companyLocation", GraphQLConstants.DataType.Object, typeof(CompanyLocationDataGQL))]
		public CompanyLocationDataGQL CompanyLocation { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyLocationId", "ID", false)]
			public abstract class CompanyLocationId { }

			[GraphQLArgument("input", "CompanyLocationUpdateInput", false)]
			public abstract class Input { }
		}
	}
}
