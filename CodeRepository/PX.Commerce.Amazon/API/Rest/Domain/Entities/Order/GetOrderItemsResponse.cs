/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// The response schema for the getOrderItems operation.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class GetOrderItemsResponse : IEntityPayloadResponse<OrderItemsList>
	{        
        /// <summary>
        /// The payload for the getOrderItems operation.
        /// </summary>
        /// <value>The payload for the getOrderItems operation.</value>
        [JsonProperty("payload")]
        public OrderItemsList Payload { get; set; }  
    }
}
