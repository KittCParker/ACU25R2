using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing a period which taxwithholding on seller's account is calculated.
	/// </summary>
	public class TaxWithholdingPeriod
	{
		/// <summary>
		/// Gets or sets the end of the time range.
		/// </summary>
		/// <value>The end of the time range.</value>
		[JsonProperty("EndDate")]
		public DateTime? EndDate { get; set; }

		/// <summary>
		/// Gets or sets the start of the time range.
		/// </summary>
		/// <value>The start of the time range.</value>
		[JsonProperty("StartDate")]
		public DateTime? StartDate { get; set; }
	}
}
