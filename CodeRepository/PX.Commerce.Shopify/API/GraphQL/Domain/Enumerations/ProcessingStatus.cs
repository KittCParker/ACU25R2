#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the possible values for the processing status of the media/file/image.
/// </summary>
public static class ProcessingStatus
{
	/// <summary>
	/// Holds a constant value for the failed status.
	/// </summary>
	public const string Failed = "FAILED";

	/// <summary>
	/// Holds a constant value for the processing status.
	/// </summary>
	public const string Processing = "PROCESSING";

	/// <summary>
	/// Holds a constant value for the ready status.
	/// </summary>
	public const string Ready = "READY";

	/// <summary>
	/// Holds a constant value for the uploaded status.
	/// </summary>
	public const string Uploaded = "UPLOADED";
}
