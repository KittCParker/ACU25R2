#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Representing the union names for <see cref="PaymentDetails"/>.<br/>
/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/unions/PaymentDetails"> Read more here</see>.
/// </summary>
public static class PaymentDetailsUnionNames
{
	/// <summary>
	/// Represents Card payment details related to a transaction.
	/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/unions/CardPaymentDetails"> Read more here</see>.<br/>
	/// </summary>
	public const string CardPaymentDetails = "CardPaymentDetails";

	/// <summary>
	/// Local payment methods payment details related to a transaction.
	/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/unions/LocalPaymentMethodsPaymentDetails"> Read more here</see>.<br/>
	/// </summary>
	public const string LocalPaymentMethodsPaymentDetails= "LocalPaymentMethodsPaymentDetails";

	/// <summary>
	/// Shop Pay Installments payment details related to a transaction.<br/>
	/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/unions/ShopPayInstallmentsPaymentDetails"> Read more here</see>.
	/// </summary>
	public const string ShopPayInstallmentsPaymentDetails= "ShopPayInstallmentsPaymentDetails";
}
