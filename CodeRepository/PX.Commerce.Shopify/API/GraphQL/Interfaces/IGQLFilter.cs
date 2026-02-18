#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines an interface for GQL filters.
/// </summary>
public interface IGQLFilter
{
	/// <summary>
	/// Gets the GQL-query for the filter.
	/// </summary>
	/// <returns>The GQL-query for the filter.</returns>
	string GetQuery();
}
