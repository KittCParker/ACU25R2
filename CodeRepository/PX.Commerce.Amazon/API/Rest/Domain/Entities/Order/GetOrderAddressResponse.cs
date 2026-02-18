/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest
{
    /// <summary>
    /// The response schema for the getOrderAddress operation.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class GetOrderAddressResponse : IEntityResponse<OrderAddress>
    {
        /// <summary>
        /// The payload for the getOrderAddress operations.
        /// </summary>
        /// <value>The payload for the getOrderAddress operations.</value>
        [JsonProperty("payload")]
        public OrderAddress Payload { get; set; }
    }
}
