using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the priceListDelete mutation.
	/// </summary>
	[GraphQLObject(MutationName = "priceListDelete")]
	public class PriceListDeletePayload : MutationPayload
	{
		/// <summary>
		/// The deleted priceList ID.
		/// </summary>
		[JsonProperty("deletedId")]
		[GraphQLField("deletedId", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public string DeletedId { get; set; }

		public class Arguments
		{
			[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
			public abstract class Id { }
		}
	}
}
