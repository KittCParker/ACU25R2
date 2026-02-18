#nullable enable
using System.Collections.Generic;
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the response container of nodes list of company locations.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class CompanyLocationsResponseData : INodeListResponse<CompanyLocationDataGQL>
{
	/// <summary>
	/// The response data part
	/// </summary>
	[JsonProperty("nodes")]
	public IEnumerable<CompanyLocationDataGQL> Nodes { get; set; }

	/// <summary>
	/// The response PageInfo part
	/// </summary>
	public PageInfo PageInfo { get; set; }
}
