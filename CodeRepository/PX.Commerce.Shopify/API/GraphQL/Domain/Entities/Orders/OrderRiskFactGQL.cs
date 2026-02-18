#nullable enable

using Newtonsoft.Json;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// A risk fact belongs to a single risk assessment and serves to provide additional context for an assessment. Risk facts are not necessarily tied to the result of the recommendation.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderRiskFactGQL
{
	/// <summary>
	/// A description of the fact.
	/// </summary>
	[JsonProperty("description")]
	[GraphQLField("description", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Description { get; set; }

	/// <summary>
	/// Indicates whether the fact is a negative, neutral or positive contributor with regards to risk.
	/// </summary>
	[JsonProperty("sentiment")]
	[GraphQLField("sentiment", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Sentiment { get; set; }
}
