using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the priceListFixedPricesDelete  mutation.
	/// </summary>
	[GraphQLObject(MutationName = "priceListFixedPricesDelete")]
	public class PriceListFixedPricesDeletePayload : MutationPayload
	{
		/// <summary>
		/// A list of deleted variant IDs for prices.
		/// </summary>
		[JsonProperty("deletedFixedPriceVariantIds")]
		[GraphQLField("deletedFixedPriceVariantIds", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public List<string> DeletedFixedPriceVariantIds { get; set; }

		public class Arguments
		{
			[GraphQLArgument("priceListId", GraphQLConstants.ScalarType.ID, false)]
			public abstract class PriceListId { }

			[GraphQLArgument("variantIds", "[ID!]", false)]
			public abstract class VariantIds { }
		}
	}
}
