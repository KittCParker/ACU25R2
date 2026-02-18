using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the catalogUpdate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "catalogUpdate")]
	public class CatalogUpdatePayload : MutationPayload
	{
		/// <summary>
		/// The updated catalog.
		/// </summary>
		[JsonProperty("catalog")]
		[GraphQLField("catalog", GraphQLConstants.DataType.Object, typeof(CompanyLocationCatalogGQL))]
		public CompanyLocationCatalogGQL Catalog { get; set; }

		public class Arguments
		{
			[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
			public abstract class Id { }

			[GraphQLArgument("input", "CatalogUpdateInput", false)]
			public abstract class Input { }
		}
	}
}
