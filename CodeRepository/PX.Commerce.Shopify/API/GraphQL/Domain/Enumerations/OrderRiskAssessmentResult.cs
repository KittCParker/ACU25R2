#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Risk Assessment Result
/// </summary>
public static class OrderRiskAssessmentResult
{
	/// <summary>
	/// Indicates a high likelihood that the order is fraudulent.
	/// </summary>
	public const string High = "HIGH";

	/// <summary>
	/// Indicates a low likelihood that the order is fraudulent.
	/// </summary>
	public const string Low = "LOW";

	/// <summary>
	/// Indicates a medium likelihood that the order is fraudulent.
	/// </summary>
	public const string Medium = "MEDIUM";

	/// <summary>
	/// Indicates that the risk assessment will not provide a recommendation for the order.
	/// </summary>
	public const string None = "NONE";

	/// <summary>
	/// Indicates that the risk assessment is still pending.
	/// </summary>
	public const string Pending = "PENDING";
}
