#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the set of valid sort keys for the FulfillmentOrder query.
/// </summary>
public static class FulfillmentOrderSortKeys
{
	/// <summary>
	/// Sort by the id value.
	/// </summary>
	public const string Id = "ID";

	/// <summary>
	/// Sort by relevance to the search terms when the query parameter is specified on the connection.
	/// </summary>
	/// <remarks>
	/// Don't use this sort key when no search query is specified.
	/// </remarks>
	public const string Relevance = "RELEVANCE";

	/// <summary>
	/// Sort by the updated_at value.
	/// </summary>
	public const string Updated_At = "UPDATED_AT";
}
