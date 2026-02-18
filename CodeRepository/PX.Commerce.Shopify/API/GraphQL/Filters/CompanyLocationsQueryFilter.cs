#nullable enable
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a filter for the 'company locations' GQL-query.
/// </summary>
public class CompanyLocationsQueryFilter : FilterBase, IGQLFilter
{
	/// <summary>
	/// Gets or sets the company location ids.
	/// </summary>
	[Description("ids")]
	public FilterArgument<string>? Ids { get; set; }
}
