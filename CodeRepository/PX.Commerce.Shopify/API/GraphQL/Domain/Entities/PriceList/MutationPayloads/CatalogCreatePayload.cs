using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the catalogCreate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "catalogCreate")]
	public class CatalogCreatePayload : MutationPayload
	{
		/// <summary>
		/// The created catalog.
		/// </summary>
		[JsonProperty("catalog")]
		[GraphQLField("catalog", GraphQLConstants.DataType.Object, typeof(CompanyLocationCatalogGQL))]
		public CompanyLocationCatalogGQL Catalog { get; set; }

		public class Arguments
		{
			[GraphQLArgument("input", "CatalogCreateInput", false)]
			public abstract class Input { }
		}
	}
}
