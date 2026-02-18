using Newtonsoft.Json;
using System;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing information related to payment instrument.
	/// </summary>
	public class ChargeInstrument
	{
		/// <summary>
		/// Gets or sets a short description of the charge instrument.
		/// </summary>
		/// <value>A short description of the charge instrument.</value>
		[JsonProperty("Description")]
		public string Description { get; set; }

		/// <summary>
		/// Gets or sets the account tail (trailing digits) of the charge instrument.
		/// </summary>
		/// <value>The account tail (trailing digits) of the charge instrument.</value>
		[JsonProperty("Tail")]
		public string Tail { get; set; }

		/// <summary>
		/// Gets or sets the amount charged to this charge instrument.
		/// </summary>
		/// <value>The amount charged to this charge instrument.</value>
		[JsonProperty("Amount")]
		public Currency Amount { get; set; }
	}
}
