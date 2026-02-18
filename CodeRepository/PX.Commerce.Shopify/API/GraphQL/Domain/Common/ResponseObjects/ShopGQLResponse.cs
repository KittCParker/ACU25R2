# nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the container of a single shop response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class ShopGQLResponse : IEntityResponse<ShopGQL>
{
	/// <inheritdoc/>
	[JsonProperty("shop")]
	public ShopGQL? TEntityData { get; set; }
}
