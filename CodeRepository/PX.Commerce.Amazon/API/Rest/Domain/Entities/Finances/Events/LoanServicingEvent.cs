using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing information related to a loan advance, loan payment, or loan refund.
	/// </summary>
	public class LoanServicingEvent : BCAPIEntity
	{
		/// <summary>
		/// Gets or sets the amount of the loan.
		/// </summary>
		/// <value>The amount of the loan.</value>
		[JsonProperty("LoanAmount")]
		public Currency LoanAmount { get; set; }

		/// <summary>
		/// Gets or sets the type of event.
		/// </summary>
		/// <value>The type of event.</value>
		[JsonProperty("SourceBusinessEventType")]
		public string SourceBusinessEventType { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid =>
			this.LoanAmount != null
			&& this.LoanAmount.IsValid
			&& !string.IsNullOrWhiteSpace(this.SourceBusinessEventType);
	}
}
