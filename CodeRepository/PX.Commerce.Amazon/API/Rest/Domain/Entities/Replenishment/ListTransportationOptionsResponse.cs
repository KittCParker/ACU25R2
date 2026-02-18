#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The listTransportationOptions response.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ListTransportationOptionsResponse : IEntitiesResponse<TransportationOption>
{
	/// <summary>
	/// Transportation options generated for the placement option.
	/// </summary>
	[JsonProperty("transportationOptions")]
	public IEnumerable<TransportationOption>? Payload { get; set; }

	/// <summary>
	/// Contains tokens to fetch from a certain page.
	/// </summary>
	[JsonProperty("pagination")]
	public Pagination? Pagination { get; set; }
}
