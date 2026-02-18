#nullable enable
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a filter for the 'companies' GQL-query.
/// </summary>
public class CompaniesQueryFilter : DateQueryFilter
{
	/// <summary>
	/// Gets or sets the company name value.
	/// </summary>
	[Description("name")]
	public FilterArgument<string>? Name { get; set; }
}
