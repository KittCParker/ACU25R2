#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The listShipmentItems response.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ListInboundPlanShipmentItemsResponse : IEntitiesResponse<ReplenishmentItem>
{
	/// <summary>
	/// A list of boxes in an inbound plan.
	/// </summary>
	[JsonProperty("items")]
	public IEnumerable<ReplenishmentItem>? Payload { get; set; }

	/// <summary>
	/// Contains tokens to fetch from a certain page.
	/// </summary>
	[JsonProperty("pagination")]
	public Pagination? Pagination { get; set; }
}
