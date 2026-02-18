using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing an event related to a Tax-Deducted-at-Source (TDS) reimbursement.
	/// </summary>
	public class TDSReimbursementEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets the date and time when the financial event was posted.
		/// </summary>
		/// <value>The date and time when the financial event was posted.</value>
		[JsonProperty("PostedDate")]
		public DateTime? PostedDate { get; set; }

		/// <summary>
		/// Gets or sets the amount reimbursed.
		/// </summary>
		/// <value>The amount reimbursed.</value>
		[JsonProperty("ReimbursedAmount")]
		public Currency ReimbursedAmount { get; set; }

		/// <summary>
		/// Gets or sets the Tax-Deducted-at-Source (TDS) identifier.
		/// </summary>
		/// <value>The Tax-Deducted-at-Source (TDS) identifier.</value>
		[JsonProperty("TDSOrderId")]
		public string TDSOrderId { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid => this.ReimbursedAmount != null
			&& this.ReimbursedAmount.IsValid
			&& !string.IsNullOrWhiteSpace(this.TDSOrderId);
	}
}
