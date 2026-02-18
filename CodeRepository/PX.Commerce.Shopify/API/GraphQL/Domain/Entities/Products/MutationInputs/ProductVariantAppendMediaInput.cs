#nullable enable
using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents an input class for product variant append media.
/// </summary>
public class ProductVariantAppendMediaInput
{
	/// <summary>
	/// Gets or sets the list of the media to detach from the variant.
	/// </summary>
	/// <value>The list of the media to detach from the variant.</value>
	[JsonProperty("mediaIds", Required = Required.Always)]
	public IEnumerable<string>? MediaIds { get; set; }

	/// <summary>
	/// Gets or sets the variant from which media will be detached.
	/// </summary>
	/// <value>The variant from which media will be detached.</value>
	[JsonProperty("variantId", Required = Required.Always)]
	public string? VariantId { get; set; }
}
