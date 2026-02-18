#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single publication response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PublicationResponse : IEntityResponse<PublicationGQL>
{
	/// <inheritdoc/>
	[JsonProperty("publication")]
	public PublicationGQL? TEntityData { get; set; }
}
