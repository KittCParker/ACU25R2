using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a fee event related to Amazon Imaging services.
	/// </summary>
	public class ImagingServicesFeeEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets the Amazon Standard Identification Number (ASIN) of the item for which the imaging service was requested.
		/// </summary>
		/// <value>The Amazon Standard Identification Number (ASIN) of the item for which the imaging service was requested.</value>
		[JsonProperty("ASIN")]
		public string Asin { get; set; }

		/// <summary>
		/// Gets or sets the Amazon Standard Identification Number (ASIN) of the item for which the imaging service was requested.
		/// </summary>
		/// <value>The Amazon Standard Identification Number (ASIN) of the item for which the imaging service was requested.</value>
		[JsonProperty("FeeList")]
		public List<FeeComponent> FeeList { get; set; }

		/// <summary>
		/// Gets or sets the identifier for the imaging services request.
		/// </summary>
		/// <value>The identifier for the imaging services request.</value>
		[JsonProperty("ImagingRequestBillingItemID")]
		public string ImagingRequestBillingItemID { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid => this.FeeList != null;
	}
}
