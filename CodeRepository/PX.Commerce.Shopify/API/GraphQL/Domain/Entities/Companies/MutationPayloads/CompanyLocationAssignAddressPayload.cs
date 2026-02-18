using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the companyLocationAssignAddress mutation.
	/// </summary>
	[GraphQLObject(MutationName = "companyLocationAssignAddress")]
	public class CompanyLocationAssignAddressPayload : MutationPayload
	{
		/// <summary>
		/// The created company.
		/// </summary>
		[JsonProperty("addresses")]
		[GraphQLField("addresses", GraphQLConstants.DataType.Object, typeof(CompanyAddressDataGQL))]
		public IEnumerable<CompanyAddressDataGQL> CompanyLocationAddresses { get; set; }

		public class Arguments
		{
			[GraphQLArgument("locationId", "ID", false)]
			public abstract class LocationId { }

			[GraphQLArgument("address", "CompanyAddressInput", false)]
			public abstract class Address { }

			[GraphQLArgument("addressTypes", "[CompanyAddressType!]", false)]
			public abstract class AddressTypes { }
		}
	}
}
