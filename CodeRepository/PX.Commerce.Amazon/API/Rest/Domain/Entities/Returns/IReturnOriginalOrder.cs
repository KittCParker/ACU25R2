#nullable enable

namespace PX.Commerce.Amazon.API.Rest;

/// <summary>
/// Defines an interface to obtain an original order for a return.
/// </summary>
public interface IReturnOriginalOrder
{
	/// <summary>
	/// Gets or sets the original order for the refund.
	/// </summary>
	/// <remarks>The value is used when there are financial events for refund fees.</remarks>
	public Order? OriginalOrder { get; set; }
}
