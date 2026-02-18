using Newtonsoft.Json;
using PX.Commerce.Core;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing an event related to an Adhoc Disbursement.
	/// </summary>
	public class AdhocDisbursementEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets the date and time when the financial event was posted.
		/// </summary>
		/// <value>The date and time when the financial event was posted.</value>
		[JsonProperty("PostedDate")]
		public DateTime? PostedDate { get; set; }

		/// <summary>
		/// Gets or sets the amount of the transaction.
		/// </summary>
		/// <value>The amount of the transaction.</value>
		[JsonProperty("TransactionAmount")]
		public Currency TransactionAmount { get; set; }

		/// <summary>
		/// Gets or sets the identifier for the transaction.
		/// </summary>
		/// <value>The identifier for the transaction.</value>
		[JsonProperty("TransactionId")]
		public string TransactionId { get; set; }

		/// <summary>
		/// Gets or sets the type of transaction.
		/// </summary>
		/// <value>The type of transaction.</value>
		/// <remarks>Example: "Disbursed to Amazon Gift Card balance".</remarks>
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
