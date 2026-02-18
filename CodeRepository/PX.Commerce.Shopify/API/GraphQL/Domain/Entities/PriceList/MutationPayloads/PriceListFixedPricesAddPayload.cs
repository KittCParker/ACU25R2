using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the priceListFixedPricesAdd  mutation.
	/// </summary>
	[GraphQLObject(MutationName = "priceListFixedPricesAdd")]
	public class PriceListFixedPricesAddPayload : MutationPayload
	{
		/// <summary>
		/// The created PriceListGQL.
		/// </summary>
		[JsonProperty("prices")]
		[GraphQLField("prices", GraphQLConstants.DataType.Object, typeof(PriceListPriceGQL))]
		public List<PriceListPriceGQL> Prices { get; set; }

		public class Arguments
		{
			[GraphQLArgument("priceListId", GraphQLConstants.ScalarType.ID, false)]
			public abstract class PriceListId { }

			[GraphQLArgument("prices", "[PriceListPriceInput!]", false)]
			public abstract class Prices { }
		}
	}
}
