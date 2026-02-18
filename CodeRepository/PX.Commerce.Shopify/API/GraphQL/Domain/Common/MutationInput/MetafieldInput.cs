#nullable enable
using Newtonsoft.Json;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The input fields to use to create or update a metafield through a mutation on the owning resource. An alternative way to create or update a metafield is by using the metafieldsSet mutation.
/// </summary>
public class MetafieldInput
{
	/// <summary>
	/// The unique ID of the metafield. You don't include an ID when you create a metafield because the metafield ID is created automatically. The ID is required when you update a metafield.
	/// </summary>
	[JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
	public string? Id { get; set; }

	/// <summary>
	/// The key name of the metafield. Required when creating but optional when updating.
	/// </summary>
	[JsonProperty("key", NullValueHandling = NullValueHandling.Ignore)]
	public string? Key { get; set; }

	/// <summary>
	/// The namespace for a metafield. The namespace is required when you create a metafield and is optional when you update a metafield.
	/// </summary>
	[JsonProperty("namespace", NullValueHandling = NullValueHandling.Ignore)]
	public string? Namespace { get; set; }

	/// <summary>
	/// The value of a metafield.
	/// </summary>
	[JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
	public string? Value { get; set; }

	/// <summary>
	/// The metafield's type. The metafield type is required when you create a metafield and is optional when you update a metafield.
	/// </summary>
	[JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
	public string? Type { get; set; }
}
