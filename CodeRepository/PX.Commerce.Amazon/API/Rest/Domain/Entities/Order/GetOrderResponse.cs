/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// The response schema for the getOrder operation.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class GetOrderResponse : IEntityResponse<Order>
	{
       
        /// <summary>
        /// The payload for the getOrder operation.
        /// </summary>
        /// <value>The payload for the getOrder operation.</value>
        [JsonProperty("payload")]
        public Order Payload { get; set; }
    }
}
