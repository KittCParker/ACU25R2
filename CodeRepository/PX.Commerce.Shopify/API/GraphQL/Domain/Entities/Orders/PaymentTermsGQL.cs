#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// The risk assessments for an order.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "PaymentTerms")]
[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public class PaymentTermsGQL : BCAPIEntity, INode
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// Duration of payment terms in days based on the payment terms template used to create the payment terms.
	/// </summary>
	[JsonProperty("dueInDays")]
	[GraphQLField("dueInDays", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	[CommerceDescription(ShopifyCaptions.DueInDays, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public int? DueInDays { get; set; }

	/// <summary>
	/// Whether the payment terms have overdue payment schedules.
	/// </summary>
	[JsonProperty("overdue")]
	[GraphQLField("overdue", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Boolean)]
	public bool? Overdue { get; set; }

	/// <summary>
	/// The name of the payment terms template used to create the payment terms.
	/// </summary>
	[JsonProperty("paymentTermsName")]
	[GraphQLField("paymentTermsName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.PaymentTermsName, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? PaymentTermsName { get; set; }

	/// <summary>
	/// The payment terms template type used to create the payment terms.
	/// </summary>
	[JsonProperty("paymentTermsType")]
	[GraphQLField("paymentTermsType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	[CommerceDescription(ShopifyCaptions.PaymentTermsType, FieldFilterStatus.Filterable, FieldMappingStatus.Import)]
	public string? PaymentTermsType { get; set; }

	/// <summary>
	/// The payment terms name, translated into the shop admin's preferred language.
	/// </summary>
	[JsonProperty("translatedName")]
	[GraphQLField("translatedName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? TranslatedName { get; set; }
}
