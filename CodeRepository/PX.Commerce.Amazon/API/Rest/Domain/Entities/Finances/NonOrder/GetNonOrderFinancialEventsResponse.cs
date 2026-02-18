using Newtonsoft.Json;
using PX.Commerce.Amazon.API.Rest.Converters;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest
{
	/// <summary>
	/// The response schema for the listFinancialEvents operation.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class GetNonOrderFinancialEventsResponse : IEntityPayloadResponse<NonOrderFinancialEventsPage>
    {
        /// <summary>
        /// The payload for the listFinancialEvents operation.
        /// </summary>
        /// <value>The payload for the listFinancialEvents operation.</value>
        [JsonProperty("payload")]
        public NonOrderFinancialEventsPage Payload { get; set; }
	}

    /// <summary>
	/// The response schema for the listFinancialEvents operation.
	/// </summary>
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
    public class NonOrderFinancialEventsPage : IEntityListResponse<NonOrderFinancialEvents>
	{
        /// <summary>
        /// Contains all information related to a financial event.
        /// </summary>
        /// <value>Contains all information related to a financial event.</value>
        [JsonProperty("FinancialEvents")]
		[JsonConverter(typeof(SingleOrArrayConverter<NonOrderFinancialEvents>))]
		public IEnumerable<NonOrderFinancialEvents> Data { get; set; }

		/// <summary>
		/// Gets or sets a string token returned in the response of your previous request.
		/// </summary>
		/// <value>A string token returned in the response of your previous request.</value>
		[JsonProperty("NextToken")]
		public string NextToken { get; set; }
	}
}
