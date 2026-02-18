using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the priceListFixedPricesUpdate  mutation.
	/// </summary>
	[GraphQLObject(MutationName = "priceListFixedPricesUpdate")]
	public class PriceListFixedPricesUpdatePayload : MutationPayload
	{
		/// <summary>
		/// A list of deleted variant IDs for prices.
		/// </summary>
		[JsonProperty("deletedFixedPriceVariantIds")]
		[GraphQLField("deletedFixedPriceVariantIds", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
		public List<string> DeletedFixedPriceVariantIds { get; set; }

		/// <summary>
		/// The price list for which the fixed prices were modified.
		/// </summary>
		[JsonProperty("priceList")]
		[GraphQLField("priceList", GraphQLConstants.DataType.Object, typeof(PriceListGQL))]
		public PriceListGQL PriceList { get; set; }

		/// <summary>
		/// The prices that were added to the price list.
		/// </summary>
		[JsonProperty("pricesAdded")]
		[GraphQLField("pricesAdded", GraphQLConstants.DataType.Object, typeof(PriceListPriceGQL))]
		public List<PriceListPriceGQL> PricesAdded { get; set; }

		public class Arguments
		{
			[GraphQLArgument("priceListId", GraphQLConstants.ScalarType.ID, false)]
			public abstract class PriceListId { }

			[GraphQLArgument("pricesToAdd", "[PriceListPriceInput!]", false)]
			public abstract class PricesToAdd { }

			[GraphQLArgument("variantIdsToDelete", "[ID!]", false)]
			public abstract class VariantIdsToDelete { }
		}
	}
}
