#nullable enable
using Newtonsoft.Json;
using System;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product publish.
/// </summary>
public class PublicationInput
{
	/// <summary>
	/// Gets or sets the ID of the publication.
	/// </summary>
	/// <value>The ID of the publication.</value>
	[JsonProperty("publicationId", NullValueHandling = NullValueHandling.Ignore)]
	public string? PublicationId { get; set; }

	/// <summary>
	/// Gets or sets the date and time that the resource was published.
	/// </summary>
	/// <value>The date and time that the resource was published.</value>
	[JsonProperty("publishDate", NullValueHandling = NullValueHandling.Ignore)]
	public DateTime? PublishDate { get; set; }
}
