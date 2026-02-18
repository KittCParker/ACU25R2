#nullable enable
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a filter for the 'productVariants' GQL-query.
/// </summary>
public class ProductVariantsQueryFilter : FilterBase, IGQLFilter
{
	/// <summary>
	/// Gets or sets the product_id value.
	/// </summary>
	[Description("product_id")]
	public FilterArgument<string>? ProductId { get; set; }

	/// <summary>
	/// Gets or sets the variant sku value.
	/// </summary>
	[Description("sku")]
	public FilterArgument<string>? Sku { get; set; }
}
