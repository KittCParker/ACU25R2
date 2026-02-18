using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing an event related to a value added service charge.
	/// </summary>
	public class ValueAddedServiceChargeEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets a short description of the service charge event.
		/// </summary>
		/// <value>A short description of the service charge event.</value>
		[JsonProperty("Description")]
		public string Description { get; set; }

		/// <summary>
		/// Gets or sets the date and time when the financial event was posted.
		/// </summary>
		/// <value>The date and time when the financial event was posted.</value>
		[JsonProperty("PostedDate")]
		public DateTime? PostedDate { get; set; }

		/// <summary>
		/// Gets or sets the amount of the service charge event.
		/// </summary>
		/// <value>The amount of the service charge event.</value>
		[JsonProperty("TransactionAmount")]
		public Currency TransactionAmount { get; set; }

		/// <summary>
		/// Gets or sets the type of transaction.
		/// </summary>
		/// <value>The type of transaction.</value>
		/// <remarks>Example: 'Other Support Service fees'.</remarks>
		[JsonProperty("TransactionType")]
		public string TransactionType { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid => 
			this.TransactionAmount != null
			&& this.TransactionAmount.IsValid
			&& !string.IsNullOrWhiteSpace(this.TransactionType);
	}
}
