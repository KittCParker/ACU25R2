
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
	/// Product information on the number of items.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public  class ProductInfoDetail : BCAPIEntity
	{

		/// <summary>
		/// The total number of items that are included in the ASIN.
		/// </summary>
		/// <value>The total number of items that are included in the ASIN.</value>
		[JsonProperty("NumberOfItems")]
		public int? NumberOfItems { get; set; }

	}

}
