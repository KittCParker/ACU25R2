using Newtonsoft.Json;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// Represents a dto for storing an event related to a financial event group.
	/// </summary>
	public class FinancialEventGroupList : IEntityListResponse<FinancialEventGroup>
	{
		/// <summary>
		/// Gets or sets a list of information related to a financial event group.
		/// </summary>
		/// <value>A list of information related to a financial event group.</value>
		[JsonProperty("FinancialEventGroupList")]
		public IEnumerable<FinancialEventGroup> Data { get; set; }

		/// <summary>
		/// Gets or sets a string token returned in the response of your previous request.
		/// </summary>
		/// <value>A string token returned in the response of your previous request.</value>
		[JsonProperty("NextToken")]
		public string NextToken { get; set; }
	}
}
