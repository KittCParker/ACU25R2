using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a payment made directly to a seller.
	/// </summary>
	public class DirectPayment
	{
		/// <summary>
		/// Gets or sets the amount of the direct payment.
		/// </summary>
		/// <value>The amount of the direct payment.</value>
		[JsonProperty("DirectPaymentAmount")]
		public Currency DirectPaymentAmount { get; set; }

		/// <summary>
		/// Gets or sets the type of payment.
		/// </summary>
		/// <value>The type of payment.</value>
		[JsonProperty("DirectPaymentType")]
		public string DirectPaymentType { get; set; }
	}
}
