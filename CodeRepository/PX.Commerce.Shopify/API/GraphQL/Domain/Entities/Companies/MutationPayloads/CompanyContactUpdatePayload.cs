using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the CompanyContactUpdate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyContactUpdate")]
	public class CompanyContactUpdatePayload : MutationPayload
	{
		/// <summary>
		/// The updated contact.
		/// </summary>
		[JsonProperty("companyContact")]
		[GraphQLField("companyContact", GraphQLConstants.DataType.Object, typeof(CompanyContactDataGQL))]
		public CompanyContactDataGQL CompanyContact { get; set; }

		public class Arguments
		{
			[GraphQLArgument("companyContactId", "ID", false)]
			public abstract class CompanyContactId { }

			[GraphQLArgument("input", "CompanyContactInput", false)]
			public abstract class Input { }
		}
	}
}
