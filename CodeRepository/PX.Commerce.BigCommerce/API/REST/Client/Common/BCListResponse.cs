#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace PX.Commerce.BigCommerce.API.REST;

/// <summary>
/// Generic model for BigCommerce response for a list of items.
/// </summary>
/// <typeparam name="T"></typeparam>
public class BCListResponse<T> : IEntitiesResponse<T>
{
	[JsonProperty("data")]
	public List<T> Data { get; set; } = new();

	[JsonProperty("meta")]
	public Meta? Meta { get; set; }
}
