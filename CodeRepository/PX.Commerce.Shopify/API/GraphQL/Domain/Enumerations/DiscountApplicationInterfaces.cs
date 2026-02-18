#nullable enable
namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Enumerates the different types of discount application interfaces in Shopify's GraphQL API.
/// </summary>
public static class DiscountApplicationInterfaces
{
	/// <summary>
	/// GraphQL interface type for Manual discount applications capture the intentions of a discount that was manually created for an order.
	/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/objects/ManualDiscountApplication">Read more here</see>.
	/// </summary>
	public const string ManualDiscountApplication = "ManualDiscountApplication";

	/// <summary>
	/// GraphQL interface type for automatic discount applications capture the intentions of a discount that was automatically applied.
	/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/objects/AutomaticDiscountApplication">Read more here</see>.
	/// </summary>
	public const string AutomaticDiscountApplication = "AutomaticDiscountApplication";

	/// <summary>
	/// GraphQL interface type for discount applications capture the intentions of a discount source at the time of application on an order's line items or shipping lines.
	/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/objects/DiscountCodeApplication">Read more here</see>.
	/// </summary>
	public const string DiscountCodeApplication = "DiscountCodeApplication";

	/// <summary>
	/// GraphQL interface type for script discount applications capture the intentions of a discount that was created by a Shopify Script for an order's line item or shipping line.
	/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/objects/ScriptDiscountApplication">Read more here</see>.
	/// </summary>
	public const string ScriptDiscountApplication = "ScriptDiscountApplication";
}
