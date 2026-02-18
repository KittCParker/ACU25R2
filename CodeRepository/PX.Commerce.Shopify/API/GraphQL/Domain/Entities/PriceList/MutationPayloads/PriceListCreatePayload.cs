using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL
{
	/// <summary>
	/// The return type of the priceListCreate  mutation.
	/// </summary>
	[GraphQLObject(MutationName = "priceListCreate")]
	public class PriceListCreatePayload : MutationPayload
	{
		/// <summary>
		/// The created PriceListGQL.
		/// </summary>
		[JsonProperty("priceList")]
		[GraphQLField("priceList", GraphQLConstants.DataType.Object, typeof(PriceListGQL))]
		public PriceListGQL PriceList { get; set; }

		public class Arguments
		{
			[GraphQLArgument("input", "PriceListCreateInput", false)]
			public abstract class Input { }
		}
	}
}
