#nullable enable

using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Objects;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the PaymentTermsTemplate of the shop's online store.
/// </summary>
[GraphQLObject(TypeNameInNodeInterface = "PaymentTermsTemplate", NodeName = "paymentTermsTemplates")]
public class PaymentTermsTemplateGQL : BCAPIEntity, INode, IPaymentTerms
{
	/// <summary>
	/// A globally-unique identifier.
	/// </summary>
	[JsonProperty("id")]
	[GraphQLField("id", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.ID)]
	public string? Id { get; set; }

	/// <summary>
	/// The number of days between the issued date and due date if this is the net type of payment terms.
	/// </summary>
	[JsonProperty("dueInDays")]
	[GraphQLField("dueInDays", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int)]
	public int? DueInDays { get; set; }

	/// <summary>
	/// The description of the payment terms template.
	/// </summary>
	[JsonProperty("description")]
	[GraphQLField("description", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Description { get; set; }

	/// <summary>
	/// The name of the payment terms template.
	/// </summary>
	[JsonProperty("name")]
	[GraphQLField("name", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? Name { get; set; }

	/// <summary>
	/// The type of the payment terms template.
	/// </summary>
	[JsonProperty("paymentTermsType")]
	[GraphQLField("paymentTermsType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? PaymentTermsType { get; set; }

	/// <summary>
	/// The translated payment terms template name.
	/// </summary>
	[JsonProperty("translatedName")]
	[GraphQLField("translatedName", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String)]
	public string? TranslatedName { get; set; }
}
