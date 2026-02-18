#nullable enable
using System;
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a base date filter for the GQL-queries.
/// </summary>
public class DateQueryFilter : FilterBase, IGQLFilter
{
	/// <summary>
	/// Gets or sets the created_at value.
	/// </summary>
	[Description("created_at")]
	public FilterArgument<DateTime>? CreatedAt { get; set; }

	/// <summary>
	/// Gets or sets the updated_at value.
	/// </summary>
	[Description("updated_at")]
	public FilterArgument<DateTime>? UpdatedAt { get; set; }
}
