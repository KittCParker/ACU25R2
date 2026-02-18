using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the catalogContextUpdate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "catalogContextUpdate")]
	public class CatalogContextUpdatePayload : MutationPayload
	{
		/// <summary>
		/// The updated catalog.
		/// </summary>
		[JsonProperty("catalog")]
		[GraphQLField("catalog", GraphQLConstants.DataType.Object, typeof(CompanyLocationCatalogGQL))]
		public CompanyLocationCatalogGQL Catalog { get; set; }

		public class Arguments
		{
			[GraphQLArgument("catalogId", GraphQLConstants.ScalarType.ID, false)]
			public abstract class CatalogId { }

			[GraphQLArgument("contextsToAdd", nameof(CatalogContextInput))]
			public abstract class ContextsToAdd { }

			[GraphQLArgument("ContextsToRemove", nameof(CatalogContextInput))]
			public abstract class ContextsToRemove { }
		}
	}
}
