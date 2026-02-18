using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing an adjustment to the seller's account.
	/// </summary>
	public class AdjustmentEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets the amount adjusted as part of this event.
		/// </summary>
		/// <value>The amount adjusted as part of this event.</value>
		[JsonProperty("AdjustmentAmount")]
		public Currency AdjustmentAmount { get; set; }

		/// <summary>
		/// Gets or sets a list of information about adjustments to an account.
		/// </summary>
		/// <value>A list of information about adjustments to an account.</value>
		[JsonProperty("AdjustmentItemList")]
		public List<AdjustmentItem> AdjustmentItemList { get; set; }

		/// <summary>
		/// Gets or sets the type of adjustment.
		/// </summary>
		/// <value>The type of adjustment.</value>
		[JsonProperty("AdjustmentType")]
		public string AdjustmentType { get; set; }

		/// <summary>
		/// Gets or sets the date and time when the financial event was posted.
		/// </summary>
		/// <value>The date and time when the financial event was posted.</value>
		[JsonProperty("PostedDate")]
		public DateTime? PostedDate { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid =>
			this.AdjustmentAmount != null 
			&& this.AdjustmentAmount.IsValid 
			&& !string.IsNullOrWhiteSpace(this.AdjustmentType);
	}
}
