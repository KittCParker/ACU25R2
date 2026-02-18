#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the possible values for the product status.
/// </summary>
public static class ProductStatusGQL
{
	/// <summary>
	/// Holds a constant value for the active status.
	/// </summary>
	public const string Active = "ACTIVE";

	/// <summary>
	/// Holds a constant value for the archived status.
	/// </summary>
	public const string Archived = "ARCHIVED";

	/// <summary>
	/// Holds a constant value for the draft status.
	/// </summary>
	public const string Draft = "DRAFT";

	/// <summary>
	/// Holds a constant value for the unlisted status.
	/// </summary>
	public const string Unlisted = "UNLISTED";
}
