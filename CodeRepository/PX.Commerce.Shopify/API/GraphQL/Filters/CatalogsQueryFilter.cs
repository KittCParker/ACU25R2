#nullable enable
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a filter for the 'catalogs' GQL-query.
/// </summary>
public class CatalogsQueryFilter : FilterBase, IGQLFilter
{
	/// <summary>
	/// Gets or sets the created_at value.
	/// </summary>
	[Description("title")]
	public FilterArgument<string>? Title { get; set; }
}
