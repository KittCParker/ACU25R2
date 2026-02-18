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
    /// Vendor procurement information for the listings item.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class ItemProcurement
    {
        /// <summary>
        /// The price (numeric value) that you want Amazon to pay you for this product.
        /// </summary>
        /// <value>The price (numeric value) that you want Amazon to pay you for this product.</value>
        [JsonProperty("costPrice")]
        [CommerceDescription(AmazonCaptions.CostPrice, FieldFilterStatus.Skipped, FieldMappingStatus.Skipped)]
        public Money CostPrice { get; set; }
    }
}
