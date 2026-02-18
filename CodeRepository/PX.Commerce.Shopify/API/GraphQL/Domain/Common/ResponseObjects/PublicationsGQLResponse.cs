#nullable enable
using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the collection of publications response from Shopify.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PublicationsGQLResponse : IEntitiesResponses<PublicationGQL, PublicationsGQLResponseData>
{
	/// <inheritdoc />
	[JsonProperty("publications")]
	public PublicationsGQLResponseData? TEntitiesData { get; set; }
}
