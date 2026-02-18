using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a charge refund transaction.
	/// </summary>
	public class ChargeRefundTransaction
	{
		/// <summary>
		/// Gets or sets the amount of the charge refund credit.
		/// </summary>
		/// <value>The amount of the charge refund credit.</value>
		[JsonProperty("ChargeAmount")]
		public Currency ChargeAmount { get; set; }

		/// <summary>
		/// Gets or sets the type of charge.
		/// </summary>
		/// <value>The type of charge.</value>
		[JsonProperty("ChargeType")]
		public string ChargeType { get; set; }

		/// <summary>
		/// Defines if the instance contains all nesessary information and could be considered as valid.
		/// </summary>
		/// <value>True if the instanse is valid; otherwise - false.</value>
		public bool IsValid => this.ChargeAmount != null 
			&& this.ChargeAmount.IsValid
			&& !string.IsNullOrWhiteSpace(this.ChargeType);
	}
}
