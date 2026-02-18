/* 
 * Created class based on https://developer-docs.amazon.com/sp-api/docs/orders-api-v0-model
 */

using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.ComponentModel.DataAnnotations;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest
{
    /// <summary>
    /// The shipping address for the order.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class OrderAddress : BCAPIEntity
    {
        /// <summary>
        /// An Amazon-defined order identifier, in 3-7-7 format.
        /// </summary>
        /// <value>An Amazon-defined order identifier, in 3-7-7 format.</value>
        [JsonProperty("AmazonOrderId")]
        public string AmazonOrderId { get; set; }

        /// <summary>
        /// Gets or Sets ShippingAddress
        /// </summary>
        [JsonProperty("ShippingAddress")]
        [CommerceDescription("Shipping Address", FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
        public Address ShippingAddress { get; set; }
    }

}