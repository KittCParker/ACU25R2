using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the catalogDelete mutation.
	/// </summary>
	[GraphQLObject(MutationName = "catalogDelete")]
	public class CatalogDeletePayload : MutationPayload
	{
		/// <summary>
		/// The deleted catalog ID.
		/// </summary>
		[JsonProperty("deletedId")]
		[GraphQLField("deletedId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string DeletedId { get; set; }

		public class Arguments
		{
			[GraphQLArgument("deleteDependentResources", GraphQLConstants.ScalarType.Boolean, true)]
			public abstract class DeleteDependentResources { }

			[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
			public abstract class Id { }
		}
	}
}
