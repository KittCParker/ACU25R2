#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The response schema for the listFinancialEvents operation.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class GetFinancialGroupEventsResponse : IEntityPayloadResponse<FinancialGroupEventsPage>
{
	/// <summary>
	/// The payload for the listFinancialEvents operation.
	/// </summary>
	/// <value>The payload for the listFinancialEvents operation.</value>
	[JsonProperty("payload")]
	public FinancialGroupEventsPage? Payload { get; set; }
}
