using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the priceListUpdate mutation.
	/// </summary>
	[GraphQLObject(MutationName = "priceListUpdate")]
	public class PriceListUpdatePayload : MutationPayload
	{
		/// <summary>
		/// The updated priceList.
		/// </summary>
		[JsonProperty("priceList")]
		[GraphQLField("priceList", GraphQLConstants.DataType.Object, typeof(PriceListGQL))]
		public PriceListGQL PriceList { get; set; }

		public class Arguments
		{
			[GraphQLArgument("id", GraphQLConstants.ScalarType.ID, false)]
			public abstract class Id { }

			[GraphQLArgument("input", "PriceListUpdateInput", false)]
			public abstract class Input { }
		}
	}
}
