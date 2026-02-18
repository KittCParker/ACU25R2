#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// OrderRisk recommendation result
/// </summary>
public static class OrderRiskRecommendationResult
{
	/// <summary>
	/// Recommends fulfilling the order.
	/// </summary>
	public const string Accept = "ACCEPT";

	/// <summary>
	/// Recommends canceling the order.
	/// </summary>
	public const string Cancel = "CANCEL";

	/// <summary>
	/// Recommends investigating the order by contacting buyers.
	/// </summary>
	public const string Investigate = "INVESTIGATE";

	/// <summary>
	/// There is no recommended action for the order.
	/// </summary>
	public const string None = "NONE";
}
