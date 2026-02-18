#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Details about the order cancellation.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderCancellationGQL
{
	/// <summary>
	/// Staff provided note for the order cancellation.
	/// </summary>
	[JsonProperty("staffNote")]
	[GraphQLField("staffNote", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? StaffNote { get; set; }
}
