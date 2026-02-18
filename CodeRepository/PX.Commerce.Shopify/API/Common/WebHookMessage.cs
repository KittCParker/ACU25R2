#nullable enable

using System;
using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API;

/// <summary>
/// Represents a webhook message received from Shopify.
/// </summary>
[JsonObject(Description = BCCaptions.WebHookMessage)]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class WebHookMessage
{
	/// <summary>
	/// Gets or sets the unique identifier of the webhook message.
	/// </summary>
	[JsonProperty("id")]
	public virtual long? Id { get; set; }

	/// <summary>
	/// Date and time when the data was created. The API returns this value in ISO 8601 format.
	/// </summary>
	[JsonProperty("created_at")]
	[ShouldNotSerialize]
	public DateTime? DateCreatedAt { get; set; }

	/// <summary>
	/// Date and time when the data was updated. The API returns this value in ISO 8601 format.
	/// </summary>
	[JsonProperty("updated_at")]
	[ShouldNotSerialize]
	public DateTime? DateModifiedAt { get; set; }
}
