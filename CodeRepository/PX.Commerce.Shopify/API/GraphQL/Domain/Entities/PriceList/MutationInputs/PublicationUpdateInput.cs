#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// https://shopify.dev/docs/api/admin-graphql/2024-10/mutations/publicationUpdate
/// </summary>
public class PublicationUpdateInput
{
	public const int MaxNumberToAdd = 50;
	public const int MaxNumberToRemove = 50;

	/// <summary>
	/// Whether new products should be automatically published to the publication.
	/// </summary>
	[JsonProperty("autoPublish")]
	public bool AutoPublish { get; set; } = false;

	/// <summary>
	/// A list of publishable IDs to add. The maximum number of publishables to update simultaneously is 50.
	/// </summary>
	[JsonProperty("publishablesToAdd")]
	public string[] PublishablesToAdd { get; set; } = [];

	/// <summary>
	/// A list of publishable IDs to remove. The maximum number of publishables to update simultaneously is 50.
	/// </summary>
	[JsonProperty("publishablesToRemove")]
	public string[] PublishablesToRemove { get; set; } = [];
}
