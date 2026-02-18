#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single draft order response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class DraftOrderResponse : IEntityResponse<DraftOrderDataGQL>
{
	/// <inheritdoc/>
	[JsonProperty("draftOrder")]
	public DraftOrderDataGQL? TEntityData { get; set; }
}
