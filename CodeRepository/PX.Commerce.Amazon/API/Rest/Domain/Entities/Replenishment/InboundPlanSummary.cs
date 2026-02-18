#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// A light-weight inbound plan.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class InboundPlanSummary : BCAPIEntity
{
	/// <summary>
	/// The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ.
	/// </summary>
	/// <value>The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ..</value>
	[JsonProperty("createdAt")]
	public DateTime? CreatedAt { get; set; }

	/// <summary>
	/// The date when the order was created.
	/// </summary>
	/// <value>The date when the order was created.</value>
	[JsonProperty("inboundPlanId")]
	public string? InboundPlanId { get; set; }

	/// <summary>
	/// The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ.
	/// </summary>
	/// <value>The ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ssZ..</value>
	[JsonProperty("lastUpdatedAt")]
	public DateTime? LastUpdatedAt { get; set; }

	/// <summary>
	/// Human-readable name of the inbound plan.
	/// </summary>
	/// <value>Human-readable name of the inbound plan.</value>
	[JsonProperty("name")]
	public string? Name { get; set; }

	/// <summary>
	/// Current status of the inbound plan.
	/// </summary>
	/// <value>ACTIVE, VOIDED, SHIPPED, ERRORED.</value>
	[JsonProperty("Status")]
	public string? Status { get; set; }

	/// <summary>
	/// Marketplace IDs.
	/// </summary>
	/// <value>Marketplace IDs.</value>
	[JsonProperty("marketplaceIds")]
	public List<string>? MarketplaceIds { get; set; }

	/// <summary>
	/// Specific details to identify a place.
	/// </summary>
	/// <value>Specific details to identify a place.</value>
	[JsonProperty("sourceAddress")]
	public Address? SourceAddress { get; set; }
}
