/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// The response schema for the getOrders operation.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class GetOrdersResponse : IEntityPayloadResponse<OrdersList>
	{
        /// <summary>
        /// The payload for the getOrders operation.
        /// </summary>
        /// <value>The payload for the getOrders operation.</value>
        [JsonProperty("payload")]
        public OrdersList Payload { get; set; }      
	}	
}
