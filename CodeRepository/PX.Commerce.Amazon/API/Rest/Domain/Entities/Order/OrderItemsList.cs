/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// The order items list along with the order ID.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class OrderItemsList : IEntityListResponse<OrderItem>
	{
        /// <summary>
        /// Gets or Sets OrderItems
        /// </summary>
        [JsonProperty("OrderItems")]
        public IEnumerable<OrderItem> Data { get; set; }

        /// <summary>
        /// When present and not empty, pass this string token in the next request to return the next response page.
        /// </summary>
        /// <value>When present and not empty, pass this string token in the next request to return the next response page.</value>
        [JsonProperty("NextToken")]
        public string NextToken { get; set; }

        /// <summary>
        /// An Amazon-defined order identifier, in 3-7-7 format.
        /// </summary>
        /// <value>An Amazon-defined order identifier, in 3-7-7 format.</value>
        [JsonProperty("AmazonOrderId")]
        public string AmazonOrderId { get; set; }       
    }
}
