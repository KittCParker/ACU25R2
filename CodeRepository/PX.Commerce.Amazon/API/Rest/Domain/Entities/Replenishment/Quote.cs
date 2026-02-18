#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The estimated shipping cost associated with the transportation option.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class Quote : BCAPIEntity
{
	/// <summary>
	/// Currency definition.
	/// </summary>
	[JsonProperty("cost")]
	public Currency? Cost { get; set; }

	/// <summary>
	/// The timestamp at which this transportation option quote becomes no longer valid.
	/// This is based in ISO 8601 datetime with pattern yyyy-MM-ddTHH:mm:ss.SSSZ.
	/// </summary>
	[JsonProperty("expiration")]
	public string? Expiration { get; set; }

	/// <summary>
	/// Voidable until timestamp.
	/// </summary>
	[JsonProperty("voidableUntil")]
	public string? VoidableUntil { get; set; }
}
