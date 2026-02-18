#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// The seller's contact information.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ContactInformation : BCAPIEntity
{
	/// <summary>
	/// The email address.
	/// </summary>
	[JsonProperty("email")]
	public string? Email { get; set; }

	/// <summary>
	/// The contact's name.
	/// </summary>
	[JsonProperty("name")]
	public string? Name { get; set; }

	/// <summary>
	/// The phone number.
	/// </summary>
	[JsonProperty("phoneNumber")]
	public string? PhoneNumber { get; set; }
}
