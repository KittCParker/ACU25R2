/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// The response schema for the getOrderBuyerInfo operation.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class GetOrderBuyerInfoResponse : IEntityResponse<BuyerInfo>
	{
		/// <summary>
		/// The payload for the getOrderBuyerInfo operations.
		/// </summary>
		/// <value>The payload for the getOrderBuyerInfo operations.</value>
		[JsonProperty("payload")]
		public BuyerInfo Payload { get; set; }
	}
}
