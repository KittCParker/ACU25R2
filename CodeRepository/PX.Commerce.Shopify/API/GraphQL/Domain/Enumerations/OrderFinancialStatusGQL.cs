#nullable enable

namespace PX.Commerce.Shopify.API.GraphQL;

/// <summary>
/// Represents the order's current financial status.
/// <see href="https://shopify.dev/docs/api/admin-graphql/latest/enums/OrderDisplayFinancialStatus">Read More.</see> 
/// </summary>
public class OrderFinancialStatusGQL
{
	/// <summary>
	/// The payment provider has validated the customer's payment information. This status appears only for manual payment capture and indicates payments should be captured before the authorization period expires.
	/// </summary>
	public const string Authorized = "AUTHORIZED";

	/// <summary>
	/// The payment wasn't captured before the payment provider's deadline on an authorized order. Some payment providers use this status to indicate failed payment processing.
	/// </summary>
	public const string Expired = "EXPIRED";

	/// <summary>
	/// The payment was automatically or manually captured, or the order was marked as paid.
	/// </summary>
	public const string Paid = "PAID";

	/// <summary>
	/// The payment was manually captured for the order with an amount less than the full order value.
	/// </summary>
	public const string PartiallyPaid = "PARTIALLY_PAID";

	/// <summary>
	/// The amount refunded to a customer is less than the full amount paid for an order.
	/// </summary>
	public const string PartiallyRefunded = "PARTIALLY_REFUNDED";

	/// <summary>
	/// Orders have this status when the payment provider needs time to complete the payment, or when manual payment methods are being used.
	/// </summary>
	public const string Pending = "PENDING";

	/// <summary>
	/// The full amount paid for an order was refunded to the customer.
	/// </summary>
	public const string Refunded = "REFUNDED";

	/// <summary>
	/// An unpaid (payment authorized but not captured) order was manually canceled.
	/// </summary>
	public const string Voided = "VOIDED";
}

