#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using System.Collections.Generic;
using System.Linq;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The risk assessments for an order.
/// </summary>
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class OrderRiskSummaryGQL
{
	/// <summary>
	/// The score of Cancel recommendation
	/// </summary>
	public const decimal ScoreOfCancel = 80m;

	/// <summary>
	/// The score of Investigate recommendation
	/// </summary>
	public const decimal ScoreOfInvestigate = 40m;

	/// <summary>
	/// The score of Accept recommendation
	/// </summary>
	public const decimal ScoreOfAccept = 10m;

	/// <summary>
	/// The score of None recommendation
	/// </summary>
	public const decimal ScoreOfNone = 0m;
	/// <summary>
	/// The list of risk assessments for the order.
	/// </summary>
	[JsonProperty("assessments")]
	[GraphQLField("assessments", GraphQLConstants.DataType.Object, typeof(OrderRiskAssessmentGQL))]
	public List<OrderRiskAssessmentGQL> Assessments { get; set; } = [];

	/// <summary>
	/// Virtual field to be compatible with old RestAPI field.
	/// Link to <see cref="Assessments"/> and represents the Description from the first Assessments
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Message, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Message { get => Assessments?.FirstOrDefault()?.Facts?.FirstOrDefault()?.Description; }

	/// <summary>
	/// The recommendation for the order based on the results of the risk assessments. This suggests the action the merchant should take with regards to its risk of fraud.
	/// </summary>
	[JsonProperty("recommendation")]
	[GraphQLField("recommendation", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.Recommendation, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public string? Recommendation { get; set; }

	/// <summary>
	/// It's the virtual field for converting the risk recommendation to risk score.<br/>
	/// The score is higher represents the risk is higher. <br/>
	/// OrderRiskRecommendationResult.Cancel is 80. <br/>
	/// OrderRiskRecommendationResult.Investigate is 40,<br/>
	/// OrderRiskRecommendationResult.Accept is 10 <br/>
	/// OrderRiskRecommendationResult.None is 0. <br/>
	/// </summary>
	[JsonIgnore]
	[CommerceDescription(ShopifyCaptions.Score, FieldFilterStatus.Skipped, FieldMappingStatus.Import)]
	public decimal RiskScore {
		get => Recommendation switch
		{
			OrderRiskRecommendationResult.Cancel => ScoreOfCancel,
			OrderRiskRecommendationResult.Investigate => ScoreOfInvestigate,
			OrderRiskRecommendationResult.Accept => ScoreOfAccept,
			OrderRiskRecommendationResult.None => ScoreOfNone,
			_ => ScoreOfNone,
		};
	}
}
