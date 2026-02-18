using Newtonsoft.Json;
using PX.Commerce.Core;

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Discount applications capture the intentions of a discount source at the time of application on an order's line items or shipping lines.
/// </summary>
public class DiscountApplicationGQL : BCAPIEntity
{
	/// <summary>
	/// The method by which the discount's value is applied to its entitled items.
	/// </summary>
	[JsonProperty("allocationMethod")]
	[GraphQLField("allocationMethod", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ManualDiscountApplication)]
	[GraphQLField("allocationMethod", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.AutomaticDiscountApplication)]
	[GraphQLField("allocationMethod", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.DiscountCodeApplication)]
	[GraphQLField("allocationMethod", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ScriptDiscountApplication)]
	public string AllocationMethod { get; set; }

	/// <summary>
	/// How the discount amount is distributed on the discounted lines.
	/// </summary>
	[JsonProperty("targetSelection")]
	[GraphQLField("targetSelection", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, nameof(DiscountApplicationInterfaces.ManualDiscountApplication))]
	[GraphQLField("targetSelection", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, nameof(DiscountApplicationInterfaces.AutomaticDiscountApplication))]
	[GraphQLField("targetSelection", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, nameof(DiscountApplicationInterfaces.DiscountCodeApplication))]
	[GraphQLField("targetSelection", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, nameof(DiscountApplicationInterfaces.ScriptDiscountApplication))]
	public string TargetSelection { get; set; }

	/// <summary>
	/// An ordered index that can be used to identify the discount application and indicate the precedence of the discount application for calculations.
	/// </summary>
	[JsonProperty("index")]
	[GraphQLField("index", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int, DiscountApplicationInterfaces.ManualDiscountApplication)]
	[GraphQLField("index", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int, DiscountApplicationInterfaces.AutomaticDiscountApplication)]
	[GraphQLField("index", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int, DiscountApplicationInterfaces.DiscountCodeApplication)]
	[GraphQLField("index", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.Int, DiscountApplicationInterfaces.ScriptDiscountApplication)]
	public int Index { get; set; }

	/// <summary>
	/// An ordered index that can be used to identify the discount application and indicate the precedence of the discount application for calculations.
	/// </summary>
	[JsonProperty("targetType", NullValueHandling = NullValueHandling.Ignore)]
	[GraphQLField("targetType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ManualDiscountApplication)]
	[GraphQLField("targetType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.AutomaticDiscountApplication)]
	[GraphQLField("targetType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.DiscountCodeApplication)]
	[GraphQLField("targetType", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ScriptDiscountApplication)]
	public string TargetType { get; set; }

	/// <summary>
	/// The description of the discount application.
	/// </summary>
	[GraphQLField("description", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ManualDiscountApplication)]
	[GraphQLField("description", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ScriptDiscountApplication)]
	public string Description { get; set; }

	/// <summary>
	/// The title of the discount application or the title of the application as defined by the Script.
	/// </summary>
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ManualDiscountApplication)]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.AutomaticDiscountApplication)]
	[GraphQLField("title", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.ScriptDiscountApplication)]
	public string Title { get; set; }

	/// <summary>
	/// The string identifying the discount code that was used at the time of application.
	/// </summary>
	[GraphQLField("code", GraphQLConstants.DataType.Scalar, GraphQLConstants.ScalarType.String, DiscountApplicationInterfaces.DiscountCodeApplication)]
	public string Code { get; set; }

	/// <summary>
	/// The value of the discount application.
	/// </summary>
	[JsonProperty("value")]
	[GraphQLField("value", GraphQLConstants.DataType.Union, typeof(PricingValueGQL), DiscountApplicationInterfaces.ManualDiscountApplication)]
	[GraphQLField("value", GraphQLConstants.DataType.Union, typeof(PricingValueGQL), DiscountApplicationInterfaces.AutomaticDiscountApplication)]
	[GraphQLField("value", GraphQLConstants.DataType.Union, typeof(PricingValueGQL), DiscountApplicationInterfaces.DiscountCodeApplication)]
	[GraphQLField("value", GraphQLConstants.DataType.Union, typeof(PricingValueGQL), DiscountApplicationInterfaces.ScriptDiscountApplication)]
	public PricingValueGQL Value { get; set; }
}
