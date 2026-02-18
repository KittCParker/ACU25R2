#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Contains tokens to fetch from a certain page.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class Pagination : BCAPIEntity
{
	/// <summary>
	/// Gets or sets a string token returned in the response of your previous request.
	/// </summary>
	/// <value>A string token returned in the response of your previous request.</value>
	[JsonProperty("nextToken")]
	public string? NextToken { get; set; }
}
