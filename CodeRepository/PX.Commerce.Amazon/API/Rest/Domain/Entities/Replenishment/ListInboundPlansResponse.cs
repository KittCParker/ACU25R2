#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The listInboundPlans response.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ListInboundPlansResponse : IEntitiesResponse<InboundPlanSummary>
{
	/// <summary>
	/// A list of inbound plans with minimal information.
	/// </summary>
	[JsonProperty("inboundPlans")]
	public IEnumerable<InboundPlanSummary>? Payload { get; set; }

	/// <summary>
	/// Contains tokens to fetch from a certain page.
	/// </summary>
	[JsonProperty("pagination")]
	public Pagination? Pagination { get; set; }
}
