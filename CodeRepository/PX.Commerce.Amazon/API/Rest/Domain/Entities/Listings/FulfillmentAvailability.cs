using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon.API.Rest
{
    /// <summary>
    /// Fulfillment availability details for the listings item.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class FulfillmentAvailability
    {
        /// <summary>
        /// Designates which fulfillment network will be used.
        /// </summary>
        /// <value>Designates which fulfillment network will be used.</value>
        [JsonProperty("fulfillmentChannelCode")]
        [CommerceDescription(AmazonCaptions.FulfillmentChannelCode, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
        public string FulfillmentChannelCode { get; set; }

        /// <summary>
        /// The quantity of the item you are making available for sale.
        /// </summary>
        /// <value>The quantity of the item you are making available for sale.</value>
        [JsonProperty("quantity")]
        [CommerceDescription(AmazonCaptions.Quantity, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
        public int? Quantity { get; set; }

    }
}
