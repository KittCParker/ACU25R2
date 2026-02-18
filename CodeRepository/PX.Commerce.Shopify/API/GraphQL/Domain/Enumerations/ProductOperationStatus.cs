#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the state of this product operation.
/// </summary>
public static class ProductOperationStatus
{
	/// <summary>
	/// Holds a constant value for the operation is currently running.
	/// </summary>
	public const string Active = "ACTIVE";

	/// <summary>
	/// Holds a constant value for the operation has been completed.
	/// </summary>
	public const string Complete = "COMPLETE";

	/// <summary>
	/// Holds a constant value for the operation has been created.
	/// </summary>
	public const string Created = "CREATED";
}
