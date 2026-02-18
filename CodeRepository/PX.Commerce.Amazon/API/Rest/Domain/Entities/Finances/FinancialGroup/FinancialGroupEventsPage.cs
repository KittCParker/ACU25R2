#nullable enable
using Newtonsoft.Json;
using PX.Commerce.Amazon.API.Rest.Converters;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The response schema for the listFinancialEvents operation.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class FinancialGroupEventsPage : IEntityListResponse<FinancialGroupEvents>
{
	/// <summary>
	/// Contains all information related to a financial event.
	/// </summary>
	/// <value>Contains all information related to a financial event.</value>
	[JsonProperty("FinancialEvents")]
	[JsonConverter(typeof(SingleOrArrayConverter<FinancialGroupEvents>))]
	public IEnumerable<FinancialGroupEvents>? Data { get; set; }

	/// <summary>
	/// Gets or sets a string token returned in the response of your previous request.
	/// </summary>
	/// <value>A string token returned in the response of your previous request.</value>
	[JsonProperty("NextToken")]
	public string? NextToken { get; set; }
}
