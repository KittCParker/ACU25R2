
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Defines constant values for different levels of order fraud risk.<br/>
/// https://shopify.dev/docs/api/admin-graphql/latest/enums/RiskAssessmentResult
/// </summary>
public static class OrderRiskLevel
{
	/// <summary>
	/// Indicates a high likelihood that the order is fraudulent.
	/// </summary>
	public const string High = "HIGH";

	/// <summary>
	/// Indicates a medium likelihood that the order is fraudulent.
	/// </summary>
	public const string Medium = "MEDIUM";

	/// <summary>
	/// Indicates a low likelihood that the order is fraudulent.
	/// </summary>
	public const string Low = "LOW";

	/// <summary>
	/// Indicates that the risk assessment will not provide a recommendation for the order.
	/// </summary>
	public const string None = "NONE";

	/// <summary>
	/// Indicates that the risk assessment is still pending.
	/// </summary>
	public const string Pending = "PENDING";
}

