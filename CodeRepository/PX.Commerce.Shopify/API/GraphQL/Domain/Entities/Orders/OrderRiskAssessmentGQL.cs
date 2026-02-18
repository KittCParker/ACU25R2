#nullable enable

using Newtonsoft.Json;
using System.Collections.Generic;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The risk assessments for an order.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderRiskAssessmentGQL
{
	/// <summary>
	/// A description of the fact.
	/// </summary>
	[JsonProperty("facts")]
	[GraphQLField("facts", GraphQLConstants.DataType.Object, typeof(OrderRiskFactGQL))]
	public List<OrderRiskFactGQL> Facts { get; set; } = new();

	/// <summary>
	/// Represents the likelihood that the order is fraudulent, as determined by this risk assessment.<br/>
	/// The value corresponds to one of the constants defined in <see cref="OrderRiskLevel"/>.
	/// </summary>
	[JsonProperty("riskLevel")]
	[GraphQLField("riskLevel", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? RiskLevel { get; set; }
}
