using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a fee payment event for the Early Reviewer Program.
	/// </summary>
	public class SellerReviewEnrollmentPaymentEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets a charge on the seller's account.
		/// </summary>
		/// <value>A charge on the seller's account.</value>
		[JsonProperty("ChargeComponent")]
		public ChargeComponent ChargeComponent { get; set; }

		/// <summary>
		/// Gets or sets an enrollment identifier.
		/// </summary>
		/// <value>An enrollment identifier.</value>
		[JsonProperty("EnrollmentId")]
		public string EnrollmentId { get; set; }

		/// <summary>
		/// Gets or sets a fee associated with the event.
		/// </summary>
		/// <value>A fee associated with the event.</value>
		[JsonProperty("FeeComponent")]
		public FeeComponent FeeComponent { get; set; }

		/// <summary>
		/// Gets or sets the Amazon Standard Identification Number (ASIN) of the item that was enrolled in the Early Reviewer Program.
		/// </summary>
		/// <value>The Amazon Standard Identification Number (ASIN) of the item that was enrolled in the Early Reviewer Program..</value>
		[JsonProperty("ParentASIN")]
		public string ParentASIN { get; set; }

		/// <summary>
		/// Gets or sets the date and time when the financial event was posted.
		/// </summary>
		/// <value>The date and time when the financial event was posted.</value>
		[JsonProperty("PostedDate")]
		public DateTime? PostedDate { get; set; }

		/// <summary>
		/// Gets or sets the FeeComponent value plus the ChargeComponent value.
		/// </summary>
		/// <value>The FeeComponent value plus the ChargeComponent value.</value>
		[JsonProperty("TotalAmount")]
		public Currency TotalAmount { get; set; }
	}
}
