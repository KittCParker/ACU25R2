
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
	/// The tax classification for the order.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class TaxClassification : BCAPIEntity
	{
        
        /// <summary>
        /// The type of tax.
        /// </summary>
        /// <value>The type of tax.</value>
        [JsonProperty("Name")]
        public string Name { get; set; }

        /// <summary>
        /// The buyer&#39;s tax identifier.
        /// </summary>
        /// <value>The buyer&#39;s tax identifier.</value>
        [JsonProperty("Value")]
        public string Value { get; set; }
       
    }

}
