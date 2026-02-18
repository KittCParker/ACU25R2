#nullable enable
using System.ComponentModel;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Provides a filter for the 'customers' GQL-query.
/// </summary>
public class CustomersQueryFilter : FilterBase, IGQLFilter
{
	/// <summary>
	/// Gets or sets the customer email value.
	/// </summary>
	[Description("email")]
	public FilterArgument<string>? Email { get; set; }

	/// <summary>
	/// Gets or sets the customer phone value.
	/// </summary>
	[Description("phone")]
	public FilterArgument<string>? Phone { get; set; }
}
